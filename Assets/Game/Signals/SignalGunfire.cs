using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        enum Discharge { Automatic, Cannon, Mortar, Broadside, Mist, Arc, Airborne }

        // Evaluated once for the actual shot. A turret's secondary and a commander's
        // overcharge can have very different signatures from their primary weapon.
        readonly struct GunBlast
        {
            public readonly Discharge Style;
            public readonly float Length, Flash, Life;
            public readonly int Puffs;

            GunBlast(Discharge style, float length, float flash, float life, int puffs)
            {
                Style = style;
                Length = length;
                Flash = flash;
                Life = life;
                Puffs = puffs;
            }

            public static GunBlast For(Shot shot, float size)
            {
                var unit = shot.Emitter;
                bool shell = shot.Gun.Kind == ShotKind.Shell;
                if (!shell && shot.Gun.Kind != ShotKind.Bolt) return default;

                // The projectile fit supplies the scale. Use the much longer
                // exposed barrel on a capital ship to size its propellant cloud.
                GunBlast Burst(float length, float ms, float life, int puffs, Discharge style = Discharge.Cannon) =>
                    new GunBlast(style, length * size, ms * .001f, life, puffs);
                GunBlast Auto(float length, float ms = 40, float life = .25f) =>
                    Burst(length, ms, life, 1, Discharge.Automatic);

                if (unit?.Role == Role.Commander && !shell && shot.Gun.Damage >= 500)
                    return Burst(1.65f, 75, .43f, 2, Discharge.Arc);
                if (unit?.Role == Role.Battleship && shell)
                    return new GunBlast(Discharge.Broadside, unit.Radius * (unit.Faction == 3 ? .86f : 1.04f),
                        .105f, unit.Faction == 3 ? 1.1f : 1.45f, 7);

                return unit?.Id switch
                {
                    "0.battleship3" or "1.battleship3" => Auto(1.02f, 55, .32f),
                    "2.battleship3" => Auto(.94f, 45, .35f),
                    "3.battleship3" => Burst(.81f, 45, .2f, 2, Discharge.Mist),
                    "0.battlecruiser3" => Burst(1.6f, 55, .4f, 2),
                    "3.battlecruiser3" => Burst(1.98f, 65, .62f, 4),
                    "0.destroyer2" => Burst(1.49f, 70, 1.2f, 4),
                    "3.destroyer2" => Burst(1.35f, 60, .7f, 3),
                    "0.cruiser2" or "1.cruiser2" or "2.cruiser2" => Auto(.93f, 50, .3f),
                    "3.cruiser2" => Burst(.86f, 50, .18f, 1, Discharge.Mist),
                    "0.frigate1" => Burst(.88f, 55, .45f, 2),
                    "3.frigate1" => Burst(.8f, 55, .18f, 1, Discharge.Mist),

                    "0.aa1" or "0.aa3" => Auto(.85f, 35),
                    "0.fighter3" => Burst(.87f, 35, .14f, 1, Discharge.Airborne),
                    "0.gunship2" => Burst(.98f, 35, .25f, 1, Discharge.Airborne),
                    "0.commander" => Burst(1.35f, 45, .4f, 2),
                    "3.commander" => Burst(1.17f, 45, .4f, 3, Discharge.Mist),
                    "0.tank1" or "0.tank2" => Auto(1.09f, 45, .35f),
                    "0.heavy2" when shot.Slot != 0 => Auto(.74f, 35),
                    "0.heavy2" or "0.heavy3" => Burst(1.55f, 58, .8f, 5),
                    "2.heavy3" => Burst(.87f, 35, .22f, 1, Discharge.Arc),
                    "3.tank1" => Auto(.89f, 40, .3f),
                    "3.tank2" => Burst(1.4f, 55, .9f, 5),
                    "3.heavy2" when !shell => Burst(.81f, 35, .2f, 1, Discharge.Mist),
                    "3.heavy2" or "3.heavy3" => Burst(1.37f, 55, .38f, 3, Discharge.Mist),

                    "0.turret1" or "3.turret1" => Auto(.83f),
                    "0.turret2" => Burst(1.06f, 50, .4f, 2),
                    "3.turret2" => Burst(1.21f, 80, 1, 6),
                    "0.arty1" or "1.arty1" => Burst(1.02f, 55, .85f, 5, Discharge.Mortar),
                    "2.arty1" => Burst(.8f, 45, .16f, 1, Discharge.Arc),
                    "0.arty2" or "2.arty2" => Burst(1.14f, 48, .7f, 6, Discharge.Mortar),
                    "3.arty1" or "3.arty2" => Burst(1.05f, 50, .63f, 4, Discharge.Mist),
                    "0.howitzer3" or "2.howitzer3" => Burst(1.78f, 70, 2.5f, 10),
                    "1.howitzer3" or "3.howitzer3" => Burst(1.61f, 80, 2.5f, 12, Discharge.Mortar),
                    "0.supergun4" => Burst(2.41f, 85, 1.45f, 8),
                    "2.supergun4" => Burst(3.15f, 120, 3.2f, 16, Discharge.Arc),
                    "0.bastion4" when shell => Burst(2.23f, 77, 1.4f, 8),
                    "0.bastion4" => Auto(.93f, 35, .33f),
                    "0.breakwater4" => Burst(1.66f, 55, 1.4f, 4),
                    "3.walker4" or "3.behemoth4" when shell => Burst(1.7f, 70, .79f, 4),
                    "3.walker4" or "3.behemoth4" => Auto(.92f, 38),
                    _ => shell ? Burst(1.32f, 60, .74f, 4) : Auto(1)
                };
            }
        }

        void DrawGunfire(CameraFrame frame, FlightPath shot, float age, float pixel, bool close, bool detailed, bool lightsMount = true)
        {
            var gun = shot.Blast;
            var port = shot.Port;
            float length = gun.Length * (.93f + .14f * Hash01(shot.Seed, 29));
            float t = age / gun.Life;
            float pulse = age / gun.Flash;
            bool naval = gun.Style == Discharge.Broadside;
            bool light = gun.Style is Discharge.Automatic or Discharge.Airborne;
            bool mist = gun.Style == Discharge.Mist;
            bool submerged = port.Point.y < -.05f && world.Map.Height(Xz(port.Point)) < 0;
            bool visible = close || naval && pixel < length * .11f;
            var fx = submerged ? frame.Submerged : frame.Flight;
            if (visible && length > pixel * 2 && fx.Count < 4096)
            {
                // The gases initially outrun the growing cloud, then slow.
                // Keep the particles in world space as the gun recoils or traverses.
                Vector3 axis = port.Direction;
                Vector3 side = WakeNormal(axis);
                Vector3 up = Vector3.Cross(side, axis);
                int count = detailed ? gun.Puffs : Mathf.Min(2, gun.Puffs);
                float roll = Hash01(shot.Seed, 13) * Mathf.PI * 2;
                float expansion = Mathf.Sqrt(t);
                float travel = 1 - 1 / (1 + 13 * t);
                float opacity = (light ? .29f : mist ? .35f : naval ? .62f : .54f)
                    * Mathf.Clamp01(age * 43) * (1 - t) * (1 - t);
                Color gas = submerged ? Spindrift : mist ? new Color(.68f, .75f, .55f) : new Color(.72f, .73f, .74f);
                Vector3 drift = (submerged ? Vector3.up : new Vector3(.7f, 0, -.45f)) * age;
                if (gun.Style == Discharge.Airborne) drift -= axis * (age * length * 1.6f);
                for (int i = 0; i < count; i++)
                {
                    float spread = Hash01(shot.Seed, i);
                    float angle = roll + i * 2.4f + travel * (.77f - spread);
                    Vector3 radial = side * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                    Vector3 direction = axis * (.57f + .83f * spread) + radial * (i == 0 ? 0 : .42f + .21f * spread);
                    Vector3 lift = Vector3.up * (t * (.45f + .66f * spread));
                    Vector3 p = port.Point + (travel * direction + lift) * length + drift;
                    if (submerged) p.y = Mathf.Min(-.03f, p.y);
                    float width = length * (.15f + expansion * .64f + travel * .26f) * (.71f + .43f * spread);
                    Color tone = mist || submerged ? gas : Color.Lerp(gas, Soot, .56f * (1 - spread) * (1 - t));
                    if (naval) tone = Color.Lerp(tone, Fire, Mathf.Max(0, 1 - pulse * .61f) * .74f);
                    fx.Puff(p, width, Opacity(tone, opacity), shot.Seed + i, t);
                }
                if (naval && !submerged && age < .55f)
                    DrawGunSpray(fx, port, length, age / .55f, shot.Seed, detailed);
            }

            if (pulse >= 1 || submerged) return;
            var muzzle = LiveMuzzle(shot);
            Vector3 start = muzzle.Point;
            Vector3 forward = muzzle.Direction;
            float heat = 1 - Mathf.SmoothStep(0, 1, (pulse - .36f) / .64f);
            float reach = length * (.77f + .62f * Mathf.Sqrt(pulse));
            float widthScale = naval ? .86f : light ? .28f : gun.Style == Discharge.Mortar ? .66f : .49f;
            float widthFlash = Mathf.Max(pixel * 1.33f, length * widthScale);
            Color flame = gun.Style switch
            {
                Discharge.Arc => new Color(.54f, .82f, 1),
                Discharge.Mist => new Color(.8f, .94f, .53f),
                _ => new Color(1, .48f, .13f)
            };
            Vector3 tip = start + forward * reach;
            fx.Flame(start, tip, widthFlash, Opacity(flame, heat), shot.Seed, pulse);
            if (!visible) return;
            Vector3 core = Vector3.Lerp(start, tip, .32f);
            fx.Streak(start, core, widthFlash * .23f, widthFlash * .09f,
                Opacity(Ivory, heat), Opacity(flame, 0));
            fx.Glow(core, widthFlash * 1.22f, Opacity(Ivory, heat * .84f));
            // The light buffer is shared across every ship. Linked barrels
            // contribute one light at the turret instead of one per round.
            if (lightsMount)
                frame.Lights.Add(core, flame, length * (naval ? 2.4f : 3.2f),
                    (naval ? 2.7f : light ? .59f : 1.36f) * heat);
            if (!detailed || light || mist || length < pixel * 6) return;

            // Brake jets vent sideways. Heavy naval charges roll forward in
            // overlapping lobes with a white core and a cooler outer fringe.
            Vector3 lateral = WakeNormal(forward);
            Vector3 vertical = Vector3.Cross(lateral, forward);
            int lobes = naval ? 5 : 2;
            for (int i = 0; i < lobes; i++)
            {
                float angle = i * (2 * Mathf.PI / lobes) + (naval ? Hash01(shot.Seed, 9) : 0);
                Vector3 outwards = lateral * Mathf.Cos(angle) + vertical * Mathf.Sin(angle);
                float r = Hash01(shot.Seed, i + 73);
                Vector3 plume = naval ? forward * (.87f + .55f * r) + outwards * (.3f + .42f * r)
                    : forward * .2f + outwards * (.31f + .22f * r);
                Vector3 lip = start + forward * (reach * (naval ? .21f : .055f));
                fx.Flame(lip, lip + plume * reach, widthFlash * (naval ? .97f : .4f),
                    Opacity(flame, heat * (naval ? .72f : .51f)), shot.Seed + i + 3, pulse);
            }
        }

        void DrawGunSpray(FlightMesh fx, Fleet.Outlet port, float length, float t, int seed, bool detailed)
        {
            // A broadside scours a fan on the water below and ahead of the guns.
            Vector3 forward = port.Direction;
            forward.y = 0;
            if (forward.sqrMagnitude < .25f || port.Direction.y > .45f) return;
            forward.Normalize();
            Vector3 across = Vector3.Cross(Vector3.up, forward);
            float travel = Mathf.Sqrt(t);
            Vector3 center = port.Point + forward * (length * (.16f + 1.07f * travel));
            center.y = .045f;
            int count = detailed ? 5 : 3;
            for (int i = 0; i < count; i++)
            {
                float side = 2f * i / (count - 1) - 1;
                Vector3 p = center + length * travel * (across * side * .71f - forward * (.36f * side * side));
                if (world.Map.Height(Xz(p)) >= 0) continue;
                float lift = Hash01(seed + 47, i) * .13f;
                float width = length * (.11f + .21f * travel);
                fx.Wake(p - forward * width, p + forward * width, width, width * .73f,
                    Opacity(Spindrift, 0), Opacity(Spindrift, .56f * (1 - t)));
                fx.Puff(p + Vector3.up * (length * lift * travel), width,
                    Opacity(Spindrift, .47f * (1 - t)), seed + 93 + i, t);
            }
        }
    }
}
