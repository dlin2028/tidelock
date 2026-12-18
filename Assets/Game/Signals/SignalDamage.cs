using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        enum PuffKind { Damage, Vent, Gust }

        struct Puff
        {
            public (int unit, int slot, PuffKind kind, int stamp) Key;
            public Vector3 Origin, Drift;
            public Color Tint;
            public float Born, Life, Size;
            public int Owner, Seed;
        }

        const int PuffLimit = 1536;
        readonly List<Puff> puffs = new List<Puff>(PuffLimit);
        readonly HashSet<(int, int, PuffKind, int)> emissions = new HashSet<(int, int, PuffKind, int)>(PuffLimit);
        static readonly Vector3 SmokeWind = new Vector3(.7f, 0, -.45f);
        float puffClock;
        int puffViewer;

        void Release(Unit unit, int slot, PuffKind kind, int stamp, Vector3 origin, Vector3 drift,
            Color tint, float life, float size)
        {
            if (unit.Cloaked || world.Winner != -1 || puffs.Count >= PuffLimit) return;
            var key = (unit.Id, slot, kind, stamp);
            if (!emissions.Add(key)) return;
            puffs.Add(new Puff
            {
                Key = key, Origin = origin, Drift = drift, Tint = tint, Born = puffClock,
                Life = life, Size = size, Owner = unit.Owner, Seed = (unit.Id * 113 + slot * 37 + stamp * 13) & 16383
            });
        }

        void DrawPuffs(CameraFrame frame, float clock, int viewer, float zoom, float detail)
        {
            if (viewer != puffViewer || clock < puffClock)
            {
                puffs.Clear();
                emissions.Clear();
            }
            puffViewer = viewer;
            puffClock = clock;
            int kept = 0;
            for (int i = 0; i < puffs.Count; i++)
            {
                var puff = puffs[i];
                float t = (clock - puff.Born) / puff.Life;
                if (t >= 1)
                {
                    emissions.Remove(puff.Key);
                    continue;
                }
                if (kept != i) puffs[kept] = puff;
                kept++;
                bool damage = puff.Key.kind == PuffKind.Damage;
                float alpha = damage ? detail : detail * Mathf.InverseLerp(59, 30, zoom);
                if (t <= 0 || alpha < .025f) continue;
                bool gust = puff.Key.kind == PuffKind.Gust;
                float spread = gust || damage ? Mathf.Sqrt(t) : t;
                // A fresh plume briefly follows the chassis. As it slows, buoyancy
                // and wind carry it away from the moving source.
                Vector3 point = puff.Origin + puff.Drift * (damage ? t / (1 + 3 * t) : spread);
                if (damage)
                {
                    point += SmokeWind * (puff.Life * t);
                    point.y += puff.Size * t * (.72f + .65f * t);
                }
                else if (!gust) point.y += puff.Size * t * (.36f + .84f * t);
                if (!frame.Canvas.InView(point, puff.Size) ||
                    !Friendly(viewer, puff.Owner) && !world.Lit(viewer, Xz(point))) continue;
                float fade = gust || damage ? Mathf.Min(1, t * (gust ? 7 : 11)) * (1 - t) : Mathf.Sin(t * Mathf.PI);
                float radius = gust ? .23f + .8f * spread : damage ? .125f + .59f * spread : .14f + .48f * spread;
                var tint = puff.Tint;
                if (damage)
                    tint = Color.Lerp(tint, Opacity(Vapor, tint.a), .43f * t * t);
                frame.Flight.Puff(point, radius * puff.Size, Opacity(tint, alpha * fade), puff.Seed, t);
            }
            if (kept < puffs.Count) puffs.RemoveRange(kept, puffs.Count - kept);
        }

        // Keep the breach on the same section of the hull as the vehicle
        // changes from damaged to burning to a cooling wreck.
        static Vector3 DamageOutlet(Spec d, int id, float yaw)
        {
            bool ship = d.Layer == Layer.Naval && !d.Building;
            float height = d.Layer == Layer.Air ? .08f : Fleet.Biped(d) ? 1.72f
                : d.Role == Role.Walker ? 1.37f : d.Building ? .76f : ship ? .25f
                : GroundFrame.For(d.Role, d.Tier, d.Faction).Deck + .14f;
            float side = ((id & 1) == 0 ? 1 : -1) * (ship ? .15f : .36f);
            return Quaternion.Euler(0, yaw, 0) * new Vector3(side, height, -.48f);
        }

        void DrawDamage(CameraFrame frame, Unit unit, Vector3 position, float alpha, float clock, float detail)
        {
            if (unit.Layer == Layer.Sub || unit.Y < -.7f || unit.Cloaked) return;
            float severity = Mathf.InverseLerp(.46f, .05f, unit.HP / unit.MaxHP);
            float size = unit.Def.Radius * (unit.Role == Role.Commander ? 1.28f : 1);
            bool aircraft = unit.Layer == Layer.Air;
            float yaw = Mathf.LerpAngle(unit.PrevFacing, unit.Facing, alpha);
            if (aircraft) position.y = Mathf.Lerp(unit.PrevHeight, unit.Y, alpha);
            Vector3 vent = position + DamageOutlet(unit.Def, unit.Id, yaw) * size;
            float phase = clock + unit.Id * .076f;
            float life = aircraft ? .52f : 1.12f;
            int stamp = Mathf.FloorToInt(phase * (aircraft ? 8 : 5) / life);
            float eddy = Hash01(unit.Id, stamp);
            Vector3 velocity = new Vector3(unit.Velocity.x, 0, unit.Velocity.y);
            Vector3 drift = velocity * (.38f * life) + Radial(eddy * 6.283f) * (.59f * size);
            Release(unit, 0, PuffKind.Damage, stamp, vent, drift,
                Opacity(Color.Lerp(Soot, Char, severity), severity * .82f),
                life * (.87f + .25f * eddy), size * (.71f + .26f * severity + .19f * eddy));
            if (severity < .48f) return;
            float heat = detail * severity * Mathf.InverseLerp(.48f, .84f, severity);
            float flicker = .69f + .21f * Mathf.Sin(phase * 27) + .10f * Mathf.Cos(phase * 13);
            Vector3 tip = vent + Vector3.ClampMagnitude(SmokeWind - velocity * .42f, size * 7) * .17f
                + Vector3.up * (.64f * size * flicker);
            frame.Flight.Flame(vent, tip, size * .196f, Opacity(Fire, heat * flicker * .76f),
                unit.Id, Mathf.Repeat(phase * 2, 1));
            frame.Lights.Add(vent, Ember, 1.05f * size, heat * flicker * .36f);
        }
    }
}
