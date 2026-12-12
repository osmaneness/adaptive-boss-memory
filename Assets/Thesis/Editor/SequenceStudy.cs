using System;
using System.IO;
using System.Linq;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace ThesisBoss.Editor
{
    public static class SequenceStudy
    {
        public static string LastOutput {get;private set;}
        sealed class Score {public int queries,issued,correct;}
        static string F(double x)=>x.ToString("R",CultureInfo.InvariantCulture);
        [MenuItem("Thesis/Run sequence prediction development study")]
        public static string Run()
        {
            string root=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
            LastOutput=Path.Combine(root,"Experiments","Sequences",DateTime.UtcNow.ToString("yyyyMMdd_HHmmss"));Directory.CreateDirectory(LastOutput);
            File.WriteAllText(Path.Combine(LastOutput,"INCOMPLETE.txt"),"Event-stream inference development study in progress.");
            File.WriteAllText(Path.Combine(LastOutput,"protocol.txt"),"Development inference study, NOT game combat or final held-out test. Seeds 1401-1420. 80 cycles per seed and profile; context sampled with equal probability: Approach-Melee-Melee then direction; Approach-Projectile-Melee then direction. Profiles: Conditional (right after MM, left after PM), Switch (reverse mapping after 40 cycles), Random (direction independent of context). Same observed stream supplied to order 1 and order 3 learners. Forecast is queried BEFORE observed dodge. Both use identical discount .88, Laplace .25, min 6 observations, total effective weight >=4, threshold .72, expiry 2.5s, cap 192 contexts. Query time equals last observed prefix time. No future direction, script label or seed passed to learners. Report coverage, conditional accuracy and correct/all queries per seed, no human or game-hit claims.\n");
            string snapshot=Path.Combine(LastOutput,"source_snapshot");Directory.CreateDirectory(snapshot);
            foreach(string name in new[]{"SequenceLearner.cs"})File.Copy(Path.Combine(Application.dataPath,"Thesis","Scripts",name),Path.Combine(snapshot,name));
            File.Copy(Path.Combine(Application.dataPath,"Thesis","Editor","SequenceStudy.cs"),Path.Combine(snapshot,"SequenceStudy.cs"));
            using(var queries=new StreamWriter(Path.Combine(LastOutput,"queries.csv")))
            using(var summary=new StreamWriter(Path.Combine(LastOutput,"summary.csv")))
            {
                queries.WriteLine("seed,profile,cycle,order,time,last_index,context,ready,prediction,confidence,support,actual,correct");
                summary.WriteLine("seed,profile,order,queries,issued,correct,wrong,abstained,coverage,conditional_accuracy,correct_per_query");
                foreach(string profile in new[]{"Conditional","Switch","Random"})for(int seed=1401;seed<=1420;seed++)
                {
                    var rng=new System.Random(seed);var learners=new[]{new SequenceLearner(null,1),new SequenceLearner(null,3)};var scores=new[]{new Score(),new Score()};double t=0;
                    for(int cycle=0;cycle<80;cycle++)
                    {
                        bool typeB=rng.NextDouble()<.5;
                        foreach(var e in new[]{PlayerMacro.Approach,typeB?PlayerMacro.Projectile:PlayerMacro.Melee,PlayerMacro.Melee})
                        {t+=.3;foreach(var learner in learners)learner.Observe(e,t);}
                        var forecasts=learners.Select(l=>l.Predict(t)).ToArray();
                        bool right=profile=="Random"?rng.NextDouble()<.5:!typeB;
                        if(profile=="Switch" && cycle>=40)right=!right;
                        var actual=right?PlayerMacro.DodgeRight:PlayerMacro.DodgeLeft;
                        for(int i=0;i<2;i++)
                        {
                            var f=forecasts[i];var s=scores[i];s.queries++;if(f.ready){s.issued++;if(f.next==actual)s.correct++;}
                            queries.WriteLine(string.Join(",",seed,profile,cycle,i==0?1:3,F(t),f.lastIndex,f.context??"",f.ready?1:0,f.ready?f.next.ToString():"none",F(f.confidence),f.support,actual,f.ready?(f.next==actual?1:0):-1));
                        }
                        t+=.3;foreach(var learner in learners)learner.Observe(actual,t);
                        t+=.3;foreach(var learner in learners)learner.Observe(PlayerMacro.Retreat,t);
                    }
                    for(int i=0;i<2;i++)
                    {var s=scores[i];summary.WriteLine(string.Join(",",seed,profile,i==0?1:3,s.queries,s.issued,s.correct,s.issued-s.correct,s.queries-s.issued,F((double)s.issued/s.queries),s.issued>0?F((double)s.correct/s.issued):"",F((double)s.correct/s.queries)));}
                }
            }
            File.Delete(Path.Combine(LastOutput,"INCOMPLETE.txt"));return LastOutput;
        }
    }
}
