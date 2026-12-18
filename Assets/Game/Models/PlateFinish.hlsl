// Hull maps use byte-linear value, relief, accent and exposed substrate.
// The abrasion map packs paint grain, scratches, dirt and tooling striations.
TEXTURE2D(_FieldPlates);
TEXTURE2D(_CarapacePlates);
TEXTURE2D(_CeramicPlates);
TEXTURE2D(_GrownPlates);
TEXTURE2D(_Machinery);
SAMPLER(sampler_FieldPlates);

float3 PlateHash(float2 cell)
{
    float3 p = frac(cell.xyx * float3(.1031, .1030, .0973));
    p += dot(p, p.yzx + 33.33);
    return frac((p.xxy + p.yzz) * p.zyx);
}

// Each vertex of a triangular lattice selects an independent piece of the
// sheet. The offset stays constant within a patch, preserving straight cuts.
// The gradients are from before the offset, keeping the mip choice continuous.
half4 PlatePatch(float2 node, float2 uv, float2 dx, float2 dy, float family)
{
    float3 offset = PlateHash(node);
    float signUV = offset.z < .5 ? 1 : -1;
    uv = uv * signUV + offset.xy;
    half4 sampleValue;
    [branch] if (family < 1.5) sampleValue = SAMPLE_TEXTURE2D_GRAD(_FieldPlates, sampler_FieldPlates, uv, dx, dy);
    else if (family < 2.5) sampleValue = SAMPLE_TEXTURE2D_GRAD(_CarapacePlates, sampler_FieldPlates, uv, dx, dy);
    else if (family < 3.5) sampleValue = SAMPLE_TEXTURE2D_GRAD(_CeramicPlates, sampler_FieldPlates, uv, dx, dy);
    else if (family < 4.5)
    {
        // Xebyll panels share the machinery's access hatches. Keep the
        // laminate and its fine capillaries below the machined seams.
        half4 frame = SAMPLE_TEXTURE2D_GRAD(_FieldPlates, sampler_FieldPlates, uv, dx, dy);
        half4 shell = SAMPLE_TEXTURE2D_GRAD(_GrownPlates, sampler_FieldPlates, uv, dx, dy);
        sampleValue = lerp(frame, shell, half4(.32,.10,.09,.76));
    }
    else sampleValue = SAMPLE_TEXTURE2D_GRAD(_Machinery, sampler_FieldPlates, uv, dx, dy);
    return sampleValue;
}

half4 PlatePlane(float2 pos, float2 dx, float2 dy, float family, float2 offset)
{
    float2 uv = pos + offset;
    float2 q = float2(uv.x - .5773503 * uv.y, 1.1547005 * uv.y) * 1.34;
    float2 base = floor(q);
    float2 f = frac(q);
    float direction = f.x + f.y > 1 ? -1 : 1;
    if (direction < 0)
    {
        f = 1 - f;
        base += 1;
    }
    float3 weight = float3(1 - f.x - f.y, f);
    // Blend only at patch edges. A broad crossfade doubles the hatch outlines.
    weight = smoothstep(0, .16, weight - max(weight.x,max(weight.y,weight.z)) + .16);
    weight /= dot(weight, 1.0.xxx);
    half4 plate = 0;
    [branch] if (weight.x > 0) plate += weight.x * PlatePatch(base, uv, dx, dy, family);
    [branch] if (weight.y > 0) plate += weight.y * PlatePatch(base + float2(direction,0), uv, dx, dy, family);
    [branch] if (weight.z > 0) plate += weight.z * PlatePatch(base + float2(0,direction), uv, dx, dy, family);
    return plate;
}

half4 Plating(float3 p, float3 dx, float3 dy, float3 w, float4 identity)
{
    float2 offset = identity.xy * float2(37.17,29.73);
    float family = identity.w;
    float pitch = family == 5 ? 24 : 32;
    p /= pitch;
    dx /= pitch;
    dy /= pitch;
    // Drop the vanishing contribution of edge-on projections.
    w = max(0, w*w - .002);
    w /= max(.0001, dot(w,1.0.xxx));
    half4 plate = 0;
    [branch] if (w.x > 0) plate += w.x * PlatePlane(p.zy, dx.zy, dy.zy, family, offset);
    [branch] if (w.y > 0) plate += w.y * PlatePlane(p.xz, dx.xz, dy.xz, family, offset + float2(11.39,7.23));
    [branch] if (w.z > 0) plate += w.z * PlatePlane(p.xy, dx.xy, dy.xy, family, offset + float2(5.01,22.4));
    return plate;
}

// Tool marks follow the axis of the part. A second oblique pass changes
// the local concentrations of rust and chips without sliding over the mesh.
half4 Abrasion(float3 p, float3 w, float2 seed)
{
    float3 uv = p / 12 + float3(seed.x, seed.y, seed.x + seed.y);
    w /= max(.001, dot(w, 1.0.xxx));
    half4 wear = SAMPLE_TEXTURE2D(_Weather, sampler_Weather, uv.zy) * w.x
               + SAMPLE_TEXTURE2D(_Weather, sampler_Weather, uv.zx) * w.y
               + SAMPLE_TEXTURE2D(_Weather, sampler_Weather, uv.xy) * w.z;
    float2 crossUV = float2(.68*p.x + .47*p.y - .54*p.z, .79*p.y + .55*p.z + .23*p.x);
    half4 crossing = SAMPLE_TEXTURE2D(_Weather, sampler_Weather, crossUV / 17.67 + seed.yx);
    wear.g = max(wear.g * (.32 + crossing.b), crossing.g * .67);
    wear.b = wear.b * .56 + crossing.b * .44;
    return wear;
}

float3 ShellFinish(float3 paint, float3 p, float4 identity, half4 coat, half4 plate, half4 wear,
    half mask, half rim, half wearMask)
{
    // Long variations are independent of the plate layout. Seeded at the
    // blueprint level, so a class retains its palette across the fleet.
    float2 uv = p.xz + p.y * float2(.73,-.41);
    float2 phase = frac(identity.xy * float2(61.31,31.03));
    float2 washUV = float2(uv.x + uv.y*.38, uv.y - uv.x*.38) / 107 + phase;
    half wash = SAMPLE_TEXTURE2D(_Weather, sampler_Weather, washUV).b;
    half accent = saturate((plate.b - .52) * 2.2) * mask;
    half recess = saturate((.48 - plate.b) * 2.5) * mask;
    half metal = plate.a * mask;
    half variation = (plate.r - .5) * mask;
    paint *= 1 + variation * 1.27 + (wash - .47) * mask * .17;
    paint *= 1 - .75 * recess;

    // One insignia band group per design, measured in hull coordinates.
    // The wear field eats into the paint. Recesses and exposed parts stay clear.
    float3 local = p / max(.001, identity.z * 10);
    float2 cut = PlateHash(identity.xx * float2(5.8,14.2)).xy;
    float path = local.z + abs(local.x) * lerp(.12,.56,cut.y) + .17 * local.y;
    float band = path - lerp(-.89,.89,cut.x);
    float soft = clamp(fwidth(band), .002, .055);
    half broad = 1 - smoothstep(.051 - soft, .051 + soft, abs(band));
    half pin = 1 - smoothstep(.010 - soft, .010 + soft, abs(band - .09));
    half intact = saturate(1 - wear.g * 1.5 - recess - metal) * smoothstep(.14,.31,plate.g);
    half marking = saturate(broad * .72 + pin) * intact * mask;

    // Disruptive field paint with long broken facets, oxidised edges on
    // bronze, cold glaze on ceramic, and iridescent deposits on grown shell.
    [branch] if (identity.w < 1.5)
    {
        float2 camo = float2(uv.x - uv.y*.31, uv.y + uv.x*.62) / 44 + phase;
        float2 patches = (floor(camo * float2(37,56)) + .5) / float2(37,56);
        half value = SAMPLE_TEXTURE2D_GRAD(_Weather, sampler_Weather, patches, ddx(camo), ddy(camo)).b;
        half light = smoothstep(.51,.63,value);
        half shade = 1 - smoothstep(.28,.39,value);
        half3 dye = lerp(half3(.67,.73,.71), half3(1,1,1), 1 - shade);
        dye = lerp(dye, half3(1.24,1.13,1.01), light);
        paint *= lerp(1, dye, coat.x * mask * (.68 + .25 * phase.x));
        paint = lerp(paint, half3(.805,.76,.573), marking * coat.x * .68);
        paint = lerp(paint, half3(.46,.46,.425) * (.59 + .86 * plate.r), metal * .79);
        paint = lerp(paint, half3(.98,.68,.17), accent);
    }
    else if (identity.w < 2.5)
    {
        paint *= 1 + coat.y * mask * (wash - .41) * half3(.69,.26,-.32);
        paint += coat.y * rim * rim * half3(.042,.032,.022);
        paint = lerp(paint, half3(.41,.337,.285) * (.41 + plate.r), metal * .72);
        half3 ochre = lerp(half3(.42,.284,.166),half3(.78,.552,.242),saturate(.16 + plate.r + wear.r*.24));
        paint = lerp(paint, ochre, saturate(accent * .81 + marking * coat.y * .7));
    }
    else if (identity.w < 3.5)
    {
        paint *= 1 + coat.z * mask * (wash - .48) * half3(.20,.18,.08);
        paint = lerp(paint, half3(.175,.215,.31) * (.47 + plate.r), metal);
        paint = lerp(paint, half3(.336,.341,.449), saturate(accent + marking * coat.z * .67));
    }
    else if (identity.w < 4.5)
    {
        // Fine growth lines stay within the fired panels. Exposed fibres
        // pick up a cool patina where the outer laminate has worn through.
        paint *= 1 + coat.w * mask * (wash - .47) * half3(.22,.32,.27);
        paint = lerp(paint,half3(.66,.395,.26) * (.56 + plate.r),accent * .58);
        paint = lerp(paint,lerp(half3(.108,.229,.216),half3(.18,.392,.342),rim),metal * .82);
    }
    else
    {
        half3 steel = half3(.50,.524,.54) * (.46 + plate.r);
        paint = lerp(paint,steel,metal);
        paint = lerp(paint,half3(.86,.54,.174),accent);
    }
    half3 undercoat = identity.w == 4 ? half3(.624,.42,.297) : half3(.67,.63,.55);
    return lerp(paint, undercoat, wearMask);
}
