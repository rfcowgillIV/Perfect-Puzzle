// A lit, shadow-casting sprite shader for the 3D (Forward+) renderer.
//
// Why this exists at all:
//
// HD-2D is sprites standing up inside a real 3D scene - Octopath Traveler, not
// a 2D game. That means the sprites have to take part in 3D lighting: receive
// light from a point lamp across the room, and drop a shadow on the floor so
// they look like they are standing on it rather than floating in front of it.
//
// URP's own Lit shader cannot be used directly, because SpriteRenderer binds
// its texture to _MainTex while URP/Lit reads _BaseMap. The sprite would come
// out untextured. This shader declares _MainTex so SpriteRenderer's binding
// lands where the lighting expects it.
//
// It is OPAQUE with alpha clipping rather than transparent, which is the whole
// trick. Transparent surfaces cannot cast shadows or write depth, so they get
// no shadows and no depth of field. Pixel art has hard alpha edges with nothing
// in between, so clipping costs us nothing: there is no soft edge to lose.
// Being opaque also means depth of field works, which is what sells the
// diorama.
Shader "PerfectPuzzle/HD2D Sprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.5

        // Sprites are flat planes, so their true normal faces the camera and
        // they would light almost identically from every direction. Leaning the
        // shading normal upward gives them a little roundness and lets floor
        // light wrap onto them. 0 = flat billboard, 1 = fully upward.
        _NormalLean ("Normal Lean", Range(0,1)) = 0.45

        // Stops a sprite going pitch black where no lamp reaches it. Pixel art
        // reads badly in true darkness - the silhouette vanishes.
        _MinLight ("Minimum Light", Range(0,1)) = 0.18

        // The most light it will take. Only for somebody carrying a lantern a
        // foot from his own face; everybody else is nowhere near it.
        _Cap ("Maximum Light", Float) = 100

        [HideInInspector] _Surface ("__surface", Float) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "TransparentCutout"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "AlphaTest"
            "IgnoreProjector" = "True"
        }

        // ------------------------------------------------------------------
        // Main lit pass
        // ------------------------------------------------------------------
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            // Two-sided: a sprite seen from behind should still draw, and the
            // walk sheet mirrors frames rather than rotating them.
            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _FORWARD_PLUS
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4  _Color;
                half   _Cutoff;
                half   _NormalLean;
                half   _MinLight;
                half   _Cap;
            CBUFFER_END

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float3 positionWS  : TEXCOORD1;
                float3 normalWS    : TEXCOORD2;
                float4 color       : COLOR;
                float  fogCoord    : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert (Attributes IN)
            {
                Varyings OUT = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                VertexPositionInputs p = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = p.positionCS;
                OUT.positionWS = p.positionWS;
                OUT.uv         = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.color      = IN.color;
                OUT.fogCoord   = ComputeFogFactor(p.positionCS.z);

                // The quad's own normal points at the camera. Blend it toward
                // straight up so lamps placed around the room actually shape
                // the sprite instead of lighting it evenly.
                float3 faceWS = normalize(TransformObjectToWorldNormal(float3(0, 0, -1)));
                OUT.normalWS  = normalize(lerp(faceWS, float3(0, 1, 0), _NormalLean));
                return OUT;
            }

            half4 frag (Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);

                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv) * IN.color * _Color;
                clip(tex.a - _Cutoff);

                // Forward+ resolves additional lights through a screen-space
                // light grid, and the LIGHT_LOOP macros read that grid off an
                // InputData in scope. Filling one properly is not optional
                // boilerplate - without normalizedScreenSpaceUV the loop reads
                // the wrong cluster and lamps light the wrong parts of the room.
                InputData inputData = (InputData)0;
                inputData.positionWS = IN.positionWS;
                inputData.normalWS   = IN.normalWS;
                inputData.viewDirectionWS =
                    normalize(GetWorldSpaceViewDir(IN.positionWS));
                inputData.shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                inputData.normalizedScreenSpaceUV =
                    GetNormalizedScreenSpaceUV(IN.positionCS);
                inputData.positionCS = IN.positionCS;

                Light main = GetMainLight(inputData.shadowCoord);

                half3 lighting = main.color * main.shadowAttenuation *
                                 saturate(dot(IN.normalWS, main.direction));

                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, IN.positionWS, half4(1,1,1,1));
                    lighting += l.color * l.distanceAttenuation * l.shadowAttenuation *
                                saturate(dot(IN.normalWS, l.direction));
                LIGHT_LOOP_END
                #endif

                // Ambient, plus a floor so nothing becomes an unreadable hole.
                half3 ambient = SampleSH(IN.normalWS);
                lighting = min(max(lighting + ambient, _MinLight.xxx), _Cap.xxx);

                half3 rgb = tex.rgb * lighting;
                rgb = MixFog(rgb, IN.fogCoord);
                return half4(rgb, 1);
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        // Shadow caster - this is the pass that puts characters ON the floor
        // ------------------------------------------------------------------
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            Cull Off
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex shadowVert
            #pragma fragment shadowFrag
            #pragma target 2.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4  _Color;
                half   _Cutoff;
                half   _NormalLean;
                half   _MinLight;
                half   _Cap;
            CBUFFER_END

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            float3 _LightDirection;

            struct SAttributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct SVaryings   { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            SVaryings shadowVert (SAttributes IN)
            {
                SVaryings OUT;
                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);

                // A billboard has no meaningful normal for bias, so bias along
                // the light instead. Without this the sprite shadow-acnes
                // against its own quad.
                float3 normalWS = -_LightDirection;
                OUT.positionCS = TransformWorldToHClip(
                    ApplyShadowBias(positionWS, normalWS, _LightDirection));

                #if UNITY_REVERSED_Z
                OUT.positionCS.z = min(OUT.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                OUT.positionCS.z = max(OUT.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif

                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                return OUT;
            }

            half4 shadowFrag (SVaryings IN) : SV_Target
            {
                half a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv).a;
                clip(a - _Cutoff);
                return 0;
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        // Depth - required for depth of field to see these sprites at all
        // ------------------------------------------------------------------
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex depthVert
            #pragma fragment depthFrag
            #pragma target 2.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4  _Color;
                half   _Cutoff;
                half   _NormalLean;
                half   _MinLight;
                half   _Cap;
            CBUFFER_END

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            struct DAttributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct DVaryings   { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            DVaryings depthVert (DAttributes IN)
            {
                DVaryings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                return OUT;
            }

            half4 depthFrag (DVaryings IN) : SV_Target
            {
                half a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv).a;
                clip(a - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
    }

    Fallback "Universal Render Pipeline/Unlit"
}
