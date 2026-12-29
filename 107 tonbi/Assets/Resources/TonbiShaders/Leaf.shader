Shader "Tonbi/Leaf"
{
    Properties { _Glow ("Self light", Range(0,1)) = 0.18 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Lambert addshadow
        #pragma target 3.0
        struct Input { float4 color : COLOR; };
        half _Glow;
        void surf (Input IN, inout SurfaceOutput o)
        {
            float3 c = IN.color.rgb;
#ifndef UNITY_COLORSPACE_GAMMA
            c = GammaToLinearSpace(c);
#endif
            o.Albedo = c * (1 - _Glow);
            o.Emission = c * _Glow;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
