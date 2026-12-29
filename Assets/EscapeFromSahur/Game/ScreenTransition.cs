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
        Text title,detail,percentage;
        MarshLoadingArt spinner;
        RectTransform footer;
        int shown=-1;
        static int backgroundIndex=-1;
        bool error,leaving;
        bool preparing;
        bool enteringWorld;
        const float SceneShare=.2f;
        float prepared;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState()=>Busy=false;

        public static void Open(GameObject host,string scene,bool level=false,bool continuing=false,Action failed=null)
        {
            if(Busy) return;
            Busy=true;
            var flow=host.AddComponent<ScreenTransition>();
            flow.previousPause=AudioListener.pause;
            flow.previousVolume=AudioListener.volume;
            flow.enteringWorld=System.IO.Path.GetFileNameWithoutExtension(scene)=="Manor";
            try
            {
                flow.Build();
                flow.StartCoroutine(flow.Transfer(scene,level,continuing,failed));
            }
            catch(Exception e)
            {
                Debug.LogException(e);
                Destroy(flow);
                failed?.Invoke();
            }
        }
        // The old scene and its canvas are gone. Continue with the same panorama
        // until navigation, player setup and the first camera views are ready.
        internal static void PrepareWorld(SwampMap map)
        {
            var flow=map.gameObject.AddComponent<ScreenTransition>();
            flow.previousVolume=AudioListener.volume;
            flow.preparing=true;
            flow.enteringWorld=true;
            flow.prepared=SceneShare;
            Busy=true;
            Time.timeScale=0;
            AudioListener.pause=true;
            try
            {
                flow.Build();
                flow.StartCoroutine(flow.LoadWorld(map));
            }
            catch(Exception e)
            {
                Debug.LogException(e);
                Destroy(flow);
                SceneManager.LoadSceneAsync("Frontend");
            }
        }

        IEnumerator LoadWorld(SwampMap map)
        {
            yield return null;
            var stages=PrepareStages(map);
            while(true)
            {
                bool more;
                try { more=stages.MoveNext(); }
                catch(Exception e)
                {
                    Debug.LogException(e);
                    error=true;
                    break;
                }
                if(!more)break;
                yield return stages.Current;
            }
            if(error)
            {
                ShowError(T("ОШИБКА ЗАГРУЗКИ КАРТЫ","MAP LOAD FAILED"));
                Cursor.lockState=CursorLockMode.None;
                Cursor.visible=true;
                Button(footer,T("В меню","Main menu"),()=>{
                    if(!leaving)leaving=SceneManager.LoadSceneAsync("Frontend")!=null;
                },0,203,350,78,true);
                yield break;
            }
            Destroy(this);
        }

        IEnumerator PrepareStages(SwampMap map)
        {
            var camera=map.GetComponentInChildren<Camera>();
            int mask=camera.cullingMask;
            camera.cullingMask=0;
            try
            {
                var world=map.Build(true);
                while(world.MoveNext())
                {
                    prepared=Mathf.Min(.8f,prepared+.06f);
                    yield return world.Current;
                }
            }
            finally { if(camera)camera.cullingMask=mask; }
            prepared=.85f;
            var walk=map.gameObject.AddComponent<SwampWalk>();
            var views=walk.PrepareViews();
            while(views.MoveNext())
            {
                prepared=Mathf.Min(.98f,prepared+.03f);
                yield return views.Current;
            }
            prepared=1;
            yield return null;
            walk.StartPlaying();
        }

        void Build()
        {
            overlay=CreateCanvas("Transition • Please wait",200);
            overlay.transform.SetParent(transform,false);
            if(!preparing || backgroundIndex<0)
                backgroundIndex=backgroundIndex<0?UnityEngine.Random.Range(0,5):(backgroundIndex+1)%5;
            var scene=Node(overlay.transform,"Swamp panorama");
            Stretch(scene);
            var panorama=scene.gameObject.AddComponent<RawImage>();
            panorama.texture=Resources.Load<Texture2D>("MenuArt/Marsh"+(backgroundIndex+1));
            float ratio=panorama.texture?(float)Screen.width/Mathf.Max(1,Screen.height)*panorama.texture.height/panorama.texture.width:1;
            float w=Mathf.Min(1,ratio),h=Mathf.Min(1,1/ratio);
            panorama.uvRect=new Rect((1-w)/2,(1-h)/2,w,h);
            if(!panorama.texture)panorama.color=Ink;
            var dim=Node(overlay.transform,"Marsh dusk");Stretch(dim);
            dim.gameObject.AddComponent<MarshLoadingArt>();
            var safe=Node(dim,"Safe area");
            var area=Screen.safeArea;
            safe.anchorMin=new Vector2(area.xMin/Screen.width,area.yMin/Screen.height);
            safe.anchorMax=new Vector2(area.xMax/Screen.width,area.yMax/Screen.height);
            safe.offsetMin=safe.offsetMax=Vector2.zero;
            footer=Node(safe,"Loading");
            footer.anchorMin=Vector2.zero;
            footer.anchorMax=Vector2.right;
            footer.offsetMin=new Vector2(78,48);
            footer.offsetMax=new Vector2(-78,348);
            bool campaign=enteringWorld && PrototypeScreen.modeId is not ("free" or "ghost");
            if(campaign)
            {
                var tally=At(footer,"Night marks",0,21,68,48).gameObject.AddComponent<MarshLoadingArt>();
                tally.layer=MarshLoadingArt.Layer.Tally;
                tally.night=SwampWalk.Night;
            }
            float left=campaign?90:0;
            Paint(At(footer,"Ember",left,44,55,3),Gold);
            Label(footer,"ESCAPE  FROM  SAHUR",left+72,22,430,45,24,Gold,true);
            var heading=Node(footer,"Destination");
            Stretch(heading,0,65,278,112);
            title=Text(heading,"",82,Paper,true);
            var caption=Node(footer,"Loading stage");
            Stretch(caption,2,193,278,43);
            detail=Text(caption,"",30,Muted);
            var line=Node(footer,"Horizon");
            Stretch(line,0,286,0,12);
            Paint(line,new Color32(189,202,194,81));
            Paint(At(line,"Accent",0,-1,96,4),Gold);
            var dial=Node(footer,"Night dial");
            dial.anchorMin=dial.anchorMax=new Vector2(1,.5f);
            dial.sizeDelta=Vector2.one*228;
            dial.anchoredPosition=new Vector2(-114,1);
            spinner=dial.gameObject.AddComponent<MarshLoadingArt>();
            spinner.layer=MarshLoadingArt.Layer.Dial;
            percentage=Text(At(dial,"Percent",60,74,108,80),"",43,Paper,true,TextAnchor.MiddleCenter);
            Destination();
            Illuminate(prepared);
        }

        void Destination()
        {
            title.text=!enteringWorld?T("ГЛАВНОЕ МЕНЮ","MAIN MENU"):PrototypeScreen.modeId switch
            {
                "free"=>T("СВОБОДНЫЙ РЕЖИМ","FREE ROAM"),
                "ghost"=>T("ПРИЗРАК","GHOST"),
                _=>T("НОЧЬ ","NIGHT ")+SwampWalk.Night.ToString("00")
            };
            detail.text=enteringWorld?T("Загрузка карты","Loading map"):
                GetComponent<Bootstrap>()?T("Загрузка игры","Loading game"):T("Возвращение в меню","Returning to menu");
        }

        void ShowError(string message)
        {
            title.text=message;
            detail.gameObject.SetActive(false);
            spinner.gameObject.SetActive(false);
        }
        IEnumerator Transfer(string scene,bool level,bool continuing,Action failed)
        {
            var screen=GetComponent<PrototypeScreen>();
            if(!screen || screen.showMap)
            {
                AudioListener.volume=0;
                AudioListener.pause=true;
            }
            yield return null;
            if(Application.CanStreamedLevelBeLoaded(scene) || Application.CanStreamedLevelBeLoaded(System.IO.Path.GetFileNameWithoutExtension(scene)))
            {
                if(level && LevelInterstitial.Eligible(P.games,continuing))
                {
                    title.text=T("ЗАГРУЗКА РЕКЛАМЫ","LOADING AD");
                    detail.text=T("Объявление появится перед началом ночи.","An advertisement will appear before the night begins.");
                    yield return null;
                    AudioListener.pause=true;
                    var ads=gameObject.AddComponent<LevelInterstitial>();
                    yield return ads.Present(()=>{
                        title.text=T("РЕКЛАМА","ADVERTISEMENT");
                        detail.text=T("Игра продолжится после закрытия объявления.","The game will continue after the advertisement.");
                    });
                    Destroy(ads);
                    while(!Application.isFocused) yield return null;
                    AudioListener.pause=previousPause;
                }
                Destination();
                yield return null;
                string destination=System.IO.Path.GetFileNameWithoutExtension(scene);
                try { load=SceneManager.LoadSceneAsync(destination); }
                catch(Exception e) {Debug.LogWarning(e.Message);}
                if(load!=null)
                {
                    // Let Unity activate the scene independently of the overlay's lifetime.
                    // A suspended or interrupted animation must never stall the load queue.
                    leaving=true;
                    yield break;
                }
            }
            error=true;
            ShowError(T("НЕ УДАЛОСЬ ОТКРЫТЬ СЦЕНУ","UNABLE TO OPEN THE SCENE"));
            var close=Button(footer,T("Вернуться","Go back"),()=>{
                failed?.Invoke();Destroy(this);
            },0,203,350,78,true);
            close.transform.SetAsLastSibling();
        }
        void Update()
        {
            if(error || !spinner)return;
            float sceneProgress=load==null?0:Mathf.Clamp01(load.progress/.9f);
            Illuminate(preparing?prepared:sceneProgress*(enteringWorld?SceneShare:1));
        }
        void Illuminate(float progress)
        {
            int value=Mathf.RoundToInt(progress*100);
            int head=P.motion && !P.eco?Mathf.FloorToInt(Time.unscaledTime*12)%12:-1;
            spinner.Display(value,head);
            if(shown==value)return;
            shown=value;
            percentage.text=value+"%";
            if(preparing)
            {
                detail.text=value>=100?T("Готово","Ready"):
                    value>=85?T("Подготовка камеры","Preparing camera"):
                    value>=74 && PrototypeScreen.modeId!="ghost"?T("Подготовка маршрутов Сахура","Preparing Sahur’s routes"):
                    T("Загрузка карты","Loading map");
            }
        }
        void OnDestroy()
        {
            if(preparing)Time.timeScale=1;
            Busy=false;
            if(overlay)Destroy(overlay.gameObject);
            AudioListener.volume=previousVolume;
            AudioListener.pause=!leaving && previousPause;
        }
    }
}
