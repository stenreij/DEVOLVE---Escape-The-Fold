Shader "DEVOLVE/Shared Paper Surface"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Floor ("Paper sheet", Float) = 0
        _ShadowOnly ("Contact shadow", Float) = 0
        _ShadowStrength ("Shadow strength", Float) = 0.14
        _PaperDepth ("Fold contrast", Range(0,0.2)) = 0
        _Exit ("Animated exit", Float) = 0
        _Flat ("Floor cutout edge", Float) = 0
        _Socket ("Inset mechanism", Float) = 0
        _InsetKind ("Floor cutout shape", Float) = 0
        _PaperLift ("Source paper exposure", Range(0,1)) = 0
        _SheetDetails ("Sheet folds and edge tear", Float) = 0
        _PaperContrast ("Paper fold contrast", Range(0.5,2)) = 1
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
            float4 _MainTex_TexelSize;
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Floor;
                float _ShadowOnly;
                float _ShadowStrength;
                float _PaperDepth;
                float _Exit;
                float _Flat;
                float _Socket;
                float _InsetKind;
                float _PaperLift;
                float _SheetDetails;
                float _PaperContrast;
            CBUFFER_END
            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; float2 world : TEXCOORD1; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(world);
                output.world = world.xy;
                output.uv = input.uv;
                output.color = input.color * _Color;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                if (_Flat > 0.5)
                {
                    float2 p = (input.uv - 0.5) * 1.35;
                    if (_InsetKind > 0.5 && _InsetKind < 1.5) p.y += 0.01;
                    float distance = _InsetKind > 1.5 ? PaperExitCut(p)
                        : _InsetKind > 0.5 ? PaperHexagon(p, 0.27)
                        : max(abs(p.x), abs(p.y)) - 0.355;
                    float edge = max(fwidth(distance), 0.001);
                    float alpha = smoothstep(-edge * 2, edge, distance)
                        * (1 - smoothstep(0.095, 0.145, distance));
                    float2 direction = normalize(p + 0.0001);
                    float light = dot(direction, float2(-0.707, 0.707));
                    float sides = _InsetKind > 0.5 && _InsetKind < 1.5 ? 6 : 8;
                    float sector = floor((atan2(p.y, p.x) + 3.14159265) * sides / 6.2831853);
                    float facet = lerp(-0.035, 0.025, fmod(sector, 2));
                    float lip = lerp(0.60 - light * 0.08, 0.96 - light * 0.045 + facet,
                        smoothstep(0, 0.026, distance));
                    lip = lerp(lip, 1, smoothstep(0.07, 0.14, distance));
                    // Same paper and world-space fibers as the sheet beneath it.
                    half3 floor = PaperFloor(half3(0.94, 0.94, 0.94), input.world);
                    return half4(floor * lip, alpha) * input.color;
                }
                float2 sampleUV = input.uv;
                float2 p = input.uv - 0.5;
                float exitBreath = sin(_Time.y * 1.9);
                if (_Exit > 0.5)
                {
                    float coreMask = 1 - smoothstep(0.14, 0.30, length(p * float2(1.3, 1)));
                    sampleUV = 0.5 + p / (1 + exitBreath * 0.11 * coreMask);
                }
                half4 texel = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, sampleUV);
                if (_ShadowOnly > 0.5)
                {
                    float2 spread = _MainTex_TexelSize.xy * 3;
                    half alpha = texel.a * 0.4;
                    alpha += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(spread.x, 0)).a * 0.15;
                    alpha += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv - float2(spread.x, 0)).a * 0.15;
                    alpha += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(0, spread.y)).a * 0.15;
                    alpha += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv - float2(0, spread.y)).a * 0.15;
                    return half4(0.17, 0.14, 0.10, alpha * _ShadowStrength * input.color.a);
                }
                half3 exposedPaper = lerp(texel.rgb, half3(1,1,1), _PaperLift);
                exposedPaper = saturate((exposedPaper - 0.55) * _PaperContrast + 0.55);
                half3 rgb = _Floor > 0.5 ? PaperFloor(texel.rgb, input.world) : PaperGrade(exposedPaper, input.world, _PaperDepth);
                if (_Floor > 0.5)
                {
                    float2 corner = min(input.uv, 1 - input.uv);
                    float margin = 1 - smoothstep(0.04, 0.18, min(corner.x, corner.y));
                    float crease = corner.x + corner.y - 0.105;
                    float width = max(fwidth(crease) * 1.3, 0.001);
                    float dark = 1 - smoothstep(0, width * 1.8, abs(crease));
                    float light = 1 - smoothstep(0, width * 1.8, abs(crease - width * 2.5));
                    rgb += (light * 0.022 - dark * 0.035) * margin;
                    if (_SheetDetails > 0.5)
                    {
                        rgb += PaperFoldTrace(input.uv, float2(0.035, 0.66), float2(0.31, 0.84));
                        rgb += PaperFoldTrace(input.uv, float2(0.73, 0.07), float2(0.96, 0.26));
                        rgb += PaperFoldTrace(input.uv, float2(0.34, 0.40), float2(0.53, 0.445)) * 0.85;
                        // A tiny irregular nick remains in the outer paper margin,
                        // away from walls and every playable collider.
                        float span = abs(input.uv.y - 0.64);
                        float taper = saturate(1 - span / 0.012);
                        float notch = (0.009 + sin(input.uv.y * 970) * 0.001) * taper;
                        float cut = input.uv.x - notch;
                        float aa = max(fwidth(cut), 0.0003);
                        texel.a *= smoothstep(-aa, aa, cut);
                        float tornLip = (1 - smoothstep(aa, aa * 3.5, cut)) * taper;
                        rgb -= tornLip * 0.045;
                    }
                }
                if (_Exit > 0.5)
                {
                    float radius = length(p);
                    // Soft light moves across the gold folds, leaving the paper frame still.
                    half gold = saturate((texel.r - texel.b) * 5);
                    float breathe = 0.5 + 0.5 * exitBreath;
                    float wave = pow(saturate(0.5 + 0.5 * sin(radius * 22 - _Time.y * 1.9)), 5);
                    rgb += half3(0.20, 0.125, 0.045) * gold * (breathe * 0.45 + wave * 0.55);
                    float center = 1 - smoothstep(0.08, 0.26, radius);
                    float facet = floor((atan2(p.y, p.x) + 3.14159265) * 3 / 3.14159265);
                    rgb *= 1 - center * (0.11 + exitBreath * 0.09 + sin(facet + _Time.y * 1.9) * 0.025);
                    rgb += half3(0.04, 0.028, 0.010) * center * breathe;
                }
                float opening = 1;
                if (_Socket > 0.5 || _Exit > 0.5)
                {
                    float cut = _Exit > 0.5 ? PaperExitCut(p) : max(abs(p.x), abs(p.y)) - 0.355;
                    float edge = max(fwidth(cut), 0.001);
                    opening = 1 - smoothstep(-edge, edge, cut);
                }
                return half4(rgb, texel.a * opening) * input.color;
            }
            ENDHLSL
        }
    }
}
