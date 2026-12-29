Shader "Swamp/DistantMist"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-100" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local_fragment _ _DISTANCE_LOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            float4 Vert(float3 position : POSITION) : SV_POSITION
            {
                return float4(position.xy * 2, 0.5, 1);
            }

            half4 Frag(float4 position : SV_POSITION) : SV_Target
            {
                float2 uv=GetNormalizedScreenSpaceUV(position.xy);
                float depth=LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams);
                // Geometry has already faded to the horizon before the far clip plane.
                // Leave the skybox (cleared depth) and foreground untouched.
                clip(_ProjectionParams.z-.05-depth);
                float density=1-saturate(depth*unity_FogParams.z+unity_FogParams.w);
                half fade=smoothstep(.02,.78,density);
                clip(fade-.002);
                half dark=smoothstep(.32,.98,density);
                if(density>=.98) return half4(unity_FogColor.rgb,1);

                // Radius is proportional to screen height, independent of render scale.
                float2 radius=float2(_ScaledScreenParams.y/_ScaledScreenParams.x,1)*(.001+.008*fade);
                float2 a=radius*float2(.42,.17);
                float2 b=radius*float2(-.17,.42);
                half3 blur=SampleSceneColor(uv+a)+SampleSceneColor(uv-a)
                          +SampleSceneColor(uv+b)+SampleSceneColor(uv-b);
                #if defined(_DISTANCE_LOW)
                    blur*=.25;
                #else
                    // Weight the inner samples more heavily to soften high-contrast edges.
                    float2 c=radius*float2(.83,-.34);
                    float2 d=radius*float2(.34,.83);
                    blur=(blur*2+SampleSceneColor(uv+c)+SampleSceneColor(uv-c)
                                +SampleSceneColor(uv+d)+SampleSceneColor(uv-d)
                                +SampleSceneColor(uv)*2)/14;
                #endif
                return half4(lerp(blur,unity_FogColor.rgb,dark),fade);
            }
            ENDHLSL
        }
    }
}
