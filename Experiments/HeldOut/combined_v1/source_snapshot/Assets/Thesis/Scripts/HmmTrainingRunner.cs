using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ThesisBoss
{
    public class HmmTrainingRunner : MonoBehaviour
    {
        public string OutputDirectory {get;private set;}
        public int Completed {get;private set;}
        public bool Finished {get;private set;}
        public string Failure {get;private set;}
        IEnumerator Start()
        {
            Application.runInBackground=true; Application.targetFrameRate=60;
            var canvas=new GameObject("TrainingHUD",typeof(Canvas),typeof(CanvasScaler)); canvas.transform.SetParent(transform);
            canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1600,900);
            var label=new GameObject("TrainingProgress",typeof(RectTransform),typeof(TextMeshProUGUI)); label.transform.SetParent(canvas.transform,false);
            var rect=label.GetComponent<RectTransform>(); rect.anchorMin=new Vector2(.07f,.1f); rect.anchorMax=new Vector2(.93f,.9f); rect.offsetMin=rect.offsetMax=Vector2.zero;
            var text=label.GetComponent<TextMeshProUGUI>(); text.font=TMP_Settings.defaultFontAsset; text.fontSize=25; text.raycastTarget=false;
            OutputDirectory=HmmTrainingPipeline.NewDirectory(); text.text="HMM PARAMETRE KESTİRİMİ\nAyrı eğitim ve doğrulama hazırlanıyor"; yield return null;
            using(var work=HmmTrainingPipeline.Run(new HmmTrainingPlan(),OutputDirectory).GetEnumerator())
            {
                while(true)
                {
                    bool next;
                    try {next=work.MoveNext();}
                    catch(Exception e) {Failure=e.ToString();text.text="ÇALIŞMA DURDU\n"+e.Message;Debug.LogException(e);yield break;}
                    if(!next) break;
                    Completed=work.Current.completed;
                    text.text="HMM PARAMETRE KESTİRİMİ\n\n"+Completed+" / "+work.Current.total+"\n"+work.Current.label+"\n\nEğitim seed'leri: 501–510\nDoğrulama seed'leri: 601–606\nAna test seed'leri kullanılmıyor";
                    yield return null;
                }
            }
            Finished=true;
            text.text="HMM EĞİTİM VE DOĞRULAMA TAMAMLANDI\n\n"+Completed+" iş tamamlandı\n\n"+OutputDirectory+"\n\nAday model varsayılan oyuna otomatik atanmadı.\nSonuçlar geliştirme/doğrulama aşamasına aittir.";
            Debug.Log("HMM supervised fitting/validation complete: "+OutputDirectory);
        }
    }
}
