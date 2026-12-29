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
        MarshLoadingArt spinner;
        RectTransform footer;
        bool error,leaving;
        bool preparing;
        bool enteringWorld;
        const float SceneShare=.2f;
        float prepared;
        SwampWalk readyWalk;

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
        // The old scene and its canvas are gone. Continue with the same loading screen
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
                },135,100,350,78,true);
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
            readyWalk=walk;
        }

        void Build()
        {
            overlay=CreateCanvas("Transition • Please wait",200);
            overlay.transform.SetParent(transform,false);
            var dim=Node(overlay.transform,"Dark background");
            Stretch(dim);
            Paint(dim,new Color32(6,9,12,255),null,true);
            var safe=Node(dim,"Safe area");
            var area=Screen.safeArea;
            safe.anchorMin=new Vector2(area.xMin/Screen.width,area.yMin/Screen.height);
            safe.anchorMax=new Vector2(area.xMax/Screen.width,area.yMax/Screen.height);
            safe.offsetMin=safe.offsetMax=Vector2.zero;
            footer=Node(safe,"Loading");
            footer.anchorMin=footer.anchorMax=footer.pivot=Vector2.right;
            footer.sizeDelta=new Vector2(620,176);
            footer.anchoredPosition=new Vector2(-72,52);
            spinner=At(footer,"Progress",0,0,620,176).gameObject.AddComponent<MarshLoadingArt>();
            spinner.raycastTarget=false;
            title=Text(At(footer,"Title",0,16,500,78),"",46,Paper,true,TextAnchor.MiddleRight);
            detail=Text(At(footer,"Ad info",0,93,620,38),"",23,Muted,false,TextAnchor.MiddleRight);
            LoadingLabel();
            Illuminate(prepared);
        }

        void LoadingLabel()
        {
            title.text=T("Загрузка","Loading");
            detail.text="";
        }

        void ShowError(string message)
        {
            footer.anchorMin=footer.anchorMax=footer.pivot=Vector2.one*.5f;
            footer.anchoredPosition=Vector2.zero;
            title.alignment=TextAnchor.MiddleCenter;
            title.transform.parent.GetComponent<RectTransform>().anchoredPosition=new Vector2(60,-4);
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
                LoadingLabel();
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
            BackButton(footer.parent,()=>{
                failed?.Invoke();Destroy(this);
            },inset:true);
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
        }
        void OnDestroy()
        {
            if(preparing)Time.timeScale=1;
            Busy=false;
            if(overlay)Destroy(overlay.gameObject);
            AudioListener.volume=previousVolume;
            AudioListener.pause=!leaving && previousPause;
            // Let the first-run guide own the pause after loading releases it.
            if(readyWalk)readyWalk.StartPlaying();
        }
    }
}
