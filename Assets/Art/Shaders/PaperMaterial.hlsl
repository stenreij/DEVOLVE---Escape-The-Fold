#ifndef DEVOLVE_PAPER_MATERIAL
#define DEVOLVE_PAPER_MATERIAL

float PaperHexagon(float2 p, float radius)
{
    p = abs(p);
    return max(p.x, p.x * 0.5 + p.y * 0.8660254) - radius * 0.8660254;
}

float PaperExitCut(float2 p)
{
    p = abs(p);
    return max(max(p.x - 0.29, p.y - 0.40), (p.x + p.y - 0.55) * 0.7071068);
}

float PaperNoise(float2 p)
{
    float2 cell = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    float4 h = frac(sin(float4(dot(cell, float2(127.1, 311.7)),
        dot(cell + float2(1, 0), float2(127.1, 311.7)),
        dot(cell + float2(0, 1), float2(127.1, 311.7)),
        dot(cell + 1, float2(127.1, 311.7)))) * 43758.5453);
    return lerp(lerp(h.x, h.y, f.x), lerp(h.z, h.w, f.x), f.y);
}

float PaperFoldTrace(float2 uv, float2 start, float2 end)
{
    float2 axis = end - start;
    float t = dot(uv - start, axis) / dot(axis, axis);
    float2 normal = normalize(float2(-axis.y, axis.x));
    float d = dot(uv - start, normal);
    float width = max(fwidth(d) * 1.1, 0.0009);
    float ends = smoothstep(0, 0.16, t) * (1 - smoothstep(0.78, 1, t));
    float dark = 1 - smoothstep(0, width * 2.2, abs(d));
    float light = 1 - smoothstep(0, width * 2.2, abs(d - width * 2.7));
    return (light * 0.030 - dark * 0.055) * ends;
}

half3 PaperGrade(half3 rgb, float2 world, half depth = 0)
{
    half luminance = dot(rgb, half3(0.2126, 0.7152, 0.0722));
    half chroma = max(rgb.r, max(rgb.g, rgb.b)) - min(rgb.r, min(rgb.g, rgb.b));
    half saturation = chroma / max(0.035, max(rgb.r, max(rgb.g, rgb.b)));
    // Lift charcoal creases into warm paper shadows, keeping functional colors.
    half3 paper = max(0.055, 0.105 + luminance * 0.85 - depth * (1 - luminance * 0.45)) * half3(1, 0.975, 0.935);
    half3 accent = lerp(luminance.xxx, rgb, 0.88) * 1.01 + 0.009;
    half3 result = lerp(paper, accent, smoothstep(0.10, 0.28, saturation));
    float grain = (PaperNoise(world * float2(35, 54)) - 0.5) * 0.006;
    grain *= 1 - saturate(max(fwidth(world.x), fwidth(world.y)) * 55);
    return saturate(result + grain);
}

half3 PaperFloor(half3 rgb, float2 world)
{
    half luminance = dot(rgb, half3(0.2126, 0.7152, 0.0722));
    float cloud = (PaperNoise(world * 0.42) - 0.5) * 0.018;
    float fibers = (PaperNoise(world * float2(25, 46)) - 0.5) * 0.012;
    fibers *= 1 - saturate(max(fwidth(world.x), fwidth(world.y)) * 30);
    // Texture density is measured in world units, independent of board size.
    // Let the supplied sheet's faint folds show, without adding lines across routes.
    return saturate((0.76 + luminance * 0.12 + cloud + fibers) * half3(1, 0.976, 0.942));
}
#endif
