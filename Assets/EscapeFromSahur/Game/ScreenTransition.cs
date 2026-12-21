using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using static EscapeFromSahur.PlayerProfile;
using static EscapeFromSahur.MenuVisuals;

namespace EscapeFromSahur
{
    public sealed class ScreenTransition : MonoBehaviour
    {
        public static bool Busy { get; private set; }
        AsyncOperation load;
        bool previousPause;
        float previousVolume;
        Canvas overlay;
        Text title,detail;
        RectTransform spinner,fill;
        Image backdrop;
        bool error,leaving;
        float began;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState()=>Busy=false;

        public static void Open(GameObject host,string scene,bool level=false,bool continuing=false,Action failed=null)
        {
            if(Busy) return;
            Busy=true;
            var flow=host.AddComponent<ScreenTransition>();
            flow.previousPause=AudioListener.pause;
            flow.previousVolume=AudioListener.volume;
            flow.began=Time.unscaledTime;
            flow.Build();
            flow.StartCoroutine(flow.Transfer(scene,level,continuing,failed));
        }
        void Build()
        {
            overlay=CreateCanvas("Transition • Please wait",200);
            overlay.transform.SetParent(transform,false);
            Background(overlay.transform);
            var dim=Node(overlay.transform,"Input blocker");Stretch(dim);
            backdrop=Paint(dim,new Color(.015f,.025f,.035f,.8f),null,true);
            var card=Node(dim,"Loading dialog");
            card.anchorMin=card.anchorMax=card.pivot=Vector2.one*.5f;
            card.sizeDelta=new Vector2(740,470);
            Paint(card,Surface,null,true);
            Paint(At(card,"Rule",0,0,740,5),Crimson);
            card.localScale=Vector3.one*1.32f;
            Icon(card,15,327,38,86);
            spinner=(RectTransform)card.GetChild(card.childCount-1);
            title=Text(At(card,"Title",70,146,600,63),T("ПОДГОТОВКА","PREPARING"),39,Paper,true,TextAnchor.MiddleCenter);
            detail=Text(At(card,"Details",70,220,600,70),T("Подождите немного","Please wait a moment"),26,Muted,false,TextAnchor.MiddleCenter);
            Paint(At(card,"Progress rail",100,320,540,5),new Color(.25f,.28f,.28f));
            fill=At(card,"Progress",100,320,60,5);Paint(fill,Gold);
            Label(card,T("Найдите укрытие раньше, чем оно понадобится.","Find a hiding place before you need one."),76,362,588,60,20,Muted);
        }
        IEnumerator Transfer(string scene,bool level,bool continuing,Action failed)
        {
            AudioListener.volume=0;
            AudioListener.pause=true;
            yield return null;
            if(Application.CanStreamedLevelBeLoaded(scene) || Application.CanStreamedLevelBeLoaded(System.IO.Path.GetFileNameWithoutExtension(scene)))
            {
                if(level && LevelInterstitial.Eligible(P.games,continuing))
                {
                    title.text=T("ЗАГРУЗКА РЕКЛАМЫ","LOADING AD");
                    detail.text=T("Объявление появится перед началом ночи.","An advertisement will appear before the night begins.");
                    yield return null;
                    var ads=gameObject.AddComponent<LevelInterstitial>();
                    yield return ads.Present(()=>{
                        title.text=T("РЕКЛАМА","ADVERTISEMENT");
                        detail.text=T("Игра продолжится после закрытия объявления.","The game will continue after the advertisement.");
                    });
                    Destroy(ads);
                    while(!Application.isFocused) yield return null;
                }
                title.text=level?T("ВОЗВРАЩАЕМСЯ В «ПРИЛИВ»","RETURNING TO TIDE"):T("ВОЗВРАЩАЕМСЯ В МЕНЮ","RETURNING TO THE MENU");
                detail.text=T("Загружаем сцену и готовим окружение.","Loading the scene and preparing the environment.");
                yield return null;
                try { load=SceneManager.LoadSceneAsync(System.IO.Path.GetFileNameWithoutExtension(scene)); }
                catch(Exception e) {Debug.LogWarning(e.Message);}
                if(load!=null)
                {
                    load.allowSceneActivation=false;
                    while(load.progress<.9f) yield return null;
                    fill.sizeDelta=new Vector2(540,5);
                    detail.text=T("Всё готово","Ready");
                    yield return null;
                    leaving=true;
                    load.allowSceneActivation=true;
                    yield break;
                }
            }
            error=true;
            title.text=T("НЕ УДАЛОСЬ ОТКРЫТЬ СЦЕНУ","UNABLE TO OPEN THE SCENE");
            detail.text=T("Закройте окно и повторите попытку.","Close this window and try again.");
            spinner.gameObject.SetActive(false);fill.gameObject.SetActive(false);
            var close=Button(title.transform.parent,T("Вернуться","Go back"),()=>{
                failed?.Invoke();Destroy(this);
            },195,300,350,78,true);
            close.transform.SetAsLastSibling();
        }
        void Update()
        {
            if(error || !spinner)return;
            spinner.localRotation=Quaternion.Euler(0,0,-Time.unscaledTime*95);
            if(load==null)
            {
                fill.anchoredPosition=new Vector2(100+Mathf.PingPong((Time.unscaledTime-began)*180,440),-320);
                fill.sizeDelta=new Vector2(100,5);
            }
            else
            {
                fill.anchoredPosition=new Vector2(100,-320);
                fill.sizeDelta=new Vector2(540*Mathf.Clamp01(load.progress/.9f),5);
            }
        }
        void OnDestroy()
        {
            Busy=false;
            if(overlay)Destroy(overlay.gameObject);
            AudioListener.volume=previousVolume;
            AudioListener.pause=!leaving && previousPause;
        }
    }
}
