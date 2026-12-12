using System;
using System.Collections.Generic;

namespace ThesisBoss
{
    public enum RhythmOutcome { None, OnTime, Missed }
    public struct RhythmForecast
    {
        public double lastObserved, issued, expected, interval, variation;
        public int intervals;
    }

    // Input is ONLY timestamps of observed public attack windups.
    // No access to player input, simulation schedule, attack intent, or future frames.
    public sealed class AttackRhythm
    {
        public const int MinimumIntervals=5, Window=6;
        public const double Lead=.28, LatestLead=.04, Tolerance=.20, MaximumVariation=.12;
        readonly Queue<double> intervals=new Queue<double>();
        int generation, consumed=-1;
        bool forecastOpen;
        public double LastObserved {get;private set;}=-1;
        public double MeanInterval {get;private set;}
        public double Variation {get;private set;}
        public int IntervalCount => intervals.Count;
        public bool Ready => intervals.Count>=MinimumIntervals && MeanInterval>=1.25 && Variation<=MaximumVariation;
        public double Expected => LastObserved<0 || MeanInterval<=0 ? -1 : LastObserved+MeanInterval;
        public int Issued {get;private set;}
        public int Correct {get;private set;}
        public int Missed {get;private set;}
        public int Resets {get;private set;}
        public RhythmForecast LastForecast {get;private set;}
        static void Validate(double now)
        {if(double.IsNaN(now) || double.IsInfinity(now) || now<0)throw new ArgumentException("Invalid rhythm timestamp");}

        public RhythmOutcome Observe(double now)
        {
            Validate(now);
            if(LastObserved>=0 && now<=LastObserved)throw new ArgumentException("Attack observations must be strictly ordered");
            var outcome=RhythmOutcome.None;
            if(forecastOpen)
            {
                bool onTime=Math.Abs(now-LastForecast.expected)<=Tolerance;
                outcome=onTime?RhythmOutcome.OnTime:RhythmOutcome.Missed;
                if(onTime)Correct++;else Missed++;
                forecastOpen=false;
            }
            if(LastObserved>=0)
            {
                double dt=now-LastObserved;
                // A clear cadence break discards the old rhythm instead of extrapolating it.
                if(intervals.Count>=3 && (dt>MeanInterval*1.35 || dt<MeanInterval*.70))
                {intervals.Clear();Resets++;}
                intervals.Enqueue(dt);while(intervals.Count>Window)intervals.Dequeue();
                double sum=0;foreach(double t in intervals)sum+=t;
                MeanInterval=sum/intervals.Count;
                double variance=0;foreach(double t in intervals)variance+=(t-MeanInterval)*(t-MeanInterval);
                Variation=Math.Sqrt(variance/intervals.Count)/MeanInterval;
            }
            LastObserved=now;generation++;
            return outcome;
        }
        public RhythmOutcome Advance(double now)
        {
            Validate(now);
            if(forecastOpen && now>LastForecast.expected+Tolerance)
            {forecastOpen=false;Missed++;return RhythmOutcome.Missed;}
            return RhythmOutcome.None;
        }
        public bool TryPrepare(double now,out RhythmForecast forecast)
        {
            Validate(now);forecast=default;
            if(!Ready || consumed==generation || now<Expected-Lead || now>Expected-LatestLead)return false;
            consumed=generation;forecastOpen=true;Issued++;
            forecast=new RhythmForecast {lastObserved=LastObserved,issued=now,expected=Expected,interval=MeanInterval,variation=Variation,intervals=intervals.Count};
            LastForecast=forecast;return true;
        }
    }
}
