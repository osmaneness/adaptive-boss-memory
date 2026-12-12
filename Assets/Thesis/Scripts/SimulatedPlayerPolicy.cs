using System;
using UnityEngine;

namespace ThesisBoss
{
    [Serializable] public class PlayerPolicySpec
    {
        public string name;
        public double preferred, opposite, missedReaction;
        public float latencyMin, latencyMax;
        public double targetedSideAvoidance;
    }
    public struct PlayerResponse
    {
        public Vector2 dodge;
        public float latency;
        public int truth; // 0/1: identifiable bias; -1: unseen (vertical C or counter D); -2: mixed transition.
        public double mixture, rightPreference;
    }
    public static class SimulatedPlayerPolicy
    {
        public static PlayerPolicySpec Describe(string family)
        {
            switch(family)
            {
                case "Reference": return new PlayerPolicySpec {name=family,preferred=.80,opposite=.13,missedReaction=.06,latencyMin=.16f,latencyMax=.62f};
                case "FastConsistent": return new PlayerPolicySpec {name=family,preferred=.90,opposite=.06,missedReaction=.02,latencyMin=.10f,latencyMax=.35f};
                case "SlowNoisy": return new PlayerPolicySpec {name=family,preferred=.62,opposite=.23,missedReaction=.15,latencyMin=.42f,latencyMax=.90f};
                case "AttackAware": return new PlayerPolicySpec {name=family,preferred=.72,opposite=.18,missedReaction=.05,latencyMin=.20f,latencyMax=.55f,targetedSideAvoidance=.35};
                default: throw new ArgumentException("Unknown player family: "+family);
            }
        }
        public static double Mixture(string schedule,int decision,int budget)
        {
            double fraction=(double)decision/budget;
            switch(schedule)
            {
                case "Stationary": return 0;
                case "AbruptReturn": return fraction>=1.0/3 && fraction<2.0/3 ? 1 : 0;
                case "GradualSwitch": return Math.Max(0,Math.Min(1,(fraction-.25)/.5));
                default: throw new ArgumentException("Unknown schedule: "+schedule);
            }
        }
        // Evaluation label; independent of the boss's chosen attack, so the B5 oracle can read it before selecting.
        public static int Truth(string schedule,int baseTruth,int decision,int budget)
        {
            if(baseTruth<0) return -1;
            double mixture=Mixture(schedule,decision,budget);
            return mixture<=.2?baseTruth:mixture>=.8?1-baseTruth:-2;
        }
        public static PlayerResponse Respond(string family,string schedule,int baseTruth,int seed,int fight,int decision,int budget,int attack)
        {
            var spec=Describe(family);
            double mixture=baseTruth<0 ? 0 : Mixture(schedule,decision,budget);
            int active=baseTruth;
            if(baseTruth>=0 && BossExperiment.Noise(seed,fight,decision,5)<mixture) active=1-baseTruth;
            int truth=Truth(schedule,baseTruth,decision,budget);
            double choice=BossExperiment.Noise(seed,fight,decision,0);
            Vector2 dodge;
            if(active==0) dodge=choice<spec.preferred?Vector2.right:choice<spec.preferred+spec.opposite?Vector2.left:Vector2.zero;
            else if(active==1) dodge=choice<spec.preferred?Vector2.left:choice<spec.preferred+spec.opposite?Vector2.right:Vector2.zero;
            else if(active==-3)
            {
                // D: adversarial "counter" player for the hard ABD test. Keeps A's right-dodging habit, so a recognizer
                // labels it A, but reads the right-targeted attack 0 (A's weak spot) and dodges left; ducks down under the
                // line attack 3, which leaves it exposed there. Built from the attack/dodge hit table, not from the HMM.
                Vector2 habit=attack==0?Vector2.left:attack==3?Vector2.down:Vector2.right;
                dodge=choice<spec.preferred?habit:choice<spec.preferred+spec.opposite?-habit:Vector2.zero;
            }
            else dodge=choice<.1?Vector2.right:choice<.2?Vector2.left:choice<.6?Vector2.up:Vector2.down;
            // Reacts to the visible locked attack, never to the boss's posterior or future outcome.
            if(spec.targetedSideAvoidance>0 && ((attack==0 && dodge.x>0) || (attack==1 && dodge.x<0)) &&
                BossExperiment.Noise(seed,fight,decision,6)<spec.targetedSideAvoidance) dodge=-dodge;
            if(BossExperiment.Noise(seed,fight,decision,1)<spec.missedReaction) dodge=Vector2.zero;
            return new PlayerResponse {dodge=dodge,truth=truth,mixture=mixture,
                rightPreference=baseTruth<0?.1:baseTruth==0?(1-mixture)*spec.preferred+mixture*spec.opposite:(1-mixture)*spec.opposite+mixture*spec.preferred,
                latency=spec.latencyMin+(float)BossExperiment.Noise(seed,fight,decision,2)*(spec.latencyMax-spec.latencyMin)+(attack==2?.04f:attack<=1?-.02f:0)};
        }
    }
}
