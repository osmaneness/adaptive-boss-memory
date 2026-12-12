using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace ThesisBoss
{
    // Offline defense study. The live arena keeps using AdaptiveDefense; nothing here changes play.
    public enum DefenseMode { D0_Rules, D1_UCB, D2_HMM, D3_HMM_ProfileMemory, D4_PlayerMemory, D5_Oracle_ProfileMemory }

    // Constants copied from BossArenaDefense / BossArena so the fixed-step study uses the live rules.
    public static class DefenseRules
    {
        public const float React = .16f, MeleeImpact = .34f, ShotLaunch = .28f;
        public const float MeleeRange = 2.1f, MeleeDamage = 7, ShotDamage = 4, ShotSpeed = 11, ShotLife = 1.8f, ShotRadius = .9f;
        public const float GuardFactor = .3f, GuardTime = 1.1f;
        public const float EvadeTime = .27f, EvadeSpeed = 7, EvadeCooldown = 1.05f;
        public const float CounterDelay = .65f, CounterRadius = 1.2f, CounterCooldown = 1.7f, CounterRange = 3.6f, CounterBonus = .15f;
        public const float AttackInterval = 2.5f, MeleeDistance = 1.7f, ShotDistance = 4.8f, LeadOffset = 1.6f;

        public static Vector2 EvadeDirection(bool melee, Vector2 boss, Vector2 player)
        {
            Vector2 away = boss - player;
            if (away.sqrMagnitude < .001f) away = Vector2.up;
            Vector2 dir = melee ? away.normalized : new Vector2(-away.y, away.x).normalized;
            Vector2 candidate = boss + dir * 1.9f;
            if (Mathf.Abs(candidate.x) > 6.8f || Mathf.Abs(candidate.y) > 3.1f) dir = -dir;
            return dir;
        }
        public static Vector2 ClampBoss(Vector2 p) => new Vector2(Mathf.Clamp(p.x, -6.9f, 6.9f), Mathf.Clamp(p.y, -3.1f, 3.1f));
    }

    [Serializable]
    public sealed class ProfileDefenseMemory
    {
        public float[] counts = new float[32], rewards = new float[32]; // 2 profiles x 4 contexts x 4 actions
        public int fights;
    }

    public sealed class ProfileDefenseLearner
    {
        const int Cells = 16;
        // Unlike the 5-action attack side (minimum 3), any stored sample is recalled, weighted by min(3, count):
        // otherwise rarely tried, known-bad defenses look unexplored and get re-tried (found in the 2001-2010 pilot).
        const float MinRecall = .999f;
        readonly DefenseMode mode;
        readonly ProfileDefenseMemory archive;
        readonly double[] counts = new double[Cells], rewards = new double[Cells];
        readonly float[] sessionCounts = new float[32], sessionRewards = new float[32];
        readonly Queue<int> recentObservations = new Queue<int>();
        int lastProfile = -1;
        bool committed;
        public readonly IStrategyEstimator Filter;
        public float LastMemoryWeight { get; private set; }

        public ProfileDefenseLearner(DefenseMode mode, ProfileDefenseMemory archive, HmmParameters hmm = null)
        {
            this.mode = mode; this.archive = archive ?? new ProfileDefenseMemory();
            Filter = mode == DefenseMode.D5_Oracle_ProfileMemory ? (IStrategyEstimator)new OracleEstimator() : new StrategyFilter(hmm);
        }
        bool Profiled => mode == DefenseMode.D3_HMM_ProfileMemory || mode == DefenseMode.D5_Oracle_ProfileMemory;
        bool Resets => mode == DefenseMode.D2_HMM || Profiled;
        bool Recognized => Filter.Confidence >= .8 && (mode == DefenseMode.D5_Oracle_ProfileMemory || Filter.Observations >= 4);
        public void SetOracleTruth(int truth)
        {
            if (!(Filter is OracleEstimator o)) throw new InvalidOperationException("Ground truth is only available to D5");
            o.SetTruth(truth);
        }

        public DefenseAction Select(int context, bool canEvade, bool canCounter)
        {
            if (context < 0 || context >= 4) throw new ArgumentOutOfRangeException(nameof(context));
            LastMemoryWeight = 0;
            if (mode == DefenseMode.D0_Rules)
                return context < 2 ? DefenseAction.Guard : canEvade ? DefenseAction.Evade : DefenseAction.Guard;
            int evidence = recentObservations.Count(o => o != 0);
            bool recallProfiles = Profiled && Recognized && (mode == DefenseMode.D5_Oracle_ProfileMemory || evidence >= 3);
            double total = 1;
            for (int a = 0; a < 4; a++) total += counts[context * 4 + a];
            int best = 0; double bestScore = double.NegativeInfinity; float bestWeight = 0;
            for (int a = 0; a < 4; a++)
            {
                if (a == 1 && !canEvade || a == 3 && !canCounter) continue;
                int cell = context * 4 + a;
                double priorN = 0, priorR = 0;
                if (recallProfiles)
                    for (int k = 0; k < 2; k++)
                    {
                        int x = k * Cells + cell;
                        if (archive.counts[x] < MinRecall) continue;
                        double w = (k == 0 ? Filter.Right : 1 - Filter.Right) * Math.Min(3, archive.counts[x]);
                        priorN += w; priorR += w * archive.rewards[x] / archive.counts[x];
                    }
                else if (mode == DefenseMode.D4_PlayerMemory && archive.counts[cell] >= MinRecall)
                { priorN = Math.Min(3, archive.counts[cell]); priorR = priorN * archive.rewards[cell] / archive.counts[cell]; }
                double n = counts[cell] + priorN;
                // Recalled outcomes count as exploration: 16 cells cannot all be tried in a few decisions.
                double score = n < .001 ? 100 - a * .01 : (rewards[cell] + priorR) / n + .65 * Math.Sqrt(Math.Log(total + priorN + 1) / n);
                if (score > bestScore) { bestScore = score; best = a; bestWeight = (float)priorN; }
            }
            LastMemoryWeight = bestWeight;
            return (DefenseAction)best;
        }

        public void Complete(int context, DefenseAction action, double reward, int observation)
        {
            if (context < 0 || context >= 4 || reward < 0 || reward > 1 || double.IsNaN(reward)) throw new ArgumentException("Invalid defense outcome");
            if (mode == DefenseMode.D0_Rules) { Filter.Observe(observation); return; }
            recentObservations.Enqueue(observation);
            while (recentObservations.Count > 8) recentObservations.Dequeue();
            Filter.Observe(observation);
            if (Resets && Recognized)
            {
                if (lastProfile != -1 && lastProfile != Filter.Profile) { Array.Clear(counts, 0, Cells); Array.Clear(rewards, 0, Cells); }
                lastProfile = Filter.Profile;
            }
            int offset = context * 4;
            for (int i = 0; i < 4; i++) { counts[offset + i] *= .94; rewards[offset + i] *= .94; }
            counts[offset + (int)action]++; rewards[offset + (int)action] += reward;
            int cell = offset + (int)action;
            if (mode == DefenseMode.D4_PlayerMemory) { sessionCounts[cell]++; sessionRewards[cell] += (float)reward; }
            else if (Profiled && Recognized && observation != 0)
            { int x = Filter.Profile * Cells + cell; sessionCounts[x]++; sessionRewards[x] += (float)reward; }
        }

        public void Commit()
        {
            if (committed || !(Profiled || mode == DefenseMode.D4_PlayerMemory)) return;
            committed = true;
            for (int x = 0; x < 32; x++)
            {
                float total = archive.counts[x] + sessionCounts[x];
                float scale = total > 100 ? 100 / total : 1;
                archive.counts[x] = total * scale;
                archive.rewards[x] = (archive.rewards[x] + sessionRewards[x]) * scale;
            }
            archive.fights++;
        }
    }

    [Serializable] public class DefenseConfig
    {
        public string protocol = "defense-development";
        public string[] families = { "Reference", "FastConsistent", "SlowNoisy", "AttackAware" };
        public string[] schedules = { "Stationary", "AbruptReturn", "GradualSwitch" };
        public string[] scenarios = { "ABA", "ABC" };
        public string[] modes = { "D0_Rules", "D1_UCB", "D2_HMM", "D3_HMM_ProfileMemory", "D4_PlayerMemory", "D5_Oracle_ProfileMemory" };
        public int[] seeds = { 2001, 2002 };
        public int attacksPerFight = 48, earlyAttacks = 12;
        public float dt = 1f / 60;
        public string hmmStatus = "Hand-set pilot HMM parameters (0.94 stay, 0.75/0.10/0.15 emission); not fitted for defense";
        public string runtime, createdUtc, sourceSha256;
        public DefenseMode[] Modes => modes.Select(m => (DefenseMode)Enum.Parse(typeof(DefenseMode), m)).ToArray();
    }

    public sealed class DefenseRecord
    {
        public int seed, fight, attack, context, observation, truth;
        public string scenario, family, schedule;
        public DefenseMode mode;
        public bool melee, counterHit, canEvade, canCounter, inCounterRange;
        public DefenseAction action;
        public double damage, potential, reward, priorRight, posteriorRight;
        public float memoryWeight;
        static string F(double v) => v.ToString("0.000000", CultureInfo.InvariantCulture);
        public const string Header = "seed,scenario,mode,fight,attack,kind,context,action,can_evade,can_counter,damage,potential,reward,counter_hit,observation,known_truth,prior_a,posterior_a,memory_weight,family,schedule";
        public string Csv() => string.Join(",", seed, scenario, mode, fight, attack, melee ? "Melee" : "Projectile", context, action, canEvade ? 1 : 0, canCounter ? 1 : 0,
            F(damage), F(potential), F(reward), counterHit ? 1 : 0, observation, truth < 0 ? "" : truth.ToString(), F(priorRight), F(posteriorRight), F(memoryWeight), family, schedule);
        public string Key => string.Join("|", seed, scenario, mode, family, schedule, fight, attack, action, F(reward), F(posteriorRight));
    }

    public static class DefenseExperiment
    {
        static double N(int seed, int fight, int attack, int channel) => BossExperiment.Noise(seed, fight, attack, channel);

        public static List<DefenseRecord> Sequence(DefenseConfig cfg, int seed, string scenario, DefenseMode mode, string family, string schedule, bool sharedPlayer = false)
        {
            if (scenario != "ABA" && scenario != "ABC" && !(sharedPlayer && scenario == "ABD")) throw new ArgumentException("Unknown scenario");
            var spec = SimulatedPlayerPolicy.Describe(family);
            var memory = new ProfileDefenseMemory();
            var rows = new List<DefenseRecord>();
            for (int fight = 0; fight < 3; fight++)
            {
                var learner = new ProfileDefenseLearner(mode, memory);
                int baseTruth = fight == 1 ? 1 : fight == 2 && scenario == "ABC" ? -1 : 0;
                float evadeReady = 0, counterReady = 0, clock = 0;
                int lastKind = -1, streak = 0;
                for (int i = 0; i < cfg.attacksPerFight; i++, clock += DefenseRules.AttackInterval)
                {
                    bool melee = N(seed, fight, i, 10) < .5;
                    int kind = melee ? 0 : 1;
                    streak = lastKind == kind ? streak + 1 : 1; lastKind = kind;
                    int context = kind * 2 + (streak >= 3 ? 1 : 0);
                    // Active style: base style, within-fight schedule switch, or per-attack coin for unseen C.
                    int active = baseTruth;
                    // Shared player: the style switch uses the attack layer's channel 5, so both layers switch together.
                    if (baseTruth >= 0 && N(seed, fight, i, sharedPlayer ? 5 : 11) < SimulatedPlayerPolicy.Mixture(schedule, i, cfg.attacksPerFight)) active = 1 - baseTruth;
                    if (baseTruth < 0) active = N(seed, fight, i, 12) < .5 ? 0 : 1;
                    double c = N(seed, fight, i, 13);
                    int behavior = c < spec.preferred ? active : c < spec.preferred + spec.opposite ? 1 - active : -1; // -1 neutral
                    int truth = SimulatedPlayerPolicy.Truth(schedule, baseTruth, i, cfg.attacksPerFight);
                    if (mode == DefenseMode.D5_Oracle_ProfileMemory) learner.SetOracleTruth(truth);

                    double angle = Mathf.Deg2Rad * (200 + 140 * N(seed, fight, i, 14));
                    Vector2 boss = BossCombatRules.BossPosition;
                    Vector2 player = boss + new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle)) * (melee ? DefenseRules.MeleeDistance : DefenseRules.ShotDistance);
                    Vector2 start = player;
                    bool canEvade = clock + DefenseRules.React >= evadeReady;
                    bool inRange = Vector2.Distance(player, boss) < DefenseRules.CounterRange;
                    bool canCounter = clock + DefenseRules.React >= counterReady && inRange;
                    var row = new DefenseRecord { seed = seed, scenario = scenario, mode = mode, fight = fight + 1, attack = i + 1, melee = melee, context = context,
                        family = family, schedule = schedule, truth = truth, priorRight = learner.Filter.Right, canEvade = canEvade, canCounter = canCounter, inCounterRange = inRange };
                    row.action = learner.Select(context, canEvade, canCounter);
                    row.memoryWeight = learner.LastMemoryWeight;
                    if (row.action == DefenseAction.Evade) evadeReady = clock + DefenseRules.React + DefenseRules.EvadeCooldown;
                    if (row.action == DefenseAction.Counter) counterReady = clock + DefenseRules.React + DefenseRules.CounterCooldown;

                    Vector2 evadeDir = DefenseRules.EvadeDirection(melee, boss, player);
                    // Projectile aim is locked at windup start: A aims at the boss, B leads toward the boss's evade side.
                    Vector2 aimPoint = behavior == 0 ? boss : behavior == 1 ? boss + DefenseRules.EvadeDirection(false, boss, player) * DefenseRules.LeadOffset
                        : boss + new Vector2(-(boss - player).normalized.y, (boss - player).normalized.x) * (float)((N(seed, fight, i, 15) * 2 - 1) * .8);
                    Vector2 aim = (aimPoint - player).normalized;
                    Vector2 counterTarget = player; bool counterLocked = false;
                    Vector2 shot = player; bool shotActive = false, shotDone = melee;
                    double damage = 0; bool counterHit = false, meleeResolved = !melee, counterResolved = row.action != DefenseAction.Counter;
                    float end = melee ? 1.6f : DefenseRules.ShotLaunch + DefenseRules.ShotLife + .05f;
                    Vector2 lungeDisplacement = Vector2.zero, retreatDisplacement = Vector2.zero;
                    for (float t = 0; t < end - 1e-5f; t += cfg.dt)
                    {
                        float step = Mathf.Min(cfg.dt, end - t);
                        bool guard = row.action == DefenseAction.Guard && t >= DefenseRules.React && t < DefenseRules.React + DefenseRules.GuardTime;
                        if (row.action == DefenseAction.Evade && t >= DefenseRules.React && t < DefenseRules.React + DefenseRules.EvadeTime)
                            boss = DefenseRules.ClampBoss(boss + evadeDir * DefenseRules.EvadeSpeed * step);
                        if (melee)
                        {
                            Vector2 before = player;
                            if (behavior == 0 && t >= .10f && t < .40f)
                            { Vector2 to = boss - player; if (to.magnitude > 1.05f) player = BossCombatRules.Move(player, to.normalized * BossCombatRules.WalkSpeed, step, boss); lungeDisplacement += player - before; }
                            else if (behavior == 1 && t >= .40f && t < .90f)
                            { Vector2 away = player - boss; player = BossCombatRules.Move(player, away.normalized * BossCombatRules.WalkSpeed, step, boss); retreatDisplacement += player - before; }
                            if (!meleeResolved && t >= DefenseRules.MeleeImpact - 1e-5f)
                            {
                                meleeResolved = true;
                                if (Vector2.Distance(player, boss) < DefenseRules.MeleeRange) damage += DefenseRules.MeleeDamage * (guard ? DefenseRules.GuardFactor : 1);
                            }
                        }
                        else
                        {
                            if (!shotActive && !shotDone && t >= DefenseRules.ShotLaunch - 1e-5f) { shotActive = true; shot = player; }
                            if (shotActive)
                            {
                                shot += aim * DefenseRules.ShotSpeed * step;
                                if (Vector2.Distance(shot, boss) < DefenseRules.ShotRadius) { damage += DefenseRules.ShotDamage * (guard ? DefenseRules.GuardFactor : 1); shotActive = false; shotDone = true; }
                                else if (t >= DefenseRules.ShotLaunch + DefenseRules.ShotLife) { shotActive = false; shotDone = true; }
                            }
                        }
                        // Counter target locks at the boss's reaction time, as in the arena.
                        if (!counterLocked && t >= DefenseRules.React - 1e-5f) { counterLocked = true; counterTarget = player; }
                        if (!counterResolved && t >= DefenseRules.React + DefenseRules.CounterDelay - 1e-5f)
                        { counterResolved = true; counterHit = Vector2.Distance(player, counterTarget) < DefenseRules.CounterRadius + BossCombatRules.PlayerRadius; }
                    }
                    row.potential = melee ? DefenseRules.MeleeDamage : DefenseRules.ShotDamage;
                    row.damage = damage; row.counterHit = counterHit;
                    row.reward = Math.Max(0, Math.Min(1, 1 - damage / row.potential + (counterHit ? DefenseRules.CounterBonus : 0)));
                    // Public behavior cue, independent of the boss's chosen defense.
                    if (melee) row.observation = lungeDisplacement.magnitude > .5f ? 1 : retreatDisplacement.magnitude > .5f ? -1 : 0;
                    else
                    {
                        Vector2 direct = (BossCombatRules.BossPosition - start).normalized;
                        float offset = Mathf.Abs(direct.x * aim.y - direct.y * aim.x) * Vector2.Distance(start, BossCombatRules.BossPosition);
                        row.observation = offset < .4f ? 1 : offset > 1.0f ? -1 : 0;
                    }
                    learner.Complete(context, row.action, row.reward, row.observation);
                    row.posteriorRight = learner.Filter.Right;
                    rows.Add(row);
                }
                learner.Commit();
            }
            return rows;
        }

        public const string FightHeader = "seed,scenario,mode,fight,attacks,mean_reward,early_mean_reward,early_count,damage,potential,recalls,wrong_recalls,family,schedule";
        static string F(double v) => v.ToString("0.000000", CultureInfo.InvariantCulture);

        public static IEnumerable<int> Run(DefenseConfig cfg, string output)
        {
            var modes = cfg.Modes;
            if (cfg.seeds.Distinct().Count() != cfg.seeds.Length || modes.Distinct().Count() != modes.Length) throw new ArgumentException("Duplicate factor");
            Directory.CreateDirectory(output);
            cfg.runtime = Application.unityVersion; cfg.createdUtc = DateTime.UtcNow.ToString("O"); cfg.sourceSha256 = BossExperiment.SourceHash();
            File.WriteAllText(Path.Combine(output, "protocol.json"), JsonUtility.ToJson(cfg, true));
            File.WriteAllText(Path.Combine(output, "INCOMPLETE.txt"), "Running; do not use partial files.");
            int violations = 0, conditions = 0, decisions = 0, count = 0;
            using (var dw = new StreamWriter(Path.Combine(output, "decisions.csv")))
            using (var fw = new StreamWriter(Path.Combine(output, "fights.csv")))
            {
                dw.WriteLine(DefenseRecord.Header); fw.WriteLine(FightHeader);
                foreach (string family in cfg.families) foreach (string schedule in cfg.schedules) foreach (string scenario in cfg.scenarios)
                foreach (int seed in cfg.seeds) foreach (var mode in modes)
                {
                    var rows = Sequence(cfg, seed, scenario, mode, family, schedule);
                    conditions++;
                    foreach (var r in rows)
                    {
                        dw.WriteLine(r.Csv()); decisions++;
                        if (r.action == DefenseAction.Evade && !r.canEvade || r.action == DefenseAction.Counter && !r.canCounter ||
                            r.memoryWeight > 3.001f || r.fight == 1 && r.memoryWeight > 0) violations++;
                    }
                    foreach (var g in rows.GroupBy(r => r.fight))
                    {
                        var early = g.Where(r => r.attack <= cfg.earlyAttacks).ToList();
                        fw.WriteLine(string.Join(",", seed, scenario, mode, g.Key, g.Count(), F(g.Average(r => r.reward)), F(early.Average(r => r.reward)), early.Count,
                            F(g.Sum(r => r.damage)), F(g.Sum(r => r.potential)), g.Count(r => r.memoryWeight > 0),
                            g.Count(r => r.memoryWeight > 0 && (r.truth < 0 || (r.priorRight >= .5 ? 0 : 1) != r.truth)), family, schedule));
                    }
                    dw.Flush(); fw.Flush();
                    yield return ++count;
                }
            }
            File.WriteAllText(Path.Combine(output, "audit.json"), "{\"protocol\":\"" + cfg.protocol + "\",\"conditions\":" + conditions + ",\"decisions\":" + decisions + ",\"violations\":" + violations + ",\"sourceSha256\":\"" + cfg.sourceSha256 + "\"}");
            if (violations > 0) throw new InvalidOperationException("Defense rule violations: " + violations);
            File.Delete(Path.Combine(output, "INCOMPLETE.txt"));
            File.WriteAllText(Path.Combine(output, "COMPLETE.txt"), "Defense run completed. Source SHA256: " + cfg.sourceSha256);
        }
    }
}
