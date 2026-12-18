using UnityEngine;
using static Tide.FlightCap;
using static Tide.FlightShape;
using static Tide.TrailStyle;

namespace Tide
{
    internal enum TrailStyle
    {
        Taper, Jacket, Rails, Ember,
        Jet, VaporJet, HeavyJet, PulseJet,
        Wash, Foam, Vee, Bubbles, Fall
    }

    // Shared by the outlet, flying body, trail and contact. Secondary mounts on
    // the same chassis may fire entirely different classes of ammunition.
    internal enum PayloadCue : byte
    {
        Standard, Overcharge, CopperRain, MeridianDriver, FoundrySiege, Breakwater,
        EstuarySalvo, HiveScreen, Furnace, Caldera, Scoriac, Spore, Corrosive,
        HeavyTorpedo, Broadside, Marker
    }

    internal readonly struct ProjectileLook
    {
        public readonly ProjectileForm Form;
        public readonly TrailStyle Trail;
        public readonly ImpactLook Impact;
        public PayloadCue Cue => Impact.Cue;
        public readonly float Scale, Length, Radius, Reach, Width;
        public readonly Color Tint;

        ProjectileLook(ProjectileForm form, TrailStyle trail, float scale, float length, float radius,
            float reach, float width, Color tint, ImpactLook impact)
        {
            Form = form;
            Trail = trail;
            Impact = impact;
            Scale = scale;
            Length = length;
            Radius = radius;
            Reach = reach;
            Width = width;
            Tint = tint;
        }

        public ProjectileLook WithTint(Color tint) =>
            new ProjectileLook(Form, Trail, Scale, Length, Radius, Reach, Width, tint, Impact);

        internal static PayloadCue CueFor(Spec emitter, Gun gun)
        {
            if (gun?.Debuff == Debuff.Corrode) return PayloadCue.Corrosive;
            if (gun == null || gun.Kind is ShotKind.Beam or ShotKind.Disruptor or ShotKind.Tractor)
                return PayloadCue.Standard;
            if (emitter == null) return PayloadCue.Standard;
            if (gun.Kind == ShotKind.Bolt && emitter.Role == Role.Commander && gun.Damage >= 500)
                return PayloadCue.Overcharge;
            if (emitter.Tier == 4)
            {
                switch (emitter.Faction, emitter.Role, gun.Kind)
                {
                    case (0, Role.Supergun, ShotKind.Shell): return PayloadCue.CopperRain;
                    case (2, Role.Supergun, ShotKind.Shell): return PayloadCue.MeridianDriver;
                    case (0, Role.Behemoth, ShotKind.Shell): return PayloadCue.FoundrySiege;
                    case (0, Role.Ark, ShotKind.Bolt): return PayloadCue.Breakwater;
                    case (1, Role.Walker, ShotKind.Rocket) when gun.Hits != Targets.Air: return PayloadCue.EstuarySalvo;
                    case (1, Role.Carrier, ShotKind.Torpedo): return PayloadCue.HiveScreen;
                    case (3, Role.Behemoth, ShotKind.Shell): return PayloadCue.Furnace;
                    case (3, Role.Walker, ShotKind.Shell): return PayloadCue.Caldera;
                    case (3, Role.Gunship, ShotKind.Rocket) when gun.Hits != Targets.Air: return PayloadCue.Scoriac;
                    case (_, Role.Ark or Role.Walker, ShotKind.Torpedo): return PayloadCue.HeavyTorpedo;
                }
            }
            if (gun.Kind == ShotKind.Shell)
            {
                if (emitter.Faction == 0 && emitter.Role == Role.Battleship) return PayloadCue.Broadside;
                if (emitter.Faction == 3 && emitter.Role == Role.Artillery && !emitter.Building &&
                    (gun.Hits == Targets.Ground || gun.Debuff == Debuff.Suppress)) return PayloadCue.Spore;
            }
            return gun.Debuff == Debuff.Expose ? PayloadCue.Marker : PayloadCue.Standard;
        }

        public static ProjectileLook For(Spec emitter, Gun gun, int slot, float opening = 0)
        {
            ShotKind kind = gun?.Kind ?? ShotKind.Bolt;
            int tier = Mathf.Clamp(emitter?.Tier ?? 1, 1, 4);
            int faction = Mathf.Clamp(emitter?.Faction ?? 0, 0, 3);
            Role? role = emitter?.Role;
            bool fixedSite = emitter?.Building == true;
            bool strategic = kind is ShotKind.Nuke or ShotKind.AntiNuke or ShotKind.Tactical;
            // Linked mounts split their damage across all rounds in the volley.
            float load = (gun?.Damage ?? 0) / (gun?.Linked == true ? Mathf.Max(1, gun.Barrels) : 1);
            float scale = strategic ? 1.6f : Mathf.Clamp(.66f + .034f * Mathf.Sqrt(Mathf.Max(0, load)), .72f, 1.32f);
            if (!strategic && emitter != null && !fixedSite) scale *= Catalog.MobileScale;

            Color trim = faction switch
            {
                1 => new Color(.95f, .55f, .35f),
                2 => new Color(.66f, .81f, .98f),
                3 => new Color(.96f, .68f, .33f),
                _ => new Color(.83f, .85f, .81f)
            };
            Color heat = kind switch
            {
                ShotKind.Bolt => new Color(.78f, .87f, .92f),
                ShotKind.Shell => new Color(1, .71f, .4f),
                ShotKind.Torpedo or ShotKind.AntiTorpedo => new Color(.64f, .83f, .88f),
                ShotKind.Bomb => new Color(.47f, .47f, .40f),
                _ => new Color(1, .81f, .59f)
            };
            var impact = ImpactLook.For(emitter, gun);
            Color metal = Color.Lerp(heat, trim, kind == ShotKind.Bomb ? .23f : .42f);
            Color tint = impact.Cue switch
            {
                PayloadCue.Overcharge => Color.Lerp(Fleet.PowerColor(faction), Color.white, .52f),
                PayloadCue.CopperRain => new Color(1, .57f, .25f),
                PayloadCue.MeridianDriver => new Color(.72f, .68f, 1),
                PayloadCue.FoundrySiege or PayloadCue.Broadside => new Color(1, .78f, .46f),
                PayloadCue.Breakwater => new Color(.58f, .91f, 1),
                PayloadCue.EstuarySalvo => new Color(1, .43f, .23f),
                PayloadCue.HiveScreen => new Color(.95f, .75f, .38f),
                PayloadCue.Furnace => new Color(1, .38f, .14f),
                PayloadCue.Caldera or PayloadCue.Scoriac => new Color(1, .71f, .21f),
                PayloadCue.Spore => new Color(.68f, .87f, .55f),
                PayloadCue.Corrosive => new Color(.84f, .93f, .32f),
                PayloadCue.Marker => new Color(.48f, .93f, .96f),
                _ when faction == 1 && kind is ShotKind.Rocket or ShotKind.Tactical => new Color(1, .52f, .23f),
                _ when faction == 2 && kind is ShotKind.Bolt or ShotKind.Rocket or ShotKind.Shell =>
                    new Color(.71f, .73f, 1),
                _ when faction == 3 && kind == ShotKind.Rocket => new Color(.56f, .91f, .68f),
                _ => Color.Lerp(metal, impact.Accent(metal), .35f)
            };

            // Match the casing's section and finish to the firing faction.
            // The opening sets instance size, so matching rounds still share
            // a mesh across units, tiers and fixed installations.
            ProjectileLook Round(FlightShape shape, FlightCap cap, TrailStyle trail, float length,
                float radius, float reach, float width)
            {
                if (impact.Cue == PayloadCue.Marker) cap = Lens;
                if (impact.Cue == PayloadCue.Corrosive) cap = Ampoule;
                var form = new ProjectileForm(shape, cap, faction, radius / length);
                // Keep clearance around the silhouette at launch. Wide bays
                // can carry smaller rounds, so limit enlargement to 20%.
                float fit = opening > 0 ? Mathf.Min(scale * 1.2f, .86f * opening / radius) : scale;
                return new ProjectileLook(form, trail, fit, length * fit, radius * fit,
                    reach, width, tint, impact);
            }

            // Dimensions are the length and half-width before per-round scaling.
            // Leave room inside each outlet, including linked shots from one bank.
            switch (impact.Cue)
            {
                case PayloadCue.Overcharge: return Round(Capacitor, Spike, Rails, 1.21f, .106f, 2.42f, 1.4f);
                case PayloadCue.CopperRain: return Round(Copper, Ogive, Ember, 2.03f, .334f, 2.72f, 1.7f);
                case PayloadCue.MeridianDriver: return Round(Driver, Chisel, Rails, 3.19f, .276f, 3.76f, 1.46f);
                case PayloadCue.FoundrySiege: return Round(Siege, Piston, Jacket, 1.47f, .237f, 2.04f, 1.54f);
                case PayloadCue.Breakwater: return Round(Ram, Bevel, Rails, 1.21f, .132f, 1.93f, 1.23f);
                case PayloadCue.EstuarySalvo: return Round(Salvo, Visor, HeavyJet, 1.95f, .187f, 1.27f, 1.21f);
                case PayloadCue.HiveScreen: return Round(FlightShape.Screen, Visor, Vee, 1.6f, .173f, 1.22f, .32f);
                case PayloadCue.HeavyTorpedo: return Round(Duct, Dome, Vee, 1.73f, .171f, 1.31f, .278f);
                case PayloadCue.Furnace: return Round(Furnace, Point, Ember, 1.12f, .17f, 1.61f, 1.26f);
                case PayloadCue.Caldera: return Round(Caldera, Crown, Ember, 1.51f, .2f, 1.98f, 1.55f);
                case PayloadCue.Scoriac: return Round(Brood, Crown, PulseJet, 1.1f, .094f, .91f, .99f);
                case PayloadCue.Spore: return gun.Hits == Targets.Ground
                    ? Round(Seed, Dome, Taper, .64f, .121f, .72f, .96f)
                    : Round(Cyst, Crown, Taper, .74f, .103f, .9f, 1.02f);
                case PayloadCue.Broadside: return Round(Barrel, Ogive, Jacket, 1.12f, .145f, 1.88f, 1.29f);
                case PayloadCue.Marker when kind == ShotKind.Rocket && gun.Hits != Targets.Air:
                    return Round(Dart, Lens, VaporJet, .78f, .055f, .65f, .57f);
            }

            // Equivalent ammunition keeps the same mesh whether fired from
            // one barrel, a rack or a fixed site.
            switch (kind)
            {
                case ShotKind.Bolt:
                    return role switch
                    {
                        Role.Heavy when faction == 0 && slot == 0 && gun.Linked =>
                            Round(Breach, Bevel, Jacket, .54f, .082f, 1.08f, 1.01f),
                        Role.Behemoth when faction == 0 && slot > 0 => LightBolt(),
                        _ when faction == 2 => Round(Prism, Chisel, Rails, .67f, .047f, 1.54f, .79f),
                        _ when faction == 3 => Round(Spine, Point, Taper, .56f, .048f, .86f, .82f),
                        Role.AA or Role.Fighter or Role.Gunship => LightBolt(),
                        Role.Heavy when slot > 0 => LightBolt(),
                        Role.Ark or Role.Battlecruiser => Round(Shank, Spike, Rails, .95f, .07f, 1.8f, .96f),
                        Role.Battleship or Role.Cruiser or Role.Destroyer => Round(Shank, Bevel, Jacket, .59f, .056f, 1.05f, .94f),
                        Role.Behemoth or Role.Heavy when tier >= 3 => Round(Core, Bevel, Rails, .78f, .078f, 1.64f, 1.15f),
                        Role.Commander or Role.Heavy => Round(Sleeve, Point, Jacket, .65f, .063f, 1.29f, 1.04f),
                        _ => tier > 1 ? Round(Sleeve, Spike, Rails, .57f, .052f, 1.21f, .92f)
                            : Round(Sleeve, Flat, Taper, .44f, .043f, .97f, .86f)
                    };
                case ShotKind.Shell:
                    if (faction == 1 && gun.Debuff == Debuff.Slow)
                        return Round(Snare, Dome, Ember, .52f, .103f, .74f, 1.06f);
                    if (faction == 2 && role == Role.Artillery)
                        return tier == 2 ? Round(Prism, Bevel, Rails, .87f, .111f, 1.26f, .86f)
                            : Round(Driver, Spike, Rails, 1.12f, .084f, 1.78f, 1.01f);
                    if (faction == 3 && role is not Role.Artillery)
                    {
                        if (gun.Debuff == Debuff.Slow || gun.Debuff == Debuff.Suppress)
                            return Round(Cyst, Crown, Taper, .71f, .096f, 1.1f, .98f);
                        if (gun.Debuff == Debuff.Corrode)
                            return Round(Cyst, Ampoule, Ember, .78f, .108f, 1.25f, 1.17f);
                        return Round(Spine, Point, Ember, .58f, .078f, .95f, 1.03f);
                    }
                    return role switch
                    {
                        Role.Supergun => Round(Drum, Spike, Jacket, 1.01f, .147f, 2.18f, 1.44f),
                        Role.Artillery when tier == 1 => Round(Collar, Dome, Ember, .47f, .1f, .87f, 1.16f),
                        Role.Artillery when tier >= 3 && faction == 1 => Round(Collar, Bevel, Jacket, .74f, .08f, 1.38f, 1.03f),
                        Role.Artillery when tier >= 3 => Round(Drum, Point, Jacket, .92f, .137f, 1.68f, 1.26f),
                        Role.Artillery or Role.Behemoth when gun?.Min > 0 => Round(Collar, Point, Jacket, .76f, .108f, 1.52f, 1.16f),
                        Role.Battleship or Role.Battlecruiser => Round(Barrel, Point, Jacket, .91f, .12f, 1.73f, 1.23f),
                        Role.Destroyer or Role.Frigate => Round(Barrel, Bevel, Ember, .66f, .091f, 1.14f, 1.11f),
                        Role.Walker or Role.Behemoth or Role.Heavy when tier >= 3 => Round(Drum, Dome, Ember, .74f, .128f, 1.5f, 1.36f),
                        _ => tier > 1 || role == Role.Commander ? Round(Case, Point, Jacket, .59f, .082f, 1.06f, 1.08f)
                            : Round(Case, Flat, Ember, .43f, .068f, .78f, 1.03f)
                    };
                case ShotKind.Rocket:
                    if (faction == 2 && role == Role.Radar && gun.Hits != Targets.Air)
                        return Round(Dart, Point, VaporJet, .78f, .055f, .65f, .57f);
                    // Light point defense, tracking pods and area defense are
                    // shared by land batteries, aircraft and naval escorts.
                    if (gun.Hits == Targets.Air)
                    {
                        if (faction == 3)
                            return gun.ProfileRange >= 45 || role == Role.Fighter && tier >= 3
                                ? Round(Quill, Spike, Jet, 1.22f, .075f, 1, .88f)
                                : Round(Quill, Point, PulseJet, .86f, .059f, .7f, .67f);
                        if (faction == 2 && role != Role.Fighter)
                            return gun.ProfileRange >= 50
                                ? Round(LongMotor, Lens, VaporJet, 1.32f, .078f, 1.31f, .77f)
                                : Round(Guard, Lens, VaporJet, .89f, .058f, .91f, .64f);
                        if (faction == 1 && gun.Debuff == Debuff.Slow)
                            return Round(Rack, Lens, Jet, .96f, .069f, .83f, .78f);
                        if (role == Role.Fighter && tier >= 3)
                            return Round(Glider, Spike, VaporJet, 1.21f, .054f, 1.12f, .65f);
                        if (role == Role.Fighter && tier == 2)
                            return Round(Slim, Lens, VaporJet, .93f, .051f, .86f, .56f);
                        if (role == Role.Fighter && tier == 1)
                            return Round(Slim, Spike, VaporJet, .83f, .054f, .71f, .57f);
                        if (role == Role.AA && slot == 0)
                            return tier switch
                            {
                                1 => PointDefense(),
                                2 => Tracking(),
                                _ => AreaDefense()
                            };
                        if (gun.ProfileRange >= 50) return AreaDefense();
                        return gun.ProfileRange >= 34 ? Tracking() : PointDefense();
                    }
                    if (faction == 3 && role == Role.Gunship)
                        return Round(Quill, Crown, PulseJet, .81f, .076f, .68f, .66f);
                    return role switch
                    {
                        Role.Artillery => Round(Booster, Bevel, HeavyJet, 1.31f, .106f, 1.09f, 1.25f),
                        Role.Destroyer when gun.Salvo >= 4 => Round(Salvo, Bevel, HeavyJet, 1.41f, .119f, 1.08f, 1.13f),
                        Role.Frigate or Role.Destroyer or Role.Battlecruiser =>
                            Round(Skimmer, Bevel, HeavyJet, 1.18f, .091f, 1.03f, 1.08f),
                        Role.Walker or Role.Gunship or Role.Heavy when tier >= 3 =>
                            Round(Rack, Dome, HeavyJet, 1.2f, .101f, .96f, 1.17f),
                        Role.Commander or Role.Heavy when slot == 0 => Round(Booster, Flat, Jet, 1.08f, .08f, .81f, .94f),
                        Role.Tank when tier == 1 => Round(Dart, Point, PulseJet, .7f, .05f, .61f, .61f),
                        Role.Gunship when slot > 0 => Round(Dart, Bevel, PulseJet, .63f, .048f, .56f, .62f),
                        Role.Gunship or Role.Heavy => Round(Pod, Point, PulseJet, .72f, .061f, .6f, .71f),
                        _ => Round(Rack, Flat, Jet, .81f, .068f, .68f, .76f)
                    };
                case ShotKind.Tactical:
                    if (role == Role.Commander) return Round(Skimmer, Flat, PulseJet, .79f, .069f, .85f, .79f);
                    return tier >= 4 ? Round(Strategic, Dome, HeavyJet, 1.39f, .129f, 1.31f, 1.38f)
                        : Round(Booster, Button, HeavyJet, .87f, .059f, 1.06f, 1.19f);
                case ShotKind.Nuke:
                    if (role == Role.MissileSub) return Round(SubLaunch, Dome, HeavyJet, 1.41f, .135f, 1.16f, 1.32f);
                    return tier == 4 ? Round(Experimental, Bevel, HeavyJet, 2.04f, .194f, 1.71f, 1.68f)
                        : Round(Strategic, Point, HeavyJet, 2.36f, .236f, 1.49f, 1.57f);
                case ShotKind.AntiNuke:
                    return Round(LongMotor, Spike, VaporJet, 1.34f, .092f, 1.21f, .8f);
                case ShotKind.AntiMissile:
                    return Round(Counter, Visor, VaporJet, .88f, .06f, .81f, .63f);
                case ShotKind.Bomb:
                    if (faction == 1 && gun.Debuff == Debuff.Suppress)
                        return Round(Snare, Button, Fall, .72f, .159f, 0, 0);
                    if (faction == 3) return tier switch
                    {
                        1 => Round(Seed, Dome, Fall, .68f, .12f, 0, 0),
                        2 => Round(Cyst, Crown, Fall, .82f, .14f, 0, 0),
                        3 => Round(Brood, Ampoule, Fall, 1.11f, .179f, 0, 0),
                        _ => Round(Strike, Flat, Fall, 1.38f, .201f, 0, 0)
                    };
                    return tier switch
                    {
                        4 => Round(Strike, Flat, Fall, 1.38f, .201f, 0, 0),
                        3 => Round(Strike, Point, Fall, 1.08f, .157f, 0, 0),
                        2 => Round(Drop, Button, Fall, .68f, .143f, 0, 0),
                        _ => Round(Drop, Dome, Fall, .73f, .104f, 0, 0)
                    };
                case ShotKind.AntiTorpedo:
                    return Round(Decoy, Button, Bubbles, .64f, .072f, .58f, .122f);
                case ShotKind.Torpedo:
                    if (faction == 3)
                        return emitter.Layer == Layer.Air
                            ? Round(Swimmer, Crown, Foam, 1.07f, .115f, 1.08f, .18f)
                            : Round(Swimmer, Dome, Bubbles, 1.22f, .126f, .97f, .166f);
                    if (emitter?.Layer == Layer.Air) return Round(Dive, Dome, Foam, 1.09f, .117f, 1.06f, .186f);
                    if (emitter?.Layer == Layer.Sub) return Round(Spindle, Dome, Bubbles, 1.09f, .103f, .98f, .163f);
                    return gun.ProfileRange >= 50 ? Round(Duct, Visor, Vee, 1.28f, .124f, 1.17f, .209f)
                        : Round(Tube, Dome, Wash, .95f, .097f, .92f, .168f);
                default:
                    return LightBolt();
            }

            ProjectileLook LightBolt() => Round(Pin, Point, Taper, .41f, .036f, .82f, .71f);
            ProjectileLook PointDefense() => Round(Guard, Point, PulseJet, .76f, .058f, .68f, .65f);
            ProjectileLook Tracking() => Round(Rack, Visor, Jet, .96f, .069f, .83f, .78f);
            ProjectileLook AreaDefense() => Round(LongMotor, Visor, HeavyJet, 1.21f, .081f, 1.04f, .92f);
        }
    }
}
