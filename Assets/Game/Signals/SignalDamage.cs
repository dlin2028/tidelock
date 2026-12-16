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
        readonly HashSet<(int, int, PuffKind, int)> emissions = new HashSet<(int, int, PuffKind, int)>();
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
                float spread = gust ? Mathf.Sqrt(t) : t;
                Vector3 point = puff.Origin + puff.Drift * spread;
                if (!gust) point.y += puff.Size * t * (.36f + .84f * t);
                if (!frame.Canvas.InView(point, puff.Size) ||
                    !Friendly(viewer, puff.Owner) && !world.Lit(viewer, Xz(point))) continue;
                float fade = gust ? Mathf.Min(1, t * 7) * (1 - t) : Mathf.Sin(t * Mathf.PI);
                float radius = gust ? .23f + .8f * spread : (damage ? .21f : .14f) + .48f * spread;
                frame.Flight.Puff(point, radius * puff.Size, Opacity(puff.Tint, alpha * fade), puff.Seed, t);
            }
            if (kept < puffs.Count) puffs.RemoveRange(kept, puffs.Count - kept);
        }

        void DrawDamage(CameraFrame frame, Unit unit, Vector3 position, float alpha, float clock, float detail)
        {
            if (unit.Layer == Layer.Sub || unit.Y < -.7f || unit.Cloaked) return;
            float severity = Mathf.InverseLerp(.46f, .05f, unit.HP / unit.MaxHP);
            float size = unit.Def.Radius;
            bool aircraft = unit.Layer == Layer.Air;
            float height = aircraft ? .08f : unit.Role is Role.Walker or Role.Commander ? 1.36f
                : unit.Def.Building ? .76f : .48f;
            float side = (unit.Id & 1) == 0 ? .32f : -.32f;
            float yaw = Mathf.LerpAngle(unit.PrevFacing, unit.Facing, alpha);
            if (aircraft) position.y = Mathf.Lerp(unit.PrevHeight, unit.Y, alpha);
            Vector3 vent = position + Quaternion.Euler(0, yaw, 0) * (new Vector3(side, height, -.39f) * size);
            float phase = clock + unit.Id * .076f;
            float life = aircraft ? 1 / 2.2f : 1 / 1.07f;
            int stamp = Mathf.FloorToInt(phase * (aircraft ? 8 : 5) / life);
            Vector3 wind = new Vector3(.7f, 0, -.45f);
            Vector3 velocity = new Vector3(unit.Velocity.x, 0, unit.Velocity.y);
            Release(unit, 0, PuffKind.Damage, stamp, vent, (wind + velocity * .09f) * life,
                Opacity(Color.Lerp(Soot, Char, severity), severity * .79f), life, size);
            if (severity < .48f) return;
            float heat = detail * severity * Mathf.InverseLerp(.48f, .84f, severity);
            float length = (.53f + Mathf.Sin(phase * 27) * .11f + Mathf.Cos(phase * 13) * .07f) * size;
            Vector3 tip = vent + (wind - velocity * .42f) * .23f + Vector3.up * length;
            var fx = frame.Flight;
            fx.Flame(vent, tip, size * .25f, Opacity(Fire, heat), unit.Id, Mathf.Repeat(phase * 2, 1));
            fx.Glow(vent, size * .7f, Opacity(Cinder, heat * .86f));
        }
    }
}
