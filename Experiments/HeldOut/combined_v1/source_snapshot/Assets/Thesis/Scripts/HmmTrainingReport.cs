using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace ThesisBoss
{
    public static class HmmTrainingReport
    {
        static string F(double x)=>x.ToString("0.000000000",CultureInfo.InvariantCulture);
        static double Critical(int n)
        {
            double[] t={0,12.706,4.303,3.182,2.776,2.571,2.447,2.365,2.306,2.262,2.228,2.201,2.179,2.16,2.145,2.131,2.12,2.11,2.101,2.093,2.086,2.08,2.074,2.069,2.064,2.06,2.056,2.052,2.048,2.045,2.042};
            int df=n-1; return df<t.Length?t[df]:1.96+2.4/df;
        }
        static (double mean,double half) Interval(double[] differences)
        {
            double mean=differences.Average();
            return (mean,Critical(differences.Length)*Math.Sqrt(differences.Sum(d=>(d-mean)*(d-mean))/(differences.Length-1)/differences.Length));
        }
        [Serializable] class Audit
        {
            public int trainingDecisions,trainingIncluded,trainingExcluded,validationObservationSequences,interactiveSequences,interactiveFights,interactiveDecisions,violations;
            public string sourceSha256,trainingDataSha256;
            public bool finalTestSeedsUsed=false,modelPromotedToDefault=false;
        }
        public static void Write(string output,HmmTrainingPlan plan,HmmFitEvidence evidence,List<HmmTrainingPipeline.FilterScore> scores,List<HmmTrainingPipeline.InteractiveScore> interactive,int violations)
        {
            var audit=new Audit {trainingDecisions=evidence.included+evidence.excluded,trainingIncluded=evidence.included,trainingExcluded=evidence.excluded,
                validationObservationSequences=scores.Count/2,interactiveSequences=interactive.Count/3,interactiveFights=interactive.Count,
                interactiveDecisions=interactive.Sum(r=>r.fight.decisions),violations=violations,sourceSha256=plan.sourceSha256,trainingDataSha256=plan.trainingDataSha256};
            File.WriteAllText(Path.Combine(output,"audit.json"),JsonUtility.ToJson(audit,true));
            var report=new StringBuilder("# Ayrı eğitim ve doğrulama ile HMM parametre kestirimi\n\n");
            report.AppendLine("Eğitim seed'leri: "+string.Join(", ",plan.trainingSeeds)+". Doğrulama seed'leri: "+string.Join(", ",plan.validationSeeds)+". 901–950 ana test için ayrılmıştır, bu aşamada çalıştırılmadı.\n");
            report.AppendLine("Model, bilinen simülasyon etiketleri üzerinde geçiş ve yayım sayımlarının alpha=1 ile düzeltilmesiyle kestirildi. Bu işlem denetimli parametre kestirimidir, Baum–Welch değildir. Başlangıç inancı 0.5/0.5 olarak sabittir. Kademeli belirsiz ve görülmeyen durumlar parametre sayımlarına girmez. İnsan verisi kullanılmadı.\n");
            report.AppendLine("Eğitimde "+audit.trainingDecisions+" karar, aynı gözlemlerde eşlenik doğrulamada "+audit.validationObservationSequences+" üçlü karşılaşma dizisi, etkileşimli doğrulamada "+audit.interactiveFights+" karşılaşma / "+audit.interactiveDecisions+" karar üretildi.\n");
            report.AppendLine("## Aynı gözlem dizilerinde filtre kalitesi\n\nÖnce her aile/seed içinde değişim programları ve senaryolar eşit ağırlıkla ortalanır. Sonra seed düzeyinde eşlenik fark ve %95 t aralığı hesaplanır. Brier ve log loss için daha düşük değer daha iyidir.\n");
            report.AppendLine("| Oyuncu ailesi | Elle verilen doğruluk | Kestirilen doğruluk | Fark yüzde puan | %95 t alt | %95 t üst | Log loss farkı |\n|---|---:|---:|---:|---:|---:|---:|");
            using(var paired=new StreamWriter(Path.Combine(output,"validation_paired_by_seed.csv")))
            {
                paired.WriteLine("family,seed,manual_accuracy,fitted_accuracy,accuracy_delta,manual_brier,fitted_brier,brier_delta,manual_log_loss,fitted_log_loss,log_loss_delta");
                foreach(string family in plan.families)
                {
                    var accuracy=new List<double>(); double manualMean=0,fittedMean=0,lossDelta=0;
                    foreach(int seed in plan.validationSeeds)
                    {
                        var hand=scores.Where(s=>s.family==family && s.seed==seed && s.model=="manual").ToArray();
                        var fit=scores.Where(s=>s.family==family && s.seed==seed && s.model=="fitted").ToArray();
                        double a=hand.Average(s=>s.Accuracy),b=fit.Average(s=>s.Accuracy);
                        double ab=hand.Average(s=>s.brier/s.known),bb=fit.Average(s=>s.brier/s.known);
                        double al=hand.Average(s=>s.logLoss/s.known),bl=fit.Average(s=>s.logLoss/s.known);
                        accuracy.Add(b-a); manualMean+=a; fittedMean+=b; lossDelta+=bl-al;
                        paired.WriteLine(string.Join(",",family,seed,F(a),F(b),F(b-a),F(ab),F(bb),F(bb-ab),F(al),F(bl),F(bl-al)));
                    }
                    var ci=Interval(accuracy.ToArray()); int n=plan.validationSeeds.Length;
                    report.AppendLine("| "+family+" | "+F(100*manualMean/n)+" | "+F(100*fittedMean/n)+" | "+F(ci.mean*100)+" | "+F((ci.mean-ci.half)*100)+" | "+F((ci.mean+ci.half)*100)+" | "+F(lossDelta/n)+" |");
                }
            }
            using(var effect=new StreamWriter(Path.Combine(output,"interactive_effects.csv")))
            {
                effect.WriteLine("comparison,family,schedule,scenario,model,mode,n,mean_difference,ci95_lower,ci95_upper");
                foreach(string family in plan.families) foreach(string schedule in plan.schedules) foreach(string scenario in new[]{"ABA","ABC"})
                {
                    var cells=interactive.Where(x=>x.fight.family==family && x.fight.schedule==schedule && x.fight.scenario==scenario && x.fight.fight==3).ToArray();
                    foreach(string variant in new[]{"manual","fitted"})
                    {
                        var d=plan.validationSeeds.Select(seed=>cells.Single(x=>x.model==variant && x.fight.seed==seed && x.fight.mode==BossMode.B3_HMM_Memory).fight.EarlyRate-cells.Single(x=>x.model==variant && x.fight.seed==seed && x.fight.mode==BossMode.B2_HMM).fight.EarlyRate).ToArray();
                        var ci=Interval(d); effect.WriteLine(string.Join(",","memory_B3_minus_B2",family,schedule,scenario,variant,"",d.Length,F(ci.mean),F(ci.mean-ci.half),F(ci.mean+ci.half)));
                    }
                    foreach(var mode in new[]{BossMode.B2_HMM,BossMode.B3_HMM_Memory})
                    {
                        var d=plan.validationSeeds.Select(seed=>cells.Single(x=>x.model=="fitted" && x.fight.seed==seed && x.fight.mode==mode).fight.EarlyRate-cells.Single(x=>x.model=="manual" && x.fight.seed==seed && x.fight.mode==mode).fight.EarlyRate).ToArray();
                        var ci=Interval(d); effect.WriteLine(string.Join(",","fitted_minus_manual",family,schedule,scenario,"",mode,d.Length,F(ci.mean),F(ci.mean-ci.half),F(ci.mean+ci.half)));
                    }
                }
            }
            report.AppendLine("\n## Etkileşimli doğrulama\n\n`interactive_effects.csv`, her aile/değişim/senaryo için iki ayrı farkı içerir: aynı model altında B3−B2 bellek katkısı ve aynı yöntem altında kestirilen−elle verilen model katkısı. Ölçüt üçüncü karşılaşmanın ilk 12 kararındaki isabet oranıdır. Bu başlangıç ölçütü orta savaştaki değişimleri tek başına açıklamaz; ham değişim olayları interactive_events.csv içindedir. Pencere bu aşamada her koşulda 10 olarak sabittir, doğrulamada en iyi pencere seçilmedi.\n");
            report.AppendLine("Aynı gözlem üzerinde filtre doğrulaması, farklı modelin farklı saldırılar seçtiği etkileşimli değerlendirmeden ayrıdır. İkinci durumda yöntemlerin konum/ödül izleri ayrışabilir. Her model ve yöntem yeni, özel bir profil belleğiyle başlar; manuel oyun profilleri okunmaz.\n");
            report.AppendLine("## Sınırlar ve model durumu\n\nTek bir T ve E matrisi farklı oyuncu ailelerini ve programlarını birleştirir. Saldırıya bağlı emisyon farklılıklarını ortalamak model uyumsuzluğu yaratabilir. Eğitimdeki saldırı politikası B0_Rules, etkileşimli doğrulamadaki politika B2/B3'tür. training_emissions_by_action.csv bu dağılım farkını incelemek için saklanır. Geç/nötr gözlemler için ayrı bir kayıp gözlem modeli henüz yoktur.\n");
            report.AppendLine("Aday parametreler doğrulama başlamadan donduruldu. Doğrulama etiketleri parametreleri güncellemez. Aday model otomatik olarak varsayılan oyun modeli yapılmadı. Buradaki seçim ve yorumlar doğrulama aşamasına aittir; ana test sonucu olarak sunulamaz.\n");
            report.AppendLine("Kural ihlali: "+violations+". Eğitim verisi SHA256: `"+plan.trainingDataSha256+"`. Kaynak SHA256: `"+plan.sourceSha256+"`.");
            File.WriteAllText(Path.Combine(output,"RESULTS.md"),report.ToString(),Encoding.UTF8);
        }
    }
}
