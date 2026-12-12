using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ThesisBoss.Editor
{
    public static class HmmTimingStudy
    {
        const string Previous="Experiments/HmmTraining/20261116_195525";
        const string Extended="outcome-close-v1";
        static string F(double x)=>x.ToString("R",CultureInfo.InvariantCulture);
        public static string LastOutput {get;private set;}
        static void Check(bool value,string message){if(!value) throw new Exception("Timing study: "+message);}
        [Serializable] class Plan
        {
            public string protocol="completed-dodge-outcome-close-development-v1";
            public int[] trainingSeeds=Enumerable.Range(201,20).ToArray(),validationSeeds=Enumerable.Range(301,10).ToArray();
            public string observations="Accept only completed physical displacement. Dodge must start between attack selection and impact and finish by outcome close. Never infer intended direction from planned dodge or future motion.";
            public string variants="Strict/pooled baseline; extended/old-pooled sensing ablation; extended/refitted model. Attack-specific emissions not used.";
            public string timing="Unchanged .8 s telegraph, .2 s outcome, .85 s recovery. Filter/reward update follows evidence collection. No later attack sees future evidence.";
            public string estimator="Supervised counts on known synthetic labels, alpha=1, fixed .5/.5 initial. Same training labels and seeds as previous stage.";
            public string caveat="Reused validation seeds are development data; no final test or human data. Expanded observation budget is an explicit method change.";
            public string sourceSha256;
        }
        static List<DecisionRecord> Collect(bool train)
        {
            var cfg=new ExperimentConfig {hmm=new HmmParameters {observationPolicy=Extended}};
            var all=new List<DecisionRecord>();
            foreach(int seed in Enumerable.Range(train?201:301,train?20:10)) foreach(string family in cfg.families)
            foreach(string schedule in train?new[]{"Stationary","AbruptReturn"}:cfg.schedules)
            foreach(string scenario in train?new[]{"ABA"}:cfg.scenarios) foreach(var mode in new[]{BossMode.B0_Rules,BossMode.B1_SWUCB})
                all.AddRange(BossExperiment.Sequence(cfg,seed,15,scenario,mode,family,schedule));
            return all;
        }
        static void WriteRows(string file,List<DecisionRecord> rows)
        {using(var writer=new StreamWriter(file)){writer.WriteLine(DecisionRecord.Header);foreach(var r in rows)writer.WriteLine(r.Csv());}}
        [MenuItem("Thesis/Study completed late dodge observations")]
        public static void Menu(){Debug.Log(Run());}
        public static string Run()
        {
            string project=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
            var old=JsonUtility.FromJson<HmmParameters>(File.ReadAllText(Path.Combine(project,Previous,"hmm_fitted.json")));old.Validate();
            Check(old.ObservationPolicy=="impact-v1","legacy model observation default");
            string output=Path.Combine(project,"Experiments","TimingStudy",DateTime.UtcNow.ToString("yyyyMMdd_HHmmss"));
            Directory.CreateDirectory(output); LastOutput=output;
            File.WriteAllText(Path.Combine(output,"INCOMPLETE.txt"),"Timing study running");
            File.WriteAllText(Path.Combine(output,"plan.json"),JsonUtility.ToJson(new Plan {sourceSha256=BossExperiment.SourceHash()},true));
            var train=Collect(true);WriteRows(Path.Combine(output,"training_decisions.csv"),train);
            var fitted=HmmTraining.Fit(train);fitted.id="completed-dodge-refit-v1";fitted.observationPolicy=Extended;
            var sensing=old.Copy();sensing.id="completed-dodge-old-emission-v1";sensing.observationPolicy=Extended;
            Check(old.transition.Zip(fitted.transition,(a,b)=>Math.Abs(a-b)).All(x=>x<1e-12),"same transitions when only observation changes");
            File.WriteAllText(Path.Combine(output,"sensing_only_model.json"),JsonUtility.ToJson(sensing,true));
            File.WriteAllText(Path.Combine(output,"refitted_model.json"),JsonUtility.ToJson(fitted,true));
            var validation=Collect(false);WriteRows(Path.Combine(output,"validation_observations.csv"),validation);
            using(var writer=new StreamWriter(Path.Combine(output,"replay.csv")))
            {
                writer.WriteLine("seed,family,schedule,scenario,mode,fight,decision,truth,action,direction,sensing_right,refitted_right");
                foreach(var fight in validation.GroupBy(r=>new {r.seed,r.family,r.schedule,r.scenario,r.mode,r.fight}))
                {
                    var a=new StrategyFilter(sensing);var b=new StrategyFilter(fitted);
                    foreach(var r in fight)
                    {
                        a.Observe(r.direction,r.action);b.Observe(r.direction,r.action);
                        writer.WriteLine(string.Join(",",r.seed,r.family,r.schedule,r.scenario,r.mode,r.fight,r.decision,r.knownTruth,r.action,r.direction,F(a.Right),F(b.Right)));
                    }
                }
            }
            foreach(var pair in new[]{new {name="SensingDevelopment",model=sensing},new {name="RefittedDevelopment",model=fitted}})
                foreach(var progress in BossExperiment.Run(new ExperimentConfig {hmm=pair.model,trainingStatus="Timing study: "+pair.name+"; train 201-220, validation 301-310 reused for development; no final test"},Path.Combine(output,pair.name))){}
            File.WriteAllText(Path.Combine(output,"validation_checks.txt"),Validate(fitted));
            File.Delete(Path.Combine(output,"INCOMPLETE.txt"));
            File.WriteAllText(Path.Combine(output,"COMPLETE.txt"),"Two timing variants and development completed. Independent CSV audit still required; no final test.");
            return output;
        }
        public static string Validate(HmmParameters model)
        {
            var persisted=JsonUtility.FromJson<HmmParameters>(JsonUtility.ToJson(model));
            persisted.Validate();new StrategyFilter(persisted).Observe(1,0);
            Check(!BossCombatRules.AcceptCompletedDodge("impact-v1",.7f,.92f,.8f,1f),"legacy excludes late completion");
            Check(BossCombatRules.AcceptCompletedDodge(Extended,.7f,.92f,.8f,1f),"extended accepts visible completed late dodge");
            Check(!BossCombatRules.AcceptCompletedDodge(Extended,.85f,.95f,.8f,1f),"post-impact start excluded");
            Check(!BossCombatRules.AcceptCompletedDodge(Extended,.7f,1.02f,.8f,1f),"future completion excluded");
            Check(!BossCombatRules.AcceptCompletedDodge(Extended,-1,-1,.8f,1f),"missing dodge excluded");
            var cfg=new ExperimentConfig {hmm=model};
            var a=BossExperiment.Sequence(cfg,101,10,"ABA",BossMode.B2_HMM,"SlowNoisy");
            var b=BossExperiment.Sequence(cfg,101,10,"ABA",BossMode.B3_HMM_Memory,"SlowNoisy");
            Check(a.Where(r=>r.fight==1).Select(r=>r.StableKey.Replace("B2_HMM","MODE")).SequenceEqual(b.Where(r=>r.fight==1).Select(r=>r.StableKey.Replace("B3_HMM_Memory","MODE"))),"first-fight parity");
            Check(a.Any(r=>r.direction!=0 && r.observationTime>r.resolvedAt+.0001f),"late evidence exercised");
            Check(a.All(r=>r.observationTime<=r.completedAt+.0001f),"evidence exists before update");
            Check(a.All(r=>r.direction==0 || BossCombatRules.AcceptCompletedDodge(Extended,r.dodgeStarted,r.dodgeCompleted,r.resolvedAt,r.completedAt)),"observation window constraints");
            var brain=new BossLearning(BossMode.B2_HMM,new ProfileMemory(),10,model);
            brain.Select(new[]{true,true,true,true,true},4);
            Check(brain.Filter.Observations==0 && brain.Filter.Right==.5,"selection has no future observation");
            return "PASS serialized-model readback, timing boundary, future exclusion, first-fight parity, real late observations, pre-update evidence, no selection leakage\n"+PilotValidation.Run()+"\n"+ExperimentValidation.Run()+"\n"+DiversityValidation.Run();
        }
    }
}
