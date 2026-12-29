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
            #pragma multi_compile_local_fragment _ SWAMP_LOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _MoonDir;
            CBUFFER_END
            struct Varyings
            {
                float4 position:SV_POSITION;
                float3 ray:TEXCOORD0;
                float4 wind:TEXCOORD1;
                half3 tint:TEXCOORD2;
            };
            Varyings Vert(float3 position:POSITION)
            {
                Varyings o;
                o.position=TransformObjectToHClip(position);
                o.ray=position;
                float time=_Time.y;
                o.wind=time*float4(.034,.009,.057,-.014);
                half shift=.5+.5*sin(time*.089);
                o.tint=lerp(half3(.008,.015,.032),half3(.016,.012,.030),shift);
                return o;
            }

            // Four lattice corners at once. Keep the hash in full precision on mobile.
            float4 Hash4(float4 n)
            {
                n=frac(n*.1031);
                n*=n+33.33;
                return frac(n*(n+n));
            }
            half CloudNoise(float2 p)
            {
                float2 cell=floor(p);
                half2 f=frac(p);
                f=f*f*(3-2*f);
                float key=dot(cell,float2(1,157));
                half4 v=Hash4(key+float4(0,1,157,158));
                half2 rows=lerp(v.xz,v.yw,f.x);
                return lerp(rows.x,rows.y,f.y);
            }
            half4 Frag(Varyings input):SV_Target
            {
                float3 d=normalize(input.ray);
                float radius=length(d-_MoonDir.xyz);
                // Keep the horizon and distant geometry at exactly the same tint.
                half haze=smoothstep(.08,.72,d.y);
                half3 sky=lerp(unity_FogColor.rgb,half3(.001,.002,.009),haze);
                half glow=.09*exp(-radius*16)+.022*exp(-radius*4);
                half disc=1-smoothstep(.021,.023,radius);
                #if defined(SWAMP_LOW)
                return half4(sky+half3(.59,.76,1)*(glow+disc*.85),1);
                #else
                // Project the whole dome continuously, fading into the existing horizon fog.
                float2 dome=d.xz/(.32+max(d.y,0.0));
                half horizon=smoothstep(.02,.29,d.y);
                float2 p=dome*float2(3.2,5.1)+input.wind.xy;
                half broad=CloudNoise(p);
                half mistBand=smoothstep(.015,.19,d.y)*(1-smoothstep(.19,.46,d.y));
                sky=lerp(sky,unity_FogColor.rgb,broad*mistBand*.48);
                half detail=CloudNoise(float2(p.x-p.y,p.x+p.y)*1.74);
                half wisps=CloudNoise(dome*float2(5.2,12.4)+input.wind.zw);
                half bank=smoothstep(.36,.73,broad*.68+detail*.32);
                half veil=smoothstep(.46,.79,wisps);
                half cloud=horizon*(bank+(1-bank)*veil*.42);

                // Fixed star positions, with independent slow changes in brightness.
                float2 grid=dome*34;
                float2 tile=floor(grid);
                half4 seed=Hash4(dot(tile,float2(1,293))+float4(0,17,53,89));
                half2 delta=frac(grid)-(.18+.64*seed.xy);
                half pointLight=saturate(1-dot(delta,delta)*135);
                half twinkle=abs(frac(seed.w+input.wind.x*3)*2-1);
                half stars=step(.946,seed.z)*pointLight*pointLight*(.055+.065*twinkle);
                stars*=smoothstep(.15,.55,d.y)*(1-cloud);

                half3 moon=half3(.59,.76,1);
                half rim=cloud*(1-cloud)*4;
                sky+=input.tint*(cloud*.64+rim*.36);
                sky+=moon*(stars+glow*(1-.52*cloud+.34*rim)+disc*.85*(1-.86*cloud));
                return half4(sky,1);
                #endif
            }
            ENDHLSL
        }
    }
}
