using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThesisBoss
{
    public enum BossMode { B0_Rules, B1_SWUCB, B2_HMM, B3_HMM_Memory }

    // Model parameters are copied per fight; the default preserves the original pilot.
    public sealed class StrategyFilter
    {
        readonly HmmParameters parameters;
        public StrategyFilter(HmmParameters parameters = null)
        { this.parameters=(parameters ?? new HmmParameters()).Copy(); Right=this.parameters.initial[0]; }
        public double Right { get; private set; }
        public int Observations { get; private set; }
        public double Confidence => Math.Max(Right, 1 - Right);
        public int Profile => Right >= .5 ? 0 : 1;
        public void Observe(int direction,int action = -1)
        {
            if(direction < -1 || direction > 1) throw new ArgumentOutOfRangeException(nameof(direction));
            double predicted = parameters.transition[0] * Right + parameters.transition[2] * (1 - Right);
            int observation=direction>0?0:direction<0?1:2;
            double[] emission=parameters.emission;
            int offset=0;
            if(parameters.HasActionEmission)
            {
                if(action<0 || action>=5) throw new ArgumentOutOfRangeException(nameof(action),"Contextual HMM requires the completed attack");
                emission=parameters.actionEmission; offset=action*6;
            }
            double a = emission[offset+observation];
            double b = emission[offset+3+observation];
            Right = predicted * a / (predicted * a + (1 - predicted) * b);
            Observations++;
        }
    }

    [Serializable] public class ProfileMemory
    {
        public int version = 1;
        public float[] counts = new float[10];
        public float[] hits = new float[10];
        public int fights;
        public bool Valid => version == 1 && counts != null && hits != null && counts.Length == 10 && hits.Length == 10;
    }

    public sealed class BossLearning
    {
        struct Result { public int action; public float reward; }
        public readonly StrategyFilter Filter;
        public readonly ProfileMemory Session = new ProfileMemory();
        readonly Queue<Result> window = new Queue<Result>();
        readonly Queue<int> recentDirections = new Queue<int>();
        readonly ProfileMemory archive;
        readonly BossMode mode;
        readonly int windowSize;
        int sequence, lastProfile = -1;
        bool committed;
        public float LastMemoryWeight { get; private set; }
        public int WindowCount => window.Count;
        public BossLearning(BossMode mode, ProfileMemory archive, int windowSize = 15, HmmParameters parameters = null)
        { this.mode = mode; this.archive = archive; this.windowSize = Math.Max(1, windowSize); Filter=new StrategyFilter(parameters); }

        public int Select(bool[] allowed, float distance)
        {
            if (mode == BossMode.B0_Rules)
            {
                int desired = distance < 2.7f ? 2 : 3;
                if (++sequence % 3 != 0 && allowed[desired]) return desired;
                for (int j = 0; j < 5; j++) { int i = (sequence + j) % 5; if (allowed[i]) return i; }
                return -1;
            }
            float[] n = new float[5], sum = new float[5];
            foreach (var r in window) { n[r.action]++; sum[r.action] += r.reward; }
            LastMemoryWeight = 0;
            int directionalEvidence = 0;
            foreach (int direction in recentDirections) if (direction != 0) directionalEvidence++;
            bool recall = mode == BossMode.B3_HMM_Memory && directionalEvidence >= 3 && Filter.Observations >= 4 && Filter.Confidence >= .8;
            int selected = -1; double best = double.NegativeInfinity;
            for (int i = 0; i < 5; i++)
            {
                if (!allowed[i]) continue;
                // Every available action must be explored in the current window, even with memory.
                if (n[i] == 0) return i;
                float priorN = 0, priorHits = 0;
                if (recall)
                {
                    for (int k = 0; k < 2; k++)
                    {
                        int x = k * 5 + i;
                        if (archive.counts[x] < 3) continue;
                        float w = (float)(k == 0 ? Filter.Right : 1 - Filter.Right) * Mathf.Min(3, archive.counts[x]);
                        priorN += w; priorHits += w * archive.hits[x] / archive.counts[x];
                    }
                }
                double score = (sum[i] + priorHits) / (n[i] + priorN) + Math.Sqrt(2 * Math.Log(Math.Max(2, window.Count)) / (n[i] + priorN));
                if (score > best) { best = score; selected = i; LastMemoryWeight = priorN; }
            }
            return selected;
        }

        public void Complete(int action, bool hit, int direction)
        {
            if (action < 0 || action >= 5) throw new ArgumentOutOfRangeException(nameof(action));
            recentDirections.Enqueue(direction);
            while (recentDirections.Count > 8) recentDirections.Dequeue();
            // Only completed outcomes enter the filter; no current-response leakage into selection.
            Filter.Observe(direction,action);
            if (mode >= BossMode.B2_HMM && Filter.Confidence >= .8 && Filter.Observations >= 4)
            {
                if (lastProfile != -1 && lastProfile != Filter.Profile) window.Clear();
                lastProfile = Filter.Profile;
            }
            window.Enqueue(new Result { action = action, reward = hit ? 1 : 0 });
            while (window.Count > windowSize) window.Dequeue();
            if (Filter.Confidence >= .8 && direction != 0)
            {
                int x = Filter.Profile * 5 + action;
                Session.counts[x]++; Session.hits[x] += hit ? 1 : 0;
            }
        }
        public void Commit()
        {
            if (committed || mode != BossMode.B3_HMM_Memory) return;
            committed = true;
            for (int x = 0; x < 10; x++)
            {
                float total = archive.counts[x] + Session.counts[x];
                float scale = total > 100 ? 100 / total : 1;
                archive.counts[x] = total * scale;
                archive.hits[x] = (archive.hits[x] + Session.hits[x]) * scale;
            }
            archive.fights++;
        }
    }
}
