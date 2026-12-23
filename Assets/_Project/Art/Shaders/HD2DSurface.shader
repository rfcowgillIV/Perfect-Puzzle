// Walls, floors and furniture for the rebuilt rooms.
//
// The sibling of HD2DSprite, for things that are really there. Same lighting,
// same minimum so nothing becomes a hole, plus the three things a sprite has
// no use for: a normal map so floorboards have edges, occlusion baked into
// vertex colour so furniture sits in its own shadow, and emission for the
// parts that are on fire.
//
// The normal map is decoded by hand (xyz * 2 - 1) from an ordinary linear
// texture. Unity's own normal-map import packs channels differently per
// platform, and a mismatch there is silent and only on the web build.
Shader "PerfectPuzzle/HD2D Surface"
{
    Properties
    {
        [MainTexture] _MainTex ("Texture", 2D) = "white" {}
        [NoScaleOffset] _NormalTex ("Normals (linear rgb)", 2D) = "grey" {}
        _Bump ("Normal strength", Range(0,2)) = 0
        _Emit ("Emission", Range(0,8)) = 0
        _Lit ("How much lamps matter", Range(0,1)) = 1
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.5
        _MinLight ("Minimum Light", Range(0,1)) = 0.05
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
        float4 _MainTex_ST;
        half _Bump, _Emit, _Lit, _Cutoff, _MinLight;
    CBUFFER_END
    TEXTURE2D(_MainTex);   SAMPLER(sampler_MainTex);
    TEXTURE2D(_NormalTex); SAMPLER(sampler_NormalTex);
    ENDHLSL

    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "IgnoreProjector"="True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct A { float4 pos : POSITION; float3 n : NORMAL; float4 t : TANGENT; float2 uv : TEXCOORD0; half4 c : COLOR; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; half3 n : TEXCOORD2; half4 t : TEXCOORD3; half4 c : COLOR; float fog : TEXCOORD4; };

            V vert (A i)
            {
                V o = (V)0;
                VertexPositionInputs p = GetVertexPositionInputs(i.pos.xyz);
                o.cs = p.positionCS; o.ws = p.positionWS;
                o.uv = TRANSFORM_TEX(i.uv, _MainTex);
                o.n = TransformObjectToWorldNormal(i.n);
                o.t = half4(TransformObjectToWorldDir(i.t.xyz), i.t.w);
                o.c = i.c;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag (V i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                clip(tex.a - _Cutoff);

                half3 n = normalize(i.n);
                half3 t = normalize(i.t.xyz);
                half3 b = cross(n, t) * i.t.w;
                half3 m = SAMPLE_TEXTURE2D(_NormalTex, sampler_NormalTex, i.uv).xyz * 2 - 1;
                n = normalize(n * max(m.z, 0.2) + (t * m.x + b * m.y) * _Bump);

                // Forward+ finds lamps through a screen grid it reads off this.
                InputData inputData = (InputData)0;
                inputData.positionWS = i.ws;
                inputData.normalWS = n;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.ws);
                inputData.shadowCoord = TransformWorldToShadowCoord(i.ws);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs);
                inputData.positionCS = i.cs;

                Light key = GetMainLight(inputData.shadowCoord);
                half3 light = key.color * key.shadowAttenuation * saturate(dot(n, key.direction));

                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, i.ws, half4(1,1,1,1));
                    light += l.color * l.distanceAttenuation * l.shadowAttenuation * saturate(dot(n, l.direction));
                LIGHT_LOOP_END
                #endif

                light = max(light + SampleSH(n), _MinLight.xxx) * i.c.rgb;
                half3 rgb = tex.rgb * (light * _Lit + _Emit);
                // Things that make their own light are not dimmed by the air.
                return half4(lerp(rgb, MixFog(rgb, i.fog), _Lit), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert (A i)
            {
                V o;
                float3 ws = TransformObjectToWorld(i.pos.xyz);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 d = normalize(_LightPosition - ws);
                #else
                float3 d = _LightDirection;
                #endif
                o.cs = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, TransformObjectToWorldNormal(i.n), d)));
                o.uv = TRANSFORM_TEX(i.uv, _MainTex);
                return o;
            }
            half4 frag (V i) : SV_Target { clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - _Cutoff); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert (A i) { V o; o.cs = TransformObjectToHClip(i.pos.xyz); o.uv = TRANSFORM_TEX(i.uv, _MainTex); return o; }
            half4 frag (V i) : SV_Target { clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - _Cutoff); return i.cs.z; }
            ENDHLSL
        }
    }
    Fallback Off
}
