#ifndef GAMEJAM_GLASS_GRIME_INCLUDED
#define GAMEJAM_GLASS_GRIME_INCLUDED

float4 GlassGrimeTriplanar(UnityTexture2D tex, float3 p, float3 w, float tile)
{
    float4 x = SAMPLE_TEXTURE2D(tex.tex, tex.samplerstate, p.zy / tile);
    float4 y = SAMPLE_TEXTURE2D(tex.tex, tex.samplerstate, p.xz / tile);
    float4 z = SAMPLE_TEXTURE2D(tex.tex, tex.samplerstate, p.xy / tile);
    return x * w.x + y * w.y + z * w.z;
}

void GlassGrime_float(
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
    out float3 BaseColor,
    out float Alpha,
    out float Smoothness)
{
    float4x4 m = GetObjectToWorldMatrix();
    float3 scale = float3(length(m._m00_m10_m20), length(m._m01_m11_m21), length(m._m02_m12_m22));
    float3 p = PositionOS * scale;

    float3 w = pow(abs(NormalOS), 4.0);
    w /= max(w.x + w.y + w.z, 1e-5);

    float tile = max(TileSize, 0.01);
    float4 g = GlassGrimeTriplanar(GrimeTex, p, w, tile);
    float macro = GlassGrimeTriplanar(GrimeTex, p + 17.31, w, tile * 3.7).a;

    float3 inner = (0.5 - abs(PositionOS)) * scale;
    float3 edgeAxes = float3(inner.x, inner.y, inner.z);
    float edgeDist = w.z > max(w.x, w.y) ? min(edgeAxes.x, edgeAxes.y)
                   : w.x > w.y ? min(edgeAxes.z, edgeAxes.y)
                   : min(edgeAxes.x, edgeAxes.z);
    float width = max(EdgeWidth, 0.001);
    float edge = 1.0 - smoothstep(0.0, width, edgeDist);
    float bottom = 1.0 - smoothstep(0.0, width * 2.5, (PositionOS.y + 0.5) * scale.y);

    float haze = g.r * smoothstep(0.25, 0.85, macro) * lerp(0.5, 1.0, edge);
    float dirt = haze * 0.3 + g.g * 0.35 + g.b * 0.12 * macro;
    dirt += (edge * 0.5 + bottom * 0.3) * lerp(0.4, 1.0, g.a);
    dirt = saturate(dirt * Amount);

    BaseColor = lerp(GlassTint, GrimeColor, saturate(dirt * 2.0));
    Alpha = lerp(GlassOpacity, 0.6, dirt);
    Smoothness = lerp(GlassSmoothness, 0.6, saturate(dirt * 1.5));
}

#endif
