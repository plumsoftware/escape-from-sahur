Shader "Swamp/NightSky"
{
    Properties { _MoonDir ("Moon direction", Vector) = (0,1,0,0) }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _MoonDir;
            CBUFFER_END
            struct Varyings { float4 position:SV_POSITION; float3 ray:TEXCOORD0; };
            Varyings Vert(float3 position:POSITION)
            {
                Varyings o;
                o.position=TransformObjectToHClip(position);
                o.ray=position;
                return o;
            }
            half4 Frag(Varyings input):SV_Target
            {
                float3 d=normalize(input.ray);
                float radius=length(d-_MoonDir.xyz);
                half3 sky=lerp(unity_FogColor.rgb,half3(.001,.002,.009),smoothstep(0,.82,d.y));
                half glow=.09*exp(-radius*16)+.022*exp(-radius*4);
                half disc=1-smoothstep(.021,.023,radius);
                half veil=.84+.1*sin(d.z*45+d.x*12)+.06*sin(d.y*115+d.x*31);
                return half4(sky+half3(.59,.76,1)*(glow+disc*.85)*veil,1);
            }
            ENDHLSL
        }
    }
}
