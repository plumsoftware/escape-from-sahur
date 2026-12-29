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
        Text title;
        RawImage lettering;
        MarshLoadingArt bar;
        bool advertising;
        static string adDestination;
        RectTransform footer;
        bool error,leaving;
        bool preparing;
        bool enteringWorld;
        const float SceneShare=.2f;
        float prepared;
        SwampWalk readyWalk;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState(){ Busy=false; adDestination=null; }

        public static void Open(GameObject host,string scene,bool showAd=false,Action failed=null)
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
                flow.StartCoroutine(flow.Transfer(scene,showAd,failed));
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
                },285,132,350,78,true);
                yield break;
            }
            if(adDestination=="Manor")yield return PresentAd();
            Destroy(this);
        }

        internal static void MenuReady(GameObject host)
        {
            if(adDestination!="Frontend")return;
            var flow=host.AddComponent<ScreenTransition>();
            flow.previousVolume=AudioListener.volume;
            flow.previousPause=AudioListener.pause;
            flow.prepared=1;
            Busy=true;
            try
            {
                flow.Build();
                flow.StartCoroutine(flow.FinishMenu());
            }
            catch(Exception e)
            {
                adDestination=null;
                Debug.LogException(e);
                Destroy(flow);
            }
        }

        IEnumerator FinishMenu()
        {
            yield return PresentAd();
            Destroy(this);
        }

        IEnumerator PresentAd()
        {
            adDestination=null;
            advertising=true;
            AudioListener.pause=true;
            LoadingLabel(true);
            bar.Waiting();
            yield return null;
            while(!Application.isFocused)yield return null;
            var ads=gameObject.AddComponent<LevelInterstitial>();
            yield return ads.Present(()=>{
                lettering.enabled=false;
                title.enabled=true;
                title.text=T("Реклама","Advertisement");
                bar.Display(100);
            });
            Destroy(ads);
            while(!Application.isFocused)yield return null;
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
            footer.anchorMin=footer.anchorMax=footer.pivot=Vector2.one*.5f;
            footer.sizeDelta=new Vector2(920,224);
            footer.anchoredPosition=Vector2.zero;
            bar=At(footer,"Progress",40,143,840,24).gameObject.AddComponent<MarshLoadingArt>();
            bar.raycastTarget=false;
            title=Text(At(footer,"Title",0,6,920,112),"",
                68,Paper,true,TextAnchor.MiddleCenter);
            lettering=Node(footer,"Painted title").gameObject.AddComponent<RawImage>();
            lettering.raycastTarget=false;
            LoadingLabel(false);
            Illuminate(prepared);
        }

        void LoadingLabel(bool ad)
        {
            title.text=ad?T("Загрузка рекламы","Loading ad"):T("Загрузка игры","Loading game");
            title.enabled=P.english;
            lettering.enabled=!P.english;
            if(P.english)return;
            var ink=NightLettering.Loading(ad);
            lettering.texture=ink;
            lettering.rectTransform.sizeDelta=new Vector2(ink.width*.61f,ink.height*.61f);
            lettering.rectTransform.anchoredPosition=new Vector2(0,48);
        }

        void ShowError(string message)
        {
            adDestination=null;
            lettering.enabled=false;
            title.enabled=true;
            title.text=message;
            bar.gameObject.SetActive(false);
        }
        IEnumerator Transfer(string scene,bool showAd,Action failed)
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
                string destination=System.IO.Path.GetFileNameWithoutExtension(scene);
                try { load=SceneManager.LoadSceneAsync(destination); }
                catch(Exception e) {Debug.LogWarning(e.Message);}
                if(load!=null)
                {
                    // Let Unity activate the scene independently of the overlay's lifetime.
                    // A suspended or interrupted animation must never stall the load queue.
                    adDestination=showAd && LevelInterstitial.Supported?destination:null;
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
            if(error || advertising || !bar)return;
            float sceneProgress=load==null?0:Mathf.Clamp01(load.progress/.9f);
            Illuminate(preparing?prepared:sceneProgress*(enteringWorld?SceneShare:1));
        }
        void Illuminate(float progress)
        {
            bar.Display(Mathf.RoundToInt(progress*100));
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
