using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        CameraFrame guideFrame;
        Camera guideCamera;
        bool guideWater;
        float guideSpan;
        readonly FlightTrails guideTrails = new();
        readonly List<(Shot Shot, FlightPath Path)> guideShots = new();
        internal readonly List<(ProjectileForm Form, Vector3 Point, Quaternion Rotation, float Length, Color Tint)> GuideRounds = new();
        int guideShotIndex;

        internal void SetGuideMaterials(MeshFilter[] surfaces)
        {
            surfaces[0].GetComponent<MeshRenderer>().sharedMaterial = flightInk;
            surfaces[1].GetComponent<MeshRenderer>().sharedMaterial = submergedInk;
            surfaces[2].GetComponent<MeshRenderer>().sharedMaterial = worldInk;
        }

        internal void BeginGuide(Camera camera, float size, float travel, float advance, float movement, Spec unit, float time,
            Spec opponent)
        {
            guideCamera = camera;
            guideSpan = size;
            guideWater = opponent?.Layer is Layer.Naval or Layer.Sub;
            guideFrame ??= new CameraFrame();
            guideFrame.Begin(camera, new Rect(0, 0, camera.pixelWidth, camera.pixelHeight));
            guideTrails.Clear();
            GuideRounds.Clear();
            guideShotIndex = 0;
            var fx = guideFrame.Flight;

            float step = size * .25f;
            float width = size * .0018f;
            var grid = new Color(.21f, .49f, .61f, .16f);
            for (int i = -14; i <= 14; i++)
            {
                float z = step * i - Mathf.Repeat(travel, step);
                fx.Streak(new Vector3(-size * 4, 0, z), new Vector3(size * 4, 0, z), width, width, grid, grid);
                fx.Streak(new Vector3(i * step, 0, -size * 4), new Vector3(i * step, 0, size * 4), width, width, grid, grid);
            }
            void Ring(Vector3 point, float radius, Color tint)
            {
                var right = Vector3.right;
                Vector3 last = point + right * radius;
                for (int i = 1; i <= 48; i++)
                {
                    float angle = i * (Mathf.PI / 24);
                    Vector3 next = point + radius * (right * Mathf.Cos(angle) + Vector3.forward * Mathf.Sin(angle));
                    fx.Streak(last, next, width * 2, width * 2, tint, tint);
                    last = next;
                }
            }
            Vector3 foot = Vector3.forward * advance;
            if (unit.Layer != Layer.Air || movement == 0 || opponent == null)
                Ring(foot, .56f * size, Opacity(Teal, .33f));
            if (movement > 0 && unit.Layer is Layer.Naval or Layer.Sub)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 bow = foot + new Vector3(.064f * side, 0, .32f) * size;
                    Vector3 stern = foot + new Vector3(.25f * side, 0, -.63f) * size;
                    fx.Wake(bow, stern, size * .014f, size * .059f, Opacity(Spindrift, .63f * movement), Opacity(Spindrift, 0));
                }
            }
            else if (movement > 0 && unit.Layer is Layer.Land or Layer.Amphibious)
            {
                for (int i = 0; i < 6; i++)
                {
                    float age = Mathf.Repeat(time * 1.6f + i / 6f, 1);
                    float side = (i % 2 == 0 ? 1 : -1) * .15f;
                    var point = foot + size * new Vector3(side, .075f * age, -.31f - age * .4f);
                    fx.Puff(point, size * (.024f + .056f * age), Opacity(GroundDust, movement * .38f * (1 - age)), i, age);
                }
            }
            if (opponent == null && (unit.Shield > 0 || unit.Radar > 0 || unit.Sonar > 0 || unit.Omni > 0))
            {
                float t = Mathf.Repeat(time * .55f, 1);
                Ring(foot, size * (.46f + .66f * t), Opacity(Teal, 1 - t));
            }
        }

        internal void GuideIncoming(Camera camera, Spec launcher, Vector3 start, Vector3 end, float clock, DemoCycle timing)
        {
            if (launcher.Guns.Length == 0) return;
            const float lead = .51f;
            if (clock < -lead) return;
            GuideProjectile(camera, launcher, launcher.Guns[0], 0, start, end, clock + lead, -lead, 0,
                timing.Flight + lead, timing.Water ? 0 : (end - start).magnitude * .62f);
        }

        internal void GuideFire(Camera camera, Spec unit, Gun gun, int slot, Vector3 muzzle, Vector3 start, Vector3 end,
            float age, int shot, int barrel, DemoCycle timing, float arc, float opponentRadius)
        {
            int seed = slot * 17 + shot * 59 + barrel;
            float rise = 4 * arc + (gun.Kind == ShotKind.Bomb ? start.y - end.y : 0);
            MuzzleEffect(guideFrame, camera, unit, gun, slot, age < 0 ? muzzle : start,
                end - start + Vector3.up * rise, seed, age, 1);
            if (age < 0) return;
            Shot round = null;
            if (timing.Ray)
            {
                var ray = Ray(unit, gun, slot, out Color tint);
                if (age < timing.Flight)
                {
                    float intensity = FiringPose.BeamIntensity(age, timing.Flight);
                    DrawRay(guideFrame, camera, start, end, opponentRadius, intensity,
                        tint, true, true, ray, age, timing.Flight, seed);
                    WeaponEffect(guideFrame, camera, unit, gun, slot, FxStage.Flight,
                        start, end - start, seed, age, age / timing.Flight, intensity, end);
                }
                else
                {
                    if (age - timing.Flight < WeaponTiming.TrailTime)
                        DrawIonization(guideFrame, camera, new BeamTrace(start, end, timing.Flight,
                            ShotTint(unit, gun, slot), seed, -1), age, 1);
                }
            }
            else
            {
                round = GuideProjectile(camera, unit, gun, slot, start, end, age, shot * timing.Interval, barrel, timing.Flight, rise);
                age -= timing.Flight;
            }
            if (age < 0) return;

            var hit = new Flash
            {
                Emitter = unit, Gun = gun, Slot = slot, Barrel = barrel, Tick = shot, Pos = end, Flight = round,
                Kind = gun.Kind == ShotKind.Nuke ? "nuke" : gun.Splash > 0 ? "blast" : "hit",
                Radius = Mathf.Max(.6f, gun.Splash)
            };
            if (hit.Kind == "nuke")
            {
                // Keep the strategic cloud in frame along with both models.
                hit.Radius = Mathf.Min(hit.Radius, guideSpan * .9f);
                DrawRupture(guideFrame, camera, hit, end, age, 1, 1, DemoCycle.NukePreview);
                return;
            }
            var impact = Contact(hit);
            float fireSize = NavalFireSize(hit, impact);
            if (age < impact.Duration)
            {
                bool heavy = impact.Size > Impact.HeavySize && unit.Tier >= 3;
                DrawContact(guideFrame, camera, end, hit, impact, age, 1, heavy, guideWater ? -1 : 0);
                if (fireSize > 0 && unit.Tier >= 3)
                    DrawNavalImpact(guideFrame, end, hit, impact, age, Mathf.Max(impact.Size, fireSize / CapitalFireScale));
            }
            DrawImpactTail(guideFrame, camera, end, hit, impact, age, 1, WeaponTiming.ImpactTime(gun.Kind, guideWater),
                guideWater ? -1 : 0);
            if (fireSize <= 0) return;
            float linger = unit.Tier == 1 || round == null ? .55f : .85f;
            float duration = Mathf.Max(impact.Duration, linger + .15f * Mathf.Min(3, impact.Size));
            if (age < duration) DrawNavalFire(guideFrame, end, hit, fireSize, age, duration);
        }

        ProjectileLook GuideRound(ProjectileLook look)
        {
            // Preserve the actual round and its trail at a readable size on the small stage.
            float factor = Mathf.Min(.011f * guideSpan / look.Radius, .13f * guideSpan / look.Length);
            return look.ScaledBy(Mathf.Clamp(factor, 1, 5));
        }

        // The studio samples a complete short trajectory at the selected time. Its
        // trails are rebuilt independently so pause and restart work between ticks.
        Shot GuideProjectile(Camera camera, Spec unit, Gun gun, int slot, Vector3 start, Vector3 end, float age,
            float born, int barrel, float duration, float rise)
        {
            if (guideShotIndex == guideShots.Count) guideShots.Add(default);
            var (shot, path) = guideShots[guideShotIndex];
            if (shot == null || shot.Emitter != unit || shot.Gun != gun || shot.Slot != slot || shot.Barrel != barrel ||
                shot.Origin != start || shot.Goal != end || path.Born != born)
            {
                var velocity = (end - start + Vector3.up * rise) / duration;
                var launch = new FreeFlight(velocity, 2 * rise / (duration * duration), duration);
                shot = new Shot
                {
                    Emitter = unit, Gun = gun, Barrel = barrel, Slot = slot, Launch = launch, Origin = start, Goal = end,
                    Velocity = velocity, Pos = end, Prev = launch.Position(start, duration - .01f),
                    Damage = gun.Damage / (gun.Linked ? Mathf.Max(1, gun.Barrels) : 1)
                };
                var look = GuideRound(Projectile(unit, gun, slot));
                var port = new Fleet.Outlet(slot, start, velocity.normalized);
                path = new FlightPath(shot, port, born, guideShotIndex + 1, look.Scale * .46f + look.Radius * 3.1f, false, look);
                guideShots[guideShotIndex] = (shot, path);
            }
            guideShotIndex++;
            bool water = gun.Kind is ShotKind.Torpedo or ShotKind.AntiTorpedo;
            if (!water && gun.Kind != ShotKind.Bomb) guideTrails.Smoke.Add(path);
            if (age < duration || Motor(gun.Kind) || water)
            {
                shot.Age = Mathf.Min(age, duration);
                DrawProjectile(camera, guideFrame, shot, end, shot.Age, born + age, 1, true, -1, age >= duration ? 1 : -1, path);
            }
            return shot;
        }

        internal void EndGuide(Camera camera, float clock, MeshFilter[] surfaces)
        {
            DrawWakes(camera, guideFrame, clock, -1, 1);
            DrawDepartures(camera, guideFrame, clock, 1, -1);
            surfaces[0].sharedMesh = guideFrame.Flight.Upload();
            surfaces[1].sharedMesh = guideFrame.Submerged.Upload();
            surfaces[2].sharedMesh = guideFrame.Effects.Upload();
            foreach (var filter in surfaces) filter.gameObject.SetActive(filter.sharedMesh.vertexCount > 0);
        }

        internal void CloseGuideFrame()
        {
            guideCamera = null;
        }
    }
}
