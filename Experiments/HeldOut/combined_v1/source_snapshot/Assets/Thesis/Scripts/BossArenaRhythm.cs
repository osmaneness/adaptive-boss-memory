using System;
using System.IO;
using UnityEngine;

namespace ThesisBoss
{
    public partial class BossArena
    {
        public bool rhythmPreparationEnabled=true;
        public AttackRhythm Rhythm {get;private set;}
        public int Preparations {get;private set;}
        public string RhythmLogPath {get;private set;}
        StreamWriter rhythmLog;
        static bool? pendingRhythm;
        bool preparedForAttack;
        float lastPreparationAt=-10;
        int demoCadence, demoAttackIndex;
        void InitializeRhythm()
        {
            if(pendingRhythm.HasValue){rhythmPreparationEnabled=pendingRhythm.Value;pendingRhythm=null;}
            Rhythm=new AttackRhythm();
            string dir=Path.GetDirectoryName(DefenseLogPath);
            if(string.IsNullOrEmpty(dir))return;
            try
            {
                RhythmLogPath=Path.Combine(dir,Path.GetFileNameWithoutExtension(DefenseLogPath)+"_rhythm.csv");
                rhythmLog=new StreamWriter(RhythmLogPath);
                rhythmLog.WriteLine("event,time,last_observed,issued,expected,interval,variation,intervals,boss_x,boss_y,player_x,player_y");
            }
            catch(Exception e){Debug.LogWarning("Ritim kaydı açılamadı: "+e.Message);}
        }
        void LogRhythm(string name)
        {
            if(rhythmLog==null)return;
            var f=Rhythm.LastForecast;
            rhythmLog.WriteLine(string.Join(",",name,F(clock),F(f.lastObserved),F(f.issued),F(f.expected),F(f.interval),F(f.variation),f.intervals,F(boss.position.x),F(boss.position.y),F(player.position.x),F(player.position.y)));rhythmLog.Flush();
        }
        void ObserveAttackRhythm()
        {
            preparedForAttack=clock-lastPreparationAt<=.9f;
            var outcome=Rhythm.Observe(clock);
            if(outcome!=RhythmOutcome.None)LogRhythm(outcome==RhythmOutcome.OnTime?"on_time":"missed");
        }
        void UpdateRhythmPreparation()
        {
            if(Rhythm.Advance(clock)==RhythmOutcome.Missed)LogRhythm("expired");
            if(!rhythmPreparationEnabled || !adaptiveDefenseEnabled || defensePending || counterPending ||
                nextEncounterRequested || clock<evadeReady || clock<evadeUntil || Defense.MeleePreference<.65)return;
            Vector2 away=(Vector2)boss.position-(Vector2)player.position;
            if(away.magnitude>3.2f || away.magnitude<.1f)return;
            Vector2 desired=(Vector2)boss.position+away.normalized*1.6f;
            Vector2 clamped=new Vector2(Mathf.Clamp(desired.x,-6.9f,6.9f),Mathf.Clamp(desired.y,-3.1f,3.1f));
            if(Vector2.Distance(boss.position,clamped)<.4f)return;
            RhythmForecast forecast;
            if(!Rhythm.TryPrepare(clock,out forecast))return;
            evadeDirection=(clamped-(Vector2)boss.position).normalized;
            evadeUntil=clock+.24f;evadeReady=clock+1.05f;
            lastPreparationAt=clock;Preparations++;
            DefensePhase="Ritim tahmini: ÖNDEN MESAFE AÇ";
            LogRhythm("prepare");
        }
        float NextDemoInterval()
        {
            demoAttackIndex++;
            if(demoCadence==1 && demoAttackIndex>=8)return 3.8f;
            if(demoCadence==2)return demoAttackIndex%2==0?2.5f:3.2f;
            return demoAttackInterval;
        }
        public void ConfigureRhythmTrial(bool enabled,int cadence)
        {
            ConfigureDefenseTrial(true,0,2.5f);
            rhythmPreparationEnabled=enabled;Rhythm=new AttackRhythm();
            demoCadence=cadence;demoAttackIndex=0;demoAttackAt=clock+1;
        }
    }
}
