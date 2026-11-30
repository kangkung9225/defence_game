Shader "DefenceGame/UI/Portrait Cooldown"
{
    Properties
    {
        [PerRendererData] _MainTex ("Portrait", 2D) = "white" {}
        _Muted ("Muted amount", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Interpolators
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            half _Muted;

            Interpolators vert(appdata_full v)
            {
                Interpolators output;
                output.position = UnityObjectToClipPos(v.vertex);
                output.uv = v.texcoord.xy;
                output.color = v.color;
                return output;
            }

            half4 frag(Interpolators input) : SV_Target
            {
                half4 portrait = tex2D(_MainTex, input.uv);
                half luminance = dot(portrait.rgb, half3(0.2126, 0.7152, 0.0722));
                half3 ink = luminance * half3(0.47, 0.56, 0.55);
                portrait.rgb = lerp(portrait.rgb, ink, _Muted);
                return portrait * input.color;
            }
            ENDCG
        }
    }
}
