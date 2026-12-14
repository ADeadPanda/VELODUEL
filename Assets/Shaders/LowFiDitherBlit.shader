Shader "LowFiArena/LowFiDitherBlit"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _ColorSteps ("Color Steps", Range(4, 64)) = 24
        _DitherAmount ("Dither Strength", Range(0, 1)) = 0.45
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _ColorSteps;
            float _DitherAmount;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            // 4x4 Bayer ordered dither threshold in [-0.5, 0.5]
            float Bayer4x4(int x, int y)
            {
                int idx = (y & 3) * 4 + (x & 3);
                float m[16] = {
                     0.0,  8.0,  2.0, 10.0,
                    12.0,  4.0, 14.0,  6.0,
                     3.0, 11.0,  1.0,  9.0,
                    15.0,  7.0, 13.0,  5.0
                };
                return (m[idx] / 16.0) - 0.5;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv);

                if (_DitherAmount > 0.001)
                {
                    int px = (int)floor(i.uv.x * _MainTex_TexelSize.z);
                    int py = (int)floor(i.uv.y * _MainTex_TexelSize.w);
                    float dither = Bayer4x4(px, py) * (_DitherAmount / _ColorSteps);
                    col.rgb = saturate(col.rgb + dither);
                    col.rgb = floor(col.rgb * _ColorSteps + 0.5) / _ColorSteps;
                }

                return col;
            }
            ENDCG
        }
    }
}
