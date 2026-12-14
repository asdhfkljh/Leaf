Shader "Leaf/Purple Digital Face"
{
    Properties
    {
        _MainTex ("Particle texture", 2D) = "white" {}
        _FaceEffect ("Face effect", Range(0, 1)) = 0
        _Tint ("Face tint", Color) = (0.545, 0.325, 0.996, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off Lighting Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Tint;
            float _FaceEffect;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 screen : TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o; o.vertex = UnityObjectToClipPos(v.vertex); o.screen = ComputeScreenPos(o.vertex);
                o.color = v.color; o.uv = v.uv; return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 dotColor = tex2D(_MainTex, i.uv) * i.color;
                float luminance = dot(i.color.rgb, float3(0.299, 0.587, 0.114));
                float value = saturate((luminance - 0.06) * 1.65);
                float2 pixel = (i.screen.xy / i.screen.w) * _ScreenParams.xy;
                float scan = lerp(0.55, 1.0, step(0.38, frac(pixel.y * 0.42)));
                float3 purple = _Tint.rgb * lerp(0.12, 1.0, value) * scan;
                dotColor.rgb = lerp(dotColor.rgb, purple, _FaceEffect);
                return dotColor;
            }
            ENDCG
        }
    }
}
