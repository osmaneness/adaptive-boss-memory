using System;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ThesisBoss.Editor
{
    public static class HmmContextStudy
    {
        const string TrainingRun="Experiments/HmmTraining/20261116_195525";
        const double PriorStrength=30; // Fixed before validation; not tuned on validation seeds.
        static string F(double value)=>value.ToString("R",CultureInfo.InvariantCulture);
        public static string LastOutput {get;private set;}
        static void Check(bool ok,string message) {if(!ok) throw new Exception("Context validation: "+message);}
        [Serializable] class Plan
        {
            public string protocol="action-conditioned-hmm-development-v1";
            public string trainingRun=TrainingRun;
            public int[] trainingSeeds=Enumerable.Range(201,20).ToArray(),validationSeeds=Enumerable.Range(301,10).ToArray();
            public double priorStrength=PriorStrength;
            public string estimate="(action/state/observation counts + 30 * pooled emission) / (action/state counts + 30)";
            public string inference="Attack-conditioned emission only. Transition and initial copied from pooled model. No family, truth, latency, reward or future input.";
            public string caveat="Validation seeds have been examined before; this is iterative development, not a fresh confirmatory test. Repeated model comparisons and synthetic labels limit inference.";
            public string sourceSha256;
        }
        [MenuItem("Thesis/Study attack-conditioned HMM")]
        public static void Menu(){Debug.Log(Run());}
        public static string Run()
        {
            string project=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
            string training=Path.Combine(project,TrainingRun);
            if(!File.Exists(Path.Combine(training,"COMPLETE.txt"))) throw new Exception("Training run incomplete");
            var pooled=JsonUtility.FromJson<HmmParameters>(File.ReadAllText(Path.Combine(training,"hmm_fitted.json")));
            pooled.Validate();
            var model=pooled.Copy(); model.id="action-conditioned-supervised-v1"; model.actionEmission=new double[30];
            var counts=new double[30]; int count=0;
            using(var reader=new StreamReader(Path.Combine(training,"training_decisions.csv")))
            {
                string[] header=reader.ReadLine().Split(',');
                int si=Array.IndexOf(header,"seed"),ti=Array.IndexOf(header,"known_truth"),ai=Array.IndexOf(header,"action"),oi=Array.IndexOf(header,"observed_direction");
                string line;
                while((line=reader.ReadLine())!=null)
                {
                    var fields=line.Split(','); int seed=int.Parse(fields[si]);
                    Check(seed>=201 && seed<=220,"training split");
                    if(string.IsNullOrEmpty(fields[ti])) continue;
                    int truth=int.Parse(fields[ti]),action=int.Parse(fields[ai]),direction=int.Parse(fields[oi]);
                    Check(truth>=0 && truth<2 && action>=0 && action<5,"training label/action");
                    counts[action*6+truth*3+(direction>0?0:direction<0?1:2)]++; count++;
                }
            }
            Check(count==46080,"training row count");
            for(int a=0;a<5;a++) for(int s=0;s<2;s++)
            {
                int start=a*6+s*3; double total=counts[start]+counts[start+1]+counts[start+2];
                for(int o=0;o<3;o++) model.actionEmission[start+o]=(counts[start+o]+PriorStrength*pooled.emission[s*3+o])/(total+PriorStrength);
            }
            model.Validate();
            string output=Path.Combine(project,"Experiments","ContextStudy",DateTime.UtcNow.ToString("yyyyMMdd_HHmmss"));
            Directory.CreateDirectory(output); LastOutput=output;
            File.WriteAllText(Path.Combine(output,"INCOMPLETE.txt"),"Context study running");
            File.WriteAllText(Path.Combine(output,"plan.json"),JsonUtility.ToJson(new Plan {sourceSha256=BossExperiment.SourceHash()},true));
            File.WriteAllText(Path.Combine(output,"pooled_model.json"),JsonUtility.ToJson(pooled,true));
            File.WriteAllText(Path.Combine(output,"context_model.json"),JsonUtility.ToJson(model,true));
            using(var raw=new StreamWriter(Path.Combine(output,"validation_observations.csv")))
            using(var replay=new StreamWriter(Path.Combine(output,"replay.csv")))
            {
                raw.WriteLine(DecisionRecord.Header);
                replay.WriteLine("seed,family,schedule,scenario,mode,fight,decision,truth,action,observation,pooled_right,context_right");
                var cfg=new ExperimentConfig();
                foreach(int seed in Enumerable.Range(301,10)) foreach(string family in cfg.families) foreach(string schedule in cfg.schedules)
                foreach(string scenario in cfg.scenarios) foreach(var mode in new[]{BossMode.B0_Rules,BossMode.B1_SWUCB})
                {
                    var rows=BossExperiment.Sequence(cfg,seed,15,scenario,mode,family,schedule);
                    foreach(var fight in rows.GroupBy(r=>r.fight))
                    {
                        var p=new StrategyFilter(pooled); var c=new StrategyFilter(model);
                        foreach(var r in fight)
                        {
                            p.Observe(r.direction,r.action); c.Observe(r.direction,r.action); raw.WriteLine(r.Csv());
                            replay.WriteLine(string.Join(",",seed,family,schedule,scenario,mode,r.fight,r.decision,r.knownTruth,r.action,r.direction,F(p.Right),F(c.Right)));
                        }
                    }
                }
            }
            foreach(var progress in BossExperiment.Run(new ExperimentConfig {hmm=model,trainingStatus="Action-conditioned synthetic-label fit; train 201-220; shrinkage 30 pre-fixed; validation 301-310 reused for development"},Path.Combine(output,"ContextDevelopment"))) {}
            File.WriteAllText(Path.Combine(output,"validation_checks.txt"),Validate(model));
            File.Delete(Path.Combine(output,"INCOMPLETE.txt"));
            File.WriteAllText(Path.Combine(output,"COMPLETE.txt"),"Context fit and development completed; independent Python audit still required. No final test.");
            return output;
        }
        public static string Validate(HmmParameters model)
        {
            var p=new HmmParameters(); var equivalent=p.Copy(); equivalent.actionEmission=new double[30];
            for(int a=0;a<5;a++) Array.Copy(p.emission,0,equivalent.actionEmission,a*6,6);
            var original=new StrategyFilter(p); var contextual=new StrategyFilter(equivalent);
            for(int i=0;i<1000;i++) {original.Observe(i%3-1);contextual.Observe(i%3-1,i%5);Check(Math.Abs(original.Right-contextual.Right)<1e-12,"equal matrix regression");}
            var copy=model.Copy(); var isolated=new StrategyFilter(copy);var control=new StrategyFilter(model);
            copy.actionEmission[0]=.0001;
            for(int i=0;i<5000;i++){ isolated.Observe(i%3-1,i%5);control.Observe(i%3-1,i%5);Check(isolated.Right==control.Right,"deep copy and finite filter");}
            bool invalid=false;try{new StrategyFilter(model).Observe(1);}catch(ArgumentOutOfRangeException){invalid=true;}Check(invalid,"require attack context");
            var cfg=new ExperimentConfig {hmm=model};
            var b2=BossExperiment.Sequence(cfg,101,10,"ABA",BossMode.B2_HMM);
            var b3=BossExperiment.Sequence(cfg,101,10,"ABA",BossMode.B3_HMM_Memory);
            Check(b2.Where(r=>r.fight==1).Select(r=>r.StableKey.Replace("B2_HMM","MODE")).SequenceEqual(b3.Where(r=>r.fight==1).Select(r=>r.StableKey.Replace("B3_HMM_Memory","MODE"))),"context first-fight B2/B3 parity");
            return "PASS equal-matrix legacy regression; deep copy; required context; B2/B3 parity\n"+PilotValidation.Run()+"\n"+ExperimentValidation.Run()+"\n"+DiversityValidation.Run();
        }
    }
}
