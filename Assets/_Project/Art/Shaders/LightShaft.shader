// Moonlight you can see in the air. One additive card, drawn from maths
// rather than a texture so there is nothing to import wrongly: bright at the
// window, gone by the floor, soft at both sides, with the window's glazing
// bars left as faint stripes.
Shader "PerfectPuzzle/Light Shaft"
{
    Properties { _Tint ("Colour", Color) = (0.45,0.65,1,1)  _Strength ("Strength", Range(0,2)) = 0.25  _Flat ("Lying on the floor", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Strength, _Flat;
            CBUFFER_END
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert (A i) { V o; o.cs = TransformObjectToHClip(i.pos.xyz); o.uv = i.uv; return o; }
            half4 frag (V i) : SV_Target
            {
                half side = saturate(min(i.uv.x, 1 - i.uv.x) * 5);
                half fall = pow(saturate(i.uv.y), 1.2);
                half bars = 0.78 + 0.22 * sin(i.uv.x * 25 + sin(_Time.y * 0.15) * 0.6);
                half2 e = saturate(min(i.uv, 1 - i.uv) * 9);
                return half4(_Tint.rgb * _Strength * lerp(side * fall * bars, e.x * e.y, _Flat), 0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
