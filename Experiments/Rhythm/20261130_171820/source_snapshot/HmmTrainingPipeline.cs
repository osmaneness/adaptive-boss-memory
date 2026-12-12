using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace ThesisBoss
{
    [Serializable] public class HmmTrainingPlan
    {
        public string protocol="offline-supervised-hmm-v1";
        public int[] trainingSeeds=Enumerable.Range(501,10).ToArray();
        public int[] validationSeeds=Enumerable.Range(601,6).ToArray();
        public string heldOutTestSeeds="901-950 reserved; never generated or evaluated in this pipeline";
        public int window=10,decisionsPerFight=48;
        public string collectionPolicy="B0_Rules on independent seeds; HMM does not control training data collection";
        public string[] families={"Reference","FastConsistent","SlowNoisy","AttackAware"};
        public string[] schedules={"Stationary","AbruptReturn","GradualSwitch"};
        public string initialPrior="Uniform 0.5/0.5 fixed by design";
        public string inference="Predict with T then condition on current completed observation, matching existing runtime convention";
        public string[] matrixOrdering={"states: right,left","emissions per state: right,left,neutral"};
        public string sourceSha256,trainingDataSha256,createdUtc;
        public void Validate()
        {
            if(trainingSeeds.Length<2 || validationSeeds.Length<2 || trainingSeeds.Distinct().Count()!=trainingSeeds.Length || validationSeeds.Distinct().Count()!=validationSeeds.Length || trainingSeeds.Intersect(validationSeeds).Any()) throw new ArgumentException("Invalid train-validation split");
            if(trainingSeeds.Concat(validationSeeds).Any(s=>s>=901 && s<=950 || s>=101 && s<=103)) throw new ArgumentException("Reserved or original development seed used for fitting/validation");
        }
    }
    public static class HmmTrainingPipeline
    {
        public sealed class Progress {public string label,directory; public int completed,total;}
        public sealed class FilterScore
        {
            public string model,family,schedule,scenario; public int seed,known,excluded,correct;
            public double brier,logLoss;
            public double Accuracy=>(double)correct/known;
            public string Csv()=>string.Join(",",model,seed,family,schedule,scenario,known,excluded,F(Accuracy),F(brier/known),F(logLoss/known));
        }
        public sealed class InteractiveScore { public string model; public FightRecord fight; }
        static string F(double x)=>x.ToString("0.000000000",CultureInfo.InvariantCulture);
        public static string NewDirectory()=>Path.GetFullPath(Path.Combine(Application.dataPath,"..","Experiments","HMMTraining",DateTime.UtcNow.ToString("yyyyMMdd_HHmmss")+"_"+Guid.NewGuid().ToString("N").Substring(0,6)));
        public static string HashFile(string path)
        { using(var sha=SHA256.Create()) using(var file=File.OpenRead(path)) return Hex(sha.ComputeHash(file)); }
        static string Hex(byte[] bytes)=>BitConverter.ToString(bytes).Replace("-","").ToLowerInvariant();
        static string ModelHash(HmmParameters model)
        {
            using(var sha=SHA256.Create()) return Hex(sha.ComputeHash(Encoding.UTF8.GetBytes(string.Join(",",model.transition.Concat(model.emission).Select(x=>x.ToString("R",CultureInfo.InvariantCulture))))));
        }
        public static IEnumerable<Progress> Run(HmmTrainingPlan plan,string output)
        {
            plan.Validate(); Directory.CreateDirectory(output);
            plan.createdUtc=DateTime.UtcNow.ToString("O"); plan.sourceSha256=BossExperiment.SourceHash();
            File.WriteAllText(Path.Combine(output,"plan.json"),JsonUtility.ToJson(plan,true));
            File.WriteAllText(Path.Combine(output,"INCOMPLETE.txt"),"Training/validation pipeline running");
            var cfg=new ExperimentConfig {decisionsPerFight=plan.decisionsPerFight};
            int per=plan.families.Length*plan.schedules.Length;
            int total=per*(plan.trainingSeeds.Length+plan.validationSeeds.Length*2+plan.validationSeeds.Length*8),done=0;
            var training=new List<List<DecisionRecord>>();
            using(var writer=new StreamWriter(Path.Combine(output,"training_decisions.csv")))
            {
                writer.WriteLine(DecisionRecord.Header);
                foreach(string family in plan.families) foreach(string schedule in plan.schedules) foreach(int seed in plan.trainingSeeds)
                {
                    var rows=BossExperiment.Sequence(cfg,seed,plan.window,"ABA",BossMode.B0_Rules,family,schedule);
                    training.Add(rows); foreach(var row in rows) writer.WriteLine(row.Csv()); writer.Flush();
                    yield return new Progress {directory=output,completed=++done,total=total,label="Training collection / "+family+" / "+schedule+" / "+seed};
                }
            }
            var fitted=HmmFitting.Fit(training,out var evidence);
            fitted.id="supervised-counts-"+ModelHash(fitted).Substring(0,12);
            plan.trainingDataSha256=HashFile(Path.Combine(output,"training_decisions.csv"));
            File.WriteAllText(Path.Combine(output,"plan.json"),JsonUtility.ToJson(plan,true));
            File.WriteAllText(Path.Combine(output,"fit_evidence.json"),JsonUtility.ToJson(evidence,true));
            File.WriteAllText(Path.Combine(output,"candidate_model.json"),JsonUtility.ToJson(fitted,true));
            File.WriteAllText(Path.Combine(output,"manual_model.json"),JsonUtility.ToJson(new HmmParameters(),true));
            WriteEmissionAudit(output,training);
            string frozen=JsonUtility.ToJson(fitted);
            training.Clear();
            var scores=new List<FilterScore>(); var interactive=new List<InteractiveScore>();
            using(var raw=new StreamWriter(Path.Combine(output,"validation_observations.csv")))
            using(var filtered=new StreamWriter(Path.Combine(output,"validation_filter.csv")))
            using(var summary=new StreamWriter(Path.Combine(output,"validation_sequences.csv")))
            {
                raw.WriteLine(DecisionRecord.Header);
                filtered.WriteLine("model,seed,family,schedule,scenario,fight,decision,truth_kind,known_truth,observation,posterior_right,correct,brier,log_loss");
                summary.WriteLine("model,seed,family,schedule,scenario,known_count,excluded_count,accuracy,brier,log_loss");
                foreach(string family in plan.families) foreach(string schedule in plan.schedules) foreach(string scenario in new[]{"ABA","ABC"}) foreach(int seed in plan.validationSeeds)
                {
                    var rows=BossExperiment.Sequence(cfg,seed,plan.window,scenario,BossMode.B0_Rules,family,schedule);
                    foreach(var row in rows) raw.WriteLine(row.Csv());
                    foreach(string variant in new[]{"manual","fitted"})
                    {
                        var score=Replay(rows,variant,variant=="manual"?new HmmParameters():fitted,filtered);
                        scores.Add(score); summary.WriteLine(score.Csv());
                    }
                    raw.Flush(); filtered.Flush(); summary.Flush();
                    yield return new Progress {directory=output,completed=++done,total=total,label="Paired observation validation / "+family+" / "+schedule+" / "+scenario+" / "+seed};
                }
            }
            int violations=0;
            using(var decisions=new StreamWriter(Path.Combine(output,"interactive_decisions.csv")))
            using(var fights=new StreamWriter(Path.Combine(output,"interactive_fights.csv")))
            using(var events=new StreamWriter(Path.Combine(output,"interactive_events.csv")))
            {
                decisions.WriteLine("model,"+DecisionRecord.Header); fights.WriteLine("model,"+FightRecord.Header); events.WriteLine("model,"+DiversityReport.EventHeader);
                foreach(string family in plan.families) foreach(string schedule in plan.schedules) foreach(string scenario in new[]{"ABA","ABC"}) foreach(int seed in plan.validationSeeds) foreach(string variant in new[]{"manual","fitted"}) foreach(var mode in new[]{BossMode.B2_HMM,BossMode.B3_HMM_Memory})
                {
                    var condition=new ExperimentConfig {hmm=variant=="manual"?new HmmParameters():fitted,decisionsPerFight=plan.decisionsPerFight};
                    var rows=BossExperiment.Sequence(condition,seed,plan.window,scenario,mode,family,schedule);
                    foreach(var row in rows)
                    {
                        decisions.WriteLine(variant+","+row.Csv());
                        if(!row.allowed || row.resolvedAt-row.selectedAt<.7999f || row.completedAt-row.resolvedAt<.1999f || row.memoryWeight>3.001f || row.fight==1 && row.memoryWeight>0) violations++;
                    }
                    foreach(var stats in BossExperiment.Summarize(rows,12)) {interactive.Add(new InteractiveScore {model=variant,fight=stats}); fights.WriteLine(variant+","+stats.Csv());}
                    using(var stream=new MemoryStream())
                    {
                        using(var temp=new StreamWriter(stream,Encoding.UTF8,1024,true)) {DiversityReport.WriteEvents(rows,temp); temp.Flush();}
                        foreach(string line in Encoding.UTF8.GetString(stream.ToArray()).TrimStart('\uFEFF').Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)) events.WriteLine(variant+","+line);
                    }
                    decisions.Flush(); fights.Flush(); events.Flush();
                    yield return new Progress {directory=output,completed=++done,total=total,label="Interactive validation / "+variant+" / "+mode+" / "+family+" / "+schedule+" / "+seed};
                }
            }
            if(JsonUtility.ToJson(fitted)!=frozen) throw new InvalidOperationException("Fitted parameters changed during validation");
            if(violations>0) throw new InvalidOperationException("Training validation fairness violations: "+violations);
            HmmTrainingReport.Write(output,plan,evidence,scores,interactive,violations);
            File.Delete(Path.Combine(output,"INCOMPLETE.txt"));
            File.WriteAllText(Path.Combine(output,"COMPLETE.txt"),"Offline supervised fit + disjoint validation complete. No held-out test seeds evaluated.\nModel: "+fitted.id);
        }
        public static FilterScore Replay(List<DecisionRecord> rows,string variant,HmmParameters parameters,StreamWriter writer=null)
        {
            var first=rows.First();
            var score=new FilterScore {model=variant,seed=first.seed,family=first.family,schedule=first.schedule,scenario=first.scenario};
            foreach(var fight in rows.GroupBy(r=>r.fight))
            {
                var filter=new StrategyFilter(parameters);
                foreach(var row in fight.OrderBy(r=>r.decision))
                {
                    filter.Observe(row.direction);
                    bool known=row.knownTruth>=0,correct=known && filter.Profile==row.knownTruth;
                    double brier=known?2*Math.Pow(filter.Right-(row.knownTruth==0?1:0),2):0;
                    double loss=known?-Math.Log(Math.Max(1e-12,row.knownTruth==0?filter.Right:1-filter.Right)):0;
                    if(known) {score.known++;score.correct+=correct?1:0;score.brier+=brier;score.logLoss+=loss;} else score.excluded++;
                    writer?.WriteLine(string.Join(",",variant,row.seed,row.family,row.schedule,row.scenario,row.fight,row.decision,row.TruthKind,known?row.knownTruth.ToString():"",row.direction,F(filter.Right),known?(correct?"1":"0"):"",known?F(brier):"",known?F(loss):""));
                }
            }
            return score;
        }
        static void WriteEmissionAudit(string output,List<List<DecisionRecord>> training)
        {
            using(var writer=new StreamWriter(Path.Combine(output,"training_emissions_by_action.csv")))
            {
                writer.WriteLine("state,action,n,right,left,neutral");
                foreach(var g in training.SelectMany(x=>x).Where(r=>r.knownTruth>=0).GroupBy(r=>new {r.knownTruth,r.action}))
                    writer.WriteLine(string.Join(",",g.Key.knownTruth,g.Key.action,g.Count(),g.Count(r=>r.direction>0),g.Count(r=>r.direction<0),g.Count(r=>r.direction==0)));
            }
        }
    }
}
