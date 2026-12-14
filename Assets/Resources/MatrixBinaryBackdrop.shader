Shader "Leaf/Matrix Binary Backdrop"
{
    Properties
    {
        _Opacity ("Digit opacity", Range(0, 1)) = 0.75
        _DigitColor ("Digit color", Color) = (0.025, 0.95, 0.06, 1)
    }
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

            float _Opacity;
            float4 _DigitColor;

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
            float stream(float2 uv, float rows, float seed, float strength)
            {
                float2 grid = float2(uv.x * rows * _ScreenParams.x / _ScreenParams.y, uv.y * rows);
                float column = floor(grid.x);
                float columnRandom = hash21(float2(column + seed, seed + 4.0));
                float speed = lerp(1.2, 4.0, columnRandom);
                float travel = _Time.y * speed + hash21(float2(column + seed, 9.0)) * 37.0;
                grid.y += travel;
                float2 cell = floor(grid);
                float2 p = frac(grid) - 0.5;
                float digit = step(0.5, hash21(cell + seed));
                float zero = segment(p, float2(-0.18, -0.27), float2(-0.18, 0.27), 0.055);
                zero = max(zero, segment(p, float2(0.18, -0.27), float2(0.18, 0.27), 0.055));
                zero = max(zero, segment(p, float2(-0.18, 0.27), float2(0.18, 0.27), 0.055));
                zero = max(zero, segment(p, float2(-0.18, -0.27), float2(0.18, -0.27), 0.055));
                float one = segment(p, float2(0.03, -0.27), float2(0.03, 0.27), 0.06);
                one = max(one, segment(p, float2(-0.12, 0.13), float2(0.03, 0.27), 0.055));
                one = max(one, segment(p, float2(-0.12, -0.27), float2(0.16, -0.27), 0.055));
                float glyph = lerp(zero, one, digit);

                // Each column has falling runs with a bright leading edge and fading tail.
                float runLength = lerp(9.0, 23.0, hash21(float2(column + seed, 12.0)));
                float phase = frac((grid.y + columnRandom * runLength) / runLength);
                float trail = smoothstep(0.12, 0.28, phase) * (1.0 - smoothstep(0.82, 0.96, phase));
                float head = smoothstep(0.67, 0.82, phase) * (1.0 - smoothstep(0.82, 0.9, phase));
                float columnVisible = step(0.24, hash21(float2(column + seed, 23.0)));
                float variation = lerp(0.35, 1.0, hash21(cell + seed + 17.0));
                float flicker = 0.8 + 0.2 * sin(_Time.y * 2.0 + hash21(cell + seed + 31.0) * 6.28);
                return glyph * columnVisible * variation * flicker * strength * (trail * phase + head * 0.8);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float light = stream(i.uv, 18.0, 5.0, 0.9);
                light += stream(i.uv + float2(0.013, 0.0), 31.0, 42.0, 0.48);
                light += stream(i.uv + float2(0.007, 0.0), 52.0, 81.0, 0.20);
                float3 black = _DigitColor.rgb * 0.004;
                return fixed4(black + _DigitColor.rgb * saturate(light) * _Opacity, 1.0);
            }
            ENDCG
        }
    }
}
