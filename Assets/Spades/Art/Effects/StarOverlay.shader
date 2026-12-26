Shader "Spades/UI/Star Overlay"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.position = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            half4 frag(Varyings input) : SV_Target
            {
                // Each quad spans one UV unit, separated by a one-unit guard band.
                float kind = floor(input.uv.x * 0.5);
                float2 uv = input.uv - float2(kind * 2.0, 0.0);
                half2 p = abs(uv * 2.0 - 1.0);
                half mask = 0.0;
                if (kind == 0.0)
                {
                    // Fold the five symmetrical sectors onto one tip and its adjacent notch.
                    float2 q = uv * 2.0 - 1.0;
                    q.x = abs(q.x);
                    const float2 axis = float2(0.951057, 0.309017);
                    q -= 2.0 * max(0.0, dot(q, float2(axis.y, -axis.x))) * float2(axis.y, -axis.x);
                    q.x = abs(q.x);
                    const float2 edgeNormal = float2(0.809017, -0.587785);
                    q -= 2.0 * max(0.0, dot(q, edgeNormal)) * edgeNormal;
                    q.x = abs(q.x);
                    float edge = q.y + 2.5 * q.x;
                    mask = 1.0 - smoothstep(0.84, 0.98, edge);
                }
                else if (kind == 1.0)
                {
                    half falloff = saturate(1.0 - dot(p,p));
                    mask = falloff * falloff * falloff;
                }
                else if (kind == 2.0)
                {
                    half edge = abs(length(p) - 0.94);
                    mask = 1.0 - smoothstep(0.006, 0.025, edge);
                }
                else if (kind == 3.0)
                    mask = 1.0 - smoothstep(0.83, 1.0, max(p.x, p.y));
                else if (kind == 4.0)
                    mask = 1.0 - smoothstep(0.52, 1.0, p.x + p.y);
                return half4(input.color.rgb, input.color.a * mask);
            }
            ENDHLSL
        }
    }
}
