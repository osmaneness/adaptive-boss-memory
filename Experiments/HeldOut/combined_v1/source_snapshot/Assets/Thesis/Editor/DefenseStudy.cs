using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ThesisBoss.Editor
{
    public static class DefenseStudy
    {
        static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Experiments", "Defense"));
        static void Check(bool value, string message) { if (!value) throw new Exception("Defense validation: " + message); }

        [MenuItem("Thesis/Defense/Validate")]
        public static void ValidateMenu() { Debug.Log(Validate()); }
        public static string Validate()
        {
            var cfg = new DefenseConfig { seeds = new[] { 2001 }, attacksPerFight = 24, earlyAttacks = 12 };
            var a = DefenseExperiment.Sequence(cfg, 2001, "ABA", DefenseMode.D3_HMM_ProfileMemory, "Reference", "AbruptReturn");
            var b = DefenseExperiment.Sequence(cfg, 2001, "ABA", DefenseMode.D3_HMM_ProfileMemory, "Reference", "AbruptReturn");
            Check(a.Select(r => r.Key).SequenceEqual(b.Select(r => r.Key)), "reproducible");
            Check(a.Where(r => r.fight == 1).All(r => r.memoryWeight == 0), "no first-fight recall");
            Check(a.All(r => r.memoryWeight <= 3.001f), "bounded memory weight");
            var d2 = DefenseExperiment.Sequence(cfg, 2001, "ABA", DefenseMode.D2_HMM, "Reference", "AbruptReturn");
            Check(a.Where(r => r.fight == 1).Select(r => r.action).SequenceEqual(d2.Where(r => r.fight == 1).Select(r => r.action)), "D2/D3 first-fight parity");
            var d0 = DefenseExperiment.Sequence(cfg, 2001, "ABA", DefenseMode.D0_Rules, "Reference", "Stationary");
            Check(d0.All(r => r.melee ? r.action == DefenseAction.Guard : r.action == DefenseAction.Evade || !r.canEvade), "D0 rule");
            var d5 = DefenseExperiment.Sequence(cfg, 2001, "ABC", DefenseMode.D5_Oracle_ProfileMemory, "Reference", "Stationary");
            Check(d5.Where(r => r.fight == 3).All(r => r.memoryWeight == 0), "oracle never recalls for unseen C");
            Check(DefenseExperiment.Sequence(cfg, 2001, "ABA", DefenseMode.D5_Oracle_ProfileMemory, "Reference", "Stationary").Where(r => r.fight == 3).Any(r => r.memoryWeight > 0), "oracle recalls on A return");
            Check(a.All(r => r.observation >= -1 && r.observation <= 1 && r.reward >= 0 && r.reward <= 1), "bounded observation and reward");
            bool guarded = false; try { new ProfileDefenseLearner(DefenseMode.D3_HMM_ProfileMemory, null).SetOracleTruth(0); } catch (InvalidOperationException) { guarded = true; }
            Check(guarded, "truth only reaches D5");

            // Design check: mean reward by style (fight 1 = A, fight 2 = B) x attack kind x defense, pooled over learners.
            var rows = new List<DefenseRecord>();
            var dev = new DefenseConfig { attacksPerFight = 48 };
            foreach (int seed in new[] { 2001, 2002, 2003 }) foreach (var m in new[] { DefenseMode.D1_UCB, DefenseMode.D2_HMM })
                rows.AddRange(DefenseExperiment.Sequence(dev, seed, "ABA", m, "Reference", "Stationary").Where(r => r.fight <= 2));
            var table = rows.GroupBy(r => (style: r.fight == 1 ? "A" : "B", kind: r.melee ? "Melee" : "Shot", r.action))
                .OrderBy(g => g.Key.style).ThenBy(g => g.Key.kind).ThenBy(g => g.Key.action)
                .Select(g => g.Key.style + " " + g.Key.kind + " " + g.Key.action + ": " + g.Average(r => r.reward).ToString("0.00") + " (n=" + g.Count() + ")");
            double obsA = rows.Where(r => r.fight == 1).Average(r => r.observation), obsB = rows.Where(r => r.fight == 2).Average(r => r.observation);
            Check(obsA > .3 && obsB < -.3, "behavior cue separates A and B");
            return "Defense: 10 checks passed\nDesign table (mean reward):\n" + string.Join("\n", table) + "\nMean cue A " + obsA.ToString("0.00") + ", B " + obsB.ToString("0.00");
        }

        public static readonly int[] DevelopmentSeeds = Enumerable.Range(2001, 10).ToArray();
        [MenuItem("Thesis/Defense/Run development pilot")]
        public static void DevelopmentMenu() { Debug.Log(RunDevelopment()); }
        public static string RunDevelopment()
        {
            string dir = Path.Combine(Root, "Development_" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss"));
            var cfg = new DefenseConfig { protocol = "defense-development-pilot", seeds = DevelopmentSeeds };
            foreach (var _ in DefenseExperiment.Run(cfg, dir)) { }
            return "Defense development pilot written to " + dir;
        }

        [MenuItem("Thesis/Defense/Run frozen defense benchmark")]
        public static void FrozenMenu() { Debug.Log(RunFrozen()); }
        public static string RunFrozen()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Experiments", "HeldOut", "defense_v1"));
            var frozen = JsonUtility.FromJson<Frozen>(File.ReadAllText(Path.Combine(root, "FROZEN_PROTOCOL.json")));
            void Verify()
            {
                if (frozen.runtimeSourceSha256 != BossExperiment.SourceHash() ||
                    frozen.configSha256 != HeldoutBenchmark.HashFile(Path.Combine(root, "frozen_config.json")) ||
                    frozen.analysisSha256 != HeldoutBenchmark.HashFile(Path.Combine(Application.dataPath, "..", "Experiments", "analyze_defense_v1.py")))
                    throw new InvalidOperationException("Frozen defense source, configuration or analysis hash changed");
            }
            Verify();
            if (File.Exists(Path.Combine(root, "RUN_STARTED.json"))) throw new InvalidOperationException("defense_v1 already started");
            var cfg = JsonUtility.FromJson<DefenseConfig>(File.ReadAllText(Path.Combine(root, "frozen_config.json")));
            if (cfg.protocol != "heldout-defense-v1" || cfg.Modes.Length != 6) throw new InvalidOperationException("Unexpected frozen defense specification");
            File.WriteAllText(Path.Combine(root, "RUN_STARTED.json"), "{\"startedUtc\":\"" + DateTime.UtcNow.ToString("O") + "\"}");
            foreach (var _ in DefenseExperiment.Run(cfg, Path.Combine(root, "Run"))) { }
            Verify();
            return "DEFENSE_HELDOUT_COMPLETE " + root;
        }
        [Serializable] class Frozen { public string runtimeSourceSha256, configSha256, analysisSha256; }

        public static void BatchValidate() => Batch(Validate);
        public static void BatchDevelopment() => Batch(RunDevelopment);
        public static void BatchFrozen() => Batch(RunFrozen);
        static void Batch(Func<string> work)
        {
            try { Debug.Log("DEFENSE_OK\n" + work()); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogError("DEFENSE_FAILED\n" + e); EditorApplication.Exit(1); }
        }
    }
}
