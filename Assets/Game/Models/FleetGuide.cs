using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    // A weapon tab repeats the same salvo, including time for the last impact to fade.
    internal readonly struct DemoCycle
    {
        internal const float NukePreview = 6f;
        internal readonly float Release, Duration, Flight, Interval, Lead;
        internal readonly int Shots;
        internal readonly bool Ray, HighArc, Water, Intercept, BombingPass;
        internal float Impact => Release + (Ray ? 0 : Flight);

        internal DemoCycle(Spec unit, Gun gun)
        {
            Ray = gun.Kind is ShotKind.Beam or ShotKind.Disruptor or ShotKind.Tractor;
            Water = gun.Kind is ShotKind.Torpedo or ShotKind.AntiTorpedo;
            BombingPass = unit.Layer == Layer.Air && (unit.Role is Role.Bomber or Role.TorpedoBomber) &&
                (gun.Kind is ShotKind.Bomb or ShotKind.Torpedo);
            Intercept = gun.Kind is ShotKind.AntiMissile or ShotKind.AntiNuke or ShotKind.AntiTorpedo;
            HighArc = gun.UsesHighArc(unit);
            bool missile = gun.Kind is ShotKind.Nuke or ShotKind.Tactical or ShotKind.AntiNuke;
            Flight = Ray ? Mathf.Clamp(FiringPose.Sustain(gun), .42f, 1.2f)
                : HighArc || missile ? .93f : Water || gun.Kind == ShotKind.Bomb ? .78f : .48f;
            Shots = Ray && gun.TracksBeam ? 1 : Mathf.Max(1, gun.Salvo);
            Interval = Mathf.Clamp(gun.SalvoDelay, .11f, .45f);
            // As in BomberRelease, center the whole salvo on the crossing.
            Lead = Flight + (Shots - 1) * Interval * .5f;
            Release = BombingPass ? 1.12f : .76f;
            Duration = Release + Flight + (Shots - 1) * Interval + (gun.Kind == ShotKind.Nuke ? NukePreview : 2.08f);
            if (BombingPass) Duration = Mathf.Max(Duration, 2 * (Release + Lead));
        }
    }

    public sealed partial class Fleet
    {
        RenderTexture rangeView;
        readonly MeshFilter[] guideEffects = new MeshFilter[3];
        readonly RangeDemo rangeDemo = new();

        internal Texture Demonstrate(Spec spec, GuideMount mount, Spec opponent, Signals signals, Color color, Color opponentColor,
            float yaw, float pitch, float zoom, float time, Spec passenger)
        {
            if (!rangeView)
            {
                rangeView = new RenderTexture(1440, 768, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                for (int i = 0; i < guideEffects.Length; i++)
                {
                    var fx = new GameObject("Unit guide effects") { layer = StudioLayer };
                    guideEffects[i] = fx.AddComponent<MeshFilter>();
                    var renderer = fx.AddComponent<MeshRenderer>();
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    fx.SetActive(false);
                }
                signals.SetGuideMaterials(guideEffects);
            }
            var model = GetDesign(spec, 0);
            var opposing = opponent == null ? null : GetDesign(opponent, 0);
            rangeDemo.Begin(spec, model, mount, signals, time, opponent, opposing, opponentColor);
            if (passenger != null) rangeDemo.Airlift(passenger, GetDesign(passenger, 0));
            RenderModel(spec, model, rangeView, color, Quaternion.Euler(pitch, yaw + rangeDemo.Bearing, 0),
                zoom, time, demo: rangeDemo);
            return rangeView;
        }

        // All distances are in studio space. No units, orders, shots or effects are
        // added to the running match, even when inspecting an enemy during a replay.
        sealed class RangeDemo
        {
            readonly List<Vector3> ports = new();
            public float Scale, Travel, Movement, Bearing, OpponentScale;
            public Vector3 Root, OpponentRoot;
            public Quaternion OpponentRotation, Attitude;
            public Spec Passenger;
            public Design Cargo;
            public SlingPose Rig;
            public float CargoScale, Drive, Rolling;
            public Color OpponentColor;
            public Spec Opponent;
            public Design OpponentDesign;
            public Signals Effects;
            Spec unit;
            Gun gun;
            int slot, cycle;
            float size, time, clock, arc, advance;
            Vector3 target, center, opponentCenter;
            DemoCycle timing;
            float PassSpeed => 1.32f * size;

            public void Begin(Spec spec, Design model, GuideMount mount, Signals effects, float seconds,
                Spec opponent, Design opposingModel, Color opponentColor)
            {
                unit = spec;
                Passenger = null;
                Attitude = Quaternion.identity;
                slot = mount.Slot;
                Opponent = opponent;
                OpponentDesign = opposingModel;
                OpponentColor = opponentColor;
                gun = mount.Gun;
                Effects = effects;
                time = seconds;
                Scale = ScaleOf(unit);
                Bounds bounds = model.SelectionBounds;
                size = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z)) * Scale;
                Bearing = gun?.Bearing ?? 0;
                ports.Clear();
                timing = gun == null ? default : new DemoCycle(spec, gun);
                Movement = gun == null && unit.Speed > 0 && !unit.Building ? .72f : 0;
                Travel = Movement == 0 ? 0 : time * Mathf.Clamp(.65f * unit.Speed / Scale, .6f, 3);
                float lift = unit.Layer == Layer.Air ? size * (.47f + .032f * Mathf.Sin(time * 2) * Movement) : 0;
                if (timing.BombingPass) lift = size * (timing.Water ? .65f : .88f);
                advance = -.13f * size * Movement * Mathf.Cos(time * 2);
                Root = Vector3.up * lift + Vector3.forward * advance -
                    new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) * Scale;
                center = Vector3.up * (bounds.extents.y * Scale + lift);
                if (gun == null) return;

                cycle = Mathf.FloorToInt(time / timing.Duration);
                clock = time - cycle * timing.Duration - timing.Release;
                bool missile = gun.Kind is ShotKind.Nuke or ShotKind.Tactical or ShotKind.AntiNuke;
                arc = (timing.HighArc ? .52f : missile ? .55f : gun.Kind == ShotKind.Rocket ? .09f : 0) * size;
                var direction = Quaternion.AngleAxis(Bearing, Vector3.up) * Vector3.forward;
                var box = opposingModel.SelectionBounds;
                float span = Mathf.Max(box.size.x, Mathf.Max(box.size.y, box.size.z));
                OpponentScale = Mathf.Clamp(ScaleOf(opponent), size * .53f / span, size * .78f / span);
                OpponentRotation = Quaternion.Euler(0, Bearing + 158, 0);
                float altitude = opponent.Layer == Layer.Air ? Mathf.Max(.57f * size, center.y) : 0;
                var basePoint = timing.BombingPass ? Vector3.zero : direction * (size * 1.68f) + Vector3.up * altitude;
                OpponentRoot = basePoint - OpponentRotation * new Vector3(box.center.x, box.min.y, box.center.z) * OpponentScale;
                var body = opposingModel.Body.Bounds;
                opponentCenter = OpponentRoot + OpponentRotation * body.center * OpponentScale;
                // Aim at the near face so the armor does not hide the contact flash.
                target = opponentCenter + OpponentRotation * Vector3.forward * (.91f * body.extents.z * OpponentScale);
                if (opponent.Layer == Layer.Land)
                    target.y = basePoint.y + box.size.y * OpponentScale * .36f;
                if (timing.Water) target.y = Mathf.Min(target.y, .04f);
                if (timing.Intercept)
                {
                    target = Vector3.Lerp(center, opponentCenter, .61f);
                    target.y = timing.Water ? .025f : Mathf.Max(center.y, opponentCenter.y) + .32f * size;
                }
                foreach (var fixedPort in model.Fixed)
                    if (fixedPort.Slot == slot)
                        foreach (var point in fixedPort.Tips) ports.Add(Root + point * Scale);
                if (timing.BombingPass)
                {
                    // Keep the bay positions at the crossing. Only the aircraft moves
                    // with the clock, so released rounds keep their original paths.
                    if (ports.Count == 0) ports.Add(Vector3.up * lift);
                    Movement = 1;
                    Travel = (clock + timing.Release) * PassSpeed / Scale;
                    advance = (clock - timing.Lead) * PassSpeed;
                    Root += Vector3.forward * advance;
                }
            }

            public void Airlift(Spec passenger, Design cargo)
            {
                Passenger = passenger;
                Cargo = cargo;
                CargoScale = Mathf.Max(ScaleOf(passenger), .38f * size / cargo.SelectionBounds.size.z);
                const float stroke = CargoHoist.Ticks * World.Dt;
                const float approach = 1.7f, start = approach + stroke, flight = 3.2f, stop = start + flight;
                const float leave = stop + stroke, period = leave + approach;
                float t = Mathf.Repeat(time, period);
                float progress = Mathf.Clamp01((t - start) / flight);
                float strokeTime = Mathf.Clamp01(Mathf.Min(t - approach, leave - t) / stroke);
                float pass = Mathf.Sin(progress * Mathf.PI);
                Movement = pass * pass;
                float acceleration = Mathf.Sin(progress * Mathf.PI * 2);
                float climb = Mathf.SmoothStep(0, 1, 1 - Mathf.Min(t, period - t) / approach);
                advance = (-.23f * climb + .13f * acceleration) * size;
                Travel = (3 * size * (progress - acceleration / (2 * Mathf.PI)) + advance) / Scale;
                float height = .68f + .25f * Movement + .19f * climb + .008f * Mathf.Sin(t * 6 * Mathf.PI / period);
                Root = new Vector3(0, height * size, advance);
                Attitude = Quaternion.Euler(acceleration * 6, 0, 0);
                center = Vector3.up * (.48f * size);

                // The tank drives into position, waits for the hooks, then clears the landing zone.
                float enter = Mathf.Clamp01(1 - t / approach), exit = Mathf.Clamp01((t - leave) / approach);
                float road = 2.2f * size * (exit * exit - enter * enter);
                Drive = road / CargoScale;
                Rolling = Mathf.Clamp01(2 * (enter + exit));
                var site = new Vector3(0, -cargo.SelectionBounds.min.y * CargoScale, road);
                Rig = new SlingPose(Root, Attitude, Scale, Vector2.zero, new Vector2(0, -.23f * acceleration),
                    cargo, CargoScale, site, Quaternion.identity, strokeTime);
            }

            public void Aim(Part part, ref Vector3 pivot, ref Quaternion local)
            {
                if (gun != null && unit.Role == Role.Commander && part.Motion == Motion.Torso &&
                    part.Tips != null && (uint)(slot - unit.Guns.Length) < (uint)part.Tips.Length)
                    ports.Add(Root + (pivot + local * part.Tips[slot - unit.Guns.Length]) * Scale);
                if (gun == null || part.Index != slot || part.Gimbal == null) return;
                var joint = part.Gimbal;
                var sight = target + Vector3.up * (4 * arc);
                // Commander mounts follow the rotating upper hull.
                bool hullMount = unit.Role == Role.Commander && part.Forearm;
                Vector3 bearing = hullMount ? pivot : joint.Root;
                SolvePivot((sight - Root) / Scale - bearing, joint.Hinge, part.Tip, out float yaw, out float pitch);
                float aim = Mathf.SmoothStep(0, 1, (clock + .72f) / .61f) *
                    Mathf.SmoothStep(1, 0, (time - (cycle + 1) * timing.Duration + .54f) / .54f);
                yaw = Mathf.LerpAngle(Bearing + 14, yaw, aim);
                AimCarriage(part, yaw, Mathf.Clamp(pitch * aim, -65, 78), ref pivot, out local);
                if (hullMount) pivot = bearing;
                if (part.Motion != Motion.Gun) return;
                if (part.Tips == null || part.Barrel >= 0)
                {
                    var tip = part.Tips == null ? part.Tip : part.Tips[part.Barrel];
                    ports.Add(Root + (pivot + local * tip) * Scale);
                }
                else foreach (var point in part.Tips) ports.Add(Root + (pivot + local * point) * Scale);
                if (clock < 0 || gun.Kind is not (ShotKind.Bolt or ShotKind.Shell)) return;
                int shot = Mathf.Min(timing.Shots - 1, Mathf.FloorToInt(clock / timing.Interval));
                if (part.Barrel >= 0 && !gun.Linked && (cycle * timing.Shots + shot) % gun.Barrels != part.Barrel) return;
                float age = clock - shot * timing.Interval;
                float kick = Mathf.SmoothStep(0, 1, age / .06f) * Mathf.SmoothStep(1, 0, (age - .06f) / .27f);
                pivot -= local * Vector3.forward * (kick * Mathf.Min(.14f, part.Batch.Bounds.size.z * .095f));
            }

            public void Frame(Camera camera, Quaternion rotation, float zoom)
            {
                Vector3 focus = gun == null ? center : Vector3.Lerp(center, opponentCenter, timing.BombingPass ? .4f : .46f)
                    + Vector3.up * (.23f * arc);
                camera.orthographicSize = size * (Passenger != null ? .70f : gun == null ? .76f : .93f) / zoom;
                if (gun?.Kind == ShotKind.Nuke)
                {
                    // Follow the rising cloud, then return to the launcher.
                    float age = clock - timing.Flight;
                    float pullBack = Mathf.SmoothStep(0, 1, (age + .19f) / .88f) *
                        Mathf.SmoothStep(0, 1, (DemoCycle.NukePreview - age) / .77f);
                    focus = Vector3.Lerp(focus, target + Vector3.up * (size * 1.52f), pullBack);
                    camera.orthographicSize *= 1 + 1.85f * pullBack;
                }
                camera.farClipPlane = size * 14 + 2;
                camera.transform.SetPositionAndRotation(focus - rotation * Vector3.forward * (size * 6 + 1), rotation);
            }

            void BombRun(int shot, ref Vector3 start, ref Vector3 hit)
            {
                start.z += (shot * timing.Interval - timing.Lead) * PassSpeed;
                // Bombs carry the plane's speed. Torpedoes steer to the hull.
                if (!timing.Water)
                    hit = new Vector3(start.x, target.y, start.z + PassSpeed * timing.Flight);
            }

            public void Draw(Camera camera, MeshFilter[] surfaces)
            {
                float scroll = gun == null ? Travel * Scale - advance : 0;
                Effects.BeginGuide(camera, size, scroll, advance, Movement, unit, time, Opponent);
                if (gun != null)
                {
                    if (ports.Count == 0) ports.Add(center + Vector3.forward * (.31f * size));
                    if (timing.Intercept)
                        Effects.GuideIncoming(camera, Opponent, opponentCenter, target, clock, timing);
                    for (int i = 0; i < timing.Shots; i++)
                    {
                        float age = clock - i * timing.Interval;
                        if (age < -WeaponTiming.MaxCharge) break;
                        int first = gun.Linked ? 0 : (cycle * timing.Shots + i) % ports.Count;
                        int end = gun.Linked ? ports.Count : first + 1;
                        for (int j = first; j < end; j++)
                        {
                            Vector3 start = ports[j], hit = target;
                            if (timing.BombingPass) BombRun(i, ref start, ref hit);
                            Vector3 muzzle = timing.BombingPass ? ports[j] + Vector3.forward * advance : start;
                            Effects.GuideFire(camera, unit, gun, slot, muzzle, start, hit, age, i, j, timing, arc, OpponentScale);
                        }
                    }
                }
                Effects.EndGuide(camera, gun == null ? 0 : clock, surfaces);
            }
        }
    }
}
