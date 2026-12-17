#ifndef GAMEJAM_CONNECTOR_POST_ATLAS_INCLUDED
#define GAMEJAM_CONNECTOR_POST_ATLAS_INCLUDED

static const float4 PostTiles[16] =
{
    float4(0.270822928, 0.560312496, -0.042334954, 0.125000000),
    float4(0.270822928, 0.560312496, -0.042334954, 0.375000000),
    float4(0.270822928, 0.560312496, -0.042334954, 0.625000000),
    float4(0.270822928, 0.560312496, -0.042334954, 0.875000000),
    float4(0.202277250, 0.622568524, 0.812500000, 0.008789062),
    float4(0.202277250, 0.622568524, 0.937500000, 0.008789062),
    float4(0.202277250, 0.622568524, 0.812500000, 0.133789062),
    float4(0.202277250, 0.622568524, 0.937500000, 0.133789062),
    float4(0.209979049, 1.078818701, 0.812500000, -2.879958460),
    float4(0.209979049, 1.078818701, 0.937500000, -2.879958460),
    float4(0.209979049, 1.078818701, 0.812500000, -2.754958460),
    float4(0.209979049, 1.078818701, 0.937500000, -2.754958460),
    float4(0.202277250, 0.404554500, 0.812500000, 0.625000000),
    float4(0.202277250, 0.404554500, 0.937500000, 0.625000000),
    float4(0.209979049, 0.419958099, 0.812500000, 0.875000000),
    float4(0.209979049, 0.419958099, 0.937500000, 0.875000000)
};

void PostSurface_float(
    float3 Position,
    UnityTexture2D BaseAtlas,
    UnityTexture2D NormalAtlas,
    float3 SurfaceNormalOS,
    out float3 BaseColor,
    out float3 NormalOS,
    out float Metallic,
    out float Smoothness,
    out float Occlusion)
{
    #if defined(SHADER_STAGE_RAY_TRACING)
        // Ray hit shaders cannot evaluate screen-space derivatives.
        float3 dpdx = float3(0, 0, 0);
        float3 dpdy = float3(0, 0, 0);
        float3 axis = abs(SurfaceNormalOS);
    #else
        float3 dpdx = ddx(Position);
        float3 dpdy = ddy(Position);
        float3 axis = abs(cross(dpdx, dpdy));
    #endif
    float2 plane;
    float2 dx;
    float2 dy;
    uint chart;

    if (axis.y >= max(axis.x, axis.z))
    {
        chart = Position.y < 0.08 ? 12 : Position.y < 1.5 ? 13 : Position.y < 2.96 ? 14 : 15;
        plane = Position.xz;
        dx = dpdx.xz;
        dy = dpdy.xz;
    }
    else
    {
        uint band = Position.y < 0.17255 ? 4 : Position.y > 2.90943 ? 8 : 0;
        if (axis.x > axis.z)
        {
            chart = band + (Position.x > 0 ? 0 : 1);
            plane = Position.zy;
            dx = dpdx.zy;
            dy = dpdy.zy;
        }
        else
        {
            chart = band + (Position.z > 0 ? 2 : 3);
            plane = Position.xy;
            dx = dpdx.xy;
            dy = dpdy.xy;
        }
    }

    if (chart < 4)
    {
        plane = plane.yx;
        dx = dx.yx;
        dy = dy.yx;
    }

    float4 rect = PostTiles[chart];
    float2 uv = plane * rect.xy + rect.zw;
    #if defined(SHADER_STAGE_RAY_TRACING)
        float4 color = SAMPLE_TEXTURE2D_LOD(BaseAtlas.tex, BaseAtlas.samplerstate, uv, 0);
        float3 encoded = SAMPLE_TEXTURE2D_LOD(NormalAtlas.tex, NormalAtlas.samplerstate, uv, 0).xzy;
    #else
        float4 color = SAMPLE_TEXTURE2D_GRAD(BaseAtlas.tex, BaseAtlas.samplerstate, uv, dx * rect.xy, dy * rect.xy);
        float3 encoded = SAMPLE_TEXTURE2D_GRAD(NormalAtlas.tex, NormalAtlas.samplerstate, uv, dx * rect.xy, dy * rect.xy).xzy;
    #endif
    BaseColor = color.rgb;
    NormalOS = normalize(encoded * 2 - 1);
    Metallic = 0.73;
    Smoothness = color.a;
    Occlusion = 1;
}

#endif
