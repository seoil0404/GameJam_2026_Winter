#ifndef GAMEJAM_STACKING_CRATE_ATLAS_INCLUDED
#define GAMEJAM_STACKING_CRATE_ATLAS_INCLUDED

void CrateSurface_float(
    float3 Position,
    UnityTexture2D BaseAtlas,
    UnityTexture2D MaskAtlas,
    UnityTexture2D NormalAtlas,
    out float3 BaseColor,
    out float3 NormalOS,
    out float Metallic,
    out float Smoothness,
    out float Occlusion)
{
    float3 localPosition = Position - float3(0, 0.61, 0);
    float3 extent = abs(localPosition);
    float3 outward;
    float3 across;
    float3 up;
    float2 tile;

    if (extent.x >= extent.y && extent.x >= extent.z)
    {
        float faceSign = localPosition.x >= 0 ? 1 : -1;
        outward = float3(faceSign, 0, 0);
        across = float3(0, 0, faceSign);
        up = float3(0, 1, 0);
        tile = float2(localPosition.x >= 0 ? 0 : 1, 0);
    }
    else if (extent.y >= extent.z)
    {
        float faceSign = localPosition.y >= 0 ? 1 : -1;
        outward = float3(0, faceSign, 0);
        across = float3(1, 0, 0);
        up = float3(0, 0, faceSign);
        tile = localPosition.y >= 0 ? float2(2, 0) : float2(0, 1);
    }
    else
    {
        float faceSign = localPosition.z >= 0 ? 1 : -1;
        outward = float3(0, 0, faceSign);
        across = float3(-faceSign, 0, 0);
        up = float3(0, 1, 0);
        tile = float2(localPosition.z >= 0 ? 1 : 2, 1);
    }

    float2 faceUV = float2(dot(localPosition, across), dot(localPosition, up)) / 1.22 + 0.5;
    float2 atlasUV = (tile + (1.0 / 64.0) + faceUV * (62.0 / 64.0)) / float2(3, 2);
    BaseColor = SAMPLE_TEXTURE2D(BaseAtlas.tex, BaseAtlas.samplerstate, atlasUV).rgb;
    float4 mask = SAMPLE_TEXTURE2D(MaskAtlas.tex, MaskAtlas.samplerstate, atlasUV);
    float3 mapNormal = UnpackNormal(SAMPLE_TEXTURE2D(NormalAtlas.tex, NormalAtlas.samplerstate, atlasUV));
    NormalOS = normalize(across * mapNormal.x + up * mapNormal.y + outward * mapNormal.z);
    Metallic = mask.r;
    Occlusion = mask.g;
    Smoothness = mask.a;
}

#endif
