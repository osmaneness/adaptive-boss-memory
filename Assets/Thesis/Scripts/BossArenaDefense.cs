using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ThesisBoss
{
    public partial class BossArena
    {
        public bool adaptiveDefenseEnabled=true;
        public bool automaticDemo;
        public int demoPattern;
        public AdaptiveDefense Defense { get; private set; }
        public int DefenseDecisions {get;private set;}
        public int AvoidedAttacks {get;private set;}
        public int CounterHits {get;private set;}
        public string DefensePhase {get;private set;}="Gözlem bekleniyor";
        public float DamageTaken {get;private set;}
        public string DefenseLogPath {get;private set;}
        static bool? pendingAdaptive, pendingDemo;
        static int pendingPattern;
        static string pendingProfile;
        string defensePath, defenseProfile="main";
        StreamWriter defenseLog;
        TextMeshProUGUI defenseHUD;
        Transform attackWindup, counterWarning, bossCore;
        bool defensePending, windupPending, reacted, counterPending, counterHit, nextEncounterRequested;
        PlayerAttackKind playerAttackKind;
        DefenseAction defenseAction;
        int defenseContext;
        float playerImpact, reactionAt, defenseDoneAt, guardUntil, evadeUntil, evadeReady, counterReady, counterAt;
        float attackStarted, attackDamage, demoAttackAt;
        float demoAttackInterval=2.5f;
        Vector2 evadeDirection, counterTarget, playerAim;
        readonly string[] defenseNames={"Bekle / gözle","Fiziksel kaçınma","Blok","Karşı saldırı"};

        void InitializeDefense()
        {
            if(pendingAdaptive.HasValue) { adaptiveDefenseEnabled=pendingAdaptive.Value;pendingAdaptive=null; }
            if(pendingDemo.HasValue) { automaticDemo=pendingDemo.Value;pendingDemo=null; }
            demoPattern=pendingPattern;
            if(pendingProfile!=null) defenseProfile=pendingProfile;
            // New namespace/profile; never modifies the frozen experiment's memory files.
            string dir=Path.Combine(Application.persistentDataPath,"ThesisBoss","AdaptiveDefense_v2Rhythm");
            defensePath=Path.Combine(dir,SafeId(playerId)+"_"+SafeId(defenseProfile)+".json");
            DefenseMemory archive=null;
            try { if(File.Exists(defensePath)) archive=JsonUtility.FromJson<DefenseMemory>(File.ReadAllText(defensePath)); }
            catch(Exception e) {Debug.LogWarning("Savunma belleği okunamadı: "+e.Message);}
            Defense=new AdaptiveDefense(archive);
            attackWindup=Shape("PlayerAttackWindup",Vector2.zero,Vector2.one,Cyan,true,1);attackWindup.gameObject.SetActive(false);
            counterWarning=Shape("CounterWarning",Vector2.zero,Vector2.one,Gold,true,1);counterWarning.gameObject.SetActive(false);
            bossCore=transform.Find("BossCore");
            defenseHUD=Label(title.transform.parent,"AdaptiveDefenseHUD",new Vector2(.73f,.15f),new Vector2(.99f,.79f),16,Color.white);
            help.fontSize=16;
            help.text="WASD: Hareket   SPACE: Kaçınma   J / Sol tık: Yakın saldırı   K / Sağ tık: Atış\nF1-F4: Eski saldırı yöntemleri   F5: Savunma öğrenmesi   F6: Otomatik demo   F7: Oyuncu tarzı\nF8: Yeni boş profil   N: Tamamla ve sonraki karşılaşma   R: Kaydetmeden yeniden başlat";
            help.text+="   F9: Ritime göre önlem   F10: Demo ritmi";
            title.text="ÖĞRENEN BOSS  /  <color=#62E6EB>SAVUNMA LAB</color>";
            try
            {
                Directory.CreateDirectory(dir);
                DefenseLogPath=Path.Combine(dir,DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff")+"_"+Guid.NewGuid().ToString("N").Substring(0,6)+".csv");
                defenseLog=new StreamWriter(DefenseLogPath);
                defenseLog.WriteLine("decision,adaptive,demo,pattern,player,profile,attack_kind,context,defense,start,impact,damage,potential,avoided,counter_hit,melee_preference,mean_interval,timing_confidence,recalled_fights,rhythm_enabled,prepared");
            }
            catch(Exception e){Debug.LogWarning("Savunma kaydı açılamadı: "+e.Message);}
            InitializeRhythm();
        }
        bool HandleDefenseKeys(Keyboard kb)
        {
            if(kb==null)return false;
            if(kb.f9Key.wasPressedThisFrame){rhythmPreparationEnabled=!rhythmPreparationEnabled;LogRhythm(rhythmPreparationEnabled?"enabled":"disabled");}
            if(kb.f10Key.wasPressedThisFrame){demoCadence=(demoCadence+1)%3;}
            if(kb.f5Key.wasPressedThisFrame){PrepareDefenseRestart(!adaptiveDefenseEnabled,automaticDemo,demoPattern);return true;}
            if(kb.f6Key.wasPressedThisFrame){PrepareDefenseRestart(adaptiveDefenseEnabled,!automaticDemo,demoPattern);return true;}
            if(kb.f7Key.wasPressedThisFrame){demoPattern=(demoPattern+1)%3;pendingPattern=demoPattern;return false;}
            if(kb.f8Key.wasPressedThisFrame)
            {
                pendingProfile="fresh_"+Guid.NewGuid().ToString("N").Substring(0,8);
                PrepareDefenseRestart(adaptiveDefenseEnabled,automaticDemo,demoPattern);return true;
            }
            if(kb.nKey.wasPressedThisFrame) nextEncounterRequested=true;
            if(nextEncounterRequested && (!defensePending || ended))
            {
                CommitDefense(); CommitSequences(); PrepareDefenseRestart(adaptiveDefenseEnabled,automaticDemo,demoPattern);return true;
            }
            return false;
        }
        void PrepareDefenseRestart(bool adaptive,bool demo,int pattern)
        {
            pendingAdaptive=adaptive;pendingDemo=demo;pendingPattern=pattern;
            Restart(mode);
        }
        void BeginPlayerAttack(PlayerAttackKind kind)
        {
            if(defensePending || playerShot.gameObject.activeSelf || clock<hitReady)return;
            hitReady=clock+.68f;
            ObserveMacro(kind==PlayerAttackKind.Melee?PlayerMacro.Melee:PlayerMacro.Projectile);
            ObserveAttackRhythm();
            playerAttackKind=kind;defenseContext=Defense.ObserveWindup(kind,clock);
            defensePending=true;windupPending=true;reacted=false;counterHit=false;attackDamage=0;
            attackStarted=clock;playerImpact=clock+(kind==PlayerAttackKind.Melee?.34f:.28f);
            playerAim=((Vector2)boss.position-(Vector2)player.position).normalized;
            reactionAt=clock+.16f;defenseDoneAt=playerImpact+.75f;
            attackWindup.gameObject.SetActive(true);
            attackWindup.position=player.position;
            attackWindup.localScale=Vector3.one*(kind==PlayerAttackKind.Melee?4.2f:.7f);
            attackWindup.GetComponent<SpriteRenderer>().color=new Color(.25f,.9f,.92f,.15f);
        }
        void UpdateDefense()
        {
            UpdateRhythmPreparation();
            if(defensePending && !reacted && clock>=reactionAt)
            {
                reacted=true;
                defenseAction=Defense.Select(defenseContext,adaptiveDefenseEnabled,clock>=evadeReady,clock>=counterReady && Vector2.Distance(player.position,boss.position)<3.6f);
                DefensePhase=defenseNames[(int)defenseAction];
                if(defenseAction==DefenseAction.Evade)
                {
                    Vector2 away=(Vector2)boss.position-(Vector2)player.position;
                    if(away.sqrMagnitude<.001f)away=Vector2.up;
                    evadeDirection=playerAttackKind==PlayerAttackKind.Melee?away.normalized:new Vector2(-away.y,away.x).normalized;
                    Vector2 candidate=(Vector2)boss.position+evadeDirection*1.9f;
                    if(Mathf.Abs(candidate.x)>6.8f || Mathf.Abs(candidate.y)>3.1f)evadeDirection=-evadeDirection;
                    evadeUntil=clock+.27f;evadeReady=clock+1.05f;
                }
                if(defenseAction==DefenseAction.Guard)guardUntil=clock+1.1f;
                if(defenseAction==DefenseAction.Counter)
                {
                    counterReady=clock+1.7f;counterAt=clock+.65f;counterPending=true;
                    counterTarget=player.position;counterWarning.position=counterTarget;counterWarning.localScale=Vector3.one*2.4f;
                    counterWarning.GetComponent<SpriteRenderer>().color=new Color(1,.7f,.3f,.28f);counterWarning.gameObject.SetActive(true);
                }
            }
            if(clock<evadeUntil)
            {
                Vector2 p=(Vector2)boss.position+evadeDirection*7*Time.deltaTime;
                boss.position=new Vector2(Mathf.Clamp(p.x,-6.9f,6.9f),Mathf.Clamp(p.y,-3.1f,3.1f));
            }
            else if(!defensePending && action<0)
                boss.position=Vector2.MoveTowards(boss.position,BossCombatRules.BossPosition,1.25f*Time.deltaTime);
            if(bossCore!=null)bossCore.position=boss.position;
            boss.GetComponent<SpriteRenderer>().color=clock<guardUntil?new Color(.4f,.65f,1):clock<evadeUntil?Color.white:Gold;
            if(windupPending && clock>=playerImpact)
            {
                windupPending=false;attackWindup.gameObject.SetActive(false);
                if(playerAttackKind==PlayerAttackKind.Melee)
                {if(Vector2.Distance(player.position,boss.position)<2.1f)ApplyPlayerDamage(7);}
                else
                {
                    playerShot.position=player.position;
                    shotVelocity=playerAim*11;
                    shotEnd=clock+1.8f;playerShot.gameObject.SetActive(true);
                    defenseDoneAt=shotEnd+.05f;
                }
            }
            if(counterPending && clock>=counterAt)
            {
                counterPending=false;counterWarning.gameObject.SetActive(false);
                counterHit=Vector2.Distance(player.position,counterTarget)<1.2f+BossCombatRules.PlayerRadius && clock>=dodgeEnd;
                if(counterHit){PlayerHealth=Mathf.Max(0,PlayerHealth-5);CounterHits++;}
            }
            if(defensePending && !windupPending && !playerShot.gameObject.activeSelf && !counterPending && clock>=defenseDoneAt)
                FinishDefense();
        }
        void ApplyPlayerDamage(float raw)
        {
            float damage=raw*(clock<guardUntil?.3f:1);
            BossHealth=Mathf.Max(0,BossHealth-damage);attackDamage+=damage;DamageTaken+=damage;
        }
        void FinishDefense()
        {
            double potential=playerAttackKind==PlayerAttackKind.Melee?7:4;
            // Don't credit pre-windup movement to the later reactive bandit action.
            if(adaptiveDefenseEnabled && !preparedForAttack)Defense.Complete(defenseContext,defenseAction,attackDamage,potential,counterHit);
            DefenseDecisions++;if(attackDamage==0)AvoidedAttacks++;
            if(defenseLog!=null)
            {
                defenseLog.WriteLine(string.Join(",",DefenseDecisions,adaptiveDefenseEnabled?1:0,automaticDemo?1:0,demoPattern,SafeId(playerId),SafeId(defenseProfile),playerAttackKind,defenseContext,defenseAction,F(attackStarted),F(playerImpact),F(attackDamage),potential,attackDamage==0?1:0,counterHit?1:0,F(Defense.MeleePreference),F(Defense.MeanInterval),F(Defense.TimingConfidence),Defense.RecalledFights,rhythmPreparationEnabled?1:0,preparedForAttack?1:0));defenseLog.Flush();
            }
            defensePending=false;
        }
        void CommitDefense()
        {
            // Only completed outcomes are in Defense; an unfinished last attack is excluded.
            if(!adaptiveDefenseEnabled || Defense.Observations==0)return;
            try{File.WriteAllText(defensePath,JsonUtility.ToJson(Defense.Commit(),true));}
            catch(Exception e){Debug.LogWarning("Savunma belleği kaydedilemedi: "+e.Message);}
        }
        void UpdateDemoPlayer()
        {
            if(nextEncounterRequested)return;
            bool melee=demoPattern==0 || demoPattern==2 && ((int)(clock/9)%2==0);
            Vector2 away=(Vector2)player.position-(Vector2)boss.position;
            if(away.sqrMagnitude<.001f)away=Vector2.down;
            Vector2 desired=(Vector2)boss.position+away.normalized*(melee?1.7f:4.8f);
            Vector2 velocity=(desired-(Vector2)player.position);
            if(!defensePending && velocity.magnitude>.05f)
                player.position=BossCombatRules.Move(player.position,velocity.normalized*BossCombatRules.WalkSpeed,Time.deltaTime,boss.position);
            if(clock>=demoAttackAt && !defensePending)
            {BeginPlayerAttack(melee?PlayerAttackKind.Melee:PlayerAttackKind.Projectile);demoAttackAt=clock+NextDemoInterval();}
        }
        public void ConfigureDefenseTrial(bool adaptive,int pattern,float interval=2.5f)
        {
            adaptiveDefenseEnabled=adaptive;automaticDemo=true;demoPattern=pattern;
            Defense=new AdaptiveDefense();demoAttackInterval=Mathf.Max(2.5f,interval);
            rhythmPreparationEnabled=false;
            sequenceTargetingEnabled=false;
        }
        void UpdateDefenseHUD()
        {
            string style=Defense.MeleePreference>.65?"Yakın saldırı ağırlıklı":Defense.MeleePreference<.35?"Uzak saldırı ağırlıklı":"Karışık / henüz belirsiz";
            defenseHUD.text="<color=#62E6EB>ÖĞRENİLEN OYUNCU PROFİLİ</color>\n"+style+"\nYakın %"+(Defense.MeleePreference*100).ToString("F0")+" / Uzak %"+((1-Defense.MeleePreference)*100).ToString("F0")+"\nSaldırı aralığı: "+Defense.MeanInterval.ToString("F2")+" sn\nRitim tutarlılığı: %"+(Defense.TimingConfidence*100).ToString("F0")+"\nAynı tür tekrar: "+Defense.Repetition+"\n\n<color=#FFBE68>BOSSUN TEPKİSİ</color>\n"+DefensePhase+"\nÖğrenme: "+(adaptiveDefenseEnabled?"AÇIK":"KAPALI - SABİT")+"\nTamamlanan saldırı: "+DefenseDecisions+"\nHasarsız sonuç: "+AvoidedAttacks+"\nAlınan hasar: "+DamageTaken.ToString("F1")+"\nKarşı saldırı isabeti: "+CounterHits+"\nEski karşılaşma: "+Defense.RecalledFights+"\n\n"+(sequenceDemoEnabled?"KOMBO OYUNCUSU / CAN SABİT":automaticDemo?"OTOMATİK DEMO / CAN SABİT\nTarz: "+(demoPattern==0?"Yakın":demoPattern==1?"Uzak":"Değişken") : "MANUEL OYUN");
            defenseHUD.text+="\n\n<color=#62E6EB>RİTME GÖRE ÖNLEM: "+(rhythmPreparationEnabled?"AÇIK":"KAPALI")+"</color>\n"+(Rhythm.Ready?"Öğrenilen aralık: "+Rhythm.MeanInterval.ToString("F2")+" sn":"Ritim belirsiz / gözlem "+Rhythm.IntervalCount+"/5")+"\nÖnlem: "+Preparations+" | Zamanında: "+Rhythm.Correct+" | Boşa: "+Rhythm.Missed+"\nDemo ritmi: "+(demoCadence==0?"Düzenli":demoCadence==1?"Değişen":"Düzensiz");
        }
    }
}
