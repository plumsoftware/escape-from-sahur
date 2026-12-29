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
            if(eco || (memory>0 && memory<4000) || (cores>0 && cores<4) ||
               (video>0 && video<1024))return Low;
            if(memory>=7500 && cores>=6 && video>=3000 &&
               SystemInfo.maxTextureSize>=8192)return Ultra;
            return Normal;
        }

        internal static void Apply(int mode,bool eco)
        {
            Current=mode==Auto?Detect(eco):mode;
            Shadows=eco || Current==Low?LightShadows.None:
                Current==Ultra?LightShadows.Soft:LightShadows.Hard;
            // Never change a serialized pipeline asset in the editor.
            if(!runtime)
            {
                if(GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset source)return;
                runtime=Object.Instantiate(source);
                runtime.hideFlags=HideFlags.DontSave;
                QualitySettings.renderPipeline=runtime;
            }
            runtime.renderScale=Current switch { Low=>.65f,Normal=>.8f,_=>1f };
            runtime.shadowDistance=Shadows==LightShadows.None?0:Current==Ultra?17f:10f;
            runtime.mainLightShadowmapResolution=Current==Ultra?2048:1024;
            // Mobile uses forward rendering. The desktop deferred renderer has no MSAA.
            runtime.msaaSampleCount=Current==Ultra && Application.isMobilePlatform?2:1;
        }
    }
}
