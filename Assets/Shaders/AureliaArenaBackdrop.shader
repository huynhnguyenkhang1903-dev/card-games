Shader "Aurelia/UI/ArenaBackdrop"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _ThemeMode ("Theme Mode (0=AshPlains, 1=Magma, 2=Eclipse)", Float) = 0
        _Aspect ("Aspect Ratio", Float) = 1.7778
        _TimeScale ("Animation Speed", Float) = 1.0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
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
            #pragma target 3.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile __ UNITY_UI_CLIP_RECT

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
                float2 uv            : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float4 _ClipRect;
            float _ThemeMode;
            float _Aspect;
            float _TimeScale;

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float fbm(float2 p)
            {
                float v = 0.0;
                float amp = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    v += amp * noise2D(p);
                    p = p * 2.04 + float2(1.7, 9.2);
                    amp *= 0.5;
                }
                return v;
            }

            v2f vert(appdata_t v)
            {
                v2f o;
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float t = _Time.y * _TimeScale;

                // Theme palettes
                float isMagma = saturate(1.0 - abs(_ThemeMode - 1.0));
                float isEclipse = saturate(1.0 - abs(_ThemeMode - 2.0));
                float isAsh = saturate(1.0 - isMagma - isEclipse);

                float3 skyTop = isAsh * float3(0.03, 0.05, 0.11)
                              + isMagma * float3(0.07, 0.02, 0.03)
                              + isEclipse * float3(0.06, 0.03, 0.12);

                float3 horizonCol = isAsh * float3(0.11, 0.22, 0.30)
                                  + isMagma * float3(0.36, 0.10, 0.05)
                                  + isEclipse * float3(0.24, 0.13, 0.34);

                float3 accentGlow = isAsh * float3(0.22, 0.72, 0.92)
                                  + isMagma * float3(1.00, 0.44, 0.12)
                                  + isEclipse * float3(0.95, 0.72, 0.26);

                float3 floorDark = isAsh * float3(0.04, 0.07, 0.12)
                                 + isMagma * float3(0.08, 0.04, 0.04)
                                 + isEclipse * float3(0.05, 0.04, 0.10);

                float horizonY = 0.56;

                // 1. Atmospheric Sky & Rolling Mist
                float skyMask = smoothstep(horizonY - 0.08, 1.0, uv.y);
                float3 col = lerp(horizonCol, skyTop, saturate((uv.y - horizonY) / (1.0 - horizonY)));

                float mist = fbm(float2(uv.x * 3.5 + t * 0.035, uv.y * 2.5 - t * 0.015));
                col = lerp(col, horizonCol * 1.35 + accentGlow * 0.12, mist * 0.42 * skyMask);

                // 2. Fractured Eclipse / Celestial Sun Disc above horizon
                float2 sunCenter = float2(0.50, 0.74);
                float2 sunDelta = float2((uv.x - sunCenter.x) * _Aspect, uv.y - sunCenter.y);
                float sunDist = length(sunDelta);
                float sunCorona = exp(-sunDist * 5.6) * 0.40;
                float sunRing = (1.0 - smoothstep(0.115, 0.138, sunDist)) * smoothstep(0.078, 0.102, sunDist);
                float fracture = 1.0 - smoothstep(0.004, 0.012, abs(sunDelta.x + sunDelta.y * 0.32 - 0.008));
                float sunCore = (1.0 - smoothstep(0.075, 0.095, sunDist)) * (1.0 - fracture * 0.85);

                col += accentGlow * (sunCorona * 0.65 + sunRing * 0.38) * step(horizonY - 0.06, uv.y);
                col += lerp(accentGlow, float3(0.95, 0.92, 0.84), 0.35) * sunCore * 0.24;

                // 3. Volumetric Diagonal God-Rays
                float rayCoord = (uv.x - 0.5) * 1.6 - (uv.y - 0.85) * 0.55;
                float rays = sin(rayCoord * 18.0 + t * 0.35) * 0.5 + 0.5;
                rays *= sin(rayCoord * 7.5 - t * 0.22) * 0.5 + 0.5;
                float rayFade = smoothstep(0.15, 0.92, uv.y) * exp(-abs(uv.x - 0.5) * 1.4);
                col += accentGlow * rays * rayFade * 0.13;

                // 4. Distant Gothic Spires & Flanking Ruined Pillars Silhouette
                float edgeFocus = smoothstep(0.18, 0.48, abs(uv.x - 0.5));
                float spireNoise = noise2D(float2(floor(uv.x * 28.0), 3.0));
                float spireHeight = horizonY + (0.04 + spireNoise * 0.22) * edgeFocus;
                float inSpires = (1.0 - smoothstep(spireHeight - 0.01, spireHeight + 0.015, uv.y)) * smoothstep(horizonY - 0.02, horizonY + 0.04, uv.y);
                col = lerp(col, skyTop * 0.55 + horizonCol * 0.22, inSpires * 0.72);

                // Side framing columns (left and right flanks only, leaving center completely open)
                float pillarL = (1.0 - smoothstep(0.070, 0.085, uv.x)) + (1.0 - smoothstep(0.155, 0.165, abs(uv.x - 0.135))) * 0.4;
                float pillarR = smoothstep(0.915, 0.930, uv.x) + (1.0 - smoothstep(0.155, 0.165, abs(uv.x - 0.865))) * 0.4;
                float pillarMask = saturate(max(pillarL, pillarR)) * smoothstep(0.05, 0.30, uv.y);
                float stoneTex = fbm(float2(uv.x * 16.0, uv.y * 12.0));
                float3 pillarCol = floorDark * (0.55 + stoneTex * 0.45) + accentGlow * (0.05 * (1.0 - edgeFocus));
                col = lerp(col, pillarCol, pillarMask * 0.78);

                // 5. Perspective Stone Battleground Floor (uv.y < horizonY)
                if (uv.y < horizonY)
                {
                    float depth = saturate((horizonY - uv.y) / horizonY);
                    float persp = 1.0 / (0.18 + depth * 1.45);
                    float2 floorUV = float2((uv.x - 0.5) * _Aspect * persp, persp * 1.6);

                    float tileNoise = fbm(floorUV * 2.2);
                    float2 tileGrid = abs(frac(floorUV * 1.15) - 0.5);
                    float seam = smoothstep(0.46, 0.495, max(tileGrid.x, tileGrid.y));

                    float3 stoneFloor = lerp(horizonCol * 0.42, floorDark, smoothstep(0.0, 0.65, depth));
                    stoneFloor *= (0.82 + tileNoise * 0.34);

                    // Glowing cracks / rune seams in the floor
                    float crackNoise = abs(fbm(floorUV * 3.1 + 1.4) - 0.5);
                    float cracks = (1.0 - smoothstep(0.006, 0.032, crackNoise)) * (0.55 + 0.45 * sin(t * 1.8 + floorUV.x));
                    float veinStrength = isMagma * 0.95 + isAsh * 0.38 + isEclipse * 0.52;

                    stoneFloor = lerp(stoneFloor, floorDark * 0.45, seam * 0.65);
                    stoneFloor += accentGlow * cracks * veinStrength * (0.35 + 0.65 * (1.0 - depth * 0.4));

                    // Center Arcane Arena Ring projected on floor
                    float2 arenaDelta = float2((uv.x - 0.5) * 1.35, (uv.y - 0.35) * 2.55);
                    float arenaDist = length(arenaDelta);
                    float outerRing = 1.0 - smoothstep(0.004, 0.022, abs(arenaDist - 0.64));
                    float innerRing = 1.0 - smoothstep(0.003, 0.016, abs(arenaDist - 0.42));
                    float angle = atan2(arenaDelta.y, arenaDelta.x);
                    float runeTicks = smoothstep(0.75, 0.95, sin(angle * 16.0 + t * 0.45)) * (1.0 - smoothstep(0.01, 0.035, abs(arenaDist - 0.53)));
                    float centerSoftGlow = exp(-arenaDist * arenaDist * 2.6) * 0.24;

                    float sigilPulse = 0.72 + 0.28 * sin(t * 1.6);
                    stoneFloor += accentGlow * (outerRing * 0.45 + innerRing * 0.35 + runeTicks * 0.42 + centerSoftGlow) * sigilPulse;

                    // Horizon blend
                    float hBlend = smoothstep(0.0, 0.14, depth);
                    col = lerp(horizonCol * 0.75 + accentGlow * 0.12, stoneFloor, hBlend);
                }

                // 6. Darken foreground slightly & add dramatic edge vignette for crisp unit/card contrast
                float2 vigVec = (uv - 0.5) * float2(1.85, 1.95);
                float vignette = 1.0 - smoothstep(0.55, 1.38, length(vigVec)) * 0.58;
                col *= vignette;

                fixed4 finalCol = fixed4(col, 1.0) * i.color;

                #ifdef UNITY_UI_CLIP_RECT
                finalCol.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif

                return finalCol;
            }
            ENDCG
        }
    }
}
