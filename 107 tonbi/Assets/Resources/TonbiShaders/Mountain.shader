Shader "Tonbi/Mountain"
{
    Properties { _Dummy ("Dummy", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _TonbiHaze;
            float _TonbiNight;

            struct v2f { float4 pos : SV_POSITION; fixed4 col : COLOR; float3 wp : TEXCOORD0; float3 nrm : TEXCOORD1; };

            v2f vert (appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.col = v.color;
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.nrm = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.nrm);
                float3 sun = normalize(float3(-0.45, 0.62, 0.45));
                float l = dot(n, sun) * 0.5 + 0.5;
                l = l * l * 0.85 + 0.25;
                float3 c = i.col.rgb * l;
                c *= lerp(1.0, 0.25, _TonbiNight);
                float dist = length(i.wp - _WorldSpaceCameraPos);
                float low = saturate(1.0 - i.wp.y / 260.0);
                float h = saturate(saturate(dist / 3800.0) * 0.5 + low * 0.45);
                h = min(h, 0.92);
                float3 hz = _TonbiHaze.rgb;
                c = lerp(c, hz, h);
#ifndef UNITY_COLORSPACE_GAMMA
                c = GammaToLinearSpace(c);
#endif
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
