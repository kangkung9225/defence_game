Shader "DefenceGame/UI/Portrait Recharge Rim"
{
    Properties
    {
        _Progress ("Recharge", Range(0, 1)) = 0
        _Opacity ("Opacity", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct VertexData
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Interpolators
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            float _Progress;
            half _Opacity;

            Interpolators vert(VertexData input)
            {
                Interpolators output;
                output.position = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 frag(Interpolators input) : SV_Target
            {
                // Measure in units of portrait height so corners and stroke keep their shape.
                float2 pixelUV = max(fwidth(input.uv), 0.00001);
                float aspect = pixelUV.y / pixelUV.x;
                float2 size = float2(aspect, 1.0);
                float2 p = (input.uv - 0.5) * size;
                const float radius = 0.075;
                float2 q = abs(p) - (0.5 * size - 0.023 - radius);
                float distanceToRim = abs(length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - radius);
                float aa = max(pixelUV.y * 0.55, 0.001);
                float rail = 1.0 - smoothstep(0.021 - aa, 0.021 + aa, distanceToRim);
                float core = 1.0 - smoothstep(0.010 - aa, 0.010 + aa, distanceToRim);

                // Start at twelve o'clock and follow the rim clockwise.
                float phase = frac(atan2(p.x, p.y) / (2.0 * UNITY_PI) + 1.0);
                float lit = saturate((_Progress - phase) * 400.0 + 0.5);
                float tip = saturate(1.0 - abs(_Progress - phase) * 42.0) * lit;
                half3 railColor = lerp(half3(0.32, 0.38, 0.34), half3(0.07, 0.46, 0.49), lit);
                half3 light = lerp(half3(0.36, 0.85, 0.87), half3(0.94, 1.0, 1.0), tip);
                half3 rgb = lerp(railColor, light, core * lit);
                return half4(rgb, rail * lerp(0.40, 1.0, lit) * _Opacity) * input.color;
            }
            ENDCG
        }
    }
}
