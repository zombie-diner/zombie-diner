Shader "UI/LeftGradient"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _LeftColor ("Left Color", Color) = (0.08, 0.067, 0.063, 0.88)
        _RightColor ("Right Color", Color) = (0.08, 0.067, 0.063, 0.0)
        _SolidWidth ("Solid Sidebar Width", Range(0, 1)) = 0.24
        _FadeEnd ("Fade End", Range(0, 1)) = 0.78
        _FalloffPower ("Falloff Curve", Range(0.5, 5)) = 2.2
        _SidebarReveal ("Sidebar Reveal", Range(0, 1)) = 1.0
        _GradientFade ("Right Gradient Fade", Range(0, 1)) = 1.0

        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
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
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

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

            fixed4 _Color;
            fixed4 _LeftColor;
            fixed4 _RightColor;
            float _SolidWidth;
            float _FadeEnd;
            float _FalloffPower;
            float _SidebarReveal;
            float _GradientFade;
            float4 _ClipRect;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float x = i.texcoord.x;

                // Underneath: right-side gradient tint flowing seamlessly under the sidebar
                float span = max(0.0001, _FadeEnd - _SolidWidth);
                float u = saturate((x - _SolidWidth) / span);
                float t = 1.0 - pow(1.0 - u, _FalloffPower);
                fixed4 gradCol = lerp(_LeftColor, _RightColor, t);
                gradCol.a *= _GradientFade;

                // On top: left-to-right sidebar wipe (0 .. _SolidWidth)
                float sidebarEdge = _SolidWidth * _SidebarReveal;
                float sidebarMask = step(0.0001, _SidebarReveal) * (1.0 - smoothstep(sidebarEdge - 0.004, sidebarEdge + 0.004, x));
                fixed4 sideCol = _LeftColor;
                sideCol.a *= sidebarMask;

                // Composite sidebar cleanly over gradient tint (no seam/gap at _SolidWidth)
                fixed4 col;
                col.rgb = lerp(gradCol.rgb, sideCol.rgb, sidebarMask);
                col.a = max(gradCol.a, sideCol.a);
                col *= i.color;
                col.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                return col;
            }
            ENDCG
        }
    }
}
