Shader "Custom/RimOutlineShader"
{
    Properties
    {
        _OutlineColor ("Outline Color", Color) = (1, 1, 1, 1)
        _OutlineWidth ("Outline Width", Range(0.0, 0.25)) = 0.03
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+1" }
        Pass
        {
            Name "OUTLINE"
            Cull Front
            ZWrite On
            ZTest LEqual

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
            };

            fixed4 _OutlineColor;
            float _OutlineWidth;

            v2f vert(appdata v)
            {
                v2f o;
                float4 clipPos = UnityObjectToClipPos(v.vertex);

                float3 worldNormal = UnityObjectToWorldNormal(v.normal);
                if (dot(worldNormal, worldNormal) < 0.0001)
                {
                    worldNormal = float3(0, 1, 0);
                }

                float3 viewNormal = mul((float3x3)UNITY_MATRIX_V, normalize(worldNormal));
                float2 clipNormal = mul((float2x2)UNITY_MATRIX_P, viewNormal.xy);
                if (dot(clipNormal, clipNormal) > 0.00001)
                {
                    clipNormal = normalize(clipNormal);
                    clipPos.xy += clipNormal * _OutlineWidth * clipPos.w;
                }

                o.pos = clipPos;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return _OutlineColor;
            }
            ENDCG
        }
    }
}