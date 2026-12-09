// Chỉ vẽ viền quanh hình sprite, phần bên trong bỏ trống.
// Gắn vào một SpriteRenderer riêng (SelectionOutline) đặt trùng chỗ với nhà đang chọn.
Shader "BladeBastion/SpriteOutline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _OutlineColor ("Outline Color", Color) = (1, 0.85, 0.2, 1)
        _Thickness ("Thickness (pixel)", Range(1, 3)) = 2
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"
               "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;   // kích thước 1 pixel của ảnh, Unity tự điền
            half4 _OutlineColor;
            float _Thickness;

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings   { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            half Alpha (float2 uv) { return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a; }

            half4 frag (Varyings i) : SV_Target
            {
                // Bên trong hình nhà: không vẽ, để hình gốc tự hiện.
                if (Alpha(i.uv) > 0.5h) discard;

                // Nhìn 8 hướng xung quanh, có điểm nào thuộc nhà không.
                float2 d = _MainTex_TexelSize.xy * _Thickness;
                half a = 0;
                a = max(a, Alpha(i.uv + float2( d.x, 0)));
                a = max(a, Alpha(i.uv + float2(-d.x, 0)));
                a = max(a, Alpha(i.uv + float2(0,  d.y)));
                a = max(a, Alpha(i.uv + float2(0, -d.y)));
                a = max(a, Alpha(i.uv + float2( d.x,  d.y)));
                a = max(a, Alpha(i.uv + float2(-d.x,  d.y)));
                a = max(a, Alpha(i.uv + float2( d.x, -d.y)));
                a = max(a, Alpha(i.uv + float2(-d.x, -d.y)));
                if (a < 0.5h) discard;

                // Alpha của SpriteRenderer vẫn có tác dụng, để sau này làm viền nhấp nháy được.
                return half4(_OutlineColor.rgb, _OutlineColor.a * i.color.a);
            }
            ENDHLSL
        }
    }
}
