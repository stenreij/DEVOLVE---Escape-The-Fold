Shader "DEVOLVE/Paper Portal Core"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Speed ("Core turn speed", Float) = 0.22
        _Pulse ("Core breathing", Range(0,0.2)) = 0.055
        _Arrival ("Teleport pulse", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="False" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "PaperMaterial.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Speed;
                float _Pulse;
                float _Arrival;
            CBUFFER_END
            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; float2 world : TEXCOORD1; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.world = TransformObjectToWorld(input.positionOS).xy;
                output.uv = input.uv;
                output.color = input.color * _Color;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 center = float2(0.5, 0.49);
                float2 p = input.uv - center;
                float angle = _Time.y * _Speed;
                float s = sin(angle), c = cos(angle);
                float2 turned = float2(c * p.x - s * p.y, s * p.x + c * p.y);
                half4 paper = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                turned /= 1 + sin(_Time.y * 1.8) * _Pulse + _Arrival * 0.1;
                half4 core = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, turned + center);
                float mask = 1 - smoothstep(0.205, 0.258, length(p));
                half3 rgb = lerp(paper.rgb, core.rgb, mask);
                rgb = PaperGrade(rgb, input.world);
                float flow = sin(length(p) * 56 - _Time.y * 2.1) * 0.025;
                rgb *= 1 + (sin(_Time.y * 1.8) * _Pulse * 1.6 + flow + _Arrival * 0.16) * mask;
                // The purple well is cut directly into the sheet. Its original
                // freestanding white frame is replaced by the floor's folded lip.
                float cut = PaperHexagon(p, 0.27);
                float edge = max(fwidth(cut), 0.001);
                float opening = 1 - smoothstep(-edge, edge, cut);
                return half4(rgb, paper.a * opening) * input.color;
            }
            ENDHLSL
        }
    }
}
