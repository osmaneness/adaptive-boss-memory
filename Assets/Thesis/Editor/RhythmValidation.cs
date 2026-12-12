using System;
using UnityEditor;
using UnityEngine;

namespace ThesisBoss.Editor
{
    public static class RhythmValidation
    {
        static void Check(bool v,string m){if(!v)throw new Exception("Rhythm check: "+m);}
        static AttackRhythm Regular()
        {var r=new AttackRhythm();for(int i=0;i<=5;i++)r.Observe(i*2.5);return r;}
        [MenuItem("Thesis/Validate attack rhythm")]
        public static string Run()
        {
            RhythmForecast f;
            var cold=new AttackRhythm();cold.Observe(0);
            Check(!cold.TryPrepare(.1,out f),"cold-start abstention");
            var r=Regular();Check(r.Ready && Math.Abs(r.MeanInterval-2.5)<1e-8,"learn observed interval");
            Check(!r.TryPrepare(14.5,out f),"no preparation too early");
            Check(r.TryPrepare(14.73,out f) && f.lastObserved==12.5 && f.issued<f.expected && f.intervals==5,"causal pre-windup forecast");
            Check(!r.TryPrepare(14.75,out f),"one preparation per observed cycle");
            Check(r.Observe(15)==RhythmOutcome.OnTime && r.Correct==1,"timing verification");
            r.TryPrepare(17.23,out f);Check(r.Advance(17.71)==RhythmOutcome.Missed && r.Missed==1,"withheld attack expires");
            Check(r.Advance(30)==RhythmOutcome.None && r.Missed==1 && !r.TryPrepare(30,out f),"no phantom repeated attacks");
            var late=Regular();Check(!late.TryPrepare(15.1,out f),"no retroactive preparation");
            var drift=Regular();drift.Observe(16.3);Check(!drift.Ready && drift.Resets==1,"cadence break invalidates old estimate");
            for(int i=1;i<=5;i++)drift.Observe(16.3+i*3.8);
            Check(drift.Ready && Math.Abs(drift.MeanInterval-3.8)<1e-8,"relearn new cadence");
            var irregular=new AttackRhythm();double time=0;irregular.Observe(time);
            for(int i=0;i<30;i++){time+=i%2==0?2.5:3.2;irregular.Observe(time);}
            Check(!irregular.Ready && !irregular.TryPrepare(time+irregular.MeanInterval-.2,out f),"variable rhythm abstention");
            bool bad=false;try{r.Observe(double.NaN);}catch(ArgumentException){bad=true;}
            Check(bad,"invalid timestamps rejected");
            bad=false;try{r.Observe(r.LastObserved);}catch(ArgumentException){bad=true;}
            Check(bad,"duplicate observations rejected");
            return "PASS: 14 rhythm checks (causality, warm-up, expiry, cadence drift, abstention, input validation).";
        }
    }
}
