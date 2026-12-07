Shader "Aurelia/UI/GoldSheen"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _SheenColor ("Sheen Color", Color) = (1.0, 0.86, 0.45, 0.35)
        _SheenSpeed ("Sheen Speed", Float) = 0.65
        _SheenWidth ("Sheen Width", Float) = 0.14
        _SheenInterval ("Sheen Pause Ratio", Float) = 2.6
        _RimStrength ("Rim Highlight", Float) = 0.22

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile __ UNITY_UI_CLIP_RECT
            #pragma multi_compile __ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex        : SV_POSITION;
                fixed4 color         : COLOR;
                float2 texcoord      : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float4 _MainTex_ST;
            fixed4 _SheenColor;
            float _SheenSpeed;
            float _SheenWidth;
            float _SheenInterval;
            float _RimStrength;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 baseCol = (tex2D(_MainTex, i.texcoord) + _TextureSampleAdd) * i.color;

                // Periodic diagonal metallic sheen sweep
                float cycle = frac(_Time.y * _SheenSpeed / max(0.5, _SheenInterval)) * _SheenInterval;
                float sweepPos = lerp(-0.4, 1.8, saturate(cycle));
                float diag = i.texcoord.x + i.texcoord.y * 0.45;
                float band = 1.0 - smoothstep(0.0, max(0.001, _SheenWidth), abs(diag - sweepPos));

                // Subtle top-edge specular rim
                float topRim = smoothstep(0.84, 1.0, i.texcoord.y) * _RimStrength;
                baseCol.rgb += _SheenColor.rgb * (band * _SheenColor.a + topRim) * baseCol.a;

                #ifdef UNITY_UI_CLIP_RECT
                baseCol.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(baseCol.a - 0.001);
                #endif

                return baseCol;
            }
            ENDCG
        }
    }
}
