using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ThesisBoss.Editor
{
    // B4 (sliding-window recognition + same memory) and B5 (ground-truth oracle + same memory).
    // Entry points run synchronously so they also work from Unity -batchmode -executeMethod.
    public static class WindowOracleStudy
    {
        public static readonly int[] DevelopmentSeeds = Enumerable.Range(1001, 20).ToArray();
        public static readonly int[] EstimatorWindows = { 4, 6, 8, 12, 16 };
        static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Experiments", "WindowOracle"));
        static void Check(bool value, string message) { if (!value) throw new Exception("Window/oracle validation: " + message); }

        static ExperimentConfig FrozenV1()
        {
            string path = Path.Combine(Application.dataPath, "..", "Experiments", "HeldOut", "benchmark_v1", "frozen_config.json");
            return JsonUtility.FromJson<ExperimentConfig>(File.ReadAllText(path));
        }

        [MenuItem("Thesis/Window-oracle/Validate")]
        public static void ValidateMenu() { Debug.Log(Validate()); }
        public static string Validate()
        {
            var log = new List<string> { PilotValidation.Run(), ExperimentValidation.Run() };

            var w = new WindowEstimator(4);
            Check(w.Right == .5 && w.Observations == 0, "window starts neutral");
            w.Observe(1); w.Observe(1); w.Observe(0);
            Check(Math.Abs(w.Right - 3.0 / 4) < 1e-12, "neutral dodges carry no direction evidence");
            w.Observe(-1); w.Observe(-1); w.Observe(-1);
            // Last four: 0,-1,-1,-1 -> right 0, left 3.
            Check(Math.Abs(w.Right - 1.0 / 5) < 1e-12 && w.Profile == 1, "old observations leave the window");
            bool rejected = false; try { new WindowEstimator(0); } catch (ArgumentOutOfRangeException) { rejected = true; }
            Check(rejected, "window size must be positive");

            var o = new OracleEstimator();
            o.SetTruth(0); Check(o.Right == 1 && o.Profile == 0, "oracle right label");
            o.SetTruth(1); Check(o.Right == 0 && o.Profile == 1, "oracle left label");
            o.SetTruth(-1); Check(o.Right == .5 && o.Confidence == .5, "oracle asserts nothing for unseen strategy");
            o.SetTruth(-2); Check(o.Right == .5, "oracle asserts nothing for mixed transition");
            bool guarded = false; try { new BossLearning(BossMode.B3_HMM_Memory, new ProfileMemory()).SetOracleTruth(0); } catch (InvalidOperationException) { guarded = true; }
            Check(guarded, "ground truth cannot reach non-oracle modes");

            var cfg = FrozenV1(); cfg.estimatorWindow = 8;
            foreach (var mode in new[] { BossMode.B4_Window_Memory, BossMode.B5_Oracle_Memory })
            {
                var a = BossExperiment.Sequence(cfg, 101, 15, "ABA", mode, "Reference", "AbruptReturn");
                var b = BossExperiment.Sequence(cfg, 101, 15, "ABA", mode, "Reference", "AbruptReturn");
                Check(a.Select(r => r.StableKey).SequenceEqual(b.Select(r => r.StableKey)), mode + " reproducible");
                Check(a.Where(r => r.fight == 1).All(r => r.memoryWeight == 0), mode + " no first-fight archive");
                Check(a.All(r => r.memoryWeight <= 3.001f), mode + " bounded memory weight");
                Check(a.All(r => r.allowed && r.resolvedAt - r.selectedAt >= BossCombatRules.Telegraph - .0001f), mode + " same fairness mask");
                Check(a.Where(r => r.fight == 3).Any(r => r.memoryWeight > 0), mode + " recalls on the ABA return");
            }
            foreach (string family in cfg.families) foreach (string schedule in cfg.schedules)
            {
                var abc = BossExperiment.Sequence(cfg, 102, 15, "ABC", BossMode.B5_Oracle_Memory, family, schedule);
                Check(abc.Where(r => r.fight == 3).All(r => r.memoryWeight == 0), "oracle never recalls for unseen C (" + family + "/" + schedule + ")");
                var aba = BossExperiment.Sequence(cfg, 102, 15, "ABA", BossMode.B5_Oracle_Memory, family, schedule);
                Check(aba.All(r => r.knownTruth >= 0 ? r.predictedProfile == r.knownTruth : r.priorRight == .5), "oracle label equals simulator truth (" + family + "/" + schedule + ")");
            }
            var b5 = BossExperiment.Sequence(cfg, 103, 15, "ABA", BossMode.B5_Oracle_Memory, "FastConsistent", "Stationary");
            Check(b5.First().priorRight == 1, "oracle knows A before the first decision");

            // Hard ABD design check: D must be mistaken for A (recalls happen), its truth is "unseen", and B5 never recalls.
            var cfgD = FrozenV1();
            int recalls = 0, decisions = 0;
            foreach (string family in cfgD.families)
            {
                var d3 = BossExperiment.Sequence(cfgD, 102, 15, "ABD", BossMode.B3_HMM_Memory, family, "Stationary").Where(r => r.fight == 3).ToList();
                Check(d3.All(r => r.knownTruth == -1), "D is labeled unseen (" + family + ")");
                recalls += d3.Count(r => r.memoryWeight > 0); decisions += d3.Count;
                var o3 = BossExperiment.Sequence(cfgD, 102, 15, "ABD", BossMode.B5_Oracle_Memory, family, "Stationary").Where(r => r.fight == 3);
                Check(o3.All(r => r.memoryWeight == 0), "oracle never recalls for D (" + family + ")");
            }
            Check(recalls > 0, "D triggers A-profile recall in B3");
            log.Add("B4/B5 checks passed; ABD design check: B3 recalls on " + recalls + "/" + decisions + " fight-3 decisions (seed 102)");
            log.Add(Regression());
            return string.Join("\n", log);
        }

        // Code changes must reproduce completed frozen benchmarks exactly: B0-B3 from v1, B3/B4/B5 from v2.
        static string Regression()
        {
            string v2 = Path.Combine(Application.dataPath, "..", "Experiments", "HeldOut", "benchmark_v2");
            var cfg2 = JsonUtility.FromJson<ExperimentConfig>(File.ReadAllText(Path.Combine(v2, "frozen_config.json")));
            int a = Compare(FrozenV1(), "benchmark_v1", 901, new[] { BossMode.B0_Rules, BossMode.B1_SWUCB, BossMode.B2_HMM, BossMode.B3_HMM_Memory });
            int b = Compare(cfg2, "benchmark_v2", 1101, new[] { BossMode.B3_HMM_Memory, BossMode.B4_Window_Memory, BossMode.B5_Oracle_Memory });
            return "Regression: " + a + " decisions identical to benchmark_v1 (B0-B3), " + b + " to benchmark_v2 (B3-B5)";
        }
        static int Compare(ExperimentConfig cfg, string benchmark, int seed, BossMode[] modes)
        {
            string csv = Path.Combine(Application.dataPath, "..", "Experiments", "HeldOut", benchmark, "Run", "decisions.csv");
            var cases = new List<(string family, string schedule, string scenario, BossMode mode)>();
            foreach (var family in new[] { "Reference", "SlowNoisy", "AttackAware" })
                foreach (var schedule in new[] { "AbruptReturn", "GradualSwitch" })
                    foreach (var scenario in new[] { "ABA", "ABC" })
                        foreach (var mode in modes)
                            cases.Add((family, schedule, scenario, mode));
            var expected = new Dictionary<string, List<string>>();
            string prefix = seed + ",15,";
            using (var reader = new StreamReader(csv))
            {
                reader.ReadLine();
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (!line.StartsWith(prefix)) continue;
                    var c = line.Split(',');
                    string key = c[26] + "|" + c[27] + "|" + c[2] + "|" + c[3];
                    if (!expected.TryGetValue(key, out var list)) expected[key] = list = new List<string>();
                    list.Add(c[4] + "," + c[5] + "," + c[6] + "," + c[14] + "," + c[16]);
                }
            }
            int compared = 0;
            foreach (var k in cases)
            {
                var rows = BossExperiment.Sequence(cfg, seed, 15, k.scenario, k.mode, k.family, k.schedule);
                var actual = rows.Select(r => r.fight + "," + r.decision + "," + r.action + "," + (r.hit ? 1 : 0) + "," + r.posteriorRight.ToString("0.000000", System.Globalization.CultureInfo.InvariantCulture)).ToList();
                string key = k.family + "|" + k.schedule + "|" + k.scenario + "|" + k.mode;
                Check(expected.ContainsKey(key) && expected[key].SequenceEqual(actual), "reproduce " + benchmark + " for " + key);
                compared += actual.Count;
            }
            return compared;
        }

        public static readonly float[] EstimatorThresholds = { .6f, .65f, .7f, .75f, .8f };
        [MenuItem("Thesis/Window-oracle/Run threshold development sweep")]
        public static void ThresholdMenu() { Debug.Log(RunThresholdDevelopment()); }
        public static string RunThresholdDevelopment()
        {
            string root = Path.Combine(Root, "DevelopmentThreshold");
            if (Directory.Exists(root)) throw new InvalidOperationException("Threshold sweep already exists; never overwrite: " + root);
            foreach (int size in EstimatorWindows) foreach (float threshold in EstimatorThresholds)
            {
                var cfg = FrozenV1();
                string tag = "W" + size + "_T" + Mathf.RoundToInt(threshold * 100);
                cfg.protocol = "window-threshold-development-v1-" + tag;
                cfg.seeds = DevelopmentSeeds;
                cfg.windows = new[] { 15 };
                cfg.modes = new[] { "B2_HMM", "B3_HMM_Memory", "B4_Window_Memory" };
                cfg.estimatorWindow = size; cfg.estimatorThreshold = threshold;
                cfg.trainingStatus = "Frozen benchmark_v1 HMM; development seeds 1001-1020 for joint B4 window/threshold selection only";
                foreach (var _ in BossExperiment.Run(cfg, Path.Combine(root, tag))) { }
            }
            return "Threshold sweep written to " + root;
        }

        [MenuItem("Thesis/Window-oracle/Run development sweep")]
        public static void DevelopmentMenu() { Debug.Log(RunDevelopment()); }
        public static string RunDevelopment()
        {
            string root = Path.Combine(Root, "Development");
            if (Directory.Exists(root)) throw new InvalidOperationException("Development sweep already exists; never overwrite: " + root);
            foreach (int size in EstimatorWindows)
            {
                var cfg = FrozenV1();
                cfg.protocol = "window-oracle-development-v1-W" + size;
                cfg.seeds = DevelopmentSeeds;
                cfg.windows = new[] { 15 };
                cfg.modes = new[] { "B2_HMM", "B3_HMM_Memory", "B4_Window_Memory" };
                cfg.estimatorWindow = size;
                cfg.trainingStatus = "Frozen benchmark_v1 HMM; development seeds 1001-1020 for B4 estimator-window selection only";
                foreach (var _ in BossExperiment.Run(cfg, Path.Combine(root, "W" + size))) { }
            }
            return "Development sweep written to " + root;
        }

        [MenuItem("Thesis/Window-oracle/Run frozen held-out v2")]
        public static void HeldoutMenu() { Debug.Log(RunHeldout()); }
        public static string RunHeldout() => RunFrozen("benchmark_v2", "heldout-synthetic-benchmark-v2-window-oracle", 6, "analyze_heldout_v2.py");
        [MenuItem("Thesis/Window-oracle/Run frozen held-out v3 (tuned window)")]
        public static void HeldoutV3Menu() { Debug.Log(RunHeldoutV3()); }
        public static string RunHeldoutV3() => RunFrozen("benchmark_v3", "heldout-synthetic-benchmark-v3-tuned-window", 3, "analyze_heldout_v3.py");
        [MenuItem("Thesis/Window-oracle/Run frozen held-out v4 (hard C)")]
        public static void HeldoutV4Menu() { Debug.Log(RunHeldoutV4()); }
        public static string RunHeldoutV4() => RunFrozen("benchmark_v4", "heldout-synthetic-benchmark-v4-hard-c", 4, "analyze_heldout_v4.py");
        [MenuItem("Thesis/Window-oracle/Run frozen held-out v5 (hard C, repeat of v4)")]
        public static void HeldoutV5Menu() { Debug.Log(RunHeldoutV5()); }
        public static string RunHeldoutV5() => RunFrozen("benchmark_v5", "heldout-synthetic-benchmark-v5-hard-c", 4, "analyze_heldout_v5.py");
        static string RunFrozen(string name, string protocol, int modeCount, string analysis)
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Experiments", "HeldOut", name));
            var frozen = JsonUtility.FromJson<FrozenV2>(File.ReadAllText(Path.Combine(root, "FROZEN_PROTOCOL.json")));
            void Verify()
            {
                if (frozen.runtimeSourceSha256 != BossExperiment.SourceHash() ||
                    frozen.configSha256 != HeldoutBenchmark.HashFile(Path.Combine(root, "frozen_config.json")) ||
                    frozen.analysisSha256 != HeldoutBenchmark.HashFile(Path.Combine(Application.dataPath, "..", "Experiments", analysis)))
                    throw new InvalidOperationException("Frozen " + name + " source, configuration or analysis hash changed");
            }
            Verify();
            if (File.Exists(Path.Combine(root, "RUN_STARTED.json"))) throw new InvalidOperationException(name + " already started; never rerun under the same label");
            var cfg = JsonUtility.FromJson<ExperimentConfig>(File.ReadAllText(Path.Combine(root, "frozen_config.json")));
            if (cfg.protocol != protocol || cfg.Modes.Length != modeCount || !cfg.windows.SequenceEqual(new[] { 15 }))
                throw new InvalidOperationException("Unexpected frozen " + name + " specification");
            File.WriteAllText(Path.Combine(root, "RUN_STARTED.json"), "{\"startedUtc\":\"" + DateTime.UtcNow.ToString("O") + "\"}");
            foreach (var _ in BossExperiment.Run(cfg, Path.Combine(root, "Run"))) { }
            Verify();
            File.WriteAllText(Path.Combine(root, "BENCHMARK_COMPLETE.txt"), "Frozen " + name + " benchmark completed at " + DateTime.UtcNow.ToString("O") + "; run " + analysis + ".");
            return "HELDOUT_COMPLETE " + root;
        }
        [Serializable] class FrozenV2 { public string runtimeSourceSha256, configSha256, analysisSha256; }

        // Batch-mode wrappers: exit code 0 on success, 1 on any exception.
        public static void BatchValidate() => Batch(Validate);
        public static void BatchDevelopment() => Batch(RunDevelopment);
        public static void BatchHeldout() => Batch(RunHeldout);
        public static void BatchThreshold() => Batch(RunThresholdDevelopment);
        public static void BatchHeldoutV3() => Batch(RunHeldoutV3);
        public static void BatchHeldoutV4() => Batch(RunHeldoutV4);
        public static void BatchHeldoutV5() => Batch(RunHeldoutV5);
        static void Batch(Func<string> work)
        {
            try { Debug.Log("WINDOW_ORACLE_OK\n" + work()); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogError("WINDOW_ORACLE_FAILED\n" + e); EditorApplication.Exit(1); }
        }
    }
}
