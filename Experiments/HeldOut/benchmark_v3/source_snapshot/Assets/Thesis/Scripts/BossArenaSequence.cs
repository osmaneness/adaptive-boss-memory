using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ThesisBoss
{
    public partial class BossArena
    {
        public bool sequenceTargetingEnabled=true, sequenceDemoEnabled;
        public SequenceLearner Sequences {get;private set;}
        public int SequenceAttacks {get;private set;}
        public int SequenceAttackHits {get;private set;}
        public int SequenceOverrides {get;private set;}
        public int SequenceCycles {get;private set;}
        public string SequenceEventPath {get;private set;}
        public string SequenceAttackPath {get;private set;}
        StreamWriter sequenceEvents,sequenceAttacks;
        string sequenceMemoryPath;
        TextMeshProUGUI sequenceHUD;
        static bool? pendingSequences,pendingSequenceDemo;
        static int pendingSequenceStyle;
        int sequenceStyle,sequenceStage,movementMacro;
        float movementSampleTime,lastMovementAt;
        Vector2 movementSamplePosition;
        SequenceForecast selectedSequence;
        int baseSequenceAction;
        bool sequenceUsed;
        PlayerMacro demoFirstAttack;
        Vector2 demoDodgeDirection;
        static string MacroName(PlayerMacro e)
        {
            switch(e){case PlayerMacro.Approach:return "Yaklaş";case PlayerMacro.Retreat:return "Uzaklaş";case PlayerMacro.Melee:return "Yakın saldırı";case PlayerMacro.Projectile:return "Atış";case PlayerMacro.DodgeRight:return "Sağa kaçın";case PlayerMacro.DodgeLeft:return "Sola kaçın";default:return "Diğer kaçınma";}
        }
        static string ContextName(string value)
        {
            if(string.IsNullOrEmpty(value))return "-";
            var tokens=value.Split('.');for(int i=0;i<tokens.Length;i++){int n;if(int.TryParse(tokens[i],out n))tokens[i]=MacroName((PlayerMacro)n);}
            return string.Join(" → ",tokens);
        }
        void InitializeSequences()
        {
            if(pendingSequences.HasValue){sequenceTargetingEnabled=pendingSequences.Value;pendingSequences=null;}
            if(pendingSequenceDemo.HasValue){sequenceDemoEnabled=pendingSequenceDemo.Value;pendingSequenceDemo=null;}
            sequenceStyle=pendingSequenceStyle;
            string dir=Path.Combine(Application.persistentDataPath,"ThesisBoss","SequencePatterns_v1");Directory.CreateDirectory(dir);
            sequenceMemoryPath=Path.Combine(dir,SafeId(playerId)+"_"+SafeId(defenseProfile)+".json");
            SequenceMemory archive=null;
            try{if(File.Exists(sequenceMemoryPath))archive=JsonUtility.FromJson<SequenceMemory>(File.ReadAllText(sequenceMemoryPath));}
            catch(Exception e){Debug.LogWarning("Örüntü belleği okunamadı: "+e.Message);}
            Sequences=new SequenceLearner(archive);
            string id=DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff")+"_"+Guid.NewGuid().ToString("N").Substring(0,6);
            SequenceEventPath=Path.Combine(dir,id+"_events.csv");SequenceAttackPath=Path.Combine(dir,id+"_attacks.csv");
            sequenceEvents=new StreamWriter(SequenceEventPath);sequenceAttacks=new StreamWriter(SequenceAttackPath);
            sequenceEvents.WriteLine("index,time,event,ready,prediction,context,confidence,support,last_time,last_index,correct");
            sequenceAttacks.WriteLine("event,time,decision,selection_time,base_action,action,used,prediction,context,confidence,support,last_time,last_index,origin_x,origin_y,target_x,target_y,player_x,player_y,dodge_end,hit");
            sequenceHUD=Label(title.transform.parent,"SequenceHUD",new Vector2(.03f,.16f),new Vector2(.40f,.41f),16,Color.white);
            help.fontSize=15;help.text+="\nF11: Örüntüye göre saldırı   F12: Kombo oyuncusu   P: Kombo tarzı";
            movementSamplePosition=player.position;movementSampleTime=clock;
        }
        bool HandleSequenceKeys(Keyboard kb)
        {
            if(kb==null)return false;
            if(kb.f11Key.wasPressedThisFrame)sequenceTargetingEnabled=!sequenceTargetingEnabled;
            if(kb.pKey.wasPressedThisFrame){sequenceStyle=(sequenceStyle+1)%4;pendingSequenceStyle=sequenceStyle;}
            if(kb.f12Key.wasPressedThisFrame)
            {pendingSequenceDemo=!sequenceDemoEnabled;pendingDemo=false;automaticDemo=false;Restart(mode);return true;}
            if(kb.f6Key.wasPressedThisFrame){sequenceDemoEnabled=false;pendingSequenceDemo=false;}
            return false;
        }
        void ObserveMacro(PlayerMacro e)
        {
            var before=Sequences.Observe(e,clock);
            sequenceEvents.WriteLine(string.Join(",",Sequences.Observations,F(clock),e,before.ready?1:0,before.ready?before.next.ToString():"none",before.context??"",F(before.confidence),before.support,F(before.lastTime),before.lastIndex,before.ready?(before.next==e?1:0):-1));sequenceEvents.Flush();
            movementSamplePosition=player.position;movementSampleTime=clock;
        }
        void SampleSequenceMovement()
        {
            if(clock-movementSampleTime<.2f || dodgePending || clock<dodgeEnd)return;
            Vector2 displacement=(Vector2)player.position-movementSamplePosition;
            Vector2 toward=((Vector2)boss.position-movementSamplePosition).normalized;
            float radial=Vector2.Dot(displacement,toward);
            int kind=radial>.16f?1:radial<-.16f?-1:0;
            if(kind!=0)
            {
                lastMovementAt=clock;
                if(kind!=movementMacro){movementMacro=kind;ObserveMacro(kind==1?PlayerMacro.Approach:PlayerMacro.Retreat);}
            }
            else if(clock-lastMovementAt>.35f)movementMacro=0;
            movementSampleTime=clock;movementSamplePosition=player.position;
        }
        void CompleteDodgeObservation()
        {
            if(action>=0 && observedDirection==0 && dodgeStartedAt>=selectionTime &&
                (!resolved || ObservationPolicy=="outcome-close-v1" && BossCombatRules.AcceptCompletedDodge(ObservationPolicy,dodgeStartedAt,clock,resolveTime,phaseEnd)))
            {observedDirection=BossCombatRules.CompletedDirection(dodgeStartPosition,player.position);observationTime=clock;}
            int dir=BossCombatRules.CompletedDirection(dodgeStartPosition,player.position);
            ObserveMacro(dir>0?PlayerMacro.DodgeRight:dir<0?PlayerMacro.DodgeLeft:PlayerMacro.DodgeOther);
            dodgePending=false;movementMacro=0;
        }
        int ApplySequenceTargeting(int original,bool[] allowed)
        {
            selectedSequence=Sequences.Predict(clock);baseSequenceAction=original;sequenceUsed=false;
            if(!sequenceTargetingEnabled || !selectedSequence.ready)return original;
            int proposed=selectedSequence.next==PlayerMacro.DodgeRight?0:selectedSequence.next==PlayerMacro.DodgeLeft?1:-1;
            if(proposed<0 || !allowed[proposed])return original;
            sequenceUsed=true;SequenceAttacks++;if(proposed!=original)SequenceOverrides++;
            return SequenceCombatRules.MapAttack(selectedSequence,sequenceTargetingEnabled,allowed,original);
        }
        void LogSequenceAttack(string stage)
        {
            if(stage=="outcome" && sequenceUsed && pendingHit)SequenceAttackHits++;
            sequenceAttacks.WriteLine(string.Join(",",stage,F(clock),Decisions+1,F(selectionTime),baseSequenceAction,action,sequenceUsed?1:0,selectedSequence.ready?selectedSequence.next.ToString():"none",selectedSequence.context??"",F(selectedSequence.confidence),selectedSequence.support,F(selectedSequence.lastTime),selectedSequence.lastIndex,F(lockedAttack.origin.x),F(lockedAttack.origin.y),F(lockedAttack.target.x),F(lockedAttack.target.y),F(player.position.x),F(player.position.y),F(dodgeEnd),stage=="outcome"?(pendingHit?1:0):-1));sequenceAttacks.Flush();
        }
        void CommitSequences()
        {
            if(Sequences==null || Sequences.Observations==0)return;
            try{File.WriteAllText(sequenceMemoryPath,JsonUtility.ToJson(Sequences.Commit(),true));}
            catch(Exception e){Debug.LogWarning("Örüntü belleği kaydedilemedi: "+e.Message);}
        }
        void UpdateSequenceHUD()
        {
            var f=Sequences.Predict(clock);
            sequenceHUD.text="<color=#62E6EB>HAREKET / SALDIRI ÖRÜNTÜSÜ</color>\n"+ContextName(Sequences.History)+"\n"+(f.ready?"Sonraki: "+MacroName(f.next)+"  %"+(100*f.confidence).ToString("F0")+"  (n="+f.support+")":"Yeterli tekrar / tutarlılık yok")+"\nÖrüntüyle hedefleme: "+(sequenceTargetingEnabled?"AÇIK":"KAPALI")+"\nYönlendirilmiş saldırı: "+SequenceAttacks+" | İsabet: "+SequenceAttackHits+"\nOlay: "+Sequences.Observations+" | Eski karşılaşma: "+Sequences.RecalledFights+(sequenceDemoEnabled?"\nKOMBO / CAN SABİT | P: "+new[]{"Sağ çıkış","Sol çıkış","Koşullu sağ/sol","Tarz değişimi"}[sequenceStyle]:"");
            sequenceHUD.text+="\nGerçek seçim değişikliği: "+SequenceOverrides;
        }
        void UpdateSequenceDemo()
        {
            Vector2 v=Vector2.zero;
            if(!nextEncounterRequested)
            {
                if(sequenceStage==0)
                {
                    Vector2 targetPosition=(Vector2)boss.position+Vector2.down*1.7f;
                    Vector2 delta=targetPosition-(Vector2)player.position;
                    if(delta.magnitude>.12f)v=delta.normalized*BossCombatRules.WalkSpeed;
                    else if(!defensePending && clock>=hitReady)
                    {
                        bool left=sequenceStyle==1 || sequenceStyle==2 && SequenceCycles%2==1 || sequenceStyle==3 && SequenceCycles>=8;
                        demoDodgeDirection=left?Vector2.left:Vector2.right;
                        demoFirstAttack=sequenceStyle==2 && left?PlayerMacro.Projectile:PlayerMacro.Melee;
                        BeginPlayerAttack(demoFirstAttack==PlayerMacro.Projectile?PlayerAttackKind.Projectile:PlayerAttackKind.Melee);sequenceStage=1;
                    }
                }
                else if(sequenceStage==1 && !defensePending && clock>=hitReady)
                {BeginPlayerAttack(PlayerAttackKind.Melee);sequenceStage=2;}
                else if(sequenceStage==2 && action>=0 && !resolved && clock>=selectionTime+.25f && clock>=dodgeReady)
                {
                    dodgeVector=demoDodgeDirection;dodgeStartPosition=player.position;dodgeStartedAt=clock;dodgePending=true;
                    dodgeEnd=clock+BossCombatRules.DodgeDuration;dodgeReady=clock+BossCombatRules.DodgeCooldown;sequenceStage=3;
                }
                else if(sequenceStage==3 && !dodgePending && (resolved || action<0))
                {SequenceCycles++;sequenceStage=0;}
            }
            bool dodging=clock<dodgeEnd;
            player.position=BossCombatRules.Move(player.position,dodging?dodgeVector*BossCombatRules.DodgeSpeed:v,Time.deltaTime,boss.position);
            player.GetComponent<SpriteRenderer>().color=dodging?Color.white:Cyan;
            if(dodgePending && clock>=dodgeEnd)CompleteDodgeObservation();
        }
        public void ConfigureSequenceTrial(bool target,int style)
        {
            sequenceDemoEnabled=true;automaticDemo=false;sequenceStyle=style;sequenceTargetingEnabled=target;
            adaptiveDefenseEnabled=false;rhythmPreparationEnabled=false;Sequences=new SequenceLearner();
            mode=BossMode.B0_Rules;Brain=new BossLearning(mode,new ProfileMemory(),windowSize,activeHmm);
        }
    }
}
