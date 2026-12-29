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
        RectTransform spinner;
        readonly Image[] spokes=new Image[12];
        static int backgroundIndex=-1;
        bool error,leaving;
        bool preparing;
        bool enteringWorld;
        const float SceneShare=.2f;
        float prepared;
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
                title.text=T("ОШИБКА ЗАГРУЗКИ КАРТЫ","MAP LOAD FAILED");
                spinner.gameObject.SetActive(false);
                Cursor.lockState=CursorLockMode.None;
                Cursor.visible=true;
                Button(title.transform.parent,T("В меню","Main menu"),()=>{
                    if(!leaving)leaving=SceneManager.LoadSceneAsync("Frontend")!=null;
                },195,300,350,78,true);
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
            var dim=Node(overlay.transform,"Input blocker");Stretch(dim);
            Paint(dim,new Color(.01f,.018f,.025f,.16f),null,true);
            var card=Node(dim,"Loading");
            card.anchorMin=card.anchorMax=card.pivot=Vector2.one*.5f;
            card.sizeDelta=new Vector2(740,470);
            title=Text(At(card,"Title",0,72,740,76),"",39,Paper,true,TextAnchor.MiddleCenter);
            detail=Text(At(card,"Details",20,151,700,60),"",26,Paper,false,TextAnchor.MiddleCenter);
            spinner=At(card,"Progress",370,287,180,180);
            spinner.pivot=Vector2.one*.5f;
            for(int i=0;i<spokes.Length;i++)
            {
                var bar=At(spinner,"Tick",90,90,14,39);
                bar.pivot=Vector2.one*.5f;
                var rotation=Quaternion.Euler(0,0,-30*i);
                bar.localRotation=rotation;
                bar.anchoredPosition=new Vector2(90,-90)+(Vector2)(rotation*Vector3.up)*63;
                spokes[i]=Paint(bar,Gold);
                Paint(At(bar,"Cap",0,-7,14,14),Color.white,Disc);
                Paint(At(bar,"Cap",0,32,14,14),Color.white,Disc);
            }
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
                title.text=detail.text="";
                yield return null;
                string destination=System.IO.Path.GetFileNameWithoutExtension(scene);
                enteringWorld=destination=="Manor";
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
            title.text=T("НЕ УДАЛОСЬ ОТКРЫТЬ СЦЕНУ","UNABLE TO OPEN THE SCENE");
            detail.text=T("Закройте окно и повторите попытку.","Close this window and try again.");
            spinner.gameObject.SetActive(false);
            var close=Button(title.transform.parent,T("Вернуться","Go back"),()=>{
                failed?.Invoke();Destroy(this);
            },195,300,350,78,true);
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
            int head=P.motion?Mathf.FloorToInt((Time.unscaledTime-began)*14)%12:0;
            for(int i=0;i<12;i++)
            {
                float glow=Mathf.Pow(1-((head-i+12)%12)/12f,3);
                var color=Color.Lerp(i<progress*12?Gold:new Color(.37f,.32f,.27f),Paper,glow);
                spokes[i].color=color;
                for(int cap=0;cap<2;cap++)spokes[i].transform.GetChild(cap).GetComponent<Image>().color=color;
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
