using UnityEngine;
using static Tide.ImpactStyle;

namespace Tide
{
    internal enum ImpactStyle
    {
        Sparks, Ricochet, Dust, Flak, Eruption, Cluster, Geyser, FoamRing,
        RedFizzle, EnergyFizz, Lightning, Sphere, Charge, Singularity, Mushroom
    }

    // One profile follows a mount from muzzle to impact. Scatter may change between
    // hits, but the number of lobes, vertical spread, motion and palette stay recognizable.
    internal readonly struct ImpactLook
    {
        public readonly ImpactStyle Style;
        public readonly int Lobes;
        public readonly float Rise, Spin;

        ImpactLook(ImpactStyle style, int lobes, float rise, float spin)
        {
            Style = style;
            Lobes = lobes;
            Rise = rise;
            Spin = spin;
        }

        public Color Accent(Color metal)
        {
            Color color = Style switch
            {
                Sparks => new Color(1, .78f, .29f),
                Ricochet => new Color(.65f, .89f, 1),
                Dust => new Color(.86f, .54f, .29f),
                Flak => new Color(1, .61f, .18f),
                Eruption => new Color(1, .27f, .035f),
                Cluster => new Color(1, .46f, .23f),
                Geyser => new Color(.47f, .82f, 1),
                FoamRing => new Color(.3f, 1, .79f),
                RedFizzle => new Color(1, .028f, .056f),
                EnergyFizz => new Color(.26f, 1, .88f),
                Lightning => new Color(.45f, .61f, 1),
                Sphere => new Color(.37f, .83f, 1),
                Charge => new Color(1, .66f, .12f),
                Singularity => new Color(.67f, .28f, 1),
                _ => new Color(1, .84f, .64f)
            };
            return Color.Lerp(metal, color, Style == RedFizzle ? .92f : .66f);
        }

        public static ImpactLook For(Spec emitter, Gun gun, int slot)
        {
            int faction = Mathf.Clamp(emitter?.Faction ?? 0, 0, 3);
            int tier = emitter?.Tier ?? 1;
            Role? role = emitter?.Role;
            bool site = emitter?.Building == true;
            ShotKind kind = gun?.Kind ?? ShotKind.Bolt;
            ImpactLook Pick(int lobes, float rise, ImpactStyle murican, ImpactStyle cybraig, ImpactStyle iskur, ImpactStyle xebyll)
            {
                var style = faction switch { 1 => cybraig, 2 => iskur, 3 => xebyll, _ => murican };
                float spin = (faction is 1 or 2 ? -1 : 1) * (1 + .17f * Mathf.Clamp(slot, 0, 4) + .13f * tier);
                return new ImpactLook(style, lobes, rise, spin);
            }

            // Resolve auxiliary weapons before the primary armament of the hull.
            switch (kind)
            {
                case ShotKind.Nuke:
                    bool sub = role == Role.MissileSub;
                    return new ImpactLook(Mushroom, (sub ? 7 : tier == 4 ? 13 : 10) + faction,
                        (sub ? .79f : tier == 4 ? 1.29f : 1) + .06f * faction, faction is 1 or 3 ? -1 : 1);
                case ShotKind.AntiNuke: return Pick(9, 1.3f, Sphere, RedFizzle, Lightning, Charge);
                case ShotKind.AntiMissile:
                    return site ? Pick(4, 1.1f, Ricochet, RedFizzle, Sphere, Flak)
                        : Pick(6, .52f, Flak, Lightning, EnergyFizz, Sparks);
                case ShotKind.AntiTorpedo:
                    return site ? Pick(4, .57f, FoamRing, EnergyFizz, Geyser, Sphere)
                        : Pick(tier + 3, .41f, Geyser, FoamRing, EnergyFizz, RedFizzle);
                case ShotKind.Tactical:
                    if (role == Role.Commander) return Pick(5, 1.25f, Cluster, Flak, Charge, Eruption);
                    return tier >= 4 ? Pick(8, .73f, Eruption, Singularity, Sphere, Charge)
                        : Pick(7, 1.42f, Charge, Cluster, Sphere, Eruption);
                case ShotKind.Disruptor:
                    return Pick(role == Role.Walker ? 6 : role == Role.Ark ? 5 : 3, tier == 4 ? 1.7f : .93f,
                        Lightning, RedFizzle, Lightning, RedFizzle);
                case ShotKind.Tractor: return Pick(3, .63f, Singularity, Singularity, Singularity, Singularity);
                case ShotKind.Torpedo:
                    return role switch
                    {
                        Role.Commander => Pick(4, .84f, Geyser, RedFizzle, FoamRing, EnergyFizz),
                        Role.Torpedo => Pick(3 + tier, 1.16f, FoamRing, Geyser, Sphere, Eruption),
                        Role.TorpedoBomber => Pick(6, 1.52f, Geyser, FoamRing, Lightning, Cluster),
                        Role.Submarine when tier == 1 => Pick(3, 1.05f, Geyser, FoamRing, EnergyFizz, Eruption),
                        Role.Submarine => Pick(5, 1.36f, FoamRing, RedFizzle, Sphere, Geyser),
                        Role.MissileSub => Pick(4, .68f, FoamRing, Geyser, Lightning, EnergyFizz),
                        Role.Destroyer => Pick(4, 1.44f, Geyser, EnergyFizz, FoamRing, Cluster),
                        Role.Battlecruiser => Pick(7, .84f, Cluster, FoamRing, Lightning, Geyser),
                        Role.Walker => Pick(5, 1.83f, Geyser, RedFizzle, Sphere, Eruption),
                        _ => Pick(8, 1.54f, Geyser, FoamRing, EnergyFizz, Eruption)
                    };
                case ShotKind.Bomb:
                    return tier switch
                    {
                        1 => Pick(4, .89f, Dust, Cluster, EnergyFizz, Eruption),
                        2 => Pick(5, 1.68f, Geyser, FoamRing, Sphere, Cluster),
                        3 => Pick(7, 1.64f, Eruption, RedFizzle, Singularity, Charge),
                        _ => Pick(9, 1.95f, Cluster, Eruption, Sphere, Charge)
                    };
                case ShotKind.Bolt when role == Role.Commander && gun?.Damage >= 500:
                    return Pick(9, 1.18f, Charge, RedFizzle, Singularity, Eruption);
            }

            if (gun?.Hits == Targets.Air)
                return role switch
                {
                    Role.AA when kind == ShotKind.Beam => Pick(3 + tier, .71f, Lightning, RedFizzle, EnergyFizz, Sphere),
                    Role.AA when site => Pick(4 + tier, 1.32f, Flak, RedFizzle, Sphere, Sparks),
                    Role.AA => Pick(3 + tier, .94f, Sparks, Flak, Lightning, Cluster),
                    Role.Fighter => Pick(2 + tier, .55f, Ricochet, RedFizzle, EnergyFizz, Flak),
                    Role.Heavy => Pick(4, .48f, Flak, RedFizzle, EnergyFizz, Cluster),
                    Role.Frigate => Pick(3, 1.23f, Flak, Sparks, EnergyFizz, Ricochet),
                    Role.Cruiser => Pick(6, 1.16f, Cluster, Lightning, Sphere, Flak),
                    Role.Battlecruiser => Pick(5, 1.49f, Sparks, RedFizzle, Lightning, Cluster),
                    Role.Battleship => Pick(6, .77f, Ricochet, Cluster, EnergyFizz, Flak),
                    Role.Carrier => Pick(3 + tier, .59f, Cluster, RedFizzle, Lightning, Sparks),
                    Role.Ark => Pick(6, 1.14f, Flak, RedFizzle, Lightning, Charge),
                    Role.FlyingCarrier => Pick(4, 1.66f, Sparks, Flak, Sphere, Cluster),
                    Role.Gunship => Pick(5, .82f, Lightning, RedFizzle, EnergyFizz, Charge),
                    _ => Pick(7, 1.24f, Flak, Cluster, Sphere, RedFizzle)
                };

            return role switch
            {
                Role.Commander => Pick(6, .78f, Ricochet, RedFizzle, Sphere, Eruption),
                Role.Tank when tier == 1 => Pick(4, .64f, Sparks, RedFizzle, EnergyFizz, Dust),
                Role.Tank => Pick(5, .77f, Ricochet, Cluster, Sphere, Eruption),
                Role.Heavy when tier == 2 => Pick(7, .87f, Dust, RedFizzle, Charge, Sparks),
                Role.Heavy => Pick(6, 1.13f, Sphere, Lightning, Singularity, Eruption),
                Role.Artillery when site => Pick(8, 1.39f, Cluster, Charge, Lightning, Eruption),
                Role.Artillery when tier == 1 => Pick(5, .98f, Dust, Sparks, Sphere, Eruption),
                Role.Artillery => Pick(6, 1.31f, Ricochet, Cluster, Charge, Dust),
                Role.Turret when tier == 1 => Pick(3, 1.09f, Ricochet, Flak, Lightning, Sparks),
                Role.Turret => Pick(5, .58f, Sparks, RedFizzle, EnergyFizz, Dust),
                Role.Gunship when tier < 4 => Pick(4, 1.22f, Sparks, RedFizzle, EnergyFizz, Flak),
                Role.Gunship => Pick(7, .69f, Cluster, RedFizzle, Sphere, Eruption),
                Role.Frigate => Pick(5, .42f, Ricochet, Flak, EnergyFizz, Sparks),
                Role.Destroyer => Pick(6, .96f, Dust, Cluster, Lightning, Eruption),
                Role.Cruiser => Pick(3, .67f, Sparks, RedFizzle, Ricochet, EnergyFizz),
                Role.Battleship when kind == ShotKind.Bolt => Pick(4, .92f, Sphere, RedFizzle, EnergyFizz, Charge),
                Role.Battleship => Pick(8, 1.08f, Eruption, Cluster, Charge, Sphere),
                Role.Battlecruiser => Pick(5, 1.07f, Lightning, Cluster, EnergyFizz, Charge),
                Role.Behemoth when slot > 0 => Pick(4, 1.48f, Charge, RedFizzle, Lightning, Eruption),
                Role.Behemoth => Pick(8, .65f, Dust, Cluster, Charge, Singularity),
                Role.Walker => Pick(7, 1.88f, Dust, Cluster, Sphere, Charge),
                Role.Ark => Pick(6, .74f, Sphere, RedFizzle, Singularity, Eruption),
                Role.FlyingCarrier => Pick(8, 1.16f, Sparks, RedFizzle, Lightning, Charge),
                Role.Supergun => Pick(9, 1.74f, Eruption, Charge, Singularity, Cluster),
                _ => Pick(5, 1, Sparks, RedFizzle, EnergyFizz, Dust)
            };
        }
    }
}
