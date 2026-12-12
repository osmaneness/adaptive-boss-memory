using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ThesisBoss
{
    public class BossBatchRunner : MonoBehaviour
    {
        public ExperimentConfig config = new ExperimentConfig();
        public string OutputDirectory { get; private set; }
        public int Completed { get; private set; }
        public bool Finished { get; private set; }
        public string Failure { get; private set; }
        TextMeshProUGUI display;
        IEnumerator Start()
        {
            Application.runInBackground=true; Application.targetFrameRate=60;
            var canvasObject=new GameObject("BatchHUD",typeof(Canvas),typeof(CanvasScaler));
            canvasObject.transform.SetParent(transform);
            canvasObject.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvasObject.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1600,900);
            var label=new GameObject("BatchProgress",typeof(RectTransform),typeof(TextMeshProUGUI)); label.transform.SetParent(canvasObject.transform,false);
            var rect=label.GetComponent<RectTransform>(); rect.anchorMin=new Vector2(.08f,.12f); rect.anchorMax=new Vector2(.92f,.88f); rect.offsetMin=rect.offsetMax=Vector2.zero;
            display=label.GetComponent<TextMeshProUGUI>(); display.font=TMP_Settings.defaultFontAsset; display.fontSize=26; display.raycastTarget=false;
            display.text="HMM / KONTROLLÜ GELİŞTİRME PİLOTU\nHazırlanıyor…";
            OutputDirectory=BossExperiment.NewOutputDirectory();
            yield return null;
            using(var iterator=BossExperiment.Run(config,OutputDirectory).GetEnumerator())
            {
                while(true)
                {
                    bool next;
                    try { next=iterator.MoveNext(); }
                    catch(Exception e) { Failure=e.ToString(); display.text="DENEY DURDU\n"+e.Message; Debug.LogException(e); yield break; }
                    if(!next) break;
                    var progress=iterator.Current; Completed=progress.completed;
                    display.text="HMM / KONTROLLÜ GELİŞTİRME PİLOTU\n\n"+progress.completed+" / "+progress.total+" koşul\n"+progress.label+"\n\nSeed: "+string.Join(", ",config.seeds)+" · Pencere: "+string.Join(", ",config.windows)+"\nA → B → A / A → B → C · B0 / B1 / B2 / B3\n\nGeliştirme verisi; ana deney değildir.";
                    yield return null;
                }
            }
            Finished=true;
            display.text="GELİŞTİRME PİLOTU TAMAMLANDI\n\n"+Completed+" koşul · "+(Completed*3)+" karşılaşma · "+(Completed*3*config.decisionsPerFight)+" karar\n\nSonuçlar:\n"+OutputDirectory+"\n\nRESULTS.md · decisions.csv · fights.csv · paired_effects.csv\n\nGeliştirme seed'leriyle sonuçlar keşifseldir.\nOynanabilir sahne: BossArena";
            Debug.Log("Development batch completed: "+OutputDirectory);
        }
    }
}
