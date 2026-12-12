using System;

namespace ThesisBoss
{
    public enum PlayerAttackKind { Melee, Projectile }
    public enum DefenseAction { Hold, Evade, Guard, Counter }

    [Serializable]
    public sealed class DefenseMemory
    {
        public int version = 1, completedFights;
        public double[] counts = new double[16], rewards = new double[16];
        public bool Valid => version == 1 && counts != null && rewards != null && counts.Length == 16 && rewards.Length == 16 && ValidValues();
        bool ValidValues()
        {
            for (int i=0;i<16;i++)
                if (double.IsNaN(counts[i]) || double.IsInfinity(counts[i]) || counts[i]<0 ||
                    double.IsNaN(rewards[i]) || double.IsInfinity(rewards[i]) || rewards[i]<0 || rewards[i]>counts[i]) return false;
            return completedFights>=0;
        }
    }

    // Separate extension: does not change the frozen HMM attack experiment.
    // Learns from completed public windups and damage outcomes, never future inputs.
    public sealed class AdaptiveDefense
    {
        readonly double[] counts = new double[16], rewards = new double[16];
        readonly DefenseMemory archive;
        readonly double[] recentKinds = new double[2];
        int lastKind=-1, streak, completed;
        double lastStart=-1, intervalMean, intervalVariance;
        bool committed;
        public int Observations => completed;
        public int Repetition => streak;
        public double MeleePreference => (recentKinds[0]+1)/(recentKinds[0]+recentKinds[1]+2);
        public double MeanInterval => intervalMean;
        public double TimingConfidence => completed<5 || intervalMean<=0 ? 0 : Math.Max(0,1-Math.Sqrt(intervalVariance)/intervalMean);
        public double NextExpectedAt => lastStart<0 ? -1 : lastStart+intervalMean;
        public int RecalledFights => archive.completedFights;

        public AdaptiveDefense(DefenseMemory memory=null)
        {
            archive=memory!=null && memory.Valid ? memory : new DefenseMemory();
            for (int i=0;i<16;i++)
            {
                // At most two prior outcomes per context/action; fresh evidence dominates.
                counts[i]=Math.Min(2,archive.counts[i]);
                rewards[i]=archive.counts[i]>0 ? counts[i]*archive.rewards[i]/archive.counts[i] : 0;
            }
        }
        public int ObserveWindup(PlayerAttackKind kind,double now)
        {
            int k=(int)kind;
            if(k<0 || k>1 || double.IsNaN(now) || double.IsInfinity(now) || now<lastStart) throw new ArgumentException("Invalid attack observation");
            if(lastStart>=0)
            {
                double dt=now-lastStart;
                if(intervalMean==0) intervalMean=dt;
                else { double delta=dt-intervalMean; intervalMean+=.22*delta; intervalVariance=.78*(intervalVariance+.22*delta*delta); }
            }
            lastStart=now;
            for(int i=0;i<2;i++) recentKinds[i]*=.88;
            recentKinds[k]++;
            streak=lastKind==k ? streak+1 : 1; lastKind=k;
            return k*2+(streak>=3 ? 1 : 0);
        }
        public DefenseAction Select(int context,bool adaptive,bool canEvade,bool canCounter)
        {
            if(context<0 || context>=4) throw new ArgumentOutOfRangeException(nameof(context));
            if(!adaptive) return DefenseAction.Hold;
            int offset=context*4;
            double total=1;
            for(int a=0;a<4;a++) total+=counts[offset+a];
            int best=0; double bestScore=double.NegativeInfinity;
            for(int a=0;a<4;a++)
            {
                if(a==1 && !canEvade || a==3 && !canCounter) continue;
                double n=counts[offset+a];
                double score=n<.001 ? 100-a*.01 : rewards[offset+a]/n+.65*Math.Sqrt(Math.Log(total+1)/n);
                if(score>bestScore){bestScore=score;best=a;}
            }
            return (DefenseAction)best;
        }
        public void Complete(int context,DefenseAction action,double damage,double potentialDamage,bool counterHit)
        {
            if(context<0 || context>=4 || (int)action<0 || (int)action>3 || double.IsNaN(damage) || double.IsInfinity(damage) || damage<0 || potentialDamage<=0 || double.IsNaN(potentialDamage) || double.IsInfinity(potentialDamage)) throw new ArgumentException("Invalid defense outcome");
            // Reward is avoided damage, with a small successful-counter bonus; clamp [0,1].
            double reward=Math.Max(0,Math.Min(1,1-damage/potentialDamage+(counterHit?.15:0)));
            int offset=context*4;
            for(int i=0;i<4;i++){counts[offset+i]*=.94;rewards[offset+i]*=.94;}
            counts[offset+(int)action]++; rewards[offset+(int)action]+=reward; completed++;
        }
        public DefenseMemory Commit()
        {
            if(committed) return archive;
            committed=true;
            for(int i=0;i<16;i++)
            {
                archive.counts[i]=Math.Min(24,counts[i]);
                archive.rewards[i]=counts[i]>0 ? archive.counts[i]*rewards[i]/counts[i] : 0;
            }
            archive.completedFights++;
            return archive;
        }
        public double SuccessEstimate(int context,DefenseAction action)
        {
            int i=context*4+(int)action;
            return counts[i]>0 ? rewards[i]/counts[i] : 0;
        }
    }
}
