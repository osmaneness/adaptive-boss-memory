using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ThesisBoss.Editor
{
    public static class SequenceValidation
    {
        static void Check(bool v,string m){if(!v)throw new Exception("Sequence validation: "+m);}
        static void Push(SequenceLearner l,ref double t,params PlayerMacro[] events)
        {foreach(var e in events){t+=.2;l.Observe(e,t);}}
        static void Combo(SequenceLearner l,ref double t,bool left)
        {Push(l,ref t,PlayerMacro.Approach,left?PlayerMacro.Projectile:PlayerMacro.Melee,PlayerMacro.Melee,left?PlayerMacro.DodgeLeft:PlayerMacro.DodgeRight,PlayerMacro.Retreat);}
        static void Prefix(SequenceLearner l,ref double t,bool left)
        {Push(l,ref t,PlayerMacro.Approach,left?PlayerMacro.Projectile:PlayerMacro.Melee,PlayerMacro.Melee);}
        [MenuItem("Thesis/Validate sequence learning")]
        public static string Run()
        {
            var l=new SequenceLearner();double t=0;
            Check(!l.Predict(0).ready,"cold abstention");
            for(int i=0;i<24;i++)Combo(l,ref t,i%2==1);
            Prefix(l,ref t,false);var right=l.Predict(t);
            Check(right.ready && right.next==PlayerMacro.DodgeRight && right.support>=6,"conditional right after two melee");
            Push(l,ref t,PlayerMacro.DodgeRight,PlayerMacro.Retreat);Prefix(l,ref t,true);var left=l.Predict(t);
            Check(left.ready && left.next==PlayerMacro.DodgeLeft,"conditional left after projectile-melee");
            var single=new SequenceLearner(null,1);double t1=0;
            for(int i=0;i<24;i++)Combo(single,ref t1,i%2==1);Prefix(single,ref t1,false);
            Check(!single.Predict(t1).ready,"ambiguous first-order context abstains");
            Check(!l.Predict(t+3).ready,"stale context expires");
            l.Observe(PlayerMacro.Melee,t+4);t+=4;Check(l.History=="2","pause breaks event history");
            var drift=new SequenceLearner();double d=0;
            for(int i=0;i<20;i++)Combo(drift,ref d,false);
            for(int i=0;i<30;i++)Push(drift,ref d,PlayerMacro.Approach,PlayerMacro.Melee,PlayerMacro.Melee,PlayerMacro.DodgeLeft,PlayerMacro.Retreat);
            Prefix(drift,ref d,false);Check(drift.Predict(d).ready && drift.Predict(d).next==PlayerMacro.DodgeLeft,"forget old direction");
            var memory=drift.Commit();Check(memory.Valid && memory.fights==1,"valid archive");
            Check(object.ReferenceEquals(memory,drift.Commit()) && memory.fights==1,"idempotent commit");
            var roundtrip=JsonUtility.FromJson<SequenceMemory>(JsonUtility.ToJson(memory));Check(roundtrip.Valid,"JSON roundtrip");
            var warm=new SequenceLearner(roundtrip);Check(warm.RecalledFights==1 && warm.Commit().cells.All(c=>c.counts.Sum()<=2.00001 && c.seen<=2),"bounded warm memory");
            double old=memory.cells.Sum(c=>c.counts.Sum());var isolated=new SequenceLearner(memory);double z=0;for(int i=0;i<8;i++)Combo(isolated,ref z,false);
            Check(Math.Abs(memory.cells.Sum(c=>c.counts.Sum())-old)<1e-9,"archive not mutated by training");
            var random=new System.Random(51);var bounded=new SequenceLearner();for(int i=0;i<5000;i++)bounded.Observe((PlayerMacro)random.Next(7),i*.1);
            Check(bounded.ContextCount<=192 && bounded.Commit().Valid,"bounded dictionary");
            Check(new SequenceLearner(new SequenceMemory{cells=new[]{new SequenceCell{context="broken"}}}).ContextCount==0,"invalid archive fallback");
            var ready=new SequenceForecast {ready=true,next=PlayerMacro.DodgeRight};
            Check(SequenceCombatRules.MapAttack(ready,true,new[]{true,true,true,true,true},3)==0,"direction-to-target mapping");
            Check(SequenceCombatRules.MapAttack(ready,true,new[]{false,false,false,true,false},3)==3,"legal action mask");
            Check(SequenceCombatRules.MapAttack(ready,false,new[]{true,true,true,true,true},3)==3,"disabled parity");
            bool bad=false;try{l.Observe(PlayerMacro.Melee,double.NaN);}catch(ArgumentException){bad=true;}
            Check(bad,"reject nonfinite time");
            return "PASS: 18 sequence checks (conditional context, drift, expiry, memory, serialization, bounds, legal targeting).";
        }
    }
}
