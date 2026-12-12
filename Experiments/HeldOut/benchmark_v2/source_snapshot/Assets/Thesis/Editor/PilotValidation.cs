using System;
using UnityEditor;
using UnityEngine;

namespace ThesisBoss.Editor
{
    public static class PilotValidation
    {
        static void Check(bool condition, string name) { if (!condition) throw new Exception("FAILED: " + name); }
        [MenuItem("Thesis/Validate learning core")]
        public static void RunMenu() { Run(); }
        public static string Run()
        {
            var f = new StrategyFilter();
            for (int i=0;i<12;i++) f.Observe(1);
            Check(f.Right > .95,"right inference");
            for (int i=0;i<12;i++) f.Observe(-1);
            Check(f.Right < .05,"strategy switch");
            for (int i=0;i<12;i++) f.Observe(1);
            Check(f.Right > .95,"A-B-A return");
            for (int i=0;i<10000;i++) f.Observe(i%3-1);
            Check(!double.IsNaN(f.Right) && f.Right>=0 && f.Right<=1,"filter stability");
            var memory = new ProfileMemory();
            var b1 = new BossLearning(BossMode.B1_SWUCB,memory,5);
            for(int i=0;i<30;i++) b1.Complete(i%5,true,1);
            Check(b1.WindowCount==5,"window expiration");
            Check(b1.Select(new[]{false,false,false,true,false},5)==3,"fairness mask");
            Check(b1.Select(new bool[5],5)==-1,"empty action mask");
            b1.Commit(); Check(memory.fights==0 && memory.counts[0]==0,"baseline memory isolation");
            var b2 = new BossLearning(BossMode.B2_HMM,memory);
            var b3 = new BossLearning(BossMode.B3_HMM_Memory,memory);
            var all = new[]{true,true,true,true,true};
            for (int i=0;i<30;i++)
            {
                Check(b2.Select(all,4)==b3.Select(all,4),"empty memory B2-B3 parity");
                b2.Complete(i%5,i%2==0,1); b3.Complete(i%5,i%2==0,1);
            }
            b2.Commit(); Check(memory.fights==0,"B2 no commit");
            b3.Commit(); Check(memory.fights==1 && memory.counts[0]>0,"B3 commit");
            var seeded = new ProfileMemory();
            for(int x=0;x<10;x++) { seeded.counts[x]=50; seeded.hits[x]=x%5==4 ? 50 : 0; }
            var recall = new BossLearning(BossMode.B3_HMM_Memory,seeded,15);
            for(int i=0;i<15;i++) recall.Complete(i%5,false,1);
            Check(recall.Select(all,5)==4 && recall.LastMemoryWeight>0 && recall.LastMemoryWeight<=3.001f,"bounded recall changes selection");
            for(int i=0;i<15;i++) recall.Complete(i%5,false,0);
            recall.Select(all,5); Check(recall.LastMemoryWeight==0,"neutral observations disable recall");
            Debug.Log("PASS: filter A-B-A, numeric stability, window expiry, action mask, B2/B3 parity, memory isolation, bounded recall, neutral fallback.");
            return "9 learning-core checks passed";
        }
    }
}
