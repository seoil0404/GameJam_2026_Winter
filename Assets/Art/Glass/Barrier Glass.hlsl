#ifndef GAMEJAM_BARRIER_GLASS_INCLUDED
#define GAMEJAM_BARRIER_GLASS_INCLUDED

#include "Assets/Art/Glass/Glass Grime.hlsl"

float BarrierLine(float d, float halfWidth, float aa)
{
    return 1.0 - smoothstep(halfWidth - aa, halfWidth + aa, d);
}

void BarrierGlass_float(
    float3 PositionOS,
    float3 NormalOS,
    UnityTexture2D GrimeTex,
    float TileSize,
    float Amount,
    float EdgeWidth,
    float3 GlassTint,
    float GlassOpacity,
    float GlassSmoothness,
    float3 GrimeColor,
    float3 GridColor,
    float GridIntensity,
    float CellSize,
    float LineWidth,
    float GlowWidth,
    float GridOpacity,
    out float3 BaseColor,
    out float Alpha,
    out float Smoothness,
    out float3 Emission)
{
    GlassGrime_float(PositionOS, NormalOS, GrimeTex, TileSize, Amount, EdgeWidth,
        GlassTint, GlassOpacity, GlassSmoothness, GrimeColor, BaseColor, Alpha, Smoothness);

    float4x4 m = GetObjectToWorldMatrix();
    float3 scale = float3(length(m._m00_m10_m20), length(m._m01_m11_m21), length(m._m02_m12_m22));
    float3 p = PositionOS * scale;
    float3 inner = (0.5 - abs(PositionOS)) * scale;
    float3 n = abs(NormalOS);

    float2 coord;
    float edgeDist;
    if (n.z >= max(n.x, n.y)) { coord = p.xy; edgeDist = min(inner.x, inner.y); }
    else if (n.x >= n.y)      { coord = p.zy; edgeDist = min(inner.z, inner.y); }
    else                      { coord = p.xz; edgeDist = min(inner.x, inner.z); }

    coord = float2(coord.x + coord.y, coord.y - coord.x) * 0.70710678;
    float cell = max(CellSize, 0.01);
    float halfWidth = max(LineWidth, 0.0005) * 0.5;
    float2 d2 = abs(frac(coord / cell + 0.5) - 0.5) * cell;
    float d = min(d2.x, d2.y);
    #if defined(SHADER_STAGE_RAY_TRACING)
        // Ray hit shaders have no screen-space derivatives.
        float aa = max(halfWidth * 0.25, 0.00001);
    #else
        float aa = max(fwidth(coord.x), fwidth(coord.y)) * 0.75;
    #endif

    float gridLine = BarrierLine(d, halfWidth, aa);
    float borderLine = BarrierLine(edgeDist, halfWidth * 1.6, aa);
    float lines = max(gridLine, borderLine);
    float glowDist = min(d, edgeDist);
    float glow = exp(-max(glowDist - halfWidth, 0.0) / max(GlowWidth, 0.0005)) * (1.0 - lines);

    float mask = saturate(lines + glow * 0.35);
    float exposure = GetInverseCurrentExposureMultiplier();
    Emission = GridColor * GridIntensity * mask * exposure;
    BaseColor = lerp(BaseColor, GridColor, lines * 0.6);
    Alpha = lerp(Alpha, max(Alpha, GridOpacity), saturate(lines + glow * 0.5));
    Smoothness = lerp(Smoothness, GlassSmoothness, lines);
}

#endif
