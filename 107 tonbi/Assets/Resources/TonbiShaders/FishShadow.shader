Shader "Tonbi/FishShadow"
{
    Properties { _MainTex ("Silhouette", 2D) = "white" {} _Color ("Water shade", Color) = (0.01,0.09,0.14,0.82) _Phase ("Phase", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; fixed4 _Color; float _Phase;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata_base v)
            {
                v2f o; float tail = v.texcoord.y;          // 0 = head, 1 = tail
                v.vertex.x += sin(tail * 4.2 - _Time.y * 9.0 + _Phase) * 0.11 * tail * tail;
                o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o;
            }
            fixed4 frag (v2f i) : SV_Target { fixed4 c = _Color; c.a *= tex2D(_MainTex, i.uv).a; return c; }
            ENDCG
        }
    }
}
