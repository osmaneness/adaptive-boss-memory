using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ThesisBoss.Editor
{
    // Supervised, smoothed count estimation from synthetic labels. This is NOT Baum-Welch.
    public static class HmmTraining
    {
        public static string LastOutput { get; private set; }
        static string F(double x)=>x.ToString("R",CultureInfo.InvariantCulture);
        static void Check(bool ok,string message) { if(!ok) throw new Exception("HMM training: "+message); }
        static string Hash(string text)
        {
            using(var hash=SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-","").ToLowerInvariant();
        }
        public static HmmParameters Fit(List<DecisionRecord> rows,double smoothing=1)
        {
            if(smoothing<=0 || double.IsNaN(smoothing) || double.IsInfinity(smoothing)) throw new ArgumentException("Invalid smoothing");
            var t=Enumerable.Repeat(smoothing,4).ToArray();
            var e=Enumerable.Repeat(smoothing,6).ToArray();
            foreach(var fight in rows.GroupBy(r=>new {r.seed,r.family,r.schedule,r.mode,r.scenario,r.window,r.fight}))
            {
                DecisionRecord previous=null;
                foreach(var row in fight.OrderBy(r=>r.decision))
                {
                    if(row.knownTruth<0) { previous=null; continue; }
                    int state=row.knownTruth, observation=row.direction>0?0:row.direction<0?1:2;
                    e[state*3+observation]++;
                    if(previous!=null && row.decision==previous.decision+1) t[previous.knownTruth*2+state]++;
                    previous=row;
                }
            }
            Check(rows.Any(r=>r.knownTruth==0) && rows.Any(r=>r.knownTruth==1),"both states must be represented");
            for(int s=0;s<2;s++)
            {
                double ts=t[s*2]+t[s*2+1], es=e[s*3]+e[s*3+1]+e[s*3+2];
                for(int j=0;j<2;j++) t[s*2+j]/=ts;
                for(int j=0;j<3;j++) e[s*3+j]/=es;
            }
            var model=new HmmParameters {id="supervised-synthetic-v1",transition=t,emission=e};
            model.Validate(); return model;
        }
        static List<DecisionRecord> Collect(int[] seeds,string[] schedules,string[] scenarios)
        {
            var cfg=new ExperimentConfig(); var all=new List<DecisionRecord>();
            foreach(int seed in seeds) foreach(string family in cfg.families) foreach(string schedule in schedules)
            foreach(string scenario in scenarios) foreach(var mode in new[]{BossMode.B0_Rules,BossMode.B1_SWUCB})
                all.AddRange(BossExperiment.Sequence(cfg,seed,15,scenario,mode,family,schedule));
            return all;
        }
        static void Replay(List<DecisionRecord> rows,HmmParameters fitted,string output)
        {
            using(var writer=new StreamWriter(Path.Combine(output,"validation_replay.csv")))
            {
                writer.WriteLine("seed,family,schedule,scenario,mode,fight,decision,truth,observed_direction,pilot_right,fitted_right,pilot_observation_nll,fitted_observation_nll");
                foreach(var fight in rows.GroupBy(r=>new {r.seed,r.family,r.schedule,r.scenario,r.mode,r.fight}))
                {
                    var pilot=new StrategyFilter(); var trained=new StrategyFilter(fitted);
                    foreach(var r in fight.OrderBy(r=>r.decision))
                    {
                        double oldNll=Nll(pilot.Right,new HmmParameters(),r.direction),newNll=Nll(trained.Right,fitted,r.direction);
                        pilot.Observe(r.direction); trained.Observe(r.direction);
                        writer.WriteLine(string.Join(",",r.seed,r.family,r.schedule,r.scenario,r.mode,r.fight,r.decision,r.knownTruth,r.direction,F(pilot.Right),F(trained.Right),F(oldNll),F(newNll)));
                    }
                }
            }
        }
        static double Nll(double right,HmmParameters m,int direction)
        {
            double p=m.transition[0]*right+m.transition[2]*(1-right);
            int o=direction>0?0:direction<0?1:2;
            return -Math.Log(p*m.emission[o]+(1-p)*m.emission[3+o]);
        }
        [MenuItem("Thesis/Train HMM and run development comparison")]
        public static void RunMenu() { Debug.Log(Run()); }
        public static string Run()
        {
            var trainSeeds=Enumerable.Range(201,20).ToArray(); var validationSeeds=Enumerable.Range(301,10).ToArray();
            Check(!trainSeeds.Intersect(validationSeeds).Any() && !trainSeeds.Intersect(new[]{101,102,103}).Any(),"disjoint seed sets");
            string output=Path.GetFullPath(Path.Combine(Application.dataPath,"..","Experiments","HmmTraining",DateTime.UtcNow.ToString("yyyyMMdd_HHmmss")));
            Directory.CreateDirectory(output); LastOutput=output;
            File.WriteAllText(Path.Combine(output,"INCOMPLETE.txt"),"Training and evaluation running");
            var train=Collect(trainSeeds,new[]{"Stationary","AbruptReturn"},new[]{"ABA"});
            var model=Fit(train); string json=JsonUtility.ToJson(model,true);
            File.WriteAllText(Path.Combine(output,"hmm_fitted.json"),json);
            using(var writer=new StreamWriter(Path.Combine(output,"training_decisions.csv")))
            { writer.WriteLine(DecisionRecord.Header); foreach(var row in train) writer.WriteLine(row.Csv()); }
            var validation=Collect(validationSeeds,new[]{"Stationary","AbruptReturn","GradualSwitch"},new[]{"ABA","ABC"});
            Replay(validation,model,output);
            string scripts=string.Join("\n",Directory.GetFiles(Path.Combine(Application.dataPath,"Thesis"),"*.cs",SearchOption.AllDirectories).OrderBy(p=>p,StringComparer.Ordinal).Select(File.ReadAllText));
            File.WriteAllText(Path.Combine(output,"split_manifest.json"),JsonUtility.ToJson(new Manifest {
                trainingSeeds=trainSeeds,validationSeeds=validationSeeds,trainingDecisions=train.Count,validationDecisions=validation.Count,
                sourceSha256=Hash(scripts),modelSha256=Hash(json),unityVersion=Application.unityVersion },true));
            var cfg=new ExperimentConfig {hmm=model,trainingStatus="Supervised synthetic-label HMM; seeds 201-220; Laplace alpha=1; fixed initial .5/.5; validation 301-310 is not a final test"};
            string development=Path.Combine(output,"FittedDevelopment");
            foreach(var progress in BossExperiment.Run(cfg,development)) { }
            Validate(model);
            File.Delete(Path.Combine(output,"INCOMPLETE.txt"));
            File.WriteAllText(Path.Combine(output,"COMPLETE.txt"),"Synthetic supervised fit, independent validation replay, and development comparison completed. Final test not run.");
            return output;
        }
        [Serializable] class Manifest
        {
            public string estimator="Supervised labeled count estimates with Laplace alpha=1; not Baum-Welch";
            public string initial="Fixed .5/.5 to avoid encoding the experiment's A-first ordering";
            public string training="B0/B1 only; all four families; Stationary/AbruptReturn; ABA; window=15; no mixed/unseen states; no cross-fight transitions";
            public string validation="B0/B1 held-out observation replay; four families; three schedules; ABA/ABC; seed-level summaries; no final-test claim";
            public string selection="No model/window selection from validation; fitted model remains opt-in. Development comparison uses 101-103 only.";
            public string limitations="Synthetic labels; pooled action-independent emissions; action-dependent reactions and wall censoring can violate HMM assumptions; fixed budget; no human study";
            public int[] trainingSeeds,validationSeeds;
            public int trainingDecisions,validationDecisions;
            public string sourceSha256,modelSha256,unityVersion;
        }
        public static string Validate(HmmParameters model)
        {
            model.Validate(); var copy=model.Copy(); var filter=new StrategyFilter(copy);
            copy.emission[0]=0; // A caller mutation must not affect the filter's copied parameters.
            for(int i=0;i<10000;i++) filter.Observe(i%3-1);
            Check(!double.IsNaN(filter.Right) && filter.Right>0 && filter.Right<1,"finite posterior");
            bool rejected=false; try { new StrategyFilter(new HmmParameters {transition=new[]{1.0,0.0,0.0,1.0}}); } catch(ArgumentException) {rejected=true;}
            Check(rejected,"reject invalid model");
            var cfg=new ExperimentConfig {hmm=model};
            var a=BossExperiment.Sequence(cfg,101,15,"ABA",BossMode.B2_HMM);
            var b=BossExperiment.Sequence(cfg,101,15,"ABA",BossMode.B3_HMM_Memory);
            Check(a.Where(r=>r.fight==1).Select(r=>r.StableKey.Replace("B2_HMM","MODE")).SequenceEqual(b.Where(r=>r.fight==1).Select(r=>r.StableKey.Replace("B3_HMM_Memory","MODE"))),"fitted B2/B3 first-fight parity");
            Check(PilotValidation.Run().Contains("passed"),"legacy core validation");
            Check(ExperimentValidation.Run().Contains("passed"),"legacy experiment validation");
            File.WriteAllText(Path.Combine(LastOutput,"validation_checks.txt"),"PASS: finite posterior; invalid model rejected; fitted B2/B3 first-fight parity; legacy learning and experiment checks\n"+DiversityValidation.Run());
            return "HMM and legacy validation passed";
        }
    }
}
