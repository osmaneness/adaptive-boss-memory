using System;
using UnityEditor;
using UnityEngine;

namespace ThesisBoss.Editor
{
    public static class AdaptiveDefenseValidation
    {
        static void Check(bool condition,string message){if(!condition)throw new Exception("Defense validation: "+message);}
        [MenuItem("Thesis/Validate adaptive defense")]
        public static string Run()
        {
            var brain=new AdaptiveDefense();
            Check(brain.MeleePreference==.5 && brain.Observations==0,"neutral cold start");
            for(int i=0;i<16;i++)brain.ObserveWindup(PlayerAttackKind.Melee,i);
            Check(brain.MeleePreference>.85 && brain.Repetition==16 && brain.TimingConfidence==0,"public observations, no completed rewards yet");
            Check(brain.Select(1,false,true,true)==DefenseAction.Hold,"disabled baseline");
            int evadeSelections=0;
            // Unit fixture: only evade avoids all damage. Not an empirical game result.
            for(int i=0;i<160;i++)
            {
                var action=brain.Select(1,true,true,true);
                brain.Complete(1,action,action==DefenseAction.Evade?0:7,7,false);
                if(i>=120 && action==DefenseAction.Evade)evadeSelections++;
            }
            Check(evadeSelections>=30,"reward-driven policy improvement");
            for(int i=16;i<40;i++)brain.ObserveWindup(PlayerAttackKind.Projectile,i);
            Check(brain.MeleePreference<.15 && brain.Repetition==24,"habit change tracked");
            Check(brain.Select(1,true,false,false)!=DefenseAction.Evade && brain.Select(1,true,false,false)!=DefenseAction.Counter,"cooldown mask");
            var memory=brain.Commit();Check(memory.Valid && memory.completedFights==1,"valid persisted data");
            brain.Commit();Check(memory.completedFights==1,"idempotent commit");
            var recalled=new AdaptiveDefense(memory);
            Check(recalled.RecalledFights==1 && recalled.SuccessEstimate(1,DefenseAction.Evade)>.99,"memory recall");
            Check(new AdaptiveDefense(new DefenseMemory {counts=new double[1]}).Observations==0,"malformed archive fallback");
            bool invalid=false;try{brain.Complete(1,DefenseAction.Hold,double.NaN,7,false);}catch(ArgumentException){invalid=true;}
            Check(invalid,"reject nonfinite reward");
            string summary="PASS: 11 adaptive-defense checks. Reward fixture is a unit test, not a combat benchmark.";
            Debug.Log(summary);return summary;
        }
    }
}
