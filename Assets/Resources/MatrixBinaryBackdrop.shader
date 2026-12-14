Shader "Leaf/Matrix Binary Backdrop"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" }
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.vertex = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }

            float hash21(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float segment(float2 p, float2 a, float2 b, float width)
            {
                float2 pa = p - a, ba = b - a;
                float d = length(pa - ba * saturate(dot(pa, ba) / dot(ba, ba)));
                return 1.0 - smoothstep(width, width + 0.045, d);
            }
            fixed4 frag(v2f i) : SV_Target
            {
                // Keep characters proportionate across aspect ratios and resolutions.
                float2 grid = float2(i.uv.x * 25.0 * _ScreenParams.x / _ScreenParams.y, i.uv.y * 25.0);
                float column = floor(grid.x);
                float speed = lerp(0.8, 2.0, hash21(float2(column, 4.0)));
                grid.y += _Time.y * speed + hash21(float2(column, 9.0)) * 20.0;
                float2 cell = floor(grid);
                float2 p = frac(grid) - 0.5;
                float digit = step(0.5, hash21(cell));
                float zero = segment(p, float2(-0.18, -0.27), float2(-0.18, 0.27), 0.055);
                zero = max(zero, segment(p, float2(0.18, -0.27), float2(0.18, 0.27), 0.055));
                zero = max(zero, segment(p, float2(-0.18, 0.27), float2(0.18, 0.27), 0.055));
                zero = max(zero, segment(p, float2(-0.18, -0.27), float2(0.18, -0.27), 0.055));
                float one = segment(p, float2(0.03, -0.27), float2(0.03, 0.27), 0.06);
                one = max(one, segment(p, float2(-0.12, 0.13), float2(0.03, 0.27), 0.055));
                one = max(one, segment(p, float2(-0.12, -0.27), float2(0.16, -0.27), 0.055));
                float glyph = lerp(zero, one, digit);
                float brightness = lerp(0.22, 1.0, hash21(cell + 17.0));
                float pulse = 0.8 + 0.2 * sin(_Time.y * 2.0 + hash21(cell + 31.0) * 6.28);
                return fixed4(float3(0.002, 0.008, 0.002) + float3(0.02, 0.95, 0.10) * glyph * brightness * pulse, 1.0);
            }
            ENDCG
        }
    }
}
