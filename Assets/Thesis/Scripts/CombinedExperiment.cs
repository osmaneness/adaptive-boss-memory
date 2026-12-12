using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace ThesisBoss
{
    // One synthetic player, two decision layers: the boss attacks (decision i), then the player attacks (defense i).
    // Both layers read the same hidden style and switch together. Design: Experiments/COMBINED_MEMORY.md.
    [Serializable] public class CombinedConfig
    {
        public string protocol = "combined-development";
        public string[] families = { "Reference", "FastConsistent", "SlowNoisy", "AttackAware" };
        public string[] schedules = { "Stationary", "AbruptReturn", "GradualSwitch" };
        public string[] scenarios = { "ABA", "ABC", "ABD" };
        public string[] cells = { "B2xD2", "B2xD4", "B3xD2", "B3xD4", "B3SxD4" };
        public int[] seeds = { 2201 };
        public int early = 12;
        public ExperimentConfig attack = new ExperimentConfig();
        public DefenseConfig defense = new DefenseConfig();
        public string runtime, createdUtc, sourceSha256;
    }

    public sealed class CombinedFight
    {
        public int seed, fight, attackEarlyHits, earlyCount, attackHits, decisions, attackRecalls, attackWrongRecalls, defenseRecalls;
        public string scenario, cell, family, schedule;
        public double defenseEarlyReward, defenseReward;
        public double AttackEarly => (double)attackEarlyHits / earlyCount;
        public double DefenseEarly => defenseEarlyReward / earlyCount;
        public double CombinedEarly => (AttackEarly + DefenseEarly) / 2;
        static string F(double v) => v.ToString("0.000000", CultureInfo.InvariantCulture);
        public const string Header = "seed,scenario,cell,fight,decisions,early_count,attack_early_rate,defense_early_reward,combined_early,attack_rate,defense_reward,attack_recalls,attack_wrong_recalls,defense_recalls,family,schedule";
        public string Csv() => string.Join(",", seed, scenario, cell, fight, decisions, earlyCount, F(AttackEarly), F(DefenseEarly), F(CombinedEarly),
            F((double)attackHits / decisions), F(defenseReward / decisions), attackRecalls, attackWrongRecalls, defenseRecalls, family, schedule);
    }

    public static class CombinedExperiment
    {
        public static void Validate(CombinedConfig cfg)
        {
            if (cfg.attack.decisionsPerFight != cfg.defense.attacksPerFight) throw new ArgumentException("Layers need the same number of rounds");
            if (cfg.attack.windows == null || cfg.attack.windows.Length != 1) throw new ArgumentException("Exactly one attack window");
            if (cfg.early < 1 || cfg.early > cfg.attack.decisionsPerFight) throw new ArgumentException("Invalid early window");
            foreach (string c in cfg.cells) Parse(c);
        }
        public static (BossMode attack, bool shared, DefenseMode defense) Parse(string cell)
        {
            var parts = cell.Split('x');
            if (parts.Length != 2) throw new ArgumentException("Unknown cell " + cell);
            bool shared = parts[0] == "B3S";
            BossMode a = parts[0] == "B2" ? BossMode.B2_HMM : parts[0] == "B3" || shared ? BossMode.B3_HMM_Memory : throw new ArgumentException("Unknown attack " + cell);
            DefenseMode d = parts[1] == "D2" ? DefenseMode.D2_HMM : parts[1] == "D4" ? DefenseMode.D4_PlayerMemory : throw new ArgumentException("Unknown defense " + cell);
            return (a, shared, d);
        }

        // Returns per-cell attack and defense records for one seed/scenario/family/schedule.
        public static Dictionary<string, (List<DecisionRecord> attack, List<DefenseRecord> defense)> Condition(CombinedConfig cfg, int seed, string scenario, string family, string schedule)
        {
            Validate(cfg);
            int window = cfg.attack.windows[0];
            var defense = new Dictionary<DefenseMode, List<DefenseRecord>>();
            var attack = new Dictionary<string, List<DecisionRecord>>();
            var result = new Dictionary<string, (List<DecisionRecord>, List<DefenseRecord>)>();
            foreach (string cell in cfg.cells)
            {
                var (a, shared, d) = Parse(cell);
                if (!defense.ContainsKey(d)) defense[d] = DefenseExperiment.Sequence(cfg.defense, seed, scenario, d, family, schedule, true);
                string key = (shared ? "S" : "") + a + "|" + d;
                if (!attack.ContainsKey(key))
                {
                    Func<int, int, int> cue = null;
                    if (shared)
                    {
                        // Cue from defense round i of this cell's own defense layer; available before attack i+1.
                        var rows = defense[d];
                        cue = (fight, i) => rows[fight * cfg.defense.attacksPerFight + i].observation;
                    }
                    attack[key] = BossExperiment.Sequence(cfg.attack, seed, window, scenario, a, family, schedule, cue);
                }
                result[cell] = (attack[key], defense[d]);
            }
            return result;
        }

        public static List<CombinedFight> Summarize(CombinedConfig cfg, string cell, List<DecisionRecord> attack, List<DefenseRecord> defense)
        {
            var list = new List<CombinedFight>();
            for (int f = 1; f <= 3; f++)
            {
                var a = attack.Where(r => r.fight == f).ToList(); var d = defense.Where(r => r.fight == f).ToList();
                if (a.Count != d.Count) throw new InvalidOperationException("Layer rounds differ");
                var x = a[0];
                list.Add(new CombinedFight { seed = x.seed, scenario = x.scenario, cell = cell, fight = f, family = x.family, schedule = x.schedule,
                    decisions = a.Count, earlyCount = cfg.early, attackEarlyHits = a.Count(r => r.decision <= cfg.early && r.hit), attackHits = a.Count(r => r.hit),
                    defenseEarlyReward = d.Where(r => r.attack <= cfg.early).Sum(r => r.reward), defenseReward = d.Sum(r => r.reward),
                    attackRecalls = a.Count(r => r.memoryWeight > 0),
                    attackWrongRecalls = a.Count(r => r.memoryWeight > 0 && (r.knownTruth == -1 || r.knownTruth >= 0 && (r.priorRight >= .5 ? 0 : 1) != r.knownTruth)),
                    defenseRecalls = d.Count(r => r.memoryWeight > 0) });
            }
            return list;
        }

        public static IEnumerable<int> Run(CombinedConfig cfg, string output)
        {
            Validate(cfg);
            if (cfg.seeds.Distinct().Count() != cfg.seeds.Length || cfg.cells.Distinct().Count() != cfg.cells.Length) throw new ArgumentException("Duplicate factor");
            Directory.CreateDirectory(output);
            cfg.runtime = Application.unityVersion; cfg.createdUtc = DateTime.UtcNow.ToString("O"); cfg.sourceSha256 = BossExperiment.SourceHash();
            File.WriteAllText(Path.Combine(output, "protocol.json"), JsonUtility.ToJson(cfg, true));
            File.WriteAllText(Path.Combine(output, "INCOMPLETE.txt"), "Running; do not use partial files.");
            int conditions = 0, violations = 0, count = 0, rounds = 0;
            using (var fw = new StreamWriter(Path.Combine(output, "fights.csv")))
            {
                fw.WriteLine(CombinedFight.Header);
                foreach (string family in cfg.families) foreach (string schedule in cfg.schedules) foreach (string scenario in cfg.scenarios)
                foreach (int seed in cfg.seeds)
                {
                    var cond = Condition(cfg, seed, scenario, family, schedule);
                    foreach (string cell in cfg.cells)
                    {
                        var (a, d) = cond[cell];
                        violations += a.Count(r => !r.allowed || r.fight == 1 && r.memoryWeight > 0) + d.Count(r => r.fight == 1 && r.memoryWeight > 0 ||
                            r.action == DefenseAction.Evade && !r.canEvade || r.action == DefenseAction.Counter && !r.canCounter);
                        for (int i = 0; i < a.Count; i++)
                            if (a[i].knownTruth != d[i].truth && !(scenario == "ABD" && a[i].fight == 3)) violations++; // same style label (D disguises as A on defense)
                        foreach (var f in Summarize(cfg, cell, a, d)) { fw.WriteLine(f.Csv()); rounds += f.decisions; }
                        conditions++;
                    }
                    fw.Flush();
                    yield return ++count;
                }
            }
            File.WriteAllText(Path.Combine(output, "audit.json"), "{\"protocol\":\"" + cfg.protocol + "\",\"conditions\":" + conditions + ",\"rounds\":" + rounds + ",\"violations\":" + violations + ",\"sourceSha256\":\"" + cfg.sourceSha256 + "\"}");
            if (violations > 0) throw new InvalidOperationException("Combined rule violations: " + violations);
            File.Delete(Path.Combine(output, "INCOMPLETE.txt"));
            File.WriteAllText(Path.Combine(output, "COMPLETE.txt"), "Combined run completed. Source SHA256: " + cfg.sourceSha256);
        }
    }
}
