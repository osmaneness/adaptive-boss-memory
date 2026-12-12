using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ThesisBoss.Editor
{
    public static class CombinedStudy
    {
        static string Project => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        static void Check(bool value, string message) { if (!value) throw new Exception("Combined validation: " + message); }

        // Attack layer settings come from the frozen hard-C benchmark (fitted HMM, window 15).
        public static CombinedConfig DevelopmentConfig(int[] seeds)
        {
            var attack = JsonUtility.FromJson<ExperimentConfig>(File.ReadAllText(Path.Combine(Project, "Experiments", "HeldOut", "benchmark_v5", "frozen_config.json")));
            attack.protocol = "combined-attack-layer"; attack.windows = new[] { 15 }; attack.seeds = seeds;
            return new CombinedConfig { seeds = seeds, attack = attack, defense = new DefenseConfig { protocol = "combined-defense-layer", seeds = seeds } };
        }

        [MenuItem("Thesis/Combined/Validate")]
        public static void ValidateMenu() { Debug.Log(Validate()); }
        public static string Validate()
        {
            // 1. Without the shared flag the defense layer is unchanged: reproduce frozen defense_v1 rows.
            string dv1 = Path.Combine(Project, "Experiments", "HeldOut", "defense_v1", "Run", "decisions.csv");
            var dcfg = new DefenseConfig();
            int compared = 0;
            foreach (var (mode, family, schedule) in new[] { (DefenseMode.D4_PlayerMemory, "Reference", "AbruptReturn"), (DefenseMode.D2_HMM, "SlowNoisy", "GradualSwitch") })
            {
                var expected = File.ReadLines(dv1).Skip(1).Where(l => l.StartsWith("2101,ABA," + mode + ",") && l.EndsWith("," + family + "," + schedule)).ToList();
                var actual = DefenseExperiment.Sequence(dcfg, 2101, "ABA", mode, family, schedule).Select(r => r.Csv()).ToList();
                Check(expected.Count == 144 && expected.SequenceEqual(actual), "defense_v1 regression " + mode);
                compared += actual.Count;
            }
            // 2. Without a cue the attack layer is unchanged: reproduce frozen benchmark_v5 B3 rows.
            var cfg = DevelopmentConfig(new[] { 2201 });
            string v5 = Path.Combine(Project, "Experiments", "HeldOut", "benchmark_v5", "Run", "decisions.csv");
            if (File.Exists(v5))
            {
                var exp = File.ReadLines(v5).Skip(1).Where(l => l.StartsWith("1501,15,ABD,B3_HMM_Memory,") && l.Contains(",Reference,AbruptReturn")).ToList();
                var act = BossExperiment.Sequence(cfg.attack, 1501, 15, "ABD", BossMode.B3_HMM_Memory, "Reference", "AbruptReturn").Select(r => r.Csv()).ToList();
                // selection_ms (column 20) is wall-clock timing and is excluded.
                string Strip(string l) { var f = l.Split(',').ToList(); f.RemoveAt(20); return string.Join(",", f); }
                Check(exp.Count == 144 && exp.Select(Strip).SequenceEqual(act.Select(Strip)), "benchmark_v5 attack regression");
                compared += act.Count;
            }
            else throw new Exception("benchmark_v5 decisions missing");

            // 3. Shared player and shared recognition.
            var cond = CombinedExperiment.Condition(cfg, 2201, "ABA", "Reference", "AbruptReturn");
            var (b3, d4) = cond["B3xD4"]; var (b3s, d4s) = cond["B3SxD4"]; var (b2, _) = cond["B2xD4"];
            Check(d4.Select(r => r.Csv()).SequenceEqual(d4s.Select(r => r.Csv())), "same defense layer across attack cells");
            Check(b3.Zip(d4, (a, d) => a.knownTruth == d.truth).All(x => x), "same style label in both layers");
            Check(b3[0].action == b3s[0].action, "first decision identical before any cue");
            Check(b3s.Where(r => r.fight == 1).All(r => r.memoryWeight == 0), "no first-fight attack recall");
            Check(!b3.Select(r => r.posteriorRight).SequenceEqual(b3s.Select(r => r.posteriorRight)), "cues change recognition");
            // Middle third of AbruptReturn is style B in fight 1: both layers should show B-like evidence there.
            var midA = b3.Where(r => r.fight == 1 && r.decision > 16 && r.decision <= 32 && r.direction != 0).Average(r => r.direction);
            var midD = d4.Where(r => r.fight == 1 && r.attack > 16 && r.attack <= 32).Average(r => r.observation);
            Check(midA < 0 && midD < 0, "styles switch together");
            bool threw = false; try { CombinedExperiment.Parse("B4xD4"); } catch (ArgumentException) { threw = true; }
            Check(threw, "unknown cell rejected");
            var abd = CombinedExperiment.Condition(cfg, 2201, "ABD", "Reference", "Stationary");
            Check(abd["B3xD4"].defense.Where(r => r.fight == 3).All(r => r.truth == 0), "D disguises as A on defense");

            var rows = CombinedExperiment.Summarize(cfg, "B3SxD4", b3s, d4s);
            return "Combined: 10 checks passed; " + compared + " rows identical to frozen runs.\nB3 fight-3 early hits " + CombinedExperiment.Summarize(cfg, "B3xD4", b3, d4)[2].AttackEarly.ToString("0.000") +
                ", B3S " + rows[2].AttackEarly.ToString("0.000") + ", B2 " + CombinedExperiment.Summarize(cfg, "B2xD4", b2, d4)[2].AttackEarly.ToString("0.000");
        }

        [MenuItem("Thesis/Combined/Run development pilot")]
        public static void DevelopmentMenu() { Debug.Log(RunDevelopment()); }
        public static string RunDevelopment()
        {
            string dir = Path.Combine(Project, "Experiments", "Combined", "Development_" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss"));
            var cfg = DevelopmentConfig(Enumerable.Range(2201, 10).ToArray()); cfg.protocol = "combined-development-pilot";
            foreach (var _ in CombinedExperiment.Run(cfg, dir)) { }
            return "Combined development pilot written to " + dir;
        }

        [MenuItem("Thesis/Combined/Run frozen combined benchmark")]
        public static void FrozenMenu() { Debug.Log(RunFrozen()); }
        public static string RunFrozen()
        {
            string root = Path.Combine(Project, "Experiments", "HeldOut", "combined_v1");
            var frozen = JsonUtility.FromJson<Frozen>(File.ReadAllText(Path.Combine(root, "FROZEN_PROTOCOL.json")));
            void Verify()
            {
                if (frozen.runtimeSourceSha256 != BossExperiment.SourceHash() ||
                    frozen.configSha256 != HeldoutBenchmark.HashFile(Path.Combine(root, "frozen_config.json")) ||
                    frozen.analysisSha256 != HeldoutBenchmark.HashFile(Path.Combine(Project, "Experiments", "analyze_combined_v1.py")))
                    throw new InvalidOperationException("Frozen combined source, configuration or analysis hash changed");
            }
            Verify();
            if (File.Exists(Path.Combine(root, "RUN_STARTED.json"))) throw new InvalidOperationException("combined_v1 already started");
            var cfg = JsonUtility.FromJson<CombinedConfig>(File.ReadAllText(Path.Combine(root, "frozen_config.json")));
            if (cfg.protocol != "heldout-combined-v1" || cfg.cells.Length != 5) throw new InvalidOperationException("Unexpected frozen combined specification");
            File.WriteAllText(Path.Combine(root, "RUN_STARTED.json"), "{\"startedUtc\":\"" + DateTime.UtcNow.ToString("O") + "\"}");
            foreach (var _ in CombinedExperiment.Run(cfg, Path.Combine(root, "Run"))) { }
            Verify();
            return "COMBINED_HELDOUT_COMPLETE " + root;
        }
        [Serializable] class Frozen { public string runtimeSourceSha256, configSha256, analysisSha256; }

        public static void BatchValidate() => Batch(Validate);
        public static void BatchDevelopment() => Batch(() => Validate() + "\n" + RunDevelopment());
        public static void BatchFrozen() => Batch(RunFrozen);
        static void Batch(Func<string> work)
        {
            try { Debug.Log("COMBINED_OK\n" + work()); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogError("COMBINED_FAILED\n" + e); EditorApplication.Exit(1); }
        }
    }
}
