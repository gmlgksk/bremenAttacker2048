// 브레멘타격대 - 선택적 글로우 스프라이트 셰이더.
// Sprites/Default와 동일하게 그리되, _GlowIntensity > 0이면 알파 모양대로 HDR 발광을 더한다.
// URP Bloom(임계값 1)과 조합: 발광값이 1을 넘는 픽셀만 빛나므로 이 머티리얼 + 강도 > 0인
// 스프라이트만 글로우가 걸린다. 강도 0이면 Sprites/Default와 완전히 같은 결과.
// 개별 제어는 TileView.SetGlow(MaterialPropertyBlock) 사용 — 머티리얼 인스턴스가 늘지 않는다.

Shader "Bremen/SpriteGlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HDR] _GlowColor ("Glow Color", Color) = (1,1,1,1)
        _GlowIntensity ("Glow Intensity", Range(0, 10)) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            half4 _GlowColor;      // HDR(>1) 값을 담아야 하므로 fixed가 아닌 half
            float _GlowIntensity;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = IN.texcoord;
                OUT.color = IN.color * _Color;
                return OUT;
            }

            half4 frag(v2f IN) : SV_Target
            {
                half4 c = tex2D(_MainTex, IN.texcoord) * IN.color;
                c.rgb *= c.a;                                    // 프리멀티플라이(Sprites/Default와 동일)
                c.rgb += c.a * _GlowColor.rgb * _GlowIntensity;  // 알파 모양을 따라 HDR 발광 추가
                return c;
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}
