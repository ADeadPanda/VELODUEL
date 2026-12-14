Shader "LowFiArena/PSXRetroLit"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Texture", 2D) = "white" {}
        _EmissionColor ("Emission", Color) = (0,0,0,1)
        _VertexSnap ("Vertex Snap Grid (0 = Off)", Range(0, 480)) = 0
        _AmbientBoost ("Ambient Boost", Range(0, 1)) = 0.40
        _Specular ("Specular Strength", Range(0, 1)) = 0.25
        _RimStrength ("Rim Highlight", Range(0, 1)) = 0.20
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
                UNITY_FOG_COORDS(3)
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed4 _EmissionColor;
            float _VertexSnap;
            float _AmbientBoost;
            float _Specular;
            float _RimStrength;

            v2f vert(appdata v)
            {
                v2f o;
                float4 clipPos = UnityObjectToClipPos(v.vertex);

                if (_VertexSnap > 1.0)
                {
                    float4 snapped = clipPos;
                    snapped.xyz = clipPos.xyz / max(clipPos.w, 0.0001);
                    snapped.x = floor(_VertexSnap * snapped.x + 0.5) / _VertexSnap;
                    snapped.y = floor((_VertexSnap * 0.75) * snapped.y + 0.5) / (_VertexSnap * 0.75);
                    snapped.xyz *= clipPos.w;
                    clipPos = snapped;
                }

                o.pos = clipPos;
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv) * _Color;

                float3 n = normalize(i.worldNormal);
                float3 viewDir = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
                float3 sunDir = normalize(_WorldSpaceLightPos0.xyz + float3(0.0001, 0.0001, 0.0001));

                // Hemisphere sky bounce + half-Lambert key light
                float ndotl = dot(n, sunDir) * 0.5 + 0.5;
                float skyBounce = saturate(n.y * 0.5 + 0.5) * 0.14;
                float3 lighting = lerp(_AmbientBoost, 1.18, ndotl) + skyBounce;

                // Subtle Blinn-Phong specular & crisp Fresnel rim for silhouette clarity
                float3 halfVec = normalize(sunDir + viewDir);
                float spec = pow(saturate(dot(n, halfVec)), 20.0) * _Specular;
                float rim = pow(1.0 - saturate(dot(n, viewDir)), 3.0) * _RimStrength;

                fixed4 col = tex;
                col.rgb = col.rgb * lighting + spec + rim * (tex.rgb + 0.25) + _EmissionColor.rgb;
                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
