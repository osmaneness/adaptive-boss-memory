using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThesisBoss
{
    // Live-scene descriptive pilot, not the independent HMM benchmark or a human study.
    public sealed class DefensePilotRunner : MonoBehaviour
    {
        public int attacksPerCondition=16;
        public string Output {get;private set;}
        public string Status {get;private set;}="Starting";
        public bool Completed {get;private set;}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            Output=Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath,"..")),"Experiments","AdaptiveDefense",DateTime.UtcNow.ToString("yyyyMMdd_HHmmss"));
            Directory.CreateDirectory(Output);
            File.WriteAllText(Path.Combine(Output,"INCOMPLETE.txt"),"Live runtime pilot in progress");
            File.WriteAllText(Path.Combine(Output,"protocol.txt"),"Descriptive live Unity pilot v1. Three public auto-player controllers (melee, projectile, switching), adaptive on/off, fresh reward memory each condition, "+attacksPerCondition+" completed attacks per condition. Nominal attack interval 2.5 seconds. Health restored in demo. Geometry and actuator are the actual BossArena runtime. No seed replication, confidence intervals or human-generalization claims. The player closes distance after boss motion; trajectories are therefore closed-loop, not matched replays. Old HMM attacks continue in both modes. Switching controller changes style every 9 game seconds.\n");
            string summary=Path.Combine(Output,"runtime_summary.csv");
            File.WriteAllText(summary,"pattern,adaptive,attacks,avoided,damage,counter_hits\n");
            int scene=SceneManager.GetActiveScene().buildIndex;
            for(int pattern=0;pattern<3;pattern++)for(int condition=0;condition<2;condition++)
            {
                if(pattern!=0 || condition!=0)
                {SceneManager.LoadScene(scene);yield return null;yield return null;}
                var arena=FindFirstObjectByType<BossArena>();
                if(arena==null){Status="Failed: BossArena missing";yield break;}
                bool adaptive=condition==1;
                arena.ConfigureDefenseTrial(adaptive,pattern);
                Status="Pattern "+pattern+", learning "+adaptive;
                float deadline=Time.realtimeSinceStartup+150;
                while(arena.DefenseDecisions<attacksPerCondition)
                {
                    if(Time.realtimeSinceStartup>deadline){Status="Failed: runtime pilot timeout";yield break;}
                    yield return null;
                }
                File.AppendAllText(summary,string.Join(",",pattern,adaptive?1:0,arena.DefenseDecisions,arena.AvoidedAttacks,arena.DamageTaken.ToString("R",CultureInfo.InvariantCulture),arena.CounterHits)+"\n");
                // Writer flushes after every completed outcome; copy only, do not delete original telemetry.
                if(File.Exists(arena.DefenseLogPath))File.Copy(arena.DefenseLogPath,Path.Combine(Output,"pattern"+pattern+"_adaptive"+condition+".csv"));
            }
            File.Delete(Path.Combine(Output,"INCOMPLETE.txt"));
            Completed=true;Status="Completed";
            Debug.Log("Adaptive defense runtime pilot completed: "+Output);
        }
    }
}
