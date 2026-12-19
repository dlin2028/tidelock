using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        static readonly Color XebyllCopper = new Color(1, .32f, .048f);
        static readonly Color XebyllPollen = new Color(.67f, 1, .21f);

        void DrawXebyllBlast(CameraFrame frame, Vector3 pos, float radius, float age, float t,
            float front, int seed, bool water, bool surface, bool close, bool commander, in ProjectileLook warhead)
        {
            var fx = frame.Flight;
            float opening = 1 - Mathf.Pow(1 - Mathf.Clamp01(front * 1.6f), 3);
            float fade = 1 - Mathf.SmoothStep(0, 1, (t - .54f) / .46f);
            float ignition = 1 - Mathf.SmoothStep(0, 1, age / .63f);
            float heat = 1 - Mathf.SmoothStep(0, 1, (t - .04f) / .29f);
            float spin = 16 * t / (1 + 1.2f * t);
            float lift = .04f + Mathf.Sqrt(t) * (commander ? 1.18f : 1.32f);
            float spread = .07f + .77f * opening + .31f * t;
            var crown = pos + Vector3.up * (radius * lift) + SmokeWind * age;
            var heart = Vector3.Lerp(pos, crown, .81f);
            Color copper = Color.Lerp(XebyllCopper, Ivory, ignition);
            var light = Color.Lerp(XebyllPollen, copper, heat);

            frame.Lights.Add(heart + Vector3.up * (.18f * radius), light, radius * (2.6f + 2.9f * ignition),
                17 * ignition + 5 * heat + .62f * fade);
            if (surface && t < .53f)
                DisplacedSurface(fx, pos, radius * 1.46f, t / .53f, seed + 73, close ? 48 : 20);

            // A twisting column feeds the ring. It lifts away from the ground as the seed burns out.
            float stem = fade * opening * (1 - Mathf.SmoothStep(0, 1, (t - .35f) / .43f));
            int levels = close ? 9 : 5;
            for (int i = 0; i < levels && stem > 0; i++)
            {
                float k = (i + .5f) / levels;
                var dir = Radial(spin * 1.37f - 5 * k);
                var center = Vector3.Lerp(pos, crown, k + .46f * t * (1 - k))
                    + dir * (radius * spread * (.064f + .12f * k));
                float width = radius * spread * (.21f + .075f * Mathf.Cos(6.28f * k));
                Color vapor = water ? Color.Lerp(Spindrift, copper, k) : copper;
                fx.Volume(FlightMesh.Shell.Smoke, center, width, Opacity(vapor, .84f * stem), seed + i, t);
            }

            if (front < 1)
            {
                float burn = 1 - Mathf.SmoothStep(0, 1, (front - .37f) / .63f);
                float width = radius * (.085f + .31f * opening) * (1 - .46f * front);
                fx.Volume(FlightMesh.Shell.Core, heart, width * .72f, Opacity(copper, burn), seed, front, aspect: 1.23f);
                fx.Volume(FlightMesh.Shell.Fire, heart, width, Opacity(copper, burn), seed + 37, front);
            }

            frame.Lights.Cloud(crown, radius * spread, .63f * fade);
            fx.Volume(FlightMesh.Shell.Torus, crown, radius * spread, Opacity(XebyllCopper, fade),
                seed + 11, t, .61f);
            XebyllTendrils(fx, crown, radius * spread, t, spin, opening * fade, seed, close, commander);
            if (front < 1) fx.BlastBloom(heart, radius * 3.1f, copper, age, front);
        }

        static void XebyllTendrils(FlightMesh fx, Vector3 crown, float size, float t, float spin,
            float strength, int seed, bool close, bool commander)
        {
            int arms = commander ? 4 : 3;
            int segments = close ? 48 : 20;
            float germination = Mathf.SmoothStep(0, 1, (t - .055f) / .28f);
            float unfurl = Mathf.SmoothStep(0, 1, t / .095f) * (1 - Mathf.SmoothStep(0, 1, (t - .15f) / .22f));
            float heading = spin + 6.28f * Hash01(seed, 13);
            for (int arm = 0; arm < arms; arm++)
            {
                float angle = heading + arm * (2 * Mathf.PI / arms);
                float pitch = .84f + .4f * Hash01(seed + 61, arm);
                Vector3 Path(float u)
                {
                    // Differential rotation carries the outer tips behind the plume.
                    float phase = angle - pitch * u * (1.14f + .34f * spin);
                    float curl = 6.28f * u - 1.4f * spin + arm;
                    float reach = .34f + (.84f + .78f * unfurl) * u + .086f * Mathf.Sin(curl);
                    return crown + size * (Radial(phase) * reach + Vector3.up *
                        (.22f * Mathf.Cos(curl) - u * u * (.33f + .56f * germination)));
                }
                Vector3 last = Path(0), next = last, lastEdge = default;
                Color lastColor = Color.clear;
                for (int j = 0; j <= segments; j++)
                {
                    float u = (float)j / segments;
                    Vector3 tip = next;
                    next = Path((float)(j + 1) / segments);
                    float pulse = .73f + .27f * Mathf.Cos(15 * u - 3 * spin);
                    float envelope = Mathf.Sin(Mathf.PI * u);
                    float width = size * ((.09f + .091f * unfurl) * envelope * pulse + .004f);
                    Color tint = Color.Lerp(XebyllCopper, XebyllPollen, germination + unfurl * u * u);
                    Color color = Opacity(tint, strength * envelope * pulse);
                    var edge = fx.RibbonEdge(next - last, width);
                    if (j > 0)
                    {
                        fx.Ribbon(last, tip, lastEdge, edge, lastColor, color);
                        if (close)
                            fx.Ribbon(last, tip, lastEdge * .19f, edge * .19f,
                                Opacity(lastColor, .81f), Opacity(color, .81f));
                    }
                    if (j % (close ? 4 : 3) == 1)
                    {
                        fx.Puff(tip, size * (.095f + .13f * envelope),
                            Opacity(tint, strength * .47f * pulse), seed + 53 * arm + j, t);
                        float bud = strength * unfurl * envelope * pulse;
                        fx.Glow(tip, size * .23f, Opacity(XebyllPollen, bud));
                        fx.Glow(tip, size * .067f, Opacity(Ivory, bud));
                    }
                    last = tip;
                    lastEdge = edge;
                    lastColor = color;
                }
            }

            // Spores detach in staggered cohorts and settle while the main vortex is still turning.
            int count = close ? 112 : 40;
            for (int i = 0; i < count; i++)
            {
                float born = .03f + .67f * Hash01(seed + 74, i);
                float u = (t - born) / (.2f + .21f * Hash01(seed + 45, i));
                if (u <= 0 || u >= 1) continue;
                float azimuth = heading + (i % arms) * (2 * Mathf.PI / arms) - 1.7f * u - Hash01(seed + 9, i);
                float distance = .55f + u * (.31f + .56f * Hash01(seed + 29, i) + .68f * unfurl);
                float height = .23f * Mathf.Sin(azimuth * 3) + .38f * u - 1.53f * u * u;
                Vector3 p = crown + size * (Radial(azimuth) * distance + Vector3.up * height);
                float glow = strength * Mathf.Sin(Mathf.PI * u);
                var mote = Color.Lerp(XebyllCopper, XebyllPollen, Mathf.Clamp01(germination + u));
                fx.Glow(p, size * .109f, Opacity(mote, glow));
                fx.Glow(p, size * .042f, Opacity(Ivory, glow));
            }
        }
    }
}
