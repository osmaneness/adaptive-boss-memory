using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ThesisBoss
{
    // Thesis demo: the boss evaluated in combined_v1. Attack = B3 (HMM + style memory) or B2; defense = D4 (player
    // memory) or D2. Same rules as the fixed-step studies (BossCombatRules, DefenseRules). The older BossArena scene
    // with rhythm/sequence layers is unchanged.
    public class ThesisDemo : MonoBehaviour
    {
        public TextAsset hmmJson;
        const int Rounds = 48, Early = 12;
        const float Step = 1f / 60;

        // Session settings
        bool memoryOn = true, botOn = true;
        int styleMode = 2; // 0 = A, 1 = B, 2 = automatic A→B→A
        float speed = 1; bool paused; float accumulator;
        static readonly float[] Speeds = { .5f, 1, 3, 6 };
        string profile = "demo";
        HmmParameters hmm;
        ProfileMemory attackArchive;
        ProfileDefenseMemory defenseArchive;
        readonly List<string> history = new List<string>();
        int encounter, seed;
        StreamWriter log;
        // -tezDemoSmoke: bot plays A→B→A at full speed, logs a summary and quits (build check). -tezDemoShot <path>: screenshot.
        bool smoke, pace; string shotPath; float shotAt = -1, paceStart = -1, paceClock;

        // Encounter state
        BossLearning attack;
        ProfileDefenseLearner defense;
        int decisions, hits, earlyHits, defenses;
        double rewardSum, earlyReward;
        bool encounterDone; float restartAt;
        float clock;
        int Style => styleMode == 2 ? (encounter % 3 == 1 ? 1 : 0) : styleMode;

        // World
        Transform player, boss, warning, marker, shot, windup, counterMark;
        Sprite disc, square;
        TextMeshProUGUI title, attackPanel, defensePanel, historyPanel, help, banner;

        // Boss attack
        int action = -1; bool resolved; float selectedAt, impactAt, closeAt, finishAt, nextAttackAt = 1.5f;
        BossAttack locked; bool pendingHit; int observedDirection; double priorRight;
        readonly float[] cooldowns = new float[5];
        readonly string[] attackNames = { "Sağ kesiş", "Sol kesiş", "Alan darbesi", "Doğrusal atış", "Konum darbesi" };

        // Player movement / dodge
        Vector2 facing = Vector2.up, dodgeVector, dodgeOrigin, anchor = new Vector2(0, -2.5f);
        float dodgeEnd = -1, dodgeReady, dodgeStartedAt = -1; bool dodgePending;
        PlayerResponse botResponse; bool botDodgeDone;

        // Player attack / boss defense
        bool pAttack, pMelee, reacted, meleeDone, shotActive, shotDone, counterPending, counterHit;
        float pStart, guardUntil, evadeUntil, evadeReady, counterReady, counterAt, pEnd;
        int dContext, lastKind = -1, streak, behavior; DefenseAction dAction = DefenseAction.Hold;
        Vector2 evadeDir, aim, shotPos, counterTarget, pStartPos; float dist10 = -1, dist40 = -1, dist90 = -1;
        double damage; string lastDefense = "—";
        // Bot attack turn
        bool botApproach; Vector2 approachPoint; bool botNextMelee;

        static readonly Color Cyan = new Color(.25f, .9f, .92f), Gold = new Color(1, .7f, .3f);

        void Start()
        {
            Application.targetFrameRate = 60; Application.runInBackground = true; QualitySettings.vSyncCount = 0;
            hmm = hmmJson != null ? JsonUtility.FromJson<HmmParameters>(hmmJson.text) : null;
            hmm?.Validate();
            seed = Environment.TickCount & 0xffff;
            disc = MakeSprite(true); square = MakeSprite(false);
            var args = Environment.GetCommandLineArgs();
            smoke = args.Contains("-tezDemoSmoke");
            if (args.Contains("-tezDemoNoMemory")) memoryOn = false;
            pace = args.Contains("-tezDemoPace"); // pacing check: 10 s real time at 1x, logs game seconds
            int si = Array.IndexOf(args, "-tezDemoShot"); if (si >= 0 && si + 1 < args.Length) { shotPath = args[si + 1]; speed = 6; }
            if (smoke || shotPath != null) profile = "smoke_" + DateTime.Now.ToString("HHmmss");
            BuildWorld(); BuildHud(); LoadProfile(); NewEncounter();
        }

        string Dir => Path.Combine(Application.persistentDataPath, "ThesisBoss", "TezDemo");
        void LoadProfile()
        {
            attackArchive = Read<ProfileMemory>(Path.Combine(Dir, profile + "_attack.json")) ?? new ProfileMemory();
            if (!attackArchive.Valid) attackArchive = new ProfileMemory();
            defenseArchive = Read<ProfileDefenseMemory>(Path.Combine(Dir, profile + "_defense.json")) ?? new ProfileDefenseMemory();
            if (defenseArchive.counts == null || defenseArchive.counts.Length != 32) defenseArchive = new ProfileDefenseMemory();
            encounter = attackArchive.fights; history.Clear();
        }
        static T Read<T>(string path) where T : class
        {
            try { return File.Exists(path) ? JsonUtility.FromJson<T>(File.ReadAllText(path)) : null; }
            catch (Exception e) { Debug.LogWarning("Demo belleği okunamadı: " + e.Message); return null; }
        }
        void SaveProfile()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllText(Path.Combine(Dir, profile + "_attack.json"), JsonUtility.ToJson(attackArchive, true));
                File.WriteAllText(Path.Combine(Dir, profile + "_defense.json"), JsonUtility.ToJson(defenseArchive, true));
            }
            catch (Exception e) { Debug.LogWarning("Demo belleği kaydedilemedi: " + e.Message); }
        }

        void NewEncounter()
        {
            if (encounterDone) encounter++; // a finished encounter advances the count; resets (M, B, R…) do not
            attack = new BossLearning(memoryOn ? BossMode.B3_HMM_Memory : BossMode.B2_HMM, attackArchive, 15, hmm);
            defense = new ProfileDefenseLearner(memoryOn ? DefenseMode.D4_PlayerMemory : DefenseMode.D2_HMM, defenseArchive);
            decisions = hits = earlyHits = defenses = 0; rewardSum = earlyReward = 0; encounterDone = false;
            action = -1; nextAttackAt = clock + 1.5f; Array.Clear(cooldowns, 0, 5);
            pAttack = false; botApproach = false; lastKind = -1; streak = 0; lastDefense = "—";
            player.position = anchor = new Vector2(0, -2.5f); boss.position = BossCombatRules.BossPosition;
            warning.gameObject.SetActive(false); marker.gameObject.SetActive(false); shot.gameObject.SetActive(false);
            windup.gameObject.SetActive(false); counterMark.gameObject.SetActive(false); banner.gameObject.SetActive(false);
            try
            {
                log?.Dispose(); Directory.CreateDirectory(Path.Combine(Dir, "logs"));
                log = new StreamWriter(Path.Combine(Dir, "logs", DateTime.UtcNow.ToString("yyyyMMdd_HHmmss") + "_" + profile + "_E" + (encounter + 1) + ".csv"));
                log.WriteLine("layer,index,style,memory,bot,action,outcome,prior_a,posterior_a,memory_weight,cue");
            }
            catch (Exception e) { Debug.LogWarning("Demo kaydı açılamadı: " + e.Message); log = null; }
        }
        void EndEncounter()
        {
            encounterDone = true; restartAt = clock + 4;
            if (memoryOn) { attack.Commit(); defense.Commit(); SaveProfile(); }
            string line = "K" + (encounter + 1) + "  " + (Style == 0 ? "A" : "B") + (botOn ? " bot" : " insan") + "  bellek " + (memoryOn ? "AÇIK " : "KAPALI") +
                "  ilk 12 → saldırı %" + (100.0 * earlyHits / Early).ToString("F0") + ", savunma " + (earlyReward / Math.Max(1, Math.Min(Early, defenses))).ToString("0.00");
            history.Add(line); if (history.Count > 6) history.RemoveAt(0);
            if (smoke)
            {
                Debug.Log("TEZDEMO_ENCOUNTER " + line + " | defenses " + defenses + " recallW " + attack.LastMemoryWeight.ToString("0.0"));
                if (encounter + 1 >= 6) { Debug.Log("TEZDEMO_SMOKE_DONE"); Application.Quit(0); }
            }
            banner.text = "KARŞILAŞMA BİTTİ\n" + line + "\n<size=60%>" + (botOn ? "Sonraki karşılaşma birazdan…" : "Enter · sonraki karşılaşma") + "</size>";
            banner.gameObject.SetActive(true);
            log?.Flush();
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.mKey.wasPressedThisFrame) { memoryOn = !memoryOn; NewEncounter(); }
                if (kb.bKey.wasPressedThisFrame) { botOn = !botOn; NewEncounter(); }
                if (kb.digit1Key.wasPressedThisFrame) { styleMode = 0; NewEncounter(); }
                if (kb.digit2Key.wasPressedThisFrame) { styleMode = 1; NewEncounter(); }
                if (kb.digit3Key.wasPressedThisFrame) { styleMode = 2; NewEncounter(); }
                if (kb.hKey.wasPressedThisFrame) speed = Speeds[(Array.IndexOf(Speeds, speed) + 1) % Speeds.Length];
                if (kb.pKey.wasPressedThisFrame) paused = !paused;
                if (kb.yKey.wasPressedThisFrame) { profile = "yeni_" + DateTime.Now.ToString("HHmmss"); LoadProfile(); NewEncounter(); }
                if (kb.enterKey.wasPressedThisFrame && encounterDone) NewEncounter();
                if (kb.rKey.wasPressedThisFrame) NewEncounter();
            }
            bool dodgePress = kb != null && kb.spaceKey.wasPressedThisFrame;
            bool meleePress = kb != null && (kb.jKey.wasPressedThisFrame || Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
            bool shotPress = kb != null && (kb.kKey.wasPressedThisFrame || Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame);
            Vector2 move = Vector2.zero;
            if (kb != null)
                move = new Vector2((kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1 : 0) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1 : 0),
                    (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1 : 0) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1 : 0));
            // Real-time pacing at any refresh rate: simulate exactly elapsed time × speed in fixed 1/60 s steps
            // (the old per-frame minimum of one step ran 1x at 2.4x real time on a 144 Hz screen).
            int steps;
            if (smoke) steps = 60;
            else
            {
                accumulator = paused ? 0 : Mathf.Min(accumulator + Time.unscaledDeltaTime * speed, 30 * Step);
                steps = Mathf.FloorToInt(accumulator / Step + 1e-4f); accumulator -= steps * Step;
            }
            if (shotPath != null && shotAt < 0 && decisions >= 20 && encounter >= 1 && !encounterDone) { shotAt = Time.unscaledTime; ScreenCapture.CaptureScreenshot(shotPath); }
            if (shotAt > 0 && Time.unscaledTime > shotAt + 2) Application.Quit(0);
            for (int i = 0; i < steps; i++)
            {
                Tick(i == 0 && dodgePress, i == 0 && meleePress, i == 0 && shotPress, move);
            }
            Hud();
            if (pace)
            {
                if (paceStart < 0 && Time.realtimeSinceStartup > 2) { paceStart = Time.realtimeSinceStartup; paceClock = clock; }
                else if (paceStart > 0 && Time.realtimeSinceStartup - paceStart >= 10)
                { Debug.Log("TEZDEMO_PACE real " + (Time.realtimeSinceStartup - paceStart).ToString("0.00") + " s, game " + (clock - paceClock).ToString("0.00") + " s, fps " + (1f / Time.smoothDeltaTime).ToString("0")); Application.Quit(0); }
            }
        }

        void Tick(bool dodgePress, bool meleePress, bool shotPress, Vector2 move)
        {
            clock += Step;
            if (encounterDone) { if (botOn && clock >= restartAt) NewEncounter(); return; }
            // Player
            if (!botOn)
            {
                if (move.sqrMagnitude > 0) facing = move.normalized;
                if (dodgePress && clock >= dodgeReady) StartDodge(facing);
                if (meleePress) BeginPlayerAttack(true, BossCombatRules.BossPosition);
                if (shotPress)
                {
                    Vector2 target = BossCombatRules.BossPosition;
                    if (Mouse.current != null && Camera.main != null) target = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
                    BeginPlayerAttack(false, target);
                }
            }
            else BotTick();
            bool dodging = clock < dodgeEnd;
            Vector2 velocity = dodging ? dodgeVector * BossCombatRules.DodgeSpeed : botOn ? BotVelocity() : move.normalized * BossCombatRules.WalkSpeed;
            player.position = BossCombatRules.Move(player.position, velocity, Step, boss.position);
            if (dodgePending && clock >= dodgeEnd) FinishDodge();
            player.GetComponent<SpriteRenderer>().color = dodging ? Color.white : Cyan;

            BossAttackTick();
            DefenseTick();
            if (decisions >= Rounds && action < 0 && !pAttack && !botApproach) EndEncounter();
        }

        // ---------- Boss attack layer (B2/B3) ----------
        void BossAttackTick()
        {
            if (action < 0 && clock >= nextAttackAt && decisions < Rounds && !(botOn && (pAttack || botApproach)))
            {
                float distance = Vector2.Distance(player.position, BossCombatRules.BossPosition);
                var allowed = BossCombatRules.Allowed(clock, cooldowns, distance);
                action = attack.Select(allowed, distance);
                if (action < 0) { nextAttackAt = clock + .1f; return; }
                priorRight = attack.Filter.Right; selectedAt = clock; impactAt = clock + BossCombatRules.Telegraph;
                closeAt = impactAt + BossCombatRules.Outcome; finishAt = closeAt; resolved = false; observedDirection = 0;
                locked = BossCombatRules.Lock(action, BossCombatRules.BossPosition, player.position);
                ShowTelegraph();
                if (botOn)
                {
                    botResponse = SimulatedPlayerPolicy.Respond("Reference", "Stationary", Style, seed + encounter * 7919, encounter, decisions, Rounds, action);
                    botDodgeDone = false;
                    anchor = new Vector2((float)(BossExperiment.Noise(seed, encounter, decisions, 3) * 2 - 1) * 1.1f, -1.4f - (float)BossExperiment.Noise(seed, encounter, decisions, 4) * 1.3f);
                }
            }
            if (action >= 0 && !resolved && clock >= impactAt)
            {
                resolved = true;
                pendingHit = BossCombatRules.Overlaps(locked, player.position) && clock >= dodgeEnd;
                if (pendingHit) hits++;
                warning.GetComponent<SpriteRenderer>().color = pendingHit ? new Color(1, .3f, .2f, .8f) : new Color(.6f, .9f, 1, .5f);
            }
            if (action >= 0 && resolved && clock >= finishAt)
            {
                attack.Complete(action, pendingHit, observedDirection);
                decisions++; if (decisions <= Early && pendingHit) earlyHits++;
                log?.WriteLine(string.Join(",", "attack", decisions, Style, memoryOn ? 1 : 0, botOn ? 1 : 0, action, pendingHit ? 1 : 0, F(priorRight), F(attack.Filter.Right), F(attack.LastMemoryWeight), observedDirection));
                cooldowns[action] = clock + BossCombatRules.AttackCooldown;
                action = -1; warning.gameObject.SetActive(false); marker.gameObject.SetActive(false);
                nextAttackAt = clock + BossCombatRules.Recovery;
                if (botOn) PlanBotAttack();
            }
        }
        void ShowTelegraph()
        {
            warning.gameObject.SetActive(true); warning.rotation = Quaternion.identity;
            var sr = warning.GetComponent<SpriteRenderer>(); sr.color = new Color(1, .35f, .22f, .32f); sr.sprite = action == 3 ? square : disc;
            if (action == 2) { warning.position = locked.origin; warning.localScale = Vector3.one * 5.2f; }
            else if (action == 3)
            {
                warning.position = locked.origin + locked.axis * 5; warning.localScale = new Vector3(10, 1.1f, 1);
                warning.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(locked.axis.y, locked.axis.x) * Mathf.Rad2Deg);
            }
            else { warning.position = locked.target; warning.localScale = Vector3.one * (action == 4 ? 2.6f : 3); }
            marker.position = locked.target; marker.gameObject.SetActive(action != 2 && action != 3);
        }
        void StartDodge(Vector2 direction)
        {
            dodgeVector = direction.normalized; dodgeOrigin = player.position; dodgeStartedAt = clock; dodgePending = true;
            dodgeEnd = clock + BossCombatRules.DodgeDuration; dodgeReady = clock + BossCombatRules.DodgeCooldown;
        }
        void FinishDodge()
        {
            dodgePending = false;
            // outcome-close-v1: a dodge started after selection and completed by outcome close is evidence for this attack.
            if (action >= 0 && dodgeStartedAt >= selectedAt && BossCombatRules.AcceptCompletedDodge("outcome-close-v1", dodgeStartedAt, clock, impactAt, closeAt))
                observedDirection = BossCombatRules.CompletedDirection(dodgeOrigin, player.position);
        }

        // ---------- Bot player ----------
        void BotTick()
        {
            if (action >= 0 && !botDodgeDone && botResponse.dodge.sqrMagnitude > 0 && clock >= selectedAt + botResponse.latency)
            { botDodgeDone = true; StartDodge(botResponse.dodge); }
            if (botApproach && Vector2.Distance(player.position, approachPoint) < .08f)
            {
                botApproach = false;
                Vector2 b = BossCombatRules.BossPosition, p = player.position;
                Vector2 side = new Vector2(-(b - p).normalized.y, (b - p).normalized.x);
                Vector2 target = behavior == 0 ? b : behavior == 1 ? b + DefenseRules.EvadeDirection(false, b, p) * DefenseRules.LeadOffset
                    : b + side * (float)((BossExperiment.Noise(seed, encounter, decisions, 15) * 2 - 1) * .8);
                BeginPlayerAttack(botNextMelee, target);
            }
        }
        void PlanBotAttack()
        {
            int i = decisions;
            botNextMelee = BossExperiment.Noise(seed, encounter, i, 10) < .5;
            var spec = SimulatedPlayerPolicy.Describe("Reference");
            double c = BossExperiment.Noise(seed, encounter, i, 13);
            behavior = c < spec.preferred ? Style : c < spec.preferred + spec.opposite ? 1 - Style : -1;
            double angle = Mathf.Deg2Rad * (200 + 140 * BossExperiment.Noise(seed, encounter, i, 14));
            Vector2 p = BossCombatRules.BossPosition + new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle)) * (botNextMelee ? DefenseRules.MeleeDistance : DefenseRules.ShotDistance);
            approachPoint = new Vector2(Mathf.Clamp(p.x, -7.4f, 7.4f), Mathf.Clamp(p.y, -3.5f, 3.5f)); botApproach = true;
        }
        Vector2 BotVelocity()
        {
            Vector2 p = player.position, b = BossCombatRules.BossPosition;
            if (pAttack && pMelee)
            {
                float t = clock - pStart;
                if (behavior == 0 && t >= .10f && t < .40f && Vector2.Distance(p, b) > 1.05f) return (b - p).normalized * BossCombatRules.WalkSpeed;
                if (behavior == 1 && t >= .40f && t < .90f) return (p - b).normalized * BossCombatRules.WalkSpeed;
                return Vector2.zero;
            }
            if (pAttack) return Vector2.zero;
            Vector2 goal = botApproach ? approachPoint : action >= 0 && !resolved ? p : anchor;
            Vector2 d = goal - p;
            return d.magnitude < .05f ? Vector2.zero : Vector2.ClampMagnitude(d / Step, BossCombatRules.WalkSpeed);
        }

        // ---------- Player attack and boss defense layer (D2/D4) ----------
        void BeginPlayerAttack(bool melee, Vector2 target)
        {
            if (pAttack) return;
            int kind = melee ? 0 : 1; streak = lastKind == kind ? streak + 1 : 1; lastKind = kind;
            dContext = kind * 2 + (streak >= 3 ? 1 : 0);
            pAttack = true; pMelee = melee; pStart = clock; reacted = false; meleeDone = !melee; shotActive = false; shotDone = melee;
            counterPending = false; counterHit = false; damage = 0; dAction = DefenseAction.Hold;
            pStartPos = player.position; dist10 = dist40 = dist90 = -1;
            aim = (target - (Vector2)player.position).sqrMagnitude > .01f ? (target - (Vector2)player.position).normalized : Vector2.up;
            pEnd = melee ? 1.6f : DefenseRules.ShotLaunch + DefenseRules.ShotLife + .05f;
            windup.gameObject.SetActive(true); windup.position = player.position; windup.localScale = Vector3.one * (melee ? 4.2f : .7f);
        }
        void DefenseTick()
        {
            Vector2 b = boss.position;
            if (pAttack)
            {
                float t = clock - pStart;
                if (!reacted && t >= DefenseRules.React)
                {
                    reacted = true;
                    bool canEvade = clock >= evadeReady, canCounter = clock >= counterReady && Vector2.Distance(player.position, b) < DefenseRules.CounterRange;
                    dAction = defense.Select(dContext, canEvade, canCounter);
                    if (dAction == DefenseAction.Evade) { evadeDir = DefenseRules.EvadeDirection(pMelee, b, player.position); evadeUntil = clock + DefenseRules.EvadeTime; evadeReady = clock + DefenseRules.EvadeCooldown; }
                    if (dAction == DefenseAction.Guard) guardUntil = clock + DefenseRules.GuardTime;
                    if (dAction == DefenseAction.Counter)
                    {
                        counterPending = true; counterAt = clock + DefenseRules.CounterDelay; counterReady = clock + DefenseRules.CounterCooldown; counterTarget = player.position;
                        counterMark.position = counterTarget; counterMark.localScale = Vector3.one * 2.4f; counterMark.gameObject.SetActive(true);
                    }
                }
                float d = Vector2.Distance(player.position, BossCombatRules.BossPosition);
                if (dist10 < 0 && t >= .10f) dist10 = d; if (dist40 < 0 && t >= .40f) dist40 = d; if (dist90 < 0 && t >= .90f) dist90 = d;
                bool guard = clock < guardUntil;
                if (!meleeDone && t >= DefenseRules.MeleeImpact)
                {
                    meleeDone = true; windup.gameObject.SetActive(false);
                    if (Vector2.Distance(player.position, b) < DefenseRules.MeleeRange) damage += DefenseRules.MeleeDamage * (guard ? DefenseRules.GuardFactor : 1);
                }
                if (!pMelee && !shotActive && !shotDone && t >= DefenseRules.ShotLaunch)
                { shotActive = true; shotPos = player.position; shot.gameObject.SetActive(true); windup.gameObject.SetActive(false); }
                if (shotActive)
                {
                    shotPos += aim * DefenseRules.ShotSpeed * Step; shot.position = shotPos;
                    if (Vector2.Distance(shotPos, b) < DefenseRules.ShotRadius) { damage += DefenseRules.ShotDamage * (guard ? DefenseRules.GuardFactor : 1); shotActive = false; shotDone = true; }
                    else if (t >= DefenseRules.ShotLaunch + DefenseRules.ShotLife) { shotActive = false; shotDone = true; }
                    if (!shotActive) shot.gameObject.SetActive(false);
                }
                if (counterPending && clock >= counterAt)
                {
                    counterPending = false; counterMark.gameObject.SetActive(false);
                    counterHit = Vector2.Distance(player.position, counterTarget) < DefenseRules.CounterRadius + BossCombatRules.PlayerRadius && clock >= dodgeEnd;
                }
                if (t >= pEnd && meleeDone && shotDone && !counterPending) FinishPlayerAttack();
            }
            if (clock < evadeUntil) boss.position = DefenseRules.ClampBoss((Vector2)boss.position + evadeDir * DefenseRules.EvadeSpeed * Step);
            else boss.position = Vector2.MoveTowards(boss.position, BossCombatRules.BossPosition, 3f * Step);
            boss.GetComponent<SpriteRenderer>().color = clock < guardUntil ? new Color(.4f, .65f, 1) : clock < evadeUntil ? Color.white : Gold;
        }
        void FinishPlayerAttack()
        {
            pAttack = false;
            double potential = pMelee ? DefenseRules.MeleeDamage : DefenseRules.ShotDamage;
            double reward = Math.Max(0, Math.Min(1, 1 - damage / potential + (counterHit ? DefenseRules.CounterBonus : 0)));
            int cue;
            if (pMelee) cue = dist10 >= 0 && dist40 >= 0 && dist10 - dist40 > .5f ? 1 : dist40 >= 0 && dist90 >= 0 && dist90 - dist40 > .5f ? -1 : 0;
            else
            {
                Vector2 direct = (BossCombatRules.BossPosition - pStartPos).normalized;
                float offset = Mathf.Abs(direct.x * aim.y - direct.y * aim.x) * Vector2.Distance(pStartPos, BossCombatRules.BossPosition);
                cue = offset < .4f ? 1 : offset > 1f ? -1 : 0;
            }
            defense.Complete(dContext, dAction, reward, cue);
            defenses++; rewardSum += reward; if (defenses <= Early) earlyReward += reward;
            lastDefense = Name(dAction) + (damage == 0 ? " · hasarsız" : " · " + damage.ToString("0.0") + " hasar") + (counterHit ? " · karşı isabet" : "");
            log?.WriteLine(string.Join(",", "defense", defenses, Style, memoryOn ? 1 : 0, botOn ? 1 : 0, dAction, F(reward), "", "", F(defense.LastMemoryWeight), cue));
            windup.gameObject.SetActive(false);
        }
        static string Name(DefenseAction a) => a == DefenseAction.Hold ? "Bekle" : a == DefenseAction.Evade ? "Kaçın" : a == DefenseAction.Guard ? "Blok" : "Karşı saldırı";
        static string F(double v) => v.ToString("0.0000", CultureInfo.InvariantCulture);

        // ---------- Presentation ----------
        void Hud()
        {
            title.text = "ÖĞRENEN BOSS  ·  <color=#62E6EB>TEZ DEMOSU</color>\n<size=60%>Karşılaşma " + (encounter + 1) + "   ·   Oyuncu: " +
                (botOn ? "sentetik bot, tarz " + (Style == 0 ? "<b>A</b> (sağa kaçar, üstüne gelir)" : "<b>B</b> (sola kaçar, temkinli)") + (styleMode == 2 ? "  [A→B→A otomatik]" : "") : "insan (sen)") +
                "   ·   Bellek: " + (memoryOn ? "<color=#7CFC9A>AÇIK</color>" : "<color=#FF8A7A>KAPALI</color>") + "   ·   Hız " + speed.ToString("0.#", CultureInfo.InvariantCulture) + "x" + (paused ? "  <color=#FFBE68>DURAKLATILDI (P)</color>" : "") + "   ·   Profil: " + profile + "</size>";
            double right = attack.Filter.Right;
            attackPanel.text = "<color=#FFBE68>SALDIRI KATMANI</color>  <size=70%>(" + (memoryOn ? "HMM + tarza özgü bellek" : "HMM, belleksiz") + ")</size>\n" +
                "Tahmin: A (sağa) %" + (right * 100).ToString("F0") + "  /  B (sola) %" + ((1 - right) * 100).ToString("F0") + "\n" +
                "Karar " + decisions + "/" + Rounds + "   ·   İsabet " + hits + "\n" +
                "İlk 12 isabet: " + earlyHits + "/" + Math.Min(Early, decisions) + "\n" +
                "Bellek ağırlığı: " + attack.LastMemoryWeight.ToString("0.0") + (action >= 0 ? "\nŞu an: " + attackNames[action] : "");
            defensePanel.text = "<color=#62E6EB>SAVUNMA KATMANI</color>  <size=70%>(" + (memoryOn ? "oyuncuya özgü bellek" : "belleksiz") + ")</size>\n" +
                "Son savunma: " + lastDefense + "\n" +
                "Savunma " + defenses + "   ·   Ort. ödül " + (defenses == 0 ? "—" : (rewardSum / defenses).ToString("0.00")) + "\n" +
                "İlk 12 ödül: " + (defenses == 0 ? "—" : (earlyReward / Math.Min(Early, defenses)).ToString("0.00")) + "\n" +
                "Bellek ağırlığı: " + defense.LastMemoryWeight.ToString("0.0") + "   ·   Kayıtlı karşılaşma: " + attackArchive.fights;
            historyPanel.text = "<color=#9FB3C8>GEÇMİŞ KARŞILAŞMALAR</color>\n" + (history.Count == 0 ? "—" : string.Join("\n", history));
        }
        void BuildWorld()
        {
            var cam = Camera.main; cam.orthographic = true; cam.orthographicSize = 6.5f; cam.transform.position = new Vector3(3.2f, -.9f, -10); // arena left, panels in the right column cam.backgroundColor = new Color(.027f, .04f, .07f);
            Shape("Backdrop", new Vector2(3.2f, -.9f), new Vector2(60, 30), new Color(.027f, .04f, .07f), false, -20); // URP ignores camera colour
            Shape("Floor", Vector2.zero, new Vector2(16, 8), new Color(.055f, .085f, .125f), false, -10);
            for (int x = -8; x <= 8; x++) Shape("Grid", new Vector2(x, 0), new Vector2(.018f, 8), new Color(.09f, .14f, .19f), false, -9);
            for (int y = -4; y <= 4; y++) Shape("Grid", new Vector2(0, y), new Vector2(16, .018f), new Color(.09f, .14f, .19f), false, -9);
            foreach (var (n, p, s) in new[] { ("N", new Vector2(0, 4), new Vector2(16, .09f)), ("S", new Vector2(0, -4), new Vector2(16, .09f)), ("W", new Vector2(-8, 0), new Vector2(.09f, 8)), ("E", new Vector2(8, 0), new Vector2(.09f, 8)) })
                Shape(n, p, s, Cyan, false, -8);
            player = Shape("Player", anchor, Vector2.one * .7f, Cyan, true, 3);
            boss = Shape("Boss", BossCombatRules.BossPosition, Vector2.one * 1.5f, Gold, true, 2);
            warning = Shape("Telegraph", Vector2.zero, Vector2.one, Color.red, true, 0);
            marker = Shape("Target", Vector2.zero, Vector2.one * .15f, Color.white, false, 1);
            shot = Shape("Shot", Vector2.zero, Vector2.one * .18f, Cyan, true, 4);
            windup = Shape("Windup", Vector2.zero, Vector2.one, new Color(.25f, .9f, .92f, .15f), true, 1);
            counterMark = Shape("Counter", Vector2.zero, Vector2.one, new Color(1, .7f, .3f, .28f), true, 1);
        }
        Transform Shape(string name, Vector2 position, Vector2 size, Color color, bool circle, int order)
        {
            var go = new GameObject(name); go.transform.SetParent(transform); go.transform.position = position; go.transform.localScale = new Vector3(size.x, size.y, 1);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = circle ? disc : square; sr.color = color; sr.sortingOrder = order; return go.transform;
        }
        static Sprite MakeSprite(bool circle)
        {
            int n = circle ? 64 : 2; var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var c = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) c[y * n + x] = !circle || Vector2.Distance(new Vector2(x + .5f, y + .5f), Vector2.one * n * .5f) <= n * .5f ? Color.white : Color.clear;
            tex.SetPixels(c); tex.Apply(); return Sprite.Create(tex, new Rect(0, 0, n, n), Vector2.one * .5f, n);
        }
        void BuildHud()
        {
            var go = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler)); go.transform.SetParent(transform);
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1600, 900); scaler.matchWidthOrHeight = .5f;
            title = Label(go.transform, new Vector2(.02f, .88f), new Vector2(.98f, .99f), 28, Color.white);
            attackPanel = Label(go.transform, new Vector2(.715f, .62f), new Vector2(.995f, .87f), 17, Color.white);
            defensePanel = Label(go.transform, new Vector2(.715f, .37f), new Vector2(.995f, .60f), 17, Color.white);
            historyPanel = Label(go.transform, new Vector2(.715f, .11f), new Vector2(.995f, .35f), 14, new Color(.8f, .87f, .93f));
            help = Label(go.transform, new Vector2(.02f, .005f), new Vector2(.98f, .10f), 15, new Color(.7f, .8f, .88f));
            help.text = "B · bot / insan   1 · tarz A   2 · tarz B   3 · A→B→A otomatik   M · bellek aç/kapa   H · hız 0.5x/1x/3x/6x   P · duraklat   Y · yeni boş profil   R · karşılaşmayı yeniden başlat\n" +
                        "İnsan modunda: WASD hareket · SPACE kaçınma · J / sol tık yakın saldırı · K / sağ tık atış (fareye doğru) · Enter sonraki karşılaşma";
            banner = Label(go.transform, new Vector2(.02f, .44f), new Vector2(.70f, .64f), 28, Color.white); banner.alignment = TextAlignmentOptions.Center;
        }
        static TextMeshProUGUI Label(Transform parent, Vector2 min, Vector2 max, int size, Color color)
        {
            var go = new GameObject("Label", typeof(RectTransform)); go.transform.SetParent(parent, false);
            var r = go.GetComponent<RectTransform>(); r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero;
            var t = go.AddComponent<TextMeshProUGUI>(); t.fontSize = size; t.color = color; t.raycastTarget = false; t.font = TMP_Settings.defaultFontAsset; t.richText = true;
            return t;
        }
        void OnDestroy() { log?.Dispose(); }
    }
}
