using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static EscapeFromSahur.PlayerProfile;

namespace EscapeFromSahur
{
    internal static class GameGraphics
    {
        internal const int Auto=0,Low=1,Normal=2,Ultra=3;
        static UniversalRenderPipelineAsset runtime;
        internal static LightShadows Shadows { get; private set; }
        internal static int Current { get; private set; }
        internal static bool Lightweight=>Current==Low;
        // Choose geometry before scene construction. Automatic mode can step down
        // mid-chase without loading and rebinding the actor on the main thread.
        internal static bool CompactActor=>Lightweight || P.graphicsMode==Auto && Application.isMobilePlatform;
        static int autoCeiling=Ultra,slowSamples,fastSamples;
        static float reduction;
        static float defaultStep,defaultMaxStep;
        static int previousMode=-1;
        static bool previousEco;
        static int defaultLights;
        static bool defaultHdr;
        internal static string Selection=>P.graphicsMode==Auto
            ? LabelFor(Auto)+" ("+LabelFor(Current)+")" : LabelFor(P.graphicsMode);

        internal static string LabelFor(int mode)=>mode switch
        {
            Low=>T("Лёгкая","Low"),
            Normal=>T("Обычная","Normal"),
            Ultra=>T("Ультра","Ultra"),
            _=>T("Авто","Auto")
        };

        static int Detect(bool eco)
        {
            int memory=SystemInfo.systemMemorySize;
            int video=SystemInfo.graphicsMemorySize;
            int cores=SystemInfo.processorCount;
            if(eco || (memory>0 && memory<5600) || (cores>0 && cores<=4) ||
               (video>0 && video<1400))return Low;
            if(memory>=10500 && cores>=6 && video>=4000 &&
               SystemInfo.maxTextureSize>=8192)return Ultra;
            return Normal;
        }

        internal static void Apply(int mode,bool eco)
        {
            if(previousMode!=mode || previousEco!=eco)
            {
                previousMode=mode;
                previousEco=eco;
                autoCeiling=Ultra;
                reduction=0;
                slowSamples=fastSamples=0;
            }
            Current=mode==Auto?Mathf.Min(autoCeiling,Detect(eco)):mode;
            Shadows=eco || Current==Low?LightShadows.None:
                Current==Ultra?LightShadows.Soft:LightShadows.Hard;
            // Never change a serialized pipeline asset in the editor.
            if(!runtime)
            {
                if(GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset source)return;
                defaultStep=Time.fixedDeltaTime;
                defaultMaxStep=Time.maximumDeltaTime;
                defaultLights=source.maxAdditionalLightsCount;
                defaultHdr=source.supportsHDR;
                runtime=Object.Instantiate(source);
                runtime.hideFlags=HideFlags.DontSave;
                QualitySettings.renderPipeline=runtime;
            }
            ApplyScale();
            runtime.supportsHDR=!Lightweight && defaultHdr;
            runtime.maxAdditionalLightsCount=Lightweight?Mathf.Min(defaultLights,2):defaultLights;
            // Avoid long physics catch-up bursts after a slow frame.
            Time.fixedDeltaTime=Lightweight?1f/30:defaultStep;
            Time.maximumDeltaTime=Lightweight ? 4f/30f : defaultMaxStep;
            runtime.shadowDistance=Shadows==LightShadows.None?0:Current==Ultra?17f:10f;
            runtime.mainLightShadowmapResolution=Current==Ultra?2048:1024;
            // Mobile uses forward rendering. The desktop deferred renderer has no MSAA.
            runtime.msaaSampleCount=Current==Ultra && Application.isMobilePlatform?2:1;
        }

        static void ApplyScale()
        {
            float shortSide=Mathf.Max(1,Mathf.Min(Screen.width,Screen.height));
            float baseline=Mathf.Clamp(480f/shortSide,.38f,.5f);
            runtime.renderScale=Current switch
            {
                Low=>Mathf.Max(.32f,baseline-reduction),
                Normal=>.8f,
                _=>1f
            };
        }

        // Half-second windows. A single hitch or a paused game must not lower quality.
        internal static bool Observe(int fps)
        {
            if(!runtime || !Application.isFocused)return false;
            slowSamples=fps<26?slowSamples+1:0;
            fastSamples=fps>42 && reduction>0?fastSamples+1:0;
            if(slowSamples>=4)
            {
                slowSamples=0;
                if(P.graphicsMode==Auto && Current>Low)
                {
                    autoCeiling=Current-1;
                    Apply(Auto,P.eco);
                    return true;
                }
                if(Lightweight && runtime.renderScale>.321f)
                {
                    reduction+=.06f;
                    ApplyScale();
                }
            }
            else if(Lightweight && fastSamples>=16 && reduction>0)
            {
                fastSamples=0;
                reduction=Mathf.Max(0,reduction-.06f);
                ApplyScale();
            }
            return false;
        }
    }
}
