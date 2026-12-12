using System;
using System.IO;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

namespace ThesisBoss
{
    public partial class BossArena : MonoBehaviour
    {
        public BossMode mode = BossMode.B3_HMM_Memory;
        public string playerId = "pilot-local";
        public int windowSize = 15;
        public TextAsset hmmParametersJson;
        HmmParameters activeHmm;
        string modelKey = "hand-set-pilot-v1";
        public const float Telegraph = BossCombatRules.Telegraph, Recovery = BossCombatRules.Recovery;
        public int Decisions { get; private set; }
        public int Hits { get; private set; }
        public float PlayerHealth { get; private set; } = 100;
        public float BossHealth { get; private set; } = 220;
        public string Phase { get; private set; } = "Hazır";
        public BossLearning Brain { get; private set; }
        public int TickCount { get; private set; }
        Transform player, boss, warning, marker, playerShot;
        TextMeshProUGUI title, status, profiles, help, result;
        Image playerBar, bossBar;
        Sprite disc, square;
        ProfileMemory memory;
        StreamWriter log;
        string memoryPath;
        float clock, phaseEnd, nextAttack = 1.5f, dodgeEnd, dodgeReady, hitReady, shotEnd;
        Vector2 facing = Vector2.up, dodgeVector, target, attackOrigin, attackAxis, shotVelocity;
        Vector2 dodgeStartPosition;
        float dodgeStartedAt;
        bool dodgePending;
        BossAttack lockedAttack;
        float shotReady;
        int action = -1, observedDirection;
        bool resolved, ended, committed;
        double priorRight, priorConfidence;
        float selectionMs, selectionTime, resolveTime;
        float observationTime=-1;
        string ObservationPolicy => activeHmm==null?"impact-v1":activeHmm.ObservationPolicy;
        readonly float[] cooldowns = new float[5];
        readonly string[] attacks = { "Sağ kesiş", "Sol kesiş", "Alan darbesi", "Doğrusal atış", "Konum darbesi" };
        static readonly Color Cyan = new Color(.25f,.9f,.92f), Gold = new Color(1,.7f,.3f);

        void Start()
        {
            Application.runInBackground = true;
            Application.targetFrameRate = 60;
            disc = MakeSprite(true); square = MakeSprite(false);
            if(hmmParametersJson != null)
            {
                activeHmm=JsonUtility.FromJson<HmmParameters>(hmmParametersJson.text);
                if(activeHmm==null) throw new InvalidOperationException("HMM model JSON is empty");
                activeHmm.Validate();
                using(var sha=System.Security.Cryptography.SHA256.Create())
                    modelKey="hmm-"+BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(hmmParametersJson.text))).Replace("-","").Substring(0,12).ToLowerInvariant();
            }
            // Different fitted models must never silently share reward-profile archives.
            string suffix=activeHmm==null?"":"_"+modelKey;
            memoryPath = Path.Combine(Application.persistentDataPath, "ThesisBoss", SafeId(playerId) + suffix + ".json");
            memory = LoadMemory(memoryPath);
            Brain = new BossLearning(mode, memory, windowSize,activeHmm);
            BuildWorld(); BuildHUD(); OpenLog(); InitializeDefense(); InitializeSequences();
        }
        public static string SafeId(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "pilot-local";
            return System.Text.RegularExpressions.Regex.Replace(value, "[^a-zA-Z0-9_-]", "_");
        }
        static ProfileMemory LoadMemory(string path)
        {
            try { if (File.Exists(path)) { var m = JsonUtility.FromJson<ProfileMemory>(File.ReadAllText(path)); if (m != null && m.Valid) return m; } }
            catch (Exception e) { Debug.LogWarning("Profil okunamadı: " + e.Message); }
            return new ProfileMemory();
        }
        void OpenLog()
        {
            try
            {
                string dir = Path.Combine(Application.persistentDataPath, "ThesisBoss", "Runs"); Directory.CreateDirectory(dir);
                string id = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff") + "_" + Guid.NewGuid().ToString("N").Substring(0,6);
                log = new StreamWriter(Path.Combine(dir, id + "_" + mode + ".csv"));
                log.WriteLine("decision,mode,player,select_time,resolve_time,attack,prior_right,prior_confidence,posterior_right,dodge_direction,hit,decision_ms,memory_weight,telegraph,window,hmm_model,observation_policy,observation_time,learning_update_time");
                Debug.Log("Tez telemetri: " + dir);
            }
            catch (Exception e) { Debug.LogWarning("Telemetri açılamadı: " + e.Message); }
        }
        void Update()
        {
            TickCount++; clock += Time.deltaTime;
            var kb = Keyboard.current;
            if(HandleSequenceKeys(kb))return;
            if (HandleDefenseKeys(kb)) return;
            if (kb != null)
            {
                if (kb.rKey.wasPressedThisFrame) { Restart(mode); return; }
                if (kb.f1Key.wasPressedThisFrame) { Restart(BossMode.B0_Rules); return; }
                if (kb.f2Key.wasPressedThisFrame) { Restart(BossMode.B1_SWUCB); return; }
                if (kb.f3Key.wasPressedThisFrame) { Restart(BossMode.B2_HMM); return; }
                if (kb.f4Key.wasPressedThisFrame) { Restart(BossMode.B3_HMM_Memory); return; }
            }
            if (!ended)
            {
                if(sequenceDemoEnabled)UpdateSequenceDemo();else if (automaticDemo) UpdateDemoPlayer(); else MovePlayer(kb);
                SampleSequenceMovement();
                if (kb != null && (kb.jKey.wasPressedThisFrame || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame))) Melee();
                if (kb != null && (kb.kKey.wasPressedThisFrame || (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame))) Shoot();
                UpdateDefense();
                UpdateShot();
                if (action < 0 && clock >= nextAttack) BeginAttack();
                if (action >= 0 && !resolved && clock >= phaseEnd) ResolveAttack();
                if (action >= 0 && resolved && clock >= phaseEnd) FinishAttack();
                if (automaticDemo || sequenceDemoEnabled) { PlayerHealth=100; BossHealth=220; }
                if (PlayerHealth <= 0 || BossHealth <= 0 || !automaticDemo && !sequenceDemoEnabled && Decisions >= 48) EndFight();
            }
            UpdateHUD(); UpdateDefenseHUD(); UpdateSequenceHUD();
        }
        void MovePlayer(Keyboard kb)
        {
            if (kb == null) return;
            Vector2 v = new Vector2((kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1 : 0) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1 : 0),
                (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1 : 0) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1 : 0));
            if (v.sqrMagnitude > 0) facing = v.normalized;
            if (kb.spaceKey.wasPressedThisFrame && clock >= dodgeReady)
            {
                dodgeVector = facing; dodgeStartPosition = player.position; dodgeStartedAt = clock; dodgePending = true;
                dodgeEnd = clock + BossCombatRules.DodgeDuration; dodgeReady = clock + BossCombatRules.DodgeCooldown;
            }
            Vector2 pos = player.position;
            bool dodging = clock < dodgeEnd;
            pos = BossCombatRules.Move(pos, dodging ? dodgeVector * BossCombatRules.DodgeSpeed : v.normalized * BossCombatRules.WalkSpeed, Time.deltaTime, boss.position);
            player.position = pos;
            player.GetComponent<SpriteRenderer>().color = dodging ? Color.white : Cyan;
            if (dodgePending && clock >= dodgeEnd)
            {
                CompleteDodgeObservation();
            }
        }
        void Melee()
        {
            BeginPlayerAttack(PlayerAttackKind.Melee);
        }
        void Shoot()
        {
            BeginPlayerAttack(PlayerAttackKind.Projectile);
        }
        void UpdateShot()
        {
            if (!playerShot.gameObject.activeSelf) return;
            playerShot.position += (Vector3)(shotVelocity * Time.deltaTime);
            if (Vector2.Distance(playerShot.position,boss.position) < .9f)
            { ApplyPlayerDamage(4); playerShot.gameObject.SetActive(false); }
            else if (clock >= shotEnd) playerShot.gameObject.SetActive(false);
        }
        void BeginAttack()
        {
            float distance = Vector2.Distance(player.position,boss.position);
            bool[] allowed = BossCombatRules.Allowed(clock,cooldowns,distance);
            var timer = System.Diagnostics.Stopwatch.StartNew();
            action = Brain.Select(allowed,distance); timer.Stop(); selectionMs = (float)timer.Elapsed.TotalMilliseconds;
            if (action < 0) { nextAttack = clock + .1f; return; }
            action=ApplySequenceTargeting(action,allowed);
            priorRight = Brain.Filter.Right; priorConfidence = Brain.Filter.Confidence;
            selectionTime = clock; observedDirection = 0; observationTime=-1; resolved = false;
            lockedAttack = BossCombatRules.Lock(action,boss.position,player.position);
            attackOrigin = lockedAttack.origin; target = lockedAttack.target; attackAxis = lockedAttack.axis;
            LogSequenceAttack("selected");
            warning.gameObject.SetActive(true); warning.rotation = Quaternion.identity;
            var sr = warning.GetComponent<SpriteRenderer>(); sr.color = new Color(1,.35f,.22f,.32f);
            sr.sprite = action == 3 ? square : disc;
            if (action == 2) { warning.position = attackOrigin; warning.localScale = Vector3.one * 5.2f; }
            else if (action == 3)
            {
                warning.position = attackOrigin + attackAxis * 5;
                warning.localScale = new Vector3(10,1.1f,1);
                warning.rotation = Quaternion.Euler(0,0,Mathf.Atan2(attackAxis.y,attackAxis.x) * Mathf.Rad2Deg);
            }
            else { warning.position = target; warning.localScale = Vector3.one * (action == 4 ? 2.6f : 3); }
            phaseEnd = clock + Telegraph; Phase = "UYARI · " + attacks[action];
            marker.position = target; marker.gameObject.SetActive(action != 2 && action != 3);
        }
        void ResolveAttack()
        {
            resolved = true; resolveTime = clock;
            bool overlap = BossCombatRules.Overlaps(lockedAttack,player.position);
            bool hit = overlap && clock >= dodgeEnd;
            if (hit) { PlayerHealth = Mathf.Max(0,PlayerHealth - 9); Hits++; }
            // Reward/filter update deferred until the full outcome window has closed.
            pendingHit = hit;
            LogSequenceAttack("outcome");
            warning.GetComponent<SpriteRenderer>().color = new Color(1,.45f,.2f,.7f);
            Phase = hit ? "İSABET" : "KAÇINILDI";
            phaseEnd = clock + BossCombatRules.Outcome;
        }
        bool pendingHit;
        void FinishAttack()
        {
            Brain.Complete(action,pendingHit,observedDirection); Decisions++;
            if (log != null)
            {
                log.WriteLine(string.Join(",", Decisions, mode, SafeId(playerId), F(selectionTime),F(resolveTime),action,F(priorRight),F(priorConfidence),F(Brain.Filter.Right),observedDirection,pendingHit ? 1 : 0,F(selectionMs),F(Brain.LastMemoryWeight),F(Telegraph),windowSize,modelKey,ObservationPolicy,F(observationTime),F(clock))); log.Flush();
            }
            cooldowns[action] = clock + BossCombatRules.AttackCooldown;
            action = -1; warning.gameObject.SetActive(false); marker.gameObject.SetActive(false);
            nextAttack = clock + Recovery; Phase = "Toparlanma";
        }
        static string F(double value) => value.ToString("0.00000",CultureInfo.InvariantCulture);
        void EndFight()
        {
            // If lethal damage ends a fight during recovery, finalize that completed outcome once.
            if (action >= 0 && resolved) FinishAttack();
            ended = true; Commit(); warning.gameObject.SetActive(false); marker.gameObject.SetActive(false);
            CommitDefense();
            CommitSequences();
            result.text = BossHealth <= 0 ? "BOSS YENİLDİ" : PlayerHealth <= 0 ? "KARŞILAŞMA BİTTİ" : "48 KARAR TAMAMLANDI";
            result.text += "\nR · Yeni karşılaşma"; result.gameObject.SetActive(true);
        }
        void Commit()
        {
            if (committed) return; committed = true;
            if (mode != BossMode.B3_HMM_Memory) return;
            Brain.Commit();
            try { Directory.CreateDirectory(Path.GetDirectoryName(memoryPath)); string temp = memoryPath + ".tmp"; File.WriteAllText(temp,JsonUtility.ToJson(memory,true)); File.Copy(temp,memoryPath,true); File.Delete(temp); }
            catch (Exception e) { Debug.LogWarning("Profil kaydedilemedi: " + e.Message); }
        }
        void Restart(BossMode next)
        {
            // Interrupted fights are excluded from persistent memory; switch is a new run.
            if (!pendingAdaptive.HasValue) pendingAdaptive=adaptiveDefenseEnabled;
            if (!pendingDemo.HasValue) pendingDemo=automaticDemo;
            pendingRhythm=rhythmPreparationEnabled;
            pendingSequences=sequenceTargetingEnabled;
            if(!pendingSequenceDemo.HasValue)pendingSequenceDemo=sequenceDemoEnabled;
            pendingSequenceStyle=sequenceStyle;
            pendingPattern=demoPattern;
            PendingMode = next;
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }
        public static BossMode? PendingMode;
        void Awake() { if (PendingMode.HasValue) { mode = PendingMode.Value; PendingMode = null; } }
        void OnDestroy() { log?.Dispose(); defenseLog?.Dispose(); rhythmLog?.Dispose(); sequenceEvents?.Dispose(); sequenceAttacks?.Dispose(); if (disc != null) { Destroy(disc.texture); Destroy(disc); } if (square != null) { Destroy(square.texture); Destroy(square); } }
        void BuildWorld()
        {
            var cam = Camera.main; cam.orthographic = true; cam.orthographicSize = 6; cam.transform.position = new Vector3(0,0,-10); cam.backgroundColor = new Color(.027f,.04f,.07f);
            Shape("ArenaFloor",Vector2.zero,new Vector2(16,8),new Color(.055f,.085f,.125f),false,-10);
            for (int x = -8; x <= 8; x++) Shape("Grid",new Vector2(x,0),new Vector2(.018f,8),new Color(.09f,.14f,.19f),false,-9);
            for (int y = -4; y <= 4; y++) Shape("Grid",new Vector2(0,y),new Vector2(16,.018f),new Color(.09f,.14f,.19f),false,-9);
            Shape("North",new Vector2(0,4),new Vector2(16,.09f),Cyan,false,-8);
            Shape("South",new Vector2(0,-4),new Vector2(16,.09f),Cyan,false,-8);
            Shape("West",new Vector2(-8,0),new Vector2(.09f,8),Cyan,false,-8);
            Shape("East",new Vector2(8,0),new Vector2(.09f,8),Cyan,false,-8);
            player = Shape("Player",new Vector2(0,-2.5f),Vector2.one * .7f,Cyan,true,3);
            boss = Shape("Boss",new Vector2(0,1),Vector2.one * 1.5f,Gold,true,2);
            Shape("BossCore",new Vector2(0,1),Vector2.one * .55f,new Color(.18f,.12f,.1f),false,3);
            warning = Shape("AttackTelegraph",Vector2.zero,Vector2.one,Color.red,true,0); warning.gameObject.SetActive(false);
            marker = Shape("LockedTarget",Vector2.zero,Vector2.one * .15f,Color.white,false,1); marker.gameObject.SetActive(false);
            playerShot = Shape("PlayerProjectile",Vector2.zero,Vector2.one * .18f,Cyan,true,4); playerShot.gameObject.SetActive(false);
        }
        Transform Shape(string name,Vector2 position,Vector2 size,Color color,bool circle,int order)
        {
            var go = new GameObject(name); go.transform.SetParent(transform); go.transform.position = position; go.transform.localScale = new Vector3(size.x,size.y,1);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = circle ? disc : square; sr.color = color; sr.sortingOrder = order; return go.transform;
        }
        static Sprite MakeSprite(bool circle)
        {
            int n = circle ? 64 : 2; var texture = new Texture2D(n,n,TextureFormat.RGBA32,false); texture.filterMode = FilterMode.Bilinear;
            var colors = new Color[n*n]; for (int y=0;y<n;y++) for(int x=0;x<n;x++) colors[y*n+x] = !circle || Vector2.Distance(new Vector2(x+.5f,y+.5f),Vector2.one*n*.5f) <= n*.5f ? Color.white : Color.clear;
            texture.SetPixels(colors); texture.Apply(); return Sprite.Create(texture,new Rect(0,0,n,n),Vector2.one*.5f,n);
        }
        void BuildHUD()
        {
            var go = new GameObject("HUD",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster)); go.transform.SetParent(transform);
            var canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1600,900); scaler.matchWidthOrHeight = .5f;
            title = Label(go.transform,"Title",new Vector2(.03f,.91f),new Vector2(.7f,.99f),28,Color.white); title.text = "HMM / BOSS LAB     <color=#62E6EB>01</color>";
            status = Label(go.transform,"Status",new Vector2(.03f,.81f),new Vector2(.65f,.91f),18,Color.white);
            profiles = Label(go.transform,"Profile",new Vector2(.68f,.82f),new Vector2(.98f,.98f),18,Cyan);
            help = Label(go.transform,"Controls",new Vector2(.03f,.01f),new Vector2(.98f,.12f),18,new Color(.7f,.8f,.88f));
            help.text = "WASD / Oklar · Hareket     SPACE · Kaçınma     J / Sol tık · Yakın saldırı     K / Sağ tık · Atış\nF1 · Kural     F2 · SW-UCB     F3 · HMM     F4 · HMM + Bellek     R · Yeniden başlat";
            playerBar = Bar(go.transform,"PlayerHealth",new Vector2(.03f,.845f),new Vector2(.35f,.855f),Cyan);
            bossBar = Bar(go.transform,"BossHealth",new Vector2(.38f,.845f),new Vector2(.70f,.855f),Gold);
            result = Label(go.transform,"Result",new Vector2(.2f,.40f),new Vector2(.8f,.64f),35,Color.white); result.alignment = TextAlignmentOptions.Center; result.gameObject.SetActive(false);
        }
        TextMeshProUGUI Label(Transform parent,string name,Vector2 min,Vector2 max,int size,Color color)
        {
            var go = new GameObject(name,typeof(RectTransform)); go.transform.SetParent(parent,false);
            var rect = go.GetComponent<RectTransform>(); rect.anchorMin=min; rect.anchorMax=max; rect.offsetMin=rect.offsetMax=Vector2.zero;
            var text = go.AddComponent<TextMeshProUGUI>(); text.fontSize=size; text.color=color; text.raycastTarget=false;
            text.font = TMP_Settings.defaultFontAsset; return text;
        }
        Image Bar(Transform parent,string name,Vector2 min,Vector2 max,Color color)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image)); go.transform.SetParent(parent,false);
            var rect=go.GetComponent<RectTransform>(); rect.anchorMin=min; rect.anchorMax=max; rect.offsetMin=rect.offsetMax=Vector2.zero;
            var image=go.GetComponent<Image>(); image.color=color; image.raycastTarget=false; rect.pivot=new Vector2(0,.5f); return image;
        }
        void UpdateHUD()
        {
            status.text = mode + "   |   Karar " + Decisions + "/48   |   İsabet " + Hits + "\n" + Phase + "    ·    Can " + PlayerHealth + "    Boss " + BossHealth;
            profiles.text = "STRATEJİ TAHMİNİ · PİLOT\nSağ %" + (Brain.Filter.Right*100).ToString("F0") + "  /  Sol %" + ((1-Brain.Filter.Right)*100).ToString("F0") + "\nKayıtlı karşılaşma: " + memory.fights + "\nBellek ağırlığı: " + Brain.LastMemoryWeight.ToString("F1");
            playerBar.rectTransform.localScale = new Vector3(PlayerHealth/100,1,1); bossBar.rectTransform.localScale = new Vector3(BossHealth/220,1,1);
        }
    }
}
