using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using static EscapeFromSahur.PlayerProfile;

namespace EscapeFromSahur
{
    public sealed class ScreenTransition : MonoBehaviour
    {
        public static bool Busy { get; private set; }
        string title;
        AsyncOperation load;
        bool previousPause;
        float previousVolume;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState()=>Busy=false;

        public static void Open(GameObject host,string scene,bool level=false,bool continuing=false,Action failed=null)
        {
            if(Busy) return;
            Busy=true;
            var flow=host.AddComponent<ScreenTransition>();
            flow.previousPause=AudioListener.pause;
            flow.previousVolume=AudioListener.volume;
            flow.StartCoroutine(flow.Transfer(scene,level,continuing,failed));
        }

        IEnumerator Transfer(string scene,bool level,bool continuing,Action failed)
        {
            title=T("Подготовка","Preparing");
            AudioListener.volume=0;
            AudioListener.pause=true;
            yield return null;
            if(Application.CanStreamedLevelBeLoaded(scene) || Application.CanStreamedLevelBeLoaded(System.IO.Path.GetFileNameWithoutExtension(scene)))
            {
                if(level && LevelInterstitial.Eligible(P.games,continuing))
                {
                    title=T("Загрузка рекламы","Loading ad");
                    yield return null;
                    var ads=gameObject.AddComponent<LevelInterstitial>();
                    yield return ads.Present(()=>title=T("Реклама","Advertisement"));
                    Destroy(ads);
                    while(!Application.isFocused) yield return null;
                }
                title=level?T("Загрузка пансионата","Loading manor"):T("Загрузка меню","Loading menu");
                yield return null;
                try { load=SceneManager.LoadSceneAsync(System.IO.Path.GetFileNameWithoutExtension(scene)); }
                catch(Exception e) { Debug.LogWarning(e.Message); }
                if(load!=null) yield break;
            }
            title=T("Сцена недоступна. Повторите переход.","Scene unavailable. Try again.");
            yield return new WaitForSecondsRealtime(2);
            failed?.Invoke();
            Destroy(this);
        }

        void OnDestroy()
        {
            Busy=false;
            AudioListener.volume=previousVolume;
            AudioListener.pause=load==null && previousPause;
        }

        void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint) return;
            int previousDepth=GUI.depth;
            GUI.depth=-100;
            float w=Screen.width,h=Screen.height,s=Mathf.Min(w/1280,h/720);
            s=Mathf.Max(s,.01f);
            void Bar(float x,float y,float width,float height,Color32 color)
            {
                GUI.color=color;
                GUI.DrawTexture(new Rect(w/2+x*s,h/2+y*s,width*s,height*s),Texture2D.whiteTexture);
            }
            Bar(-w/(2*s),-h/(2*s),w/s,h/s,new Color32(4,6,9,230));
            Bar(-320,-95,640,190,new Color32(28,29,34,255));
            Bar(-275,38,550,6,new Color32(74,70,72,255));
            float offset=load==null?Mathf.PingPong(Time.unscaledTime*340,440):0;
            Bar(-275+offset,38,load==null?110:550*Mathf.Clamp01(load.progress/.9f),6,new Color32(212,73,71,255));
            GUI.color=Color.white;
            var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=Mathf.RoundToInt(28*s),wordWrap=true};
            style.normal.textColor=Color.white;
            GUI.Label(new Rect(w/2-300*s,h/2-80*s,600*s,105*s),title,style);
            GUI.depth=previousDepth;
        }
    }
}
