// SpriteBatch supplies premultiplied color and PointClamp samplers.
sampler2D AlbedoTexture : register(s0);
sampler2D SurfaceMap : register(s1); // Raw RG normal XY, B roughness, A metallic.

float4 Surface; // texel size XY, palette profile, use packed map
float4 Basis;   // cos, sin, horizontal and vertical flip signs
float3 LightStart;
float3 LightEnd;
float3 LightDirection;
float3 AccentColor;

static const float3 Luma = float3(0.2126, 0.7152, 0.0722);

float HeightAt(float2 uv)
{
    float4 texel = tex2D(AlbedoTexture, uv);
    return 0.26 * texel.a + 0.74 * dot(texel.rgb, Luma);
}

void InferSurface(float2 uv, float along, float3 albedo, out float3 normal, out float roughness, out float metallic)
{
    float value = dot(albedo, Luma);
    float chroma = max(albedo.r, max(albedo.g, albedo.b)) - min(albedo.r, min(albedo.g, albedo.b));
    float steel = smoothstep(0.12, 0.36, value) * (1.0 - smoothstep(0.10, 0.23, chroma));
    float gold = smoothstep(0.28, 0.56, albedo.g) * smoothstep(0.05, 0.15, albedo.g - albedo.b);
    float silver = smoothstep(0.095, 0.32, value) * (1.0 - smoothstep(0.07, 0.22, chroma));
    float head = smoothstep(0.44, 0.76, along);
    metallic = lerp(max(steel, gold * 0.88), silver, Surface.z) * lerp(0.66, 0.96, head);
    roughness = lerp(0.84, 0.30, metallic);

    // Combine the painted relief with a shallow curved facet across the blade.
    // The facet keeps highlights moving even across a constant-color plane.
    float2 dx = float2(Surface.x, 0.0);
    float2 dy = float2(0.0, Surface.y);
    float2 slope = float2(HeightAt(uv - dx) - HeightAt(uv + dx),
                          HeightAt(uv - dy) - HeightAt(uv + dy));
    float across = clamp(uv.x + uv.y - 1.05, -0.32, 0.32);
    float2 facet = float2(0.68, 0.73) * (1.35 * across - 0.27)
                 + float2(0.73, -0.68) * (along - 0.84);
    normal = normalize(float3(slope * 0.86 + facet * metallic, 1.0));
}

// GGX distribution, Schlick-GGX Smith visibility and Schlick Fresnel. V = (0,0,1).
float3 Specular(float3 N, float3 L, float NL, float roughness, float3 f0)
{
    float3 H = normalize(L + float3(0.0, 0.0, 1.0));
    float NH = saturate(dot(N, H));
    float NV = saturate(N.z);
    float alpha = roughness * roughness;
    float a2 = alpha * alpha;
    float d = NH * NH * (a2 - 1.0) + 1.0;
    float D = a2 / (3.14159265 * d * d);
    float k = (roughness + 1.0) * (roughness + 1.0) * 0.125;
    float visibility = 0.25 / (lerp(NV, 1.0, k) * lerp(NL, 1.0, k));
    float grazing = 1.0 - saturate(H.z);
    float g2 = grazing * grazing;
    float3 F = f0 + (1.0 - f0) * (g2 * g2 * grazing);
    return D * visibility * F * NL;
}

float4 SurfacePS(float4 tint : COLOR0, float2 coords : TEXCOORD0) : COLOR0
{
    // Evaluate every term at texel centers so scaling preserves the pixel grid.
    float2 uv = (floor(coords / Surface.xy) + 0.5) * Surface.xy;
    float4 texel = tex2D(AlbedoTexture, uv);
    if (texel.a <= 0.0)
        return float4(0.0, 0.0, 0.0, 0.0);

    float3 albedo = saturate(texel.rgb / texel.a);
    float2 axis = float2(0.57, -0.52);
    float along = saturate(dot(uv - float2(0.20, 0.80), axis) / dot(axis, axis));
    float3 localNormal;
    float roughness, metallic;
    if (Surface.w > 0.5)
    {
        float4 mapData = tex2D(SurfaceMap, uv);
        float2 xy = mapData.rg * 2.0 - 1.0;
        localNormal = normalize(float3(xy, sqrt(saturate(1.0 - dot(xy, xy)))));
        roughness = max(mapData.b, 0.22);
        metallic = mapData.a;
    }
    else
    {
        InferSurface(uv, along, albedo, localNormal, roughness, metallic);
    }

    float2 p = localNormal.xy * Basis.zw;
    float3 N = float3(Basis.x * p.x - Basis.y * p.y, Basis.y * p.x + Basis.x * p.y, localNormal.z);
    float3 L = normalize(float3(LightDirection.xy, max(0.05, LightDirection.z)));
    float NL = saturate(dot(N, L));
    float3 environment = saturate(lerp(LightStart, LightEnd, along));
    float3 accent = clamp(AccentColor, 0.0, 0.3);
    float body = smoothstep(0.07, 0.21, dot(albedo, Luma));

    // The sprite includes painted shadows. Keep their contrast and only modulate
    // the local relief around the response of a flat, front-facing texel.
    float3 lighting = 0.40 + 0.60 * environment;
    lighting += body * (0.28 * (NL - L.z) * environment + NL * accent);
    float3 f0 = lerp(float3(0.04, 0.04, 0.04), albedo * albedo, metallic);
    float3 spec = Specular(N, L, NL, roughness, f0);
    float3 glint = 0.45 * spec / (0.60 + spec);
    float3 color = albedo * lighting + glint * body * (environment + accent);
    return float4(saturate(color) * texel.a, texel.a) * tint;
}

technique AriaPBR
{
    pass P0
    {
        PixelShader = compile ps_3_0 SurfacePS();
    }
}
