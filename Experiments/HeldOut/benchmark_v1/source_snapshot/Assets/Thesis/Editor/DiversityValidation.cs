using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ThesisBoss.Editor
{
    public static class DiversityValidation
    {
        static void Check(bool value,string message) { if(!value) throw new Exception("Diversity validation: "+message); }
        [MenuItem("Thesis/Validate player diversity")]
        public static void RunMenu() { Debug.Log(Run()); }
        public static string Run()
        {
            var cfg=new ExperimentConfig {decisionsPerFight=24,earlyDecisions=6};
            foreach(string family in cfg.families)
            {
                var spec=SimulatedPlayerPolicy.Describe(family);
                Check(spec.preferred+spec.opposite<=1 && spec.preferred>spec.opposite && spec.latencyMax>=spec.latencyMin,"valid policy probabilities");
                foreach(string schedule in cfg.schedules)
                {
                    var a=BossExperiment.Sequence(cfg,101,10,"ABA",BossMode.B3_HMM_Memory,family,schedule);
                    var b=BossExperiment.Sequence(cfg,101,10,"ABA",BossMode.B3_HMM_Memory,family,schedule);
                    Check(a.Select(r=>r.StableKey).SequenceEqual(b.Select(r=>r.StableKey)),"determinism for "+family+"/"+schedule);
                    Check(a.Where(r=>r.fight==1).All(r=>r.memoryWeight==0),"isolated first-fight archive");
                    Check(a.All(r=>r.direction==0 || r.dodgeCompleted<=r.resolvedAt+.0001f),"no future observation");
                }
            }
            Check(SimulatedPlayerPolicy.Describe("FastConsistent").latencyMax<SimulatedPlayerPolicy.Describe("SlowNoisy").latencyMin,"separated reaction speeds");
            Check(SimulatedPlayerPolicy.Mixture("AbruptReturn",15,48)==0 && SimulatedPlayerPolicy.Mixture("AbruptReturn",16,48)==1 && SimulatedPlayerPolicy.Mixture("AbruptReturn",32,48)==0,"abrupt switch boundaries");
            Check(SimulatedPlayerPolicy.Mixture("GradualSwitch",0,48)==0 && SimulatedPlayerPolicy.Mixture("GradualSwitch",24,48)==.5 && SimulatedPlayerPolicy.Mixture("GradualSwitch",47,48)==1,"gradual boundaries");
            var mixed=SimulatedPlayerPolicy.Respond("Reference","GradualSwitch",0,101,0,24,48,4);
            Check(mixed.truth==-2 && mixed.mixture==.5,"ambiguous region excluded from hard labels");
            Check(SimulatedPlayerPolicy.Respond("Reference","GradualSwitch",-1,101,2,24,48,4).truth==-1,"unseen C remains unseen");
            bool countered=false;
            for(int i=0;i<100;i++)
            {
                var plain=SimulatedPlayerPolicy.Respond("AttackAware","Stationary",0,101,0,i,200,4);
                var attack=SimulatedPlayerPolicy.Respond("AttackAware","Stationary",0,101,0,i,200,0);
                if(plain.dodge==Vector2.right && attack.dodge==Vector2.left) countered=true;
            }
            Check(countered,"visible attack changes response");
            var rows=BossExperiment.Sequence(new ExperimentConfig(),102,15,"ABA",BossMode.B3_HMM_Memory,"Reference","GradualSwitch");
            var summary=BossExperiment.Summarize(rows,12);
            Check(summary.All(f=>f.knownCount<48 && f.mixedRecalls+f.wrongRecalls<=f.recalls),"mixed recall accounting");
            foreach(var row in rows) { row.knownTruth=row.decision<5?0:1; row.posteriorRight=.5; row.predictedProfile=0; }
            using(var stream=new MemoryStream()) using(var writer=new StreamWriter(stream,Encoding.UTF8,1024,true))
            {
                DiversityReport.WriteEvents(rows,writer); writer.Flush();
                string output=Encoding.UTF8.GetString(stream.ToArray());
                Check(output.Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries).All(line=>line.TrimEnd('\r').EndsWith(",,1")),"non-detection is censored rather than removed");
            }
            return "Player diversity checks passed for all 12 family/schedule combinations, change labels, attack response, mixed recall accounting and censored detection";
        }
    }
}
