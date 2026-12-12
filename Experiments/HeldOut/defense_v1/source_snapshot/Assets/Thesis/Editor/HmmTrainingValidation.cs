using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ThesisBoss.Editor
{
    public static class HmmTrainingValidation
    {
        static void Check(bool value,string message) {if(!value) throw new Exception("HMM fitting validation: "+message);}
        [MenuItem("Thesis/Validate HMM fitting")]
        public static void Menu(){Debug.Log(Run());}
        public static string Run()
        {
            var rows=new List<DecisionRecord> {
                new DecisionRecord {fight=1,decision=1,knownTruth=0,direction=1},
                new DecisionRecord {fight=1,decision=2,knownTruth=0,direction=0},
                new DecisionRecord {fight=1,decision=3,knownTruth=1,direction=-1},
                new DecisionRecord {fight=2,decision=1,knownTruth=1,direction=-1},
                new DecisionRecord {fight=2,decision=2,knownTruth=-2,direction=1},
                new DecisionRecord {fight=2,decision=3,knownTruth=0,direction=1}};
            var model=HmmFitting.Fit(new[]{rows},out var evidence);
            Check(evidence.included==5 && evidence.excluded==1,"known versus mixed counts");
            Check(evidence.transitionCounts.Sum()==2 && evidence.transitionCounts[2]==0,"no transition across fights or excluded gaps");
            Check(Math.Abs(model.emission[0]-3.0/6)<1e-12 && Math.Abs(model.transition[0]-.5)<1e-12,"smoothed count estimates");
            model.Validate();
            var filter=new StrategyFilter(model); double before=filter.Right; var original=model.Copy();
            model.transition[0]=.1;
            filter.Observe(1);
            var reference=new StrategyFilter(original);reference.Observe(1);
            Check(Math.Abs(filter.Right-reference.Right)<1e-12 && before==.5,"filter owns a parameter copy");
            var bad=new HmmParameters {emission=new double[6]}; bool rejected=false;
            try {bad.Validate();}catch(ArgumentException){rejected=true;}
            Check(rejected,"invalid parameters rejected");
            var plan=new HmmTrainingPlan();plan.Validate();
            plan.validationSeeds=plan.trainingSeeds;rejected=false;
            try {plan.Validate();}catch(ArgumentException){rejected=true;}
            Check(rejected,"overlapping split rejected");
            var cfg=new ExperimentConfig(); var trace=BossExperiment.Sequence(cfg,601,10,"ABA",BossMode.B0_Rules);
            string frozen=JsonUtility.ToJson(original);
            var a=HmmTrainingPipeline.Replay(trace,"fitted",original);var b=HmmTrainingPipeline.Replay(trace,"fitted",original);
            Check(a.correct==b.correct && a.brier==b.brier && a.logLoss==b.logLoss,"deterministic replay");
            Check(frozen==JsonUtility.ToJson(original),"validation does not update parameters");
            return "8 HMM fitting checks passed";
        }
        [MenuItem("Thesis/Open HMM training scene")]
        public static void OpenScene()
        {
            if(EditorApplication.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Stop play and save the current scene first");
            const string path="Assets/Scenes/BossArena_HMMTraining.unity";
            if(System.IO.File.Exists(path)){EditorSceneManager.OpenScene(path);return;}
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var camera=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));camera.tag="MainCamera";camera.transform.position=new Vector3(0,0,-10);camera.GetComponent<Camera>().backgroundColor=new Color(.027f,.04f,.07f);
            new GameObject("OfflineHMMTraining").AddComponent<HmmTrainingRunner>();EditorSceneManager.SaveScene(scene,path);
            var builds=EditorBuildSettings.scenes.ToList();if(!builds.Any(s=>s.path==path))builds.Add(new EditorBuildSettingsScene(path,true));EditorBuildSettings.scenes=builds.ToArray();
        }
    }
}
