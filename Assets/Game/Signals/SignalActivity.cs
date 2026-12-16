using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        static bool HasActivity(Unit unit) => unit.Def.Factory != Branch.None ? unit.Power > .03f : unit.Role switch
        {
            Role.Engineer or Role.Commander or Role.Station => unit.Power > .03f,
            Role.Shield => unit.Shield > 0,
            Role.Scout or Role.Radar or Role.Omni or Role.Sonar or Role.Stealth or Role.Jammer or
            Role.Transport or Role.Staging or Role.Generator or Role.Reactor or Role.Hydro or
            Role.Extractor or Role.Fabricator or Role.MassStorage or Role.EnergyStorage => true,
            _ => false
        };

        bool DrawActivity(CameraFrame frame, Camera camera, Unit unit, Vector3 pos, float clock, float detail)
        {
            Spec d = unit.Def;
            float r = d.Radius;
            float strength = detail * Mathf.InverseLerp(48, 25, camera.orthographicSize);
            if (strength < .04f || unit.Paused || unit.Cloaked || unit.Y < -.65f) return false;
            float time = clock + unit.Id * .1564f;
            float pulse = .76f + .24f * Mathf.Sin(time * 5.3f);
            float blend = Mathf.Clamp01(clock / World.Dt - (world.Tick - 1));
            float yaw = Mathf.LerpAngle(unit.PrevFacing, unit.Facing, blend);
            if (unit.Layer == Layer.Air) pos.y = Mathf.Lerp(unit.PrevHeight, unit.Y, blend);
            var facing = Quaternion.Euler(0, yaw, 0);
            var fx = frame.Flight;
            Color light = Fleet.PowerColor(d.Faction);
            Color core = Color.Lerp(light, Ivory, .54f);
            Vector3 At(float x, float y, float z) => pos + facing * (new Vector3(x, y, z) * r);
            if (d.Factory != Branch.None && world.FactoryLaunches && unit.Upgrade.Length == 0)
            {
                if (fleet == null || !fleet.TryOutlet(unit.Id, Fleet.WeldPoint, out var seam) ||
                    !fleet.TryOutlet(unit.Id, Fleet.LeftWelder, out var left) ||
                    !fleet.TryOutlet(unit.Id, Fleet.RightWelder, out var right)) return false;
                Vector3 point = seam.Point + seam.Direction * (Mathf.Sin(time * 7) * .055f * r);
                Color arc = Opacity(core, strength * pulse);
                fx.Streak(left.Point, point, .014f * r, .025f * r, Opacity(light, strength), arc);
                fx.Streak(right.Point, point, .014f * r, .025f * r, Opacity(light, strength), arc);
                fx.Glow(point, .18f * r, arc);
                for (int i = 0; i < 5; ++i)
                {
                    float age = Mathf.Repeat(time * 3 + i * .2f, 1);
                    Vector3 spark = (Radial(i * 2.4f) * .14f + Vector3.up * (.33f - .37f * age)) * (age * r);
                    fx.Streak(point + spark * .82f, point + spark, .006f * r, .011f * r,
                        Opacity(core, 0), Opacity(Ivory, strength * (1 - age)));
                }
                return true;
            }
            switch (unit.Role)
            {
                case Role.Scout:
                case Role.Radar:
                case Role.Omni:
                {
                    bool scout = unit.Role == Role.Scout;
                    bool flying = unit.Layer == Layer.Air;
                    float h = flying ? (scout ? .08f : .34f)
                        : d.Building ? (unit.Role == Role.Omni ? 1.22f + .21f * d.Tier : 1.78f + .35f * d.Tier)
                        : GroundFrame.For(d.Role, d.Tier, d.Faction).Deck + (scout ? .32f : 1.03f);
                    Vector3 source = At(0, h, scout ? .59f : 0);
                    float bearing = yaw + (scout ? Mathf.Sin(time * 2.4f) * 48 : time * 42 + unit.Id * 37);
                    float length = scout ? 2.15f : 1.72f + .21f * d.Tier;
                    fx.Glow(source, .53f * r, Opacity(light, strength * pulse));
                    for (int i = 0; i < 5; i++)
                    {
                        float a = (bearing - i * 4) * Mathf.Deg2Rad;
                        Vector3 end = source + new Vector3(Mathf.Sin(a), scout ? -.21f : .06f, Mathf.Cos(a)) * (length * r);
                        fx.Streak(source, end, .028f * r, (i == 0 ? .033f : .16f) * r,
                            Opacity(i == 0 ? core : light, (i == 0 ? .86f : .29f - .05f * i) * strength), Opacity(light, 0));
                    }
                    break;
                }
                case Role.Sonar:
                {
                    for (int i = 0; i < 2; i++)
                    {
                        float t = Mathf.Repeat(time * .58f + i * .5f, 1);
                        GroundWave(frame.Effects, camera, Xz(pos), (.52f + 1.47f * t) * r, r * .043f,
                            Opacity(core, strength * .68f * Mathf.Sin(Mathf.PI * t)), 28);
                    }
                    break;
                }
                case Role.Shield:
                case Role.Jammer:
                case Role.Stealth:
                {
                    float h = d.Building ? (d.Role == Role.Shield ? .74f : 1.03f + d.Tier * .21f) : .71f;
                    for (int i = 0; i < 3; i++)
                    {
                        float a = 52 * Mathf.Deg2Rad * time + i * (Mathf.PI * 2 / 3);
                        Vector3 p = At(Mathf.Sin(a) * .53f, h + .41f, Mathf.Cos(a) * .53f);
                        fx.Glow(p, .37f * r, Opacity(light, strength * pulse * .7f));
                        fx.Streak(At(0, h, 0), p, .021f * r, .052f * r, Opacity(light, 0), Opacity(core, strength * pulse));
                    }
                    break;
                }
                case Role.Transport:
                {
                    float sweep = d.Faction switch { 1 => -.247f, 2 => .183f, 3 => .112f, _ => -.035f };
                    float rear = d.Faction switch { 1 => 1.22f, 3 => 1.12f, _ => .921f };
                    bool paired = d.Tier == 2;
                    for (int side = -1; side <= 1; side += 2)
                    for (int j = 0; j < (paired ? 2 : 1); j++)
                    {
                        float z = paired ? .482f - j * 1.02f + sweep * .64f : sweep;
                        Vector3 p = At(.793f * side * (j == 1 ? rear : 1), -.093f, z);
                        fx.Streak(p, p - Vector3.up * (r * (.52f + .27f * pulse)), .23f * r, .31f * r,
                            Opacity(light, .76f * strength), Opacity(light, 0));
                        fx.Glow(p, .41f * r, Opacity(core, strength * .51f));
                    }
                    break;
                }
                case Role.Staging:
                case Role.Factory:
                {
                    bool landing = d.Role == Role.Staging;
                    float level = landing ? .26f : d.FactoryRoof + .036f;
                    float z = Mathf.Repeat(time * .77f, 1) * (landing ? 1.44f : .92f) - (landing ? .72f : .79f);
                    Vector3 left = At(-.59f, level, z), right = At(.59f, level, z);
                    if (!landing)
                        fx.Streak(left, right, .039f * r, .039f * r, Opacity(light, strength), Opacity(core, strength));
                    fx.Glow(left, .24f * r, Opacity(core, strength * pulse));
                    fx.Glow(right, .24f * r, Opacity(core, strength * pulse));
                    break;
                }
                case Role.Engineer:
                case Role.Station:
                case Role.Commander:
                {
                    if (fleet == null || !fleet.TryOutlet(unit.Id, -1, out var outlet)) return false;
                    fx.Glow(outlet.Point, .53f * r, Opacity(light, strength * pulse));
                    for (int i = 0; i < 6; i++)
                    {
                        float t = Mathf.Repeat(time * 2.7f + i / 6f, 1);
                        var drift = Radial(time * 4 + i * 2.4f) + Vector3.up * (.31f + .63f * t);
                        var p = outlet.Point + drift * (t * r * .43f);
                        fx.Streak(p, p - drift * (.08f * r), .009f * r, .026f * r,
                            Opacity(light, 0), Opacity(core, strength * (1 - t)));
                    }
                    break;
                }
                default:
                {
                    bool storage = d.Role == Role.MassStorage || d.Role == Role.EnergyStorage;
                    bool mining = d.Role == Role.Extractor || d.Role == Role.Fabricator;
                    float top = storage ? .95f : mining ? .68f + .214f * d.Tier :
                        d.Role == Role.Reactor ? 1.46f : .72f + .205f * d.Tier;
                    for (int i = 0; i < 6; i++)
                    {
                        float t = Mathf.Repeat(time * .78f + i / 6f, 1);
                        float spread = storage ? .23f : .37f;
                        float a = i * 2.4f + time * 1.7f;
                        Vector3 p = At(Mathf.Sin(a) * spread, top + t * .51f, Mathf.Cos(a) * spread);
                        if (d.Role == Role.Hydro)
                        {
                            int side = (i & 1) == 0 ? 1 : -1;
                            p = At(.435f * side + .17f * t, 1.01f + side * .135f + t * .72f, -.51f);
                            fx.Puff(p, (.16f + .24f * t) * r, Opacity(Spindrift, strength * .46f * Mathf.Sin(t * Mathf.PI)), unit.Id + i, t);
                            continue;
                        }
                        float shine = Mathf.Sin(t * Mathf.PI) * strength * (storage ? .43f : .82f);
                        fx.Glow(p, .127f * r, Opacity(light, shine));
                        fx.Streak(p - Vector3.up * (.11f * r), p, .012f * r, .024f * r,
                            Opacity(light, 0), Opacity(core, shine));
                    }
                    if (d.Role != Role.Hydro)
                        fx.Glow(At(0, top, 0), .71f * r, Opacity(light, strength * (storage ? .17f : .54f) * pulse));
                    break;
                }
            }
            return true;
        }
    }
}
