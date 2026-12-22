using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class WeaponEffects
    {
        public static void Run()
        {
            using var world = new World(new Setup { Mode = Rule.Sandbox, Km = 5 });
            int hash = world.Checksum();
            int slots = 0;
            foreach (var spec in world.Specs.Values.Where(s => !s.Debris))
            {
                var mounts = world.GuideMounts(spec);
                if (mounts.Length < spec.Guns.Length || mounts.Select(m => (m.Gun, m.Slot)).Distinct().Count() != mounts.Length)
                    throw new Exception($"Invalid guide mounts for {spec.Id}");
                for (int slot = 0; slot < spec.Guns.Length; slot++)
                    if (mounts[slot].Slot != slot || mounts[slot].Gun != spec.Guns[slot])
                        throw new Exception($"Wrong guide weapon for {spec.Id} slot {slot}");
                slots += mounts.Length;
            }
            using var renderer = new Signals(world);
            var camera = new GameObject("Weapon check").AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 8;
            camera.transform.rotation = Quaternion.Euler(21, -14, 0);
            try
            {
                foreach (ShotKind kind in Enum.GetValues(typeof(ShotKind)))
                    renderer.CheckWeaponEffects(camera, kind);
            }
            finally { UnityEngine.Object.DestroyImmediate(camera.gameObject); }
            Test.Check("10.05", slots > 0 && hash == world.Checksum(),
                $"Guide covers {slots} weapons and effects preserve the simulation checksum.");
        }
    }

    public sealed partial class Signals
    {
        internal void CheckWeaponEffects(Camera camera, ShotKind kind)
        {
            var gun = new Gun { Kind = kind };
            var spec = new Spec { Id = "test." + kind, Guns = new[] { gun } };
            using var frame = new CameraFrame();
            var particles = new List<Vector4>();
            float Sample(FxStage stage, float age, float t, StrikeSurface surface = StrikeSurface.Hull)
            {
                bool deep = surface == StrikeSurface.Submerged;
                var batch = deep ? frame.Submerged : frame.Flight;
                batch.Begin(camera);
                frame.Lights.Clear();
                particles.Clear();
                WeaponEffect(frame, camera, spec, gun, 0, stage, deep ? Vector3.down : Vector3.up,
                    Vector3.right, 25, age, t, end: Vector3.right * 4,
                    surface: surface, ground: deep || surface == StrikeSurface.Water ? -3 : 0);
                if (batch.Count == 0) return 0;
                var mesh = batch.Upload();
                mesh.GetUVs(0, particles);
                if (batch.Count > 64 || mesh.vertices.Any(v => !float.IsFinite(v.sqrMagnitude)) ||
                    !particles.Any(p => p.z == (int)FlightMesh.Sprite.Atlas))
                    throw new Exception($"{kind} invalid {stage} batch ({batch.Count} quads at {age}s)");
                return mesh.colors.Sum(c => c.a);
            }

            bool Has(Motif motif) => particles.Any(p => p.z == (int)FlightMesh.Sprite.Atlas && p.w == (int)motif);

            float charge = WeaponTiming.ChargeTime(spec, gun);
            float muzzle = WeaponTiming.MuzzleTime(kind);
            float impact = kind == ShotKind.Nuke ? DemoCycle.NukePreview : WeaponTiming.ImpactTime(kind);
            if (charge <= 0 || charge > WeaponTiming.MaxCharge || charge > gun.Reload || muzzle <= 0 || impact <= 0)
                throw new Exception($"{kind} invalid presentation timing");

            var strength = new float[4];
            foreach (float t in new[] { .45f, .68f, .84f, .95f })
                strength[(int)FxStage.Charge] += Sample(FxStage.Charge, (t - 1) * charge, t);
            foreach (float age in new[] { .025f, .08f, .16f, .34f, .65f })
            {
                if (age < muzzle) strength[(int)FxStage.Muzzle] += Sample(FxStage.Muzzle, age, age / muzzle);
                strength[(int)FxStage.Flight] += Sample(FxStage.Flight, age, age);
                if (age < impact) strength[(int)FxStage.Impact] += Sample(FxStage.Impact, age, age / impact);
            }
            for (int i = 0; i < strength.Length; i++)
                if (!(strength[i] > 0) || !float.IsFinite(strength[i]))
                    throw new Exception($"{kind} missing or invalid {(FxStage)i} effect");

            // Scrubbing the guide must reconstruct the same geometry from the shot clock.
            Sample(FxStage.Impact, .08f, .08f / impact);
            var first = frame.Flight.Upload().vertices;
            Sample(FxStage.Impact, .24f, .24f / impact);
            Sample(FxStage.Impact, .08f, .08f / impact);
            bool repeatable = first.Length > 0 && first.SequenceEqual(frame.Flight.Upload().vertices);

            var hit = new Flash { Gun = gun };
            if (kind == ShotKind.Bolt)
            {
                if (SurfaceAt(hit, 0) != StrikeSurface.Hull || SurfaceAt(hit, -3) != StrikeSurface.Water ||
                    Sample(FxStage.Impact, .45f, .24f) != 0)
                    throw new Exception("Bolt contact or flash lifetime is wrong");
                hit.TerrainImpact = hit.Pos;
                if (SurfaceAt(hit, 0) != StrikeSurface.Ground ||
                    Sample(FxStage.Impact, .16f, .09f, StrikeSurface.Ground) <= 0 || !Has(Motif.Dust))
                    throw new Exception("Bolt landing on ground failed to throw dirt");
            }
            if (kind is ShotKind.AntiNuke or ShotKind.AntiMissile && SurfaceAt(hit, 0) != StrikeSurface.Air)
                throw new Exception($"{kind} interception was classified as a land strike");
            if (kind is ShotKind.Torpedo or ShotKind.AntiTorpedo)
            {
                hit.Pos = Vector3.down;
                if (SurfaceAt(hit, -3) != StrikeSurface.Submerged ||
                    Sample(FxStage.Impact, .11f, .06f, StrikeSurface.Submerged) <= 0 || Has(Motif.Ember))
                    throw new Exception($"Invalid submerged {kind} reaction");
            }
            if (kind is ShotKind.Bolt or ShotKind.Shell or ShotKind.Bomb or ShotKind.Rocket or ShotKind.Tactical)
            {
                if (Sample(FxStage.Impact, .17f, .09f, StrikeSurface.Water) <= 0 || Has(Motif.Ember) || Has(Motif.Dust))
                    throw new Exception($"Invalid {kind} splash");
            }

            Test.Check("10.05", repeatable,
                $"{kind} renders one deterministic shot with charge, muzzle, flight and impact effects.");
        }
    }
}
