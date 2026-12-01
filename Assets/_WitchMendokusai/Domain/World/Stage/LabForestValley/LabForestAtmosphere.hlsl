#ifndef WM_LAB_FOREST_ATMOSPHERE_INCLUDED
#define WM_LAB_FOREST_ATMOSPHERE_INCLUDED

float ForestHash(float2 p)
{
    float3 q = frac(float3(p.xyx) * .1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

float ForestNoise(float2 p)
{
    float2 cell = floor(p);
    float2 t = frac(p);
    t = t * t * (3 - 2 * t);
    return lerp(lerp(ForestHash(cell), ForestHash(cell + float2(1, 0)), t.x),
        lerp(ForestHash(cell + float2(0, 1)), ForestHash(cell + 1), t.x), t.y);
}

float ForestCloudDensity(float2 p)
{
    return ForestNoise(p) * .52 + ForestNoise(p * 2.06) * .27
        + ForestNoise(p * 4.23) * .14 + ForestNoise(p * 8.31) * .07;
}

half3 ForestSky(float3 ray, float3 toSun, half3 horizon, half3 zenith, float showSun)
{
    float height = max(ray.y, 0);
    float towardsSun = saturate(dot(ray, toSun));
    half3 sky = lerp(horizon, zenith, pow(saturate(height), .45));
    sky += half3(.24, .16, .08) * pow(towardsSun, 12) * (1 - height * .48);
    float2 p = ray.xz / (.19 + height) * 3.8 + float2(17.1, 21.5);
    float cloud = ForestCloudDensity(p);
    float sunFacingEdge = saturate((cloud - ForestCloudDensity(p + toSun.xz * .13)) * 5 + .43);
    float shape = smoothstep(.49, .65, cloud) * smoothstep(.02, .22, height);
    half3 cloudColor = lerp(half3(.26, .40, .57), half3(1.22, 1.17, 1.08), sunFacingEdge);
    sky = lerp(sky, cloudColor, shape * .93);
    float halo = pow(towardsSun, 112) * .32;
    float disk = smoothstep(.99978, .99993, towardsSun) * 3.1 * showSun;
    return sky + half3(1, .81, .57) * (halo + disk) * (1 - shape * .88);
}

half3 ForestAerial(half3 scene, float3 eye, float3 positionWS, float3 toSun, half shaft)
{
    float3 segment = positionWS - eye;
    float distanceToEye = max(length(segment), .01);
    float3 ray = segment / distanceToEye;
    float lowAir = exp(-max(0, (positionWS.y + eye.y) * .5 - 8) * .041);
    float opticalDepth = max(0, distanceToEye - 7) * (.0016 + .0045 * lowAir);
    half3 transmission = exp(-opticalDepth * float3(1.22, .93, .71));
    half3 skyLight = lerp(half3(.22, .42, .54), half3(.16, .34, .53), max(ray.y, 0));
    half3 sunScatter = half3(.73, .47, .21) * pow(saturate(dot(ray, toSun)), 8);
    return scene * transmission + (skyLight + sunScatter * .21) * (1 - transmission)
        + shaft * half3(.58, .51, .32);
}

#endif
