using UnityEngine;
using static Tide.ProjectileForm;
using static Tide.TrailStyle;

namespace Tide
{
    internal enum TrailStyle
    {
        Taper, Jacket, Rails, Ember, Plasma,
        Jet, SplitJet, VaporJet, HeavyJet, PulseJet,
        Wash, Foam, Vee, Bubbles, Fall
    }

    internal readonly struct ProjectileLook
    {
        public readonly ProjectileForm Form;
        public readonly TrailStyle Trail;
        public readonly ImpactLook Impact;
        public readonly float Scale, Length, Radius, Spin, Reach, Width;
        public readonly Color Tint;

        ProjectileLook(ProjectileForm form, TrailStyle trail, float scale, float length, float radius,
            float spin, float reach, float width, Color tint, ImpactLook impact)
        {
            Form = form;
            Trail = trail;
            Impact = impact;
            Scale = scale;
            Length = length;
            Radius = radius;
            Spin = spin;
            Reach = reach;
            Width = width;
            Tint = tint;
        }

        public ProjectileLook WithTint(Color tint) =>
            new ProjectileLook(Form, Trail, Scale, Length, Radius, Spin, Reach, Width, tint, Impact);

        internal static bool Heavy(Spec emitter, Gun gun) =>
            emitter?.Tier >= 3 && gun != null && gun.Hits != Targets.None && gun.Kind != ShotKind.Nuke;

        public static ProjectileLook For(Spec emitter, Gun gun, int slot)
        {
            ShotKind kind = gun?.Kind ?? ShotKind.Bolt;
            int tier = Mathf.Clamp(emitter?.Tier ?? 1, 1, 4);
            int faction = emitter?.Faction ?? 0;
            Role? role = emitter?.Role;
            bool fixedSite = emitter?.Building == true;
            bool strategic = kind is ShotKind.Nuke or ShotKind.AntiNuke or ShotKind.Tactical;
            float scale = strategic ? 2 : Mathf.Clamp(.56f + .048f * Mathf.Sqrt(Mathf.Max(0, gun?.Damage ?? 0)), .65f, 1.45f);
            if (!strategic && emitter != null && !fixedSite) scale *= Catalog.MobileScale;

            var (stretch, girth, trim) = faction switch
            {
                1 => (1.09f, .87f, new Color(1, .49f, .32f)),
                2 => (1.18f, .82f, new Color(.51f, .81f, .97f)),
                3 => (.87f, 1.21f, new Color(1, .68f, .26f)),
                _ => (1f, 1f, new Color(.85f, .87f, .87f))
            };
            Color heat = kind switch
            {
                ShotKind.Bolt => new Color(.65f, .81f, 1),
                ShotKind.Shell => new Color(1, .53f, .18f),
                ShotKind.Torpedo or ShotKind.AntiTorpedo => new Color(.64f, .83f, .88f),
                ShotKind.Bomb => new Color(.47f, .47f, .40f),
                _ => new Color(1, .78f, .51f)
            };
            Color tint = Color.Lerp(heat, trim, kind == ShotKind.Bomb ? .32f : .49f);
            bool heavy = Heavy(emitter, gun);
            if (heavy)
            {
                scale *= tier == 4 ? 1.55f : 1.28f;
                tint = Color.Lerp(tint, Fleet.PowerColor(faction), tier == 4 ? .63f : .46f);
            }
            var impact = ImpactLook.For(emitter, gun, slot);
            tint = impact.Accent(tint);
            stretch *= .84f + .16f * impact.Rise;
            girth *= .78f + .04f * impact.Lobes;
            ProjectileLook Round(ProjectileForm form, TrailStyle trail, float length, float radius,
                float spin, float reach, float width) =>
                new ProjectileLook(form, trail, scale, length * stretch * scale, radius * girth * scale,
                    spin * girth * impact.Spin, reach * stretch, width * girth, tint, impact);

            if (heavy && (kind == ShotKind.Bolt || kind == ShotKind.Shell && faction is 2 or 3))
            {
                float radius = kind == ShotKind.Bolt ? .33f : .43f;
                return impact.Style switch
                {
                    ImpactStyle.Singularity => Round(Gyre, Plasma, radius * 3, radius * 1.18f, 204, 3, 1),
                    ImpactStyle.Lightning or ImpactStyle.RedFizzle => Round(Crescent, Plasma, radius * 2.6f, radius, 385, 1.9f, .71f),
                    ImpactStyle.Eruption => Round(Crescent, Plasma, radius * 2, radius * 1.15f, 193, 1.6f, 1.2f),
                    ImpactStyle.Charge => Round(Gyre, Plasma, radius * 2.1f, radius, 283, 2.4f, .97f),
                    _ => Round(Cage, Plasma, radius * 2.3f, radius, 320, 2.6f, .82f)
                };
            }

            switch (kind)
            {
                case ShotKind.Bolt:
                    return role switch
                    {
                        Role.Commander when gun?.Damage >= 500 => Round(Lance, Rails, 1.03f, .115f, 180, 2.1f, 1.33f),
                        Role.Commander => Round(Sabot, Jacket, .69f, .089f, 235, 1.15f, 1.15f),
                        Role.AA => Round(Flechette, Taper, .38f, .047f, 400, .86f, .78f),
                        Role.Gunship => Round(Needle, Taper, .59f, .05f, 105, .85f, .65f),
                        Role.Heavy when tier > 2 => Round(Lance, Rails, .91f, .099f, 255, 1.86f, 1.12f),
                        Role.Heavy => Round(Sabot, Jacket, .75f, .08f, 285, 1.32f, 1.09f),
                        Role.Turret when tier > 1 => Round(Lance, Jacket, .76f, .067f, 215, 1.52f, .91f),
                        Role.Turret => Round(Flechette, Rails, .54f, .065f, 280, 1.08f, .81f),
                        Role.Battlecruiser => Round(Lance, Taper, 1.08f, .085f, 160, 1.82f, .88f),
                        Role.Battleship => Round(Sabot, Ember, .62f, .092f, 205, .93f, 1.17f),
                        Role.Cruiser => Round(Flechette, Jacket, .67f, .061f, 328, 1.04f, .86f),
                        Role.Ark => Round(Lance, Jacket, 1.18f, .105f, 120, 2.14f, 1.3f),
                        Role.Behemoth => Round(Sabot, Rails, .81f, .099f, 330, 1.43f, 1.12f),
                        Role.Tank when tier > 1 => Round(Flechette, Rails, .61f, .062f, 420, 1.26f, .92f),
                        _ => Round(Needle, Taper, .49f, .055f, 165, .98f, .88f)
                    };
                case ShotKind.Shell:
                    return role switch
                    {
                        Role.Supergun => Round(Siege, Jacket, 1.12f, .185f, 122, 2.5f, 1.54f),
                        Role.Walker => Round(Siege, Ember, .91f, .159f, 196, 1.83f, 1.57f),
                        Role.Behemoth when slot == 0 => Round(Howitzer, Jacket, 1.07f, .144f, 155, 1.96f, 1.26f),
                        Role.Behemoth => Round(Broadside, Ember, .85f, .138f, 192, 1.34f, 1.45f),
                        Role.Artillery when fixedSite => Round(Howitzer, Ember, .88f, .138f, 205, 1.64f, 1.23f),
                        Role.Artillery when tier > 1 => Round(Howitzer, Jacket, .79f, .114f, 276, 1.3f, 1.08f),
                        Role.Artillery => Round(Mortar, Ember, .58f, .12f, 168, .89f, 1.24f),
                        Role.Battleship => Round(Broadside, Jacket, 1.09f, .152f, 210, 1.89f, 1.33f),
                        Role.Battlecruiser => Round(Sabot, Rails, .94f, .106f, 159, 1.5f, 1.07f),
                        Role.Destroyer => Round(Broadside, Ember, .83f, .128f, 246, 1.19f, 1.28f),
                        Role.Frigate => Round(Slug, Taper, .69f, .087f, 308, 1.12f, .95f),
                        Role.Commander => Round(Mortar, Jacket, .72f, .116f, 202, 1.16f, 1.17f),
                        Role.Turret => Round(tier > 1 ? Howitzer : Slug, Jacket, .61f, .09f, 335, 1.01f, 1.07f),
                        Role.Heavy => Round(tier > 2 ? Broadside : Sabot, Ember, .78f, .116f, 229, 1.2f, 1.25f),
                        _ => Round(tier > 1 ? Sabot : Slug, Ember, .54f, .092f, 290, .82f, 1.06f)
                    };
                case ShotKind.Rocket:
                    return role switch
                    {
                        Role.Fighter when tier >= 3 => Round(Glider, VaporJet, 1.32f, .071f, 0, 1.13f, .64f),
                        Role.Fighter when tier == 2 => Round(Arrow, Jet, 1.12f, .08f, 38, .85f, .74f),
                        Role.Fighter => Round(Wasp, VaporJet, .91f, .07f, 132, .72f, .56f),
                        Role.Gunship when tier >= 4 => Round(Manta, HeavyJet, 1.56f, .133f, 23, 1.05f, 1.24f),
                        Role.Gunship => Round(Fork, SplitJet, 1.01f, .09f, 0, .61f, .86f),
                        Role.Walker => Round(Manta, SplitJet, 1.82f, .157f, 92, 1.37f, 1.5f),
                        Role.AA when fixedSite => Round(tier == 1 ? Arrow : tier == 2 ? Interceptor : Booster,
                            tier == 3 ? HeavyJet : Jet, 1 + .16f * tier, .098f, 110, .91f, .96f),
                        Role.AA => Round(tier == 1 ? Wasp : tier == 2 ? Arrow : Fork,
                            tier == 3 ? SplitJet : PulseJet, .87f + .12f * tier, .083f, 224, .77f, .75f),
                        Role.Heavy when slot > 0 => Round(Wasp, PulseJet, .77f, .072f, 250, .64f, .6f),
                        Role.Heavy when tier >= 3 => Round(Manta, PulseJet, 1.39f, .128f, 70, .94f, 1.29f),
                        Role.Heavy => Round(Harpoon, Jet, 1.31f, .097f, 96, .81f, 1),
                        Role.Turret => Round(tier == 1 ? Wasp : Harpoon, Jet, .92f, .089f, 133, .7f, .82f),
                        Role.Tank => Round(tier == 1 ? Wasp : Fork, tier == 1 ? Jet : SplitJet, .84f, .086f, 123, .55f, .72f),
                        Role.Artillery => Round(Booster, HeavyJet, 1.54f, .136f, 94, 1.11f, 1.38f),
                        Role.Commander => Round(Fork, SplitJet, 1.22f, .111f, 26, .79f, 1.03f),
                        Role.Frigate when slot > 0 => Round(Interceptor, VaporJet, .76f, .065f, 195, .6f, .64f),
                        Role.Frigate => Round(Harpoon, PulseJet, 1.12f, .088f, 92, .83f, .93f),
                        Role.Battlecruiser when slot > 0 => Round(Arrow, PulseJet, .98f, .078f, 144, .72f, .77f),
                        Role.Battlecruiser => Round(Glider, HeavyJet, 1.61f, .123f, 0, 1.16f, 1.27f),
                        Role.Battleship => Round(Interceptor, Jet, 1.18f, .095f, 129, .97f, .81f),
                        Role.Destroyer => Round(Harpoon, HeavyJet, 1.37f, .113f, 66, 1.03f, 1.12f),
                        Role.Cruiser => Round(Interceptor, PulseJet, 1.25f, .096f, 190, 1, 1),
                        Role.Carrier when tier == 4 => Round(Glider, SplitJet, 1.47f, .104f, 0, 1.12f, 1.11f),
                        Role.Carrier => Round(Arrow, VaporJet, 1.04f, .086f, 90, 1, .74f),
                        Role.Ark => Round(Glider, VaporJet, 1.35f, .087f, 0, 1.21f, .8f),
                        Role.FlyingCarrier => Round(Fork, SplitJet, 1.17f, .103f, 86, .96f, .94f),
                        Role.Behemoth => Round(Booster, PulseJet, 1.31f, .11f, 96, 1.04f, 1.07f),
                        _ => Round(Arrow, Jet, 1.07f, .089f, 89, .8f, .89f)
                    };
                case ShotKind.Tactical:
                    if (role == Role.Commander) return Round(Harpoon, PulseJet, .89f, .086f, 110, .85f, .79f);
                    return tier >= 4 ? Round(Fork, SplitJet, 1.51f, .151f, 32, 1.32f, 1.43f)
                        : Round(Booster, HeavyJet, 1.16f, .126f, 64, 1.04f, 1.21f);
                case ShotKind.Nuke:
                    if (role == Role.MissileSub) return Round(Booster, SplitJet, 1.49f, .156f, 23, 1.15f, 1.35f);
                    return tier == 4 ? Round(Strategic, SplitJet, 2.13f, .225f, 0, 1.75f, 1.82f)
                        : Round(Strategic, HeavyJet, 1.85f, .194f, 32, 1.53f, 1.64f);
                case ShotKind.AntiNuke:
                    return Round(Counter, VaporJet, 1.46f, .113f, 154, 1.23f, .79f);
                case ShotKind.AntiMissile:
                    return fixedSite ? Round(Interceptor, VaporJet, 1.02f, .072f, 190, .86f, .6f)
                        : Round(Counter, PulseJet, .92f, .081f, 320, .71f, .65f);
                case ShotKind.Bomb:
                    return tier switch
                    {
                        4 => Round(Bunker, Fall, 1.58f, .239f, 14, 0, 0),
                        3 => Round(Bomb, Fall, 1.19f, .19f, 36, 0, 0),
                        2 => Round(Pod, Fall, .78f, .174f, 84, 0, 0),
                        _ => Round(Bomb, Fall, .82f, .126f, 64, 0, 0)
                    };
                case ShotKind.AntiTorpedo:
                    return Round(Decoy, Bubbles, .63f, .079f, 189, .52f, fixedSite ? .13f : .115f);
                case ShotKind.Torpedo:
                    return role switch
                    {
                        Role.Submarine when tier > 1 => Round(Torpedo, Vee, 1.34f, .131f, 0, 1.09f, .16f),
                        Role.Submarine => Round(Torpedo, Bubbles, 1.07f, .118f, 0, .93f, .16f),
                        Role.MissileSub => Round(Torpedo, Bubbles, 1.32f, .145f, 0, 1.13f, .195f),
                        Role.TorpedoBomber => Round(Torpedo, Foam, 1.23f, .143f, 52, 1.05f, .19f),
                        Role.Carrier => Round(Torpedo, Vee, 1.6f, .159f, 0, 1.32f, .23f),
                        Role.Ark => Round(Torpedo, Foam, 1.42f, .189f, 0, 1.17f, .26f),
                        Role.Walker => Round(Torpedo, Foam, 1.52f, .167f, 0, 1.21f, .255f),
                        Role.Battlecruiser => Round(Torpedo, Vee, 1.21f, .14f, 0, .99f, .2f),
                        Role.Torpedo => Round(Torpedo, tier > 1 ? Foam : Wash, 1.1f, .122f, 0, .78f, .175f),
                        Role.Commander => Round(Torpedo, Foam, .96f, .113f, 0, .7f, .16f),
                        _ => Round(Torpedo, Wash, 1.05f, .12f, 0, .92f, .17f)
                    };
                default:
                    return Round(Needle, Taper, .51f, .057f, 170, 1, .95f);
            }
        }
    }
}
