Shader "Tonbi/VertexLit"
{
    Properties
    {
        _FeatherTex ("Feather albedo", 2D) = "white" {}
        _FeatherMix ("Feather detail", Range(0,1)) = 0
        _Smooth ("Smoothness", Range(0,1)) = 0.2
        _Tint ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        #pragma shader_feature_local _ TONBI_FEATHERS

        struct Input { float4 color : COLOR; float2 uv_FeatherTex; };
        sampler2D _FeatherTex;
        half _FeatherMix;
        half _Smooth;
        fixed4 _Tint;

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
#ifdef UNITY_COLORSPACE_GAMMA
            o.Albedo = IN.color.rgb * _Tint.rgb;
#else
            o.Albedo = GammaToLinearSpace(IN.color.rgb) * _Tint.rgb;
#endif
#ifdef TONBI_FEATHERS
            float3 detail = tex2D(_FeatherTex, IN.uv_FeatherTex).rgb;
            float gray = dot(detail, float3(.3,.59,.11));
            float feet = saturate((IN.color.r - IN.color.b) * 3.0 - .8);
            o.Albedo *= lerp(1.0, .72 + gray * 1.0, _FeatherMix * (1.0-feet));
#endif
            o.Smoothness = _Smooth;
            o.Metallic = 0;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
