using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ThesisBoss.Editor
{
    public static class HeldoutBenchmark
    {
        public static string Status {get;private set;}="idle";
        public static int Completed {get;private set;}
        public static int Total {get;private set;}
        public static string Failure {get;private set;}
        static IEnumerator<BossExperiment.Progress> iterator;
        static string root;
        [Serializable] class Frozen {public string runtimeSourceSha256,modelSha256,configSha256,analysisSha256;}
        public static string HashFile(string path)
        {using(var sha=SHA256.Create())using(var input=File.OpenRead(path))return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant();}
        static void Verify()
        {
            var p=JsonUtility.FromJson<Frozen>(File.ReadAllText(Path.Combine(root,"FROZEN_PROTOCOL.json")));
            if(p.runtimeSourceSha256!=BossExperiment.SourceHash() || p.modelSha256!=HashFile(Path.Combine(root,"frozen_model.json")) ||
                p.configSha256!=HashFile(Path.Combine(root,"frozen_config.json")) || p.analysisSha256!=HashFile("Experiments/analyze_heldout.py"))
                throw new InvalidOperationException("Frozen source, model, configuration or analysis hash changed");
        }
        [MenuItem("Thesis/Run frozen held-out benchmark")]
        public static void Menu(){Debug.Log(Start());}
        public static string Start()
        {
            if(iterator!=null)throw new InvalidOperationException("Benchmark already running");
            root=Path.GetFullPath(Path.Combine(Application.dataPath,"..","Experiments","HeldOut","benchmark_v1"));
            Verify();
            if(File.Exists(Path.Combine(root,"RUN_STARTED.json")))throw new InvalidOperationException("Single frozen benchmark already started; never silently overwrite or restart inspected results");
            var cfg=JsonUtility.FromJson<ExperimentConfig>(File.ReadAllText(Path.Combine(root,"frozen_config.json")));
            if(!cfg.seeds.SequenceEqual(Enumerable.Range(901,50)) || !cfg.windows.SequenceEqual(new[]{15}) || cfg.protocol!="heldout-synthetic-benchmark-v1" || cfg.hmm.ObservationPolicy!="outcome-close-v1")
                throw new InvalidOperationException("Unexpected frozen benchmark specification");
            File.WriteAllText(Path.Combine(root,"RUN_STARTED.json"),"{\"startedUtc\":\""+DateTime.UtcNow.ToString("O")+"\"}");
            iterator=BossExperiment.Run(cfg,Path.Combine(root,"Run")).GetEnumerator();
            Completed=0;Total=4800;Failure=null;Status="running";
            EditorApplication.update+=Tick;
            return root;
        }
        static void Tick()
        {
            try
            {
                for(int i=0;i<4;i++)
                {
                    if(!iterator.MoveNext())
                    {
                        Verify();Status="completed";Dispose();
                        File.WriteAllText(Path.Combine(root,"BENCHMARK_COMPLETE.txt"),"Frozen synthetic benchmark completed at "+DateTime.UtcNow.ToString("O")+"; independent audit and frozen analysis still required.");
                        Debug.Log("HELDOUT_COMPLETE "+root);return;
                    }
                    Completed=iterator.Current.completed;
                }
                if(Completed%40==0)File.WriteAllText(Path.Combine(root,"progress.txt"),Completed+"/"+Total);
            }
            catch(Exception e){Status="failed";Failure=e.ToString();Dispose();File.WriteAllText(Path.Combine(root,"FAILED.txt"),Failure);Debug.LogException(e);}
        }
        static void Dispose(){EditorApplication.update-=Tick;iterator?.Dispose();iterator=null;}
    }
}
