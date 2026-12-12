using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace ThesisBoss
{
    public static class DiversityReport
    {
        public const string EventHeader="family,schedule,scenario,window,seed,mode,fight,event_decision,event_type,new_truth,observed_decisions,first8_hit_rate,first8_posterior_accuracy,confirmation_delay,censored";
        public static void WriteEvents(List<DecisionRecord> rows,StreamWriter writer)
        {
            foreach(var fight in rows.GroupBy(r=>r.fight))
            {
                var ordered=fight.OrderBy(r=>r.decision).ToArray();
                for(int i=1;i<ordered.Length;i++)
                {
                    var row=ordered[i];
                    if(row.knownTruth<0 || row.knownTruth==ordered[i-1].knownTruth) continue;
                    var interval=ordered.Skip(i).TakeWhile(r=>r.knownTruth==row.knownTruth).Take(8).ToArray();
                    int streak=0,delay=-1;
                    for(int j=0;j<interval.Length;j++)
                    {
                        var r=interval[j]; bool confident=Math.Max(r.posteriorRight,1-r.posteriorRight)>=.8;
                        streak=confident && r.predictedProfile==row.knownTruth?streak+1:0;
                        if(streak>=3) {delay=j+1;break;}
                    }
                    writer.WriteLine(string.Join(",",row.family,row.schedule,row.scenario,row.window,row.seed,row.mode,row.fight,row.decision,
                        ordered[i-1].knownTruth==-2?"entered_known_region":"abrupt_switch",row.knownTruth,interval.Length,
                        F(interval.Average(r=>r.hit?1:0)),F(interval.Average(r=>r.predictedProfile==r.knownTruth?1:0)),delay<0?"":delay.ToString(),delay<0?1:0));
                }
            }
        }
        static string F(double value)=>value.ToString("0.000000",CultureInfo.InvariantCulture);
        static double TCritical(int n)
        {
            double[] t={0,12.706,4.303,3.182,2.776,2.571,2.447,2.365,2.306,2.262,2.228,2.201,2.179,2.16,2.145,2.131,2.12,2.11,2.101,2.093,2.086,2.08,2.074,2.069,2.064,2.06,2.056,2.052,2.048,2.045,2.042};
            int df=n-1; return df<t.Length?t[df]:1.96+2.4/df;
        }
        static double[] Differences(List<FightRecord> fights,ExperimentConfig config,string family,string schedule,string scenario,int window)
        {
            return config.seeds.Select(seed=>
            {
                var matched=fights.Where(r=>r.family==family && r.schedule==schedule && r.scenario==scenario && r.window==window && r.seed==seed && r.fight==3).ToArray();
                return matched.Single(r=>r.mode==BossMode.B3_HMM_Memory).EarlyRate-matched.Single(r=>r.mode==BossMode.B2_HMM).EarlyRate;
            }).ToArray();
        }
        [Serializable] class AuditSummary
        {
            public string protocol,sourceSha256;
            public int conditions,fights,decisions,violations,seedsPerCell;
            public float meanSelectionMs,p95SelectionMs;
        }
        public static void Write(ExperimentConfig config,string output,List<FightRecord> fights,List<float> times,int violations)
        {
            times.Sort();
            var audit=new AuditSummary {protocol=config.protocol,sourceSha256=config.sourceSha256,conditions=fights.Count/3,
                fights=fights.Count,decisions=fights.Sum(r=>r.decisions),violations=violations,seedsPerCell=config.seeds.Length,
                meanSelectionMs=times.Average(),p95SelectionMs=times[(int)Math.Ceiling(times.Count*.95)-1]};
            File.WriteAllText(Path.Combine(output,"audit.json"),JsonUtility.ToJson(audit,true));
            var report=new StringBuilder("# Boss deneyleri — "+config.protocol+"\n\n");
            report.AppendLine(audit.conditions+" koşul, "+audit.fights+" karşılaşma, "+audit.decisions+" karar. Her hücrede "+config.seeds.Length+" eşlenik seed vardır; saldırılar bağımsız örnek sayılmaz.\n");
            report.AppendLine("HMM durumu: "+config.trainingStatus+". Gözlem kuralı: "+(config.hmm==null?"impact-v1":config.hmm.ObservationPolicy)+".\n");
            report.AppendLine("Birincil pilot ölçüt: üçüncü karşılaşmanın ilk "+config.earlyDecisions+" kararında B3−B2 isabet oranı farkı. Aşağıdaki tablo, pencerelerin eşit ağırlıklı BETİMSEL ortalamasıdır; pencere seçimi veya bağımsız tekrar sayısını artırmak için kullanılmaz.\n");
            // One column per configured scenario (earlier versions assumed exactly ABA and ABC).
            report.AppendLine("| Oyuncu ailesi | Savaş içi değişim | "+string.Join(" | ",config.scenarios.Select(s=>s+" farkı"))+" |\n|---|---|"+string.Concat(config.scenarios.Select(_=>"---:|")));
            foreach(string family in config.families) foreach(string schedule in config.schedules)
                report.AppendLine("| "+family+" | "+schedule+" | "+string.Join(" | ",config.scenarios.Select(s=>F(config.windows.Average(w=>Differences(fights,config,family,schedule,s,w).Average()))))+" |");
            using(var pairs=new StreamWriter(Path.Combine(output,"paired_effects.csv")))
            {
                pairs.WriteLine("family,schedule,scenario,window,n,mean_B3_minus_B2,ci95_lower,ci95_upper");
                foreach(string family in config.families) foreach(string schedule in config.schedules) foreach(string scenario in config.scenarios) foreach(int window in config.windows)
                {
                    var d=Differences(fights,config,family,schedule,scenario,window); double mean=d.Average();
                    double half=TCritical(d.Length)*Math.Sqrt(d.Sum(x=>(x-mean)*(x-mean))/(d.Length-1)/d.Length);
                    pairs.WriteLine(string.Join(",",family,schedule,scenario,window,d.Length,F(mean),F(mean-half),F(mean+half)));
                }
            }
            using(var means=new StreamWriter(Path.Combine(output,"condition_summary.csv")))
            {
                means.WriteLine("family,schedule,scenario,window,mode,n,F3_early_hit_rate,F3_total_hits,F3_recalls,F3_wrong_recalls,F3_mixed_recalls");
                foreach(var g in fights.Where(r=>r.fight==3).GroupBy(r=>new{r.family,r.schedule,r.scenario,r.window,r.mode}))
                    means.WriteLine(string.Join(",",g.Key.family,g.Key.schedule,g.Key.scenario,g.Key.window,g.Key.mode,g.Count(),
                        F(g.Average(r=>r.EarlyRate)),F(g.Average(r=>r.hits)),F(g.Average(r=>r.recalls)),F(g.Average(r=>r.wrongRecalls)),F(g.Average(r=>r.mixedRecalls))));
            }
            report.AppendLine("\n`paired_effects.csv`: her aile/program/senaryo/pencere için seed düzeyinde %95 Student t aralığı. Çoklu keşifsel karşılaştırmalardır; düzeltilmiş anlamlılık testi yapılmaz. Üç seed veya sıfır örnek varyansı, popülasyon belirsizliğini güvenilir biçimde sınırlandırmaz.\n");
            report.AppendLine("`adaptation_events.csv`: savaş içi bilinen strateji değişiminden sonraki en çok 8 kararda isabet ve tanıma. Uyum gecikmesi: yeni doğru profile en az %80 güvenle üç ardışık karar sonunda ulaşılan karar sayısı. Sekiz kararda doğrulanmazsa censored=1; başarısızlıklar ortalamadan sessizce çıkarılmamalıdır. Kademeli geçişte olay zamanı karışımın %80 yeni tercih bölgesine girişidir, gizli bir ani değişim zamanı değildir. Bu, ÖDÜL toparlanma gecikmesinden farklı bir tanıma ölçütüdür.\n");
            report.AppendLine("Kademeli geçişte %20–%80 arası karışım `mixed` etiketlidir; kesin durum doğruluğu ve yanlış geri çağırma hesabına katılmaz, `mixed_recalls` ayrı sayılır. ABC'nin üçüncü karşılaşmasındaki dikey politika `unseen` olarak kalır. Saldırıya duyarlı oyuncuda etiket temel eğilimi belirtir; gerçekleşmiş her kaçınmanın kesin yönünü belirtmez.\n");
            report.AppendLine("Oyuncu parametreleri ve rastgelelik kanalları protocol.json/SimulatedPlayerPolicy.cs içinde kayıtlıdır. AttackAware yalnızca o anda görünen saldırı türüne tepki verir; HMM posterioru veya gelecek ödül kullanılmaz. Simülasyonun sağlık bitişi ve oyuncu saldırıları kapalıdır; ödül ortak dövüş geometrisinden hesaplanır.\n");
            report.AppendLine("Kural ihlali: "+violations+". Seçim çağrısı ortalama "+F(audit.meanSelectionMs)+" ms; p95 "+F(audit.p95SelectionMs)+" ms. Tam oyun döngüsünün runtime ölçümü değildir.\n");
            report.AppendLine("Kaynak SHA256: `"+config.sourceSha256+"`.\n");
            File.WriteAllText(Path.Combine(output,"RESULTS.md"),report.ToString(),Encoding.UTF8);
            if(violations>0) throw new InvalidOperationException("Fairness violations: "+violations);
        }
    }
}
