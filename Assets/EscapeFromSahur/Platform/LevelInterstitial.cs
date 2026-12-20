using System;
using System.Collections;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using YandexMobileAds;
using YandexMobileAds.Base;
#endif

namespace EscapeFromSahur
{
    public sealed class LevelInterstitial : MonoBehaviour
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        const string Production="R-M-20703641-1";
        const string Demo="demo-interstitial-yandex";
        const string Stamp="EscapeFromSahur.LastInterstitialUTC";
        InterstitialAdLoader loader;
        Interstitial ad;
        bool loading,displaying,shown;
        int request;
        public static bool Eligible(int games,bool continuing)
        {
            long.TryParse(PlayerPrefs.GetString(Stamp,"0"),out long last);
            return games>=3 && !continuing && DateTimeOffset.UtcNow.ToUnixTimeSeconds()-last>=300;
        }

        public IEnumerator Present(Action presenting)
        {
            int id=++request;
            loading=true;
            float deadline=Time.realtimeSinceStartup+9;
            try
            {
                loader=new InterstitialAdLoader();
                loader.LoadAd(new AdRequest(Debug.isDebugBuild?Demo:Production),
                    loaded=>{
                        if(id!=request || !loading) { loaded.Destroy(); return; }
                        ad=loaded;
                        loading=false;
                    },
                    failure=>{ if(id==request) loading=false; });
            }
            catch(Exception e) { Debug.LogWarning(e.Message); loading=false; }
            while(loading && Time.realtimeSinceStartup<deadline) yield return null;
            if(loading || ad==null || !Application.isFocused) { Release(); yield break; }

            displaying=true;
            shown=false;
            presenting();
            try
            {
                ad.OnAdDismissed+=Dismissed;
                ad.OnAdFailedToShow+=Failed;
                ad.OnAdShown+=Shown;
                ad.Show();
            }
            catch(Exception e) { Debug.LogWarning(e.Message); displaying=false; }
            deadline=Time.realtimeSinceStartup+10;
            while(displaying)
            {
                if(!shown && Application.isFocused && Time.realtimeSinceStartup>deadline) break;
                yield return null;
            }
            Release();
        }

        void Shown(object sender,EventArgs args)
        {
            if(sender!=ad || !displaying || shown) return;
            shown=true;
            PlayerPrefs.SetString(Stamp,DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString());
            PlayerPrefs.Save();
        }
        void Dismissed(object sender,EventArgs args) { if(sender==ad) displaying=false; }
        void Failed(object sender,AdFailureEventArgs args) { if(sender==ad) displaying=false; }
        void OnDestroy()=>Release();
        void Release()
        {
            request++;
            displaying=false;
            try
            {
                if(loading) loader?.CancelLoading();
                if(ad!=null)
                {
                    ad.OnAdDismissed-=Dismissed;
                    ad.OnAdFailedToShow-=Failed;
                    ad.OnAdShown-=Shown;
                    ad.Destroy();
                }
            }
            catch(Exception e) { Debug.LogWarning(e.Message); }
            loading=false;
            loader=null;
            ad=null;
        }
#else
        public static bool Eligible(int games,bool continuing)=>false;
        public IEnumerator Present(Action presenting) { yield break; }
#endif
    }
}
