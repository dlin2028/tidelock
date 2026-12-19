using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        void DrawGeuBlast(CameraFrame frame, Vector3 pos, float radius, float age, float t, float front,
            int seed, bool water, bool surface, bool close, bool commander, in ProjectileLook warhead)
        {
            var fx = frame.Flight;
            var heat = commander ? new Color(1, .84f, .55f) : new Color(1, .76f, .33f);
            float heading = 2 * Mathf.PI * Hash01(seed, 92);
            float expansion = 1 - Mathf.Pow(1 - Mathf.Clamp01(front), 4);
            float spread = Mathf.Sqrt(t);
            float loft = .31f * expansion + .64f * (1 - Mathf.Pow(1 - t, 3)) + .59f * spread;
            if (warhead.Form.Shape == FlightShape.SubLaunch) loft *= .82f;
            var crown = pos + Vector3.up * (radius * loft) + SmokeWind * age;
            float flash = 1 - Mathf.SmoothStep(0, 1, age / .68f);
            float fire = 1 - Mathf.SmoothStep(0, 1, front / 1.46f);
            float cloud = Mathf.SmoothStep(0, 1, front * 3) * (1 - Mathf.SmoothStep(0, 1, (t - .49f) / .51f));

            if (surface && t < .68f)
                DisplacedSurface(fx, pos, radius * 1.33f, t / .68f, seed + 107, close ? 52 : 16);
            if (surface && front < 1)
                GeuBaseSurge(fx, pos, radius, front, heading, seed, close);

            // Draw the distant halves of the vapor layers behind the rising cap.
            void Condensation(Vector3 hemisphere)
            {
                if (t > .09f && t < .64f)
                {
                    float u = (t - .09f) / .55f;
                    float veil = Mathf.Sin(u * Mathf.PI);
                    Vector3 collar = Vector3.Lerp(pos, crown, .61f - .19f * u);
                    GeuCollar(fx, collar, radius * (.56f + .57f * Mathf.Sqrt(u)), radius * (.047f + .088f * u),
                        Opacity(Ivory, .85f * veil), seed + 214, u, close ? 88 : 36, hemisphere);
                    if (close && !commander)
                        GeuCollar(fx, collar + Vector3.up * (.16f * radius), radius * (.44f + .51f * u),
                            radius * (.04f + .05f * u), Opacity(Ivory, .66f * veil), seed + 323, u, 76, hemisphere);
                }
            }
            if (frame.GroundForward != Vector3.zero) Condensation(frame.GroundForward);

            // The wind bends the top of the stem before it can move the base.
            int levels = close ? 8 : 5;
            for (int i = 0; i < levels; i++)
            {
                float k = (i + .4f) / levels;
                var axis = Vector3.Lerp(pos, crown, k);
                axis += Radial(heading + 2.4f * i + 4 * t) * (.043f * radius * expansion);
                float width = .28f - .13f * Mathf.Sin(k * Mathf.PI) + .07f * spread;
                var tint = Color.Lerp(heat, Cinder, .67f * k);
                fx.Volume(FlightMesh.Shell.Smoke, axis, radius * expansion * width,
                    Opacity(tint, cloud * (1 - t * (1 - k))), seed + i, t, aspect: close ? 1.28f : 1.7f);
            }

            if (close && !water && surface)
            {
                float elapsed = frame == guideFrame ? t * 16 : age;
                if (elapsed < 16) BlastDebris(fx, pos, radius, elapsed, seed, heat);
            }

            // Convection carries the inner puffs upward, over the lip and back under the rim.
            float widthCap = radius * (.38f * expansion + .39f * spread);
            float roll = 7 * spread + 2 * t;
            var cap = crown + Vector3.up * (.13f * widthCap);
            frame.Lights.Cloud(cap, widthCap * 1.55f, .88f * cloud);
            fx.Volume(FlightMesh.Shell.Smoke, cap, widthCap * 1.04f, Opacity(heat, cloud), seed + 61, t, aspect: .79f);
            int lobes = close ? 14 : 9;
            for (int i = 0; i < lobes; i++)
            {
                float variation = Hash01(seed + 47, i);
                float phase = roll + 2.6f * variation;
                float distance = .78f + .15f * Mathf.Sin(phase);
                Vector3 radial = Radial(heading + i * (2 * Mathf.PI / lobes) + .32f * t);
                Vector3 center = crown + widthCap * (radial * distance + Vector3.up * (.19f * Mathf.Cos(phase)));
                float size = widthCap * (.46f + .25f * variation);
                var tint = Color.Lerp(heat, Cinder, .12f + .41f * variation);
                fx.Volume(FlightMesh.Shell.Smoke, center, size, Opacity(tint, cloud), seed + 72 + i, t);
                if (close && i % 2 == 0)
                {
                    var crest = center + widthCap * (.27f * Vector3.up - .26f * radial);
                    fx.Volume(FlightMesh.Shell.Smoke, crest, size * .78f, Opacity(heat, cloud), seed + 96 + i, t);
                }
            }

            var source = Vector3.Lerp(pos, crown, .78f);
            if (fire > 0)
            {
                var sunlight = Color.Lerp(heat, Ivory, .92f * flash);
                frame.Lights.Add(source + Vector3.up * (.26f * radius), sunlight,
                    radius * (3.1f + 2.8f * flash), 19 * flash + 6 * fire);
            }
            if (front < 1)
            {
                float reach = radius * (.082f + .71f * expansion);
                float fade = 1 - Mathf.SmoothStep(0, 1, (front - .28f) / .72f);
                var center = crown - Vector3.up * (.12f * reach);
                fx.Volume(FlightMesh.Shell.Core, center, reach * (.86f - .26f * front),
                    Opacity(heat, fade), seed, front, aspect: 1 - .31f * expansion);
                fx.Volume(FlightMesh.Shell.Fire, center, reach, Opacity(heat, fade), seed + 23, front,
                    aspect: 1 - .33f * expansion);
                fx.BlastBloom(center, radius * 3.72f, heat, age, front);
            }

            Condensation(-frame.GroundForward);
        }

        void GeuBaseSurge(FlightMesh fx, Vector3 origin, float radius, float front, float heading, int seed, bool close)
        {
            float reach = radius * (.1f + 1.42f * (1 - Mathf.Pow(1 - front, 3)));
            float width = radius * (.052f + .17f * front);
            float strength = Mathf.Clamp01(front * 9) * (1 - Mathf.SmoothStep(0, 1, (front - .34f) / .66f));
            int count = close ? 96 : 40;
            Vector3 last = default, lastEdge = default;
            Color lastTint = Color.clear;
            for (int i = 0; i <= count; i++)
            {
                float angle = heading + (i % count) * (2 * Mathf.PI / count);
                var dir = Radial(angle);
                float roll = 7 * front + angle * 9 + 1.6f * Mathf.Sin(angle * 5);
                float scale = .73f + .74f * Hash01(seed + 7, i % count);
                Vector3 crest = origin + dir * (reach + width * .39f * Mathf.Sin(roll));
                float ground = fx == guideFrame?.Flight ? 0 : world.Map.Height(Xz(crest));
                crest.y = Mathf.Max(0, ground) + width * (.38f + .27f * Mathf.Cos(roll));
                var ash = ground < -.05f ? Spindrift : GroundDust;
                if (i < count) fx.Puff(crest, width * scale, Opacity(ash, .73f * strength), seed + 112 + i, front);
                // A thin sheet of condensation races just ahead of the rolling dust.
                var lip = crest + dir * (.74f * width);
                var edge = dir * (width * .38f * scale);
                var tint = Opacity(Ivory, strength * (.39f + .27f * Mathf.Cos(roll)) * scale);
                if (i > 0) fx.Ribbon(last, lip, lastEdge, edge, lastTint, tint);
                last = lip;
                lastEdge = edge;
                lastTint = tint;
            }
        }

        static void GeuCollar(FlightMesh fx, Vector3 center, float reach, float width, Color tint, int seed, float t, int count,
            Vector3 hemisphere = default)
        {
            float heading = Hash01(seed, 37) * 2 * Mathf.PI;
            for (int i = 0; i < count; i++)
            {
                float angle = heading + i * (2 * Mathf.PI / count);
                float variation = Hash01(seed + 3, i);
                float wave = Mathf.Sin(5 * angle + 4 * t) + .5f * Mathf.Cos(11 * angle - 2 * t);
                var axis = Radial(angle);
                if (Vector3.Dot(axis, hemisphere) < 0) continue;
                var centerline = center + axis * (reach + width * .21f * wave);
                fx.Puff(centerline + Vector3.up * (width * .19f * wave), width * (.76f + .53f * variation),
                    Opacity(tint, .68f + .31f * Mathf.Sin(angle * 3 + t)), seed + i, t);
            }
        }
    }
}
