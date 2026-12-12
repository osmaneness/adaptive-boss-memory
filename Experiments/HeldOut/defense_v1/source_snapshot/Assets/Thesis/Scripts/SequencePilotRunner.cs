using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThesisBoss
{
    public sealed class SequencePilotRunner : MonoBehaviour
    {
        public int bossDecisionsPerCondition=48;
        public string Status {get;private set;}="Starting";
        public string Output {get;private set;}
        public bool Completed {get;private set;}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            Output=Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath,"..")),"Experiments","SequenceCombat",DateTime.UtcNow.ToString("yyyyMMdd_HHmmss"));Directory.CreateDirectory(Output);
            File.WriteAllText(Path.Combine(Output,"INCOMPLETE.txt"),"Live pattern combat pilot in progress");
            File.WriteAllText(Path.Combine(Output,"protocol.txt"),"Descriptive live-scene pilot. "+bossDecisionsPerCondition+" completed boss decisions/condition. Fixed-rule B0 base attack policy in both variants; reactive defense and rhythm OFF to isolate offensive targeting; health fixed. Sequence model observes both variants; learned targeting OFF/ON. Fresh model and scene each case. Player styles: two melee->right dodge, alternating two melee->right and projectile-melee->left. Dodge direction observed ONLY on completed physical displacement. Player begins dodge .25s into a public boss telegraph, after two attack starts; no intent fed to model. Same movement speeds, legal masks, cooldowns, locked target geometry and .8s boss warning. Closed-loop live trajectories, not identical fixed-step replays. Report consulted forecasts, actual base-action changes and physical hits separately. Not a repeated-seed combat or human study.\n");
            string snap=Path.Combine(Output,"source_snapshot");Directory.CreateDirectory(snap);foreach(string f in Directory.GetFiles(Path.Combine(Application.dataPath,"Thesis","Scripts"),"*.cs"))File.Copy(f,Path.Combine(snap,Path.GetFileName(f)));
            string file=Path.Combine(Output,"summary.csv");File.WriteAllText(file,"style,targeting,decisions,hits,cycles,macro_events,consulted,changed,consulted_hits\n");
            int scene=SceneManager.GetActiveScene().buildIndex;
            foreach(int style in new[]{0,2})for(int enabled=0;enabled<2;enabled++)
            {
                SceneManager.LoadScene(scene);yield return null;yield return null;
                var arena=FindAnyObjectByType<BossArena>();arena.ConfigureSequenceTrial(enabled==1,style);
                Status="Style "+style+", targeting "+enabled;float deadline=Time.realtimeSinceStartup+160;
                while(arena.Decisions<bossDecisionsPerCondition){if(Time.realtimeSinceStartup>deadline){Status="Failed: timeout";yield break;}yield return null;}
                File.AppendAllText(file,string.Join(",",style,enabled,arena.Decisions,arena.Hits,arena.SequenceCycles,arena.Sequences.Observations,arena.SequenceAttacks,arena.SequenceOverrides,arena.SequenceAttackHits)+"\n");
                string prefix=Path.Combine(Output,"style"+style+"_target"+enabled);
                File.Copy(arena.SequenceEventPath,prefix+"_events.csv");File.Copy(arena.SequenceAttackPath,prefix+"_attacks.csv");
            }
            Completed=true;Status="Completed";File.Delete(Path.Combine(Output,"INCOMPLETE.txt"));
            Debug.Log("Sequence combat pilot complete: "+Output);
        }
    }
}
