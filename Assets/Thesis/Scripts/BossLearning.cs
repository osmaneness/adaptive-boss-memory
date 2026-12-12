using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThesisBoss
{
    // B4/B5 are offline control conditions for the thesis; the live arena exposes B0-B3 only.
    public enum BossMode { B0_Rules, B1_SWUCB, B2_HMM, B3_HMM_Memory, B4_Window_Memory, B5_Oracle_Memory }

    // Strategy recognition used for window reset and memory recall. Right = P(right-leaning strategy).
    public interface IStrategyEstimator
    {
        double Right { get; }
        int Observations { get; }
        double Confidence { get; }
        int Profile { get; }
        void Observe(int direction, int action = -1);
    }

    // B4 ablation: no hidden-state model, only the smoothed right share of the last N directional dodges.
    public sealed class WindowEstimator : IStrategyEstimator
    {
        readonly Queue<int> recent = new Queue<int>();
        readonly int size;
        public WindowEstimator(int size)
        { if (size < 1) throw new ArgumentOutOfRangeException(nameof(size)); this.size = size; Right = .5; }
        public double Right { get; private set; }
        public int Observations { get; private set; }
        public double Confidence => Math.Max(Right, 1 - Right);
        public int Profile => Right >= .5 ? 0 : 1;
        public void Observe(int direction, int action = -1)
        {
            if (direction < -1 || direction > 1) throw new ArgumentOutOfRangeException(nameof(direction));
            recent.Enqueue(direction);
            while (recent.Count > size) recent.Dequeue();
            int right = 0, left = 0;
            foreach (int d in recent) { if (d > 0) right++; else if (d < 0) left++; }
            // Laplace smoothing keeps the estimate inside (0,1) and neutral when evidence is absent.
            Right = (right + 1.0) / (right + left + 2.0);
            Observations++;
        }
    }

    // B5 upper bound: receives the simulator's ground-truth label before each decision. Not realizable in play.
    public sealed class OracleEstimator : IStrategyEstimator
    {
        public double Right { get; private set; } = .5;
        public int Observations { get; private set; }
        public double Confidence => Math.Max(Right, 1 - Right);
        public int Profile => Right >= .5 ? 0 : 1;
        public void Observe(int direction, int action = -1)
        {
            if (direction < -1 || direction > 1) throw new ArgumentOutOfRangeException(nameof(direction));
            Observations++;
        }
        // 0: right-leaning, 1: left-leaning, negative: unseen or mixed, so no profile is asserted.
        public void SetTruth(int truth) => Right = truth == 0 ? 1 : truth == 1 ? 0 : .5;
    }

    // Model parameters are copied per fight; the default preserves the original pilot.
    public sealed class StrategyFilter : IStrategyEstimator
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
        public readonly IStrategyEstimator Filter;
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
        // Confidence needed to treat a profile as recognized (recall, window reset, memory write).
        // Fixed at .8 for B2/B3/B5; tunable only for the B4 window ablation.
        readonly double threshold;
        public BossLearning(BossMode mode, ProfileMemory archive, int windowSize = 15, HmmParameters parameters = null, int estimatorWindow = 8, double estimatorThreshold = .8)
        {
            this.mode = mode; this.archive = archive; this.windowSize = Math.Max(1, windowSize);
            if (estimatorThreshold <= .5 || estimatorThreshold >= 1) throw new ArgumentOutOfRangeException(nameof(estimatorThreshold));
            threshold = mode == BossMode.B4_Window_Memory ? estimatorThreshold : .8;
            Filter = mode == BossMode.B4_Window_Memory ? new WindowEstimator(estimatorWindow) :
                mode == BossMode.B5_Oracle_Memory ? (IStrategyEstimator)new OracleEstimator() : new StrategyFilter(parameters);
        }
        public bool UsesMemory => mode == BossMode.B3_HMM_Memory || mode == BossMode.B4_Window_Memory || mode == BossMode.B5_Oracle_Memory;
        // The oracle knows the strategy from the first decision; inferred estimators need four observations.
        bool Recognized => Filter.Confidence >= threshold &&(mode == BossMode.B5_Oracle_Memory || Filter.Observations >= 4);
        public void SetOracleTruth(int truth)
        {
            if (!(Filter is OracleEstimator oracle)) throw new InvalidOperationException("Ground truth is only available to the B5 oracle");
            oracle.SetTruth(truth);
        }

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
            bool recall = UsesMemory && Recognized && (mode == BossMode.B5_Oracle_Memory || directionalEvidence >= 3);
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
            if (mode >= BossMode.B2_HMM && Recognized)
            {
                if (lastProfile != -1 && lastProfile != Filter.Profile) window.Clear();
                lastProfile = Filter.Profile;
            }
            window.Enqueue(new Result { action = action, reward = hit ? 1 : 0 });
            while (window.Count > windowSize) window.Dequeue();
            if (Filter.Confidence >= threshold && direction != 0)
            {
                int x = Filter.Profile * 5 + action;
                Session.counts[x]++; Session.hits[x] += hit ? 1 : 0;
            }
        }
        // Combined study only: a behavior cue from the defense layer updates recognition (filter, directional evidence,
        // window reset) but never the reward window or the memory write.
        public void ObserveShared(int cue)
        {
            if (cue < -1 || cue > 1) throw new ArgumentOutOfRangeException(nameof(cue));
            if (mode < BossMode.B2_HMM) return;
            recentDirections.Enqueue(cue);
            while (recentDirections.Count > 8) recentDirections.Dequeue();
            Filter.Observe(cue);
            if (Recognized)
            {
                if (lastProfile != -1 && lastProfile != Filter.Profile) window.Clear();
                lastProfile = Filter.Profile;
            }
        }
        public void Commit()
        {
            if (committed || !UsesMemory) return;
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
