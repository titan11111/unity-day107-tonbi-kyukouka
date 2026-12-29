Shader "Tonbi/Surf"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            struct v2f { float4 pos : SV_POSITION; fixed4 col : COLOR; float2 wp : TEXCOORD0; UNITY_FOG_COORDS(1) };
            v2f vert (appdata_full v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.col = v.color;
                o.wp = mul(unity_ObjectToWorld, v.vertex).xz; UNITY_TRANSFER_FOG(o, o.pos); return o;
            }
            float h (float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float n (float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(h(i), h(i + float2(1,0)), f.x), lerp(h(i + float2(0,1)), h(i + float2(1,1)), f.x), f.y);
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float lace = n(i.wp * float2(1.3, 2.1) + _Time.y * float2(0.5, -0.8)) * 0.65 + n(i.wp * 4.2 - _Time.y * 1.1) * 0.35;
                float white = saturate((i.col.r - 0.45) * 2.2);
                fixed4 c = i.col;
                c.a *= lerp(1.0, smoothstep(0.22, 0.72, lace) * 1.25, white);
                c.a = saturate(c.a);
                UNITY_APPLY_FOG(i.fogCoord, c); return c;
            }
            ENDCG
        }
    }
}
