// The one stone of Area 1's mountains and what lies on it (spec-area-1-nordic-mountains): the same grey gneiss, its warm fresh breaks, its
// moss and its old snow on the terrain's cliffs (CliffTerrain), on rock models (NordicRock) and on the far peaks (FarPeaks).
// Everything is read from the world's position and the surface's normal, so a rock and the cliff it leans on agree.
#ifndef GAME_NORDIC_STONE_INCLUDED
#define GAME_NORDIC_STONE_INCLUDED

#define STONE_LOOK half3(1.52, 1.57, 1.66)     // the texture is dark: over it, a cold mid grey
#define STONE_WARM half3(1.75, 1.46, 1.16)     // where the face broke fresh
#define STONE_DARK half3(0.84, 0.88, 0.96)     // wet and shaded beds
#define SNOW_LOOK half3(0.78, 0.82, 0.88)
#define MOSS_LOOK half3(0.125, 0.118, 0.045)

float StoneHash(float3 p) { p = frac(p * 0.1031); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z); }

// Smooth noise, 0 to 1.
half StoneNoise(float3 p)
{
    float3 i = floor(p), f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    float4 low = float4(StoneHash(i), StoneHash(i + float3(1, 0, 0)), StoneHash(i + float3(0, 1, 0)), StoneHash(i + float3(1, 1, 0)));
    float4 high = float4(StoneHash(i + float3(0, 0, 1)), StoneHash(i + float3(1, 0, 1)), StoneHash(i + float3(0, 1, 1)), StoneHash(i + 1.0));
    float4 a = lerp(low, high, f.z);
    float2 b = lerp(a.xz, a.yw, f.x);
    return lerp(b.x, b.y, f.y);
}

// The colour laid over the stone's texture: broad lighter and darker faces, tilted beds (mountains.json, strata), streaks of water, ochre breaks.
half3 StoneTint(float3 p, half3 n)
{
    half broad = StoneNoise(p / 23.0), mid = StoneNoise(p / 6.3 + 11.0);
    float bed = p.y + 0.34 * p.x * 0.35 - 0.22 * p.z * 0.35 + 3.0 * broad;
    half beds = StoneNoise(float3(bed / 2.6, broad * 2.0, 3.0));
    half streak = StoneNoise(p * float3(0.45, 0.04, 0.45) + 7.0) * saturate(1.3 - abs(n.y) * 1.6);
    half3 tint = lerp(STONE_DARK, STONE_LOOK, saturate(0.30 + 0.55 * broad + 0.35 * beds));
    tint = lerp(tint, STONE_WARM, smoothstep(0.60, 0.82, mid * 0.6 + broad * 0.4) * 0.45);
    return tint * (1.0 - 0.34 * smoothstep(0.45, 0.85, streak));
}

// How much old snow lies here: none under y 46, traces by the road, half the ledges at 100 m, all but the steep faces from 170 m. It keeps
// longer on the north side. detail: the texture's own relief, 0 in a crack, 1 on a crest.
half StoneSnow(float3 p, half3 n, half detail)
{
    half high = smoothstep(52.0, 178.0, p.y);
    half broken = StoneNoise(p / 13.0) * 0.55 + StoneNoise(p / 3.1 + 5.0) * 0.45;
    half need = lerp(lerp(1.27, 0.60, high), 0.38, smoothstep(170.0, 330.0, p.y));      // the great peaks are white but for their walls
    half has = saturate(n.y) * 0.80 + 0.07 * n.z + broken * 0.55 + (0.5 - detail) * 0.16;
    return smoothstep(need, need + 0.13, has) * smoothstep(46.0, 58.0, p.y);
}

// Moss on ledges and rock tops, less of it with height.
half StoneMoss(float3 p, half3 n, half detail)
{
    half patch = StoneNoise(p / 2.6 + 23.0) * 0.6 + StoneNoise(p / 0.7 + 41.0) * 0.4;
    half ledge = smoothstep(0.38, 0.85, n.y);
    return smoothstep(0.56, 0.72, patch * 0.72 + ledge * 0.30 - detail * 0.10) * ledge * (1.0 - 0.85 * smoothstep(80.0, 135.0, p.y));
}

#endif
