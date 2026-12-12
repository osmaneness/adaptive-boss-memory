using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThesisBoss
{
    public sealed class RhythmPilotRunner : MonoBehaviour
    {
        public int attacksPerCondition=16;
        public string Status {get;private set;}="Starting";
        public string Output {get;private set;}
        public bool Completed {get;private set;}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            Output=Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath,"..")),"Experiments","Rhythm",DateTime.UtcNow.ToString("yyyyMMdd_HHmmss"));
            Directory.CreateDirectory(Output);
            File.WriteAllText(Path.Combine(Output,"INCOMPLETE.txt"),"Live rhythm pilot running");
            File.WriteAllText(Path.Combine(Output,"protocol.txt"),"Descriptive live-scene pilot v2. Reactive learning ON in both conditions; rhythm preparation OFF/ON. Fresh memory per condition; 16 completed melee attacks; regular 2.5s, shifted 2.5->3.8s after eighth launch, irregular alternating 2.5/3.2s. Controller schedule is NOT supplied to predictor. Player closes distance; closed-loop trajectories are not identical replays. Health fixed, old HMM boss attacks continue. One run per condition, no independent replicates, confidence intervals or human claims. Five observed intervals required. Timing within +/-0.20s; forecast once per observed cycle; no attack means forecast expires. Predictor inputs and physical preparation events are saved.\n");
            string snapshots=Path.Combine(Output,"source_snapshot");Directory.CreateDirectory(snapshots);
            foreach(string file in Directory.GetFiles(Path.Combine(Application.dataPath,"Thesis","Scripts"),"*.cs"))File.Copy(file,Path.Combine(snapshots,Path.GetFileName(file)));
            string summary=Path.Combine(Output,"summary.csv");
            File.WriteAllText(summary,"cadence,preparation,attacks,damage,avoided,preparations,on_time,missed,resets\n");
            int scene=SceneManager.GetActiveScene().buildIndex;
            for(int cadence=0;cadence<3;cadence++)for(int enabled=0;enabled<2;enabled++)
            {
                // All cases start in a freshly loaded scene, including the first case.
                SceneManager.LoadScene(scene);yield return null;yield return null;
                var arena=FindAnyObjectByType<BossArena>();
                if(arena==null){Status="Failed: no arena";yield break;}
                arena.ConfigureRhythmTrial(enabled==1,cadence);
                Status="Cadence "+cadence+", preparation "+enabled;
                float deadline=Time.realtimeSinceStartup+150;
                while(arena.DefenseDecisions<attacksPerCondition)
                {
                    if(Time.realtimeSinceStartup>deadline){Status="Failed: timeout";yield break;}
                    yield return null;
                }
                File.AppendAllText(summary,string.Join(",",cadence,enabled,arena.DefenseDecisions,arena.DamageTaken.ToString("R",CultureInfo.InvariantCulture),arena.AvoidedAttacks,arena.Preparations,arena.Rhythm.Correct,arena.Rhythm.Missed,arena.Rhythm.Resets)+"\n");
                string prefix=Path.Combine(Output,"cadence"+cadence+"_prep"+enabled);
                File.Copy(arena.DefenseLogPath,prefix+"_attacks.csv");
                File.Copy(arena.RhythmLogPath,prefix+"_events.csv");
            }
            Completed=true;Status="Completed";
            File.Delete(Path.Combine(Output,"INCOMPLETE.txt"));
            Debug.Log("Rhythm pilot completed: "+Output);
        }
    }
}
