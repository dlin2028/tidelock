using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        // Mobile scanners, emitters and rotors already have powered machinery
        // on the hull. A generic cone would also light up tankers and decoys
        // that share a role with scouts but have no such emitter.
        static bool HasActivity(Unit unit) => unit.Def.Factory != Branch.None
            ? unit.Power > .03f
            : unit.Def.Building && unit.Role is Role.Radar or Role.Omni or Role.Sonar or Role.Stealth or Role.Jammer
                or Role.Staging or Role.Generator or Role.Reactor or Role.Hydro or Role.Fabricator;

        bool DrawActivity(CameraFrame frame, Camera camera, Unit unit, Vector3 pos, float clock, float detail)
        {
            Spec d = unit.Def;
            float r = d.Radius;
            float strength = detail * Mathf.InverseLerp(48, 25, camera.orthographicSize);
            if (strength < .04f || unit.Paused || unit.Cloaked || unit.Y < -.65f) return false;
            float time = clock + unit.Id * .1564f;
            var fx = frame.Flight;
            Color core = Color.Lerp(Fleet.PowerColor(d.Faction), Ivory, .71f);
            if (d.Factory != Branch.None && world.FactoryLaunches && unit.Upgrade.Length == 0)
            {
                if (fleet == null || !fleet.TryOutlet(unit.Id, Fleet.WeldPoint, out var seam) ||
                    !fleet.TryOutlet(unit.Id, Fleet.LeftWelder, out var left) ||
                    !fleet.TryOutlet(unit.Id, Fleet.RightWelder, out var right)) return false;
                Vector3 point = seam.Point + seam.Direction * (Mathf.Sin(time * 7) * .055f * r);
                float cycle = time * 3.61f;
                int batch = Mathf.FloorToInt(cycle);
                float pulse = strength * (.66f + .31f * Mathf.Sin(time * 31));
                float width = Mathf.Clamp(.007f * r, .018f, .053f);
                Color arc = Opacity(core, pulse);
                fx.Streak(left.Point, point, width, width * 1.28f, Opacity(core, strength * .32f), arc);
                fx.Streak(right.Point, point, width, width * 1.28f, Opacity(core, strength * .32f), arc);
                fx.Glow(point, .104f * r, arc);
                WeldingSparks(fx, point, Mathf.Min(1.23f, .175f * r), cycle - batch, batch + unit.Id, strength);
                return true;
            }

            if (!d.Building) return false;
            var facing = Quaternion.Euler(0, unit.Facing, 0);
            Vector3 At(float x, float y, float z) => pos + facing * (new Vector3(x, y, z) * r);
            switch (unit.Role)
            {
                case Role.Radar:
                case Role.Omni:
                case Role.Sonar:
                case Role.Jammer:
                case Role.Stealth:
                {
                    // The receiver catches a brief glint as the array turns.
                    // Match the rotation clock and mast heights in Fleet.
                    if (fleet != null) time = fleet.MachineryTime(unit, time);
                    bool beacon = unit.Role is Role.Jammer or Role.Stealth;
                    float phase = (unit.Facing + (beacon ? time * 52 : time * 42 + unit.Id * 37)) * Mathf.Deg2Rad;
                    Vector3 bearing = new Vector3(Mathf.Sin(phase), 0, Mathf.Cos(phase));
                    float glare = Mathf.Clamp01(-Vector3.Dot(camera.transform.forward, bearing));
                    float mast = unit.Role switch
                    {
                        Role.Radar => 1.92f + .35f * d.Tier,
                        Role.Omni => 1.31f + .21f * d.Tier,
                        Role.Sonar => .25f + .123f * d.Tier + (d.Tier == 1 ? .864f : .928f),
                        _ => 1.16f + .21f * d.Tier
                    };
                    fx.Glow(At(0, mast, 0), r * .125f, Opacity(core, strength * (.13f + .74f * glare * glare)));
                    break;
                }
                case Role.Staging:
                {
                    // Sequential approach lights stay fixed to the runway.
                    bool twin = d.Tier == 2;
                    int row = Mathf.FloorToInt(Mathf.Repeat(time * 4, 5)) - 2;
                    float z = (twin ? .052f : 0) + (twin ? .806f : .833f) * row * .36f;
                    float x = twin ? .324f + .321f * .79f : .713f * .79f;
                    for (int side = -1; side <= 1; side += 2)
                        fx.Glow(At(x * side, World.AircraftDeckLevel(d) + .026f, z), .095f * r, Opacity(Ivory, .59f * strength));
                    break;
                }
                case Role.Hydro:
                case Role.Fabricator:
                {
                    // Condensation rises from the two physical cooling stacks.
                    bool hydro = unit.Role == Role.Hydro;
                    for (int i = 0; i < 6; i++)
                    {
                        int side = (i & 1) == 0 ? 1 : -1;
                        float t = Mathf.Repeat(time * .67f + i / 6f, 1);
                        Vector3 stack = hydro ? At(.435f * side, .99f + side * .135f, -.51f)
                            : At(.516f * side, .57f + d.Tier * .329f, -.46f);
                        Vector3 p = stack + new Vector3(.17f * t, .72f, -.1f * t) * (t * r);
                        fx.Puff(p, (.129f + .202f * t) * r,
                            Opacity(Spindrift, strength * (hydro ? .35f : .19f) * Mathf.Sin(t * Mathf.PI)), unit.Id + i, t);
                    }
                    break;
                }
                case Role.Generator:
                case Role.Reactor:
                {
                    bool reactor = unit.Role == Role.Reactor;
                    float h = reactor ? 1.43f : .541f + .205f * d.Tier;
                    float collar = .075f + (reactor ? .374f : .241f + .037f * d.Tier);
                    for (int s = -1; s <= 1; s += 2)
                        fx.Glow(At(s * collar, h + .05f, 0), .096f * r, Opacity(core, .34f * strength));
                    break;
                }
                case Role.Factory:
                    // Upgrade and legacy production have no animated seam.
                    for (int side = -1; side <= 1; side += 2)
                        fx.Glow(At(side * .59f, d.FactoryRoof + .036f, .12f), .12f * r,
                            Opacity(Gold, strength * (.43f + .31f * Mathf.Sin(time * 7))));
                    break;
                default:
                    return false;
            }
            return true;
        }
    }
}
