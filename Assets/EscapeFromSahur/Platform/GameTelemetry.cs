using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Firebase;
using Firebase.Analytics;
using Firebase.Crashlytics;
using Firebase.Extensions;
using Firebase.Messaging;
using UnityEngine.Android;
#endif

namespace EscapeFromSahur
{
    public static class GameTelemetry
    {
        public static void Track(string name,string mode="",int night=0,int item=-1)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if(failed)return;
            if(!ready)
            {
                if(pending.Count<32)pending.Enqueue((name,mode,night,item));
                return;
            }
            try
            {
                if(item>=0)FirebaseAnalytics.LogEvent(name,"supply_id",(long)item);
                else if(night>0)FirebaseAnalytics.LogEvent(name,
                    new Parameter("difficulty",mode),new Parameter("night",(long)night));
                else FirebaseAnalytics.LogEvent(name);
            }
            catch(System.Exception e){Warn(e);}
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static readonly System.Collections.Generic.Queue<(string name,string mode,int night,int item)> pending=new();
        static bool ready,failed;
        static FirebaseApp app;
#if SAHUR_GOOGLEPLAY
        const string Store="googleplay";
#elif SAHUR_APPGALLERY
        const string Store="appgallery";
#else
        const string Store="rustore";
#endif
        static void Warn(System.Exception e)=>Debug.LogWarning("[Firebase] "+e.GetType().Name);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Initialize()
        {
            try
            {
                FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task=>
                {
                    if(task.IsCanceled || task.IsFaulted || task.Result!=DependencyStatus.Available)
                    {
                        Disable();
                        return;
                    }
                    try {app=FirebaseApp.DefaultInstance;}
                    catch(System.Exception e){Warn(e);Disable();return;}
                    try
                    {
                        Crashlytics.ReportUncaughtExceptionsAsFatal=true;
                        Crashlytics.SetCustomKey("store",Store);
                    }
                    catch(System.Exception e){Warn(e);}
                    try {FirebaseAnalytics.SetUserProperty("store",Store);}
                    catch(System.Exception e){Warn(e);}
                    ready=true;
                    while(pending.Count>0)
                    {
                        var entry=pending.Dequeue();
                        Track(entry.name,entry.mode,entry.night,entry.item);
                    }
                    try
                    {
                        FirebaseMessaging.TokenReceived+=OnToken;
                        FirebaseMessaging.MessageReceived+=OnMessage;
                        RequestNotifications();
                    }
                    catch(System.Exception e){Warn(e);}
                });
            }
            catch(System.Exception e){Warn(e);Disable();}
        }

        static void Disable()
        {
            failed=true;
            pending.Clear();
            Debug.LogWarning("[Firebase] Dependencies unavailable. Continuing without Firebase.");
        }

        static void RequestNotifications()
        {
            const string permission="android.permission.POST_NOTIFICATIONS";
            const string asked="Sahur.NotificationPermissionRequested";
            using var version=new AndroidJavaClass("android.os.Build$VERSION");
            if(version.GetStatic<int>("SDK_INT")<33 || Permission.HasUserAuthorizedPermission(permission) ||
               PlayerPrefs.HasKey(asked))return;
            Permission.RequestUserPermission(permission);
            PlayerPrefs.SetInt(asked,1);
            PlayerPrefs.Save();
        }

        static void OnToken(object sender,TokenReceivedEventArgs args)
        {
            if(Debug.isDebugBuild)Debug.Log("[Firebase] FCM registration received.");
        }

        static void OnMessage(object sender,MessageReceivedEventArgs args)
        {
            // Android displays background notifications. Keep foreground gameplay uninterrupted.
            if(!args.Message.NotificationOpened)Track("push_received_in_app");
        }
#endif
    }
}
