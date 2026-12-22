using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        void NukeFx(in WeaponFx f)
        {
            if (f.Stage == FxStage.Impact) NukeAftershock(f);
            else if (f.Stage == FxStage.Flight) NukeMotor(f);
            else NukeHatch(f);
        }

        static void NukeHatch(in WeaponFx f)
        {
            bool cold = f.Spec?.Role == Role.MissileSub || f.Water;
            bool venting = f.Stage == FxStage.Charge;
            float s = f.Size, time = venting ? 0 : f.Age;
            float pressure = venting ? Mathf.SmoothStep(0, 1, f.T) : 1 - Mathf.SmoothStep(0, 1, time / .21f);
            float lift = 1 - Mathf.Exp(-6 * time);
            Vector3 lip = f.Start + Vector3.up * (.05f * s);
            Color steam = cold ? Spindrift : Color.Lerp(Vapor, Ivory, .56f);
            // The submarine's ejection gas drives a crown of spray. Only land silos ignite in the tube.
            if (!cold && pressure > 0)
            {
                float flash = pressure * (venting ? Mathf.SmoothStep(0, .62f, (f.T - .74f) / .26f) : 1) * f.Strength;
                f.Sprite(Motif.Flare, lip, 1.13f * s, Gold, flash, 0, .48f);
                f.Light(lip, Fire, 2.7f * s, 2.2f * flash);
                if (!venting)
                    f.Strip(Motif.Jet, lip, lip + Vector3.up * s * (.64f + lift), .32f * s, .12f * s, Ivory, flash, 0);
            }

            const int ports = 6;
            for (int i = 0; i < ports; i++)
            {
                float a = i * (2 * Mathf.PI / ports);
                Vector3 radial = Radial(a);
                float u = venting ? Mathf.SmoothStep(0, 1, (f.T - .06f * i) / .69f) : 1;
                float age = time / (.86f + .45f * f.Random(i));
                if (u <= 0 || age >= 1) continue;
                Vector3 vent = lip + radial * (.18f * s);
                float height = cold ? .19f * u + 3.7f * age * (1 - age) : .13f * u + age * age;
                Vector3 drift = radial * (.24f * u + lift * (.46f + .61f * f.Random(i + 8)));
                Vector3 plume = vent + s * (drift + Vector3.up * height + SmokeWind * (.42f * age * age));
                float width = s * (.21f * u + .26f * lift + .27f * age);
                float opacity = u * (1 - age * age) * f.Strength;
                if (!venting) opacity *= 1 - Mathf.SmoothStep(0, 1, (f.T - .76f) / .24f);
                f.Sprite(cold ? Motif.Mist : Motif.Smoke, plume, width, steam, .66f * opacity, a + age);
                if (pressure > 0)
                    f.Strip(Motif.Plume, vent, plume, .046f * s, width, steam, pressure * opacity, .2f * opacity);
                if (!venting && (i & 1) == 0)
                {
                    Vector3 wake = Vector3.Lerp(vent, plume, .58f) + Vector3.up * (.32f * s * lift);
                    f.Sprite(Motif.Mist, wake, width * .84f, Ivory, lift * opacity * .52f, -a, 1.4f);
                }
            }
        }

        static void NukeMotor(in WeaponFx f)
        {
            float length = Vector3.Distance(f.Start, f.End);
            if (length <= .001f) return;
            float s = Mathf.Min(f.Size, length);
            bool cold = f.Spec?.Role == Role.MissileSub && f.End.y < 0;
            float boost = Mathf.Clamp01(f.Axis.y);
            float pulse = JetPulse(f.Age, f.Seed);
            float power = f.Strength * (.66f + .34f * boost);
            Vector3 flow = -f.Axis * (s * (.62f + .4f * boost + .15f * pulse));
            if (cold)
            {
                f.Strip(Motif.Plume, f.End, f.End + flow, .1f * s, .36f * s, Spindrift, power, 0);
                for (int i = 0; i < 4; i++)
                {
                    float u = Mathf.Repeat(f.Age * 2 + i * .39f, 1);
                    var bubble = f.End + flow * u + Radial(i * 2.4f) * (s * u * .28f);
                    f.Sprite(Motif.Mist, bubble, s * (.12f + .18f * u), Ivory, .48f * power * Mathf.Sin(u * Mathf.PI), i);
                }
                return;
            }

            // Short, separated compression diamonds inside the existing continuous exhaust.
            Color hot = Color.Lerp(f.Tint, Ivory, .65f);
            f.Sprite(Motif.Halo, f.End, .46f * s, hot, power * pulse);
            f.Strip(Motif.Jet, f.End, f.End + flow, .12f * s, .06f * s, f.Tint, power, 0);
            if (boost > 0) f.Light(f.End, hot, 2.1f * s, .8f * power * boost * pulse);
            for (int i = 0; i < 3; i++)
            {
                float k = 1 - .22f * i;
                Vector3 center = f.End + flow * (.11f + .19f * i);
                Vector3 span = flow * (.082f * k);
                f.Strip(Motif.Tracer, center - span, center, .01f * s, .09f * s * k, hot, 0, k * power);
                f.Strip(Motif.Tracer, center, center + span, .09f * s * k, .01f * s, Ivory, k * power, 0);
            }
        }

        void NukeAftershock(in WeaponFx f)
        {
            // Synchronize with the faction cloud, including Iskur's initial compression.
            float delay = f.Spec?.Faction == 2 ? .048f : 0;
            float t = (f.T - delay) / (1 - delay);
            if (t < 0 || t >= 1) return;
            float s = f.Size;
            Vector3 source = f.Start + Vector3.up * (.26f * s);
            float flash = f.Strength * Mathf.Exp(-76 * t);
            if (flash > .01f)
            {
                f.Sprite(Motif.Flare, source, 3.8f * s, Ivory, flash, 0, .31f);
                f.Sprite(Motif.Flash, source, 2.6f * s, f.Tint, flash * .64f, f.Random(61) * 6);
            }

            // The first blast throws fingers of vapor outward. The rising stem then pulls
            // their cooler edges back toward its base, leaving the center unobscured.
            bool air = f.Surface == StrikeSurface.Air;
            bool spray = f.Water || air;
            Color ash = spray ? Spindrift : GroundDust;
            float heading = f.Random(60) * (2 * Mathf.PI);
            const int count = 9;
            for (int i = 0; i < count; i++)
            {
                float variation = f.Random(i);
                float u = (t - .024f * variation) / (.74f + .22f * f.Random(32 + i));
                if (u <= 0 || u >= 1) continue;
                float push = 1 - Mathf.Exp(-18 * u);
                float draw = Mathf.SmoothStep(0, 1, (u - .24f) / .76f);
                float angle = heading + i * 2.4f + variation * .74f + draw * .41f;
                Vector3 radial = Radial(angle);
                float reach = push * (1.63f + .86f * variation) * (1 - .84f * draw);
                float height = .11f + push * (.14f + .38f * f.Random(i + 16)) + draw * draw * 1.9f;
                Vector3 p = f.Start + s * (radial * reach + SmokeWind * (.45f * draw));
                if (!air) p.y = f.Floor;
                p.y += s * height;
                float opacity = f.Strength * push * (1 - u * u);
                float width = s * (.13f + .38f * push + .26f * u);
                Color tint = Color.Lerp(ash, Ivory, Mathf.Exp(-8 * u));
                f.Sprite(spray ? Motif.Mist : Motif.Dust, p, width, tint, opacity * .61f, angle, .75f + draw);
                if (u < .27f)
                {
                    Vector3 basePoint = p - (radial * .87f + Vector3.up * .18f) * (s * push);
                    f.Strip(Motif.Plume, basePoint, p, .04f * s, width * .69f, tint, 0, .8f * opacity * (1 - u / .27f));
                }
                if ((i & 1) == 0) continue;
                float drift = Mathf.Sin(Mathf.PI * u);
                Vector3 tip = p + s * drift * (radial * .29f + Vector3.up * (.31f + .58f * variation));
                f.Sprite(spray ? Motif.Mist : Motif.Smoke, tip, .64f * width, spray ? Ivory : Soot,
                    .54f * opacity * drift, -angle);
            }
        }
    }
}
