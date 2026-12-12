using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ThesisBoss.Editor
{
    public static class ExperimentValidation
    {
        static void Check(bool value,string message) { if(!value) throw new Exception("Experiment validation: "+message); }
        [MenuItem("Thesis/Validate experiment core")]
        public static void RunMenu() { Debug.Log(Run()); }
        public static string Run()
        {
            var right=BossCombatRules.Lock(0,BossCombatRules.BossPosition,new Vector2(0,-2.5f));
            Check(BossCombatRules.Overlaps(right,new Vector2(2.64f,-2.5f)),"right attack hits right dodge endpoint");
            Check(!BossCombatRules.Overlaps(right,new Vector2(-2.64f,-2.5f)),"right attack misses left dodge endpoint");
            Check(BossCombatRules.CompletedDirection(Vector2.zero,Vector2.zero)==0,"wall-blocked dodge is neutral");
            Check(BossCombatRules.CompletedDirection(Vector2.zero,Vector2.up)==0,"vertical dodge is neutral");
            var cfg=new ExperimentConfig {decisionsPerFight=18,earlyDecisions=6};
            var a=BossExperiment.Sequence(cfg,101,10,"ABA",BossMode.B3_HMM_Memory);
            var b=BossExperiment.Sequence(cfg,101,10,"ABA",BossMode.B3_HMM_Memory);
            Check(a.Select(r=>r.StableKey).SequenceEqual(b.Select(r=>r.StableKey)),"reproducible full trajectory");
            var b2=BossExperiment.Sequence(cfg,101,10,"ABA",BossMode.B2_HMM);
            Check(a.Where(r=>r.fight==1).Select(r=>r.action).SequenceEqual(b2.Where(r=>r.fight==1).Select(r=>r.action)),"B2 B3 first fight parity");
            Check(a.All(r=>r.allowed && r.resolvedAt-r.selectedAt>=BossCombatRules.Telegraph-.0001f),"fair action mask and warning time");
            Check(a.All(r=>r.completedAt-r.resolvedAt>=BossCombatRules.Outcome-.0001f),"complete outcome window");
            Check(a.All(r=>r.direction==0 || r.dodgeCompleted>=0 && r.dodgeCompleted<=r.resolvedAt+.0001f),"completed-only observations");
            Check(a.Where(r=>r.fight==1).All(r=>r.memoryWeight==0),"no first-fight archive");
            var abc=BossExperiment.Summarize(BossExperiment.Sequence(cfg,102,15,"ABC",BossMode.B3_HMM_Memory),6);
            Check(abc[2].knownCount==0,"unknown strategy excluded from known-state accuracy");
            var memory=new ProfileMemory(); var brain=new BossLearning(BossMode.B3_HMM_Memory,memory);
            for(int i=0;i<8;i++) brain.Complete(0,true,1);
            brain.Commit(); float count=memory.counts[0]; brain.Commit();
            Check(memory.counts[0]==count && memory.fights==1,"idempotent memory commit");
            return "12 experiment checks passed";
        }
        [MenuItem("Thesis/Create or open batch test scene")]
        public static void CreateBatchScene()
        {
            if(EditorApplication.isPlaying) throw new InvalidOperationException("Stop play mode first");
            const string path="Assets/Scenes/BossArena_BatchTest.unity";
            if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save the active scene before opening the batch scene");
            if(System.IO.File.Exists(path)) { EditorSceneManager.OpenScene(path); return; }
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var camera=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener)); camera.tag="MainCamera";
            camera.transform.position=new Vector3(0,0,-10); camera.GetComponent<Camera>().backgroundColor=new Color(.027f,.04f,.07f);
            new GameObject("DevelopmentBatch").AddComponent<BossBatchRunner>();
            EditorSceneManager.SaveScene(scene,path);
            var scenes=EditorBuildSettings.scenes.ToList(); if(!scenes.Any(s=>s.path==path)) scenes.Add(new EditorBuildSettingsScene(path,true)); EditorBuildSettings.scenes=scenes.ToArray();
        }
    }
}
