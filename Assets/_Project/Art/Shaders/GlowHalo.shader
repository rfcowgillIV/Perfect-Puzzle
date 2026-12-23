// The soft ball of light round a flame.
//
// Bloom does this too, but bloom is the first thing to go on a phone and it
// spreads from whatever happens to be bright. These sit exactly where the
// flames are. Every halo in a room is one mesh: each corner arrives at the
// flame's own position and is pushed outward here, in the camera's space, so
// they face the camera from anywhere without a script turning them.
Shader "PerfectPuzzle/Glow Halo"
{
    Properties { _Tint ("Colour", Color) = (1,0.62,0.28,1)  _Strength ("Strength", Range(0,2)) = 0.30 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+20" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True" }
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
                half _Strength;
            CBUFFER_END
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; float2 size : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half flicker : TEXCOORD1; };
            V vert (A i)
            {
                V o;
                float3 ws = TransformObjectToWorld(i.pos.xyz);
                float3 vs = TransformWorldToView(ws);
                vs.xy += (i.uv - 0.5) * 2 * i.size.x;
                vs.z += 0.25;                      // clear of the wall it hangs on
                o.cs = TransformWViewToHClip(vs);
                o.uv = i.uv;
                float t = _Time.y + dot(ws, float3(3.1, 1.7, 5.3));
                o.flicker = 0.90 + 0.06 * sin(t * 7.3) + 0.04 * sin(t * 12.7);
                return o;
            }
            half4 frag (V i) : SV_Target
            {
                half d = saturate(1 - length(i.uv - 0.5) * 2);
                return half4(_Tint.rgb * (_Strength * i.flicker * d * d * d), 0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
