using UnityEngine;
using static Tide.ImpactStyle;

namespace Tide
{
    internal enum ImpactStyle
    {
        Sparks, Ricochet, Dust, Flak, Eruption, Cluster, Geyser, Spray, Aerosol,
        ShortCircuit, EnergyFizz, Lightning, Condensation, Charge, Singularity, Mushroom
    }

    // The mount supplies the impulse and fragment density. The contact surface
    // decides whether that impulse throws sparks, loose soil or spray.
    internal readonly struct ImpactLook
    {
        public readonly PayloadCue Cue;
        public readonly ImpactStyle Style;
        public readonly int Lobes;
        public readonly float Rise, Spin;

        ImpactLook(PayloadCue cue, ImpactStyle style, int lobes, float rise, float spin)
        {
            Cue = cue;
            Style = style;
            Lobes = lobes;
            Rise = rise;
            Spin = spin;
        }

        public Color Accent(Color metal)
        {
            Color color = Style switch
            {
                Sparks => new Color(1, .81f, .55f),
                Ricochet => new Color(.89f, .91f, .91f),
                Dust => new Color(.84f, .65f, .47f),
                Flak => new Color(1, .79f, .49f),
                Eruption => new Color(1, .63f, .34f),
                Cluster => new Color(.96f, .71f, .47f),
                Geyser or Spray => new Color(.69f, .81f, .83f),
                Aerosol => new Color(.67f, .73f, .48f),
                ShortCircuit => new Color(.81f, .87f, .96f),
                EnergyFizz => new Color(.71f, .93f, .87f),
                Lightning => new Color(.66f, .79f, .96f),
                Condensation => new Color(.81f, .87f, .94f),
                Charge => new Color(1, .83f, .59f),
                Singularity => new Color(.75f, .75f, .89f),
                _ => new Color(1, .84f, .64f)
            };
            return Color.Lerp(metal, color, .57f);
        }

        public static ImpactLook For(Spec emitter, Gun gun)
        {
            ShotKind kind = gun?.Kind ?? ShotKind.Bolt;
            bool air = gun?.Hits == Targets.Air;
            bool rapid = gun?.Salvo > 1 || gun?.Reload < .55f;
            float damage = gun?.Damage ?? 0;
            if (gun?.Linked == true) damage /= Mathf.Max(1, gun.Barrels);
            int fragments = damage >= 360 ? 8 : damage >= 100 ? 6 : damage >= 36 ? 5 : 4;

            var cue = ProjectileLook.CueFor(emitter, gun);
            ImpactLook Profile(ImpactStyle style, int count, float rise, float spin = 0) =>
                new ImpactLook(cue, style, count, rise, spin);

            switch (cue)
            {
                case PayloadCue.Overcharge: return Profile(Sparks, 8, .82f);
                case PayloadCue.MeridianDriver: return Profile(Dust, 10, 1.66f);
                case PayloadCue.CopperRain: return Profile(Dust, 7, 1.09f);
                case PayloadCue.FoundrySiege: return Profile(Dust, 8, 1.25f);
                case PayloadCue.Furnace: return Profile(Dust, 5, .65f);
                case PayloadCue.Caldera: return Profile(Dust, 8, 1.08f);
                case PayloadCue.Breakwater: return Profile(Ricochet, 6, .62f);
                case PayloadCue.EstuarySalvo: return Profile(Cluster, 5, .87f);
                case PayloadCue.Scoriac: return Profile(Cluster, 4, .57f);
                case PayloadCue.HiveScreen: return Profile(Geyser, 6, .81f);
                case PayloadCue.HeavyTorpedo: return Profile(Geyser, 8, 1.47f);
                case PayloadCue.Corrosive: return Profile(Aerosol, fragments, .56f);
                case PayloadCue.Spore: return Profile(Aerosol, fragments, .88f);
                case PayloadCue.Marker when gun.Splash <= 0: return Profile(Sparks, 2, .43f);
            }

            // Match the payload and trajectory, including mounts shared across hulls.
            switch (kind)
            {
                case ShotKind.Nuke:
                    if (emitter?.Role == Role.MissileSub) return Profile(Mushroom, 7, .79f, 1);
                    return emitter?.Tier == 4 ? Profile(Mushroom, 13, 1.29f, 1) : Profile(Mushroom, 10, 1, 1);
                case ShotKind.AntiNuke: return Profile(Flak, 8, 1.23f);
                case ShotKind.AntiMissile: return Profile(Flak, 4, .65f);
                case ShotKind.AntiTorpedo: return Profile(Spray, 4, .56f);
                case ShotKind.Torpedo:
                    return gun.Splash > 0 ? Profile(Geyser, fragments, 1.2f) : Profile(Spray, fragments, .78f);
                case ShotKind.Disruptor:
                    bool chains = gun.Splash > 0 && emitter?.Tier >= 3;
                    return chains ? Profile(Lightning, fragments, 1.2f) : Profile(ShortCircuit, fragments, .83f);
                case ShotKind.Tractor: return Profile(Singularity, 3, .63f);
                case ShotKind.Beam:
                    if (gun.Sweeping) return Profile(Condensation, 5, 1.14f);
                    if (damage >= 100) return Profile(Charge, fragments, 1.05f);
                    return Profile(EnergyFizz, air ? 3 : fragments, air ? .56f : .79f);
                case ShotKind.Tactical: return Profile(Eruption, fragments + 1, 1.4f);
            }

            if (kind == ShotKind.Bolt && gun?.Splash > 0 && emitter?.Faction == 0)
                return air ? Profile(Flak, fragments, .55f) : Profile(Dust, fragments, .49f);
            if (air)
            {
                if (kind == ShotKind.Bolt)
                    return Profile(Ricochet, rapid ? 3 : fragments, .55f);
                return Profile(Flak, fragments, .9f);
            }
            return kind switch
            {
                ShotKind.Bomb => Profile(Eruption, fragments + 1, 1.35f),
                ShotKind.Shell or ShotKind.Rocket when gun.HighArc => Profile(Dust, fragments + 1, 1.29f),
                ShotKind.Rocket => Profile(Cluster, fragments, rapid ? .67f : .97f),
                ShotKind.Shell => Profile(Dust, fragments, damage > 180 ? 1.12f : .84f),
                _ when rapid => Profile(Ricochet, fragments - 1, .49f),
                _ => Profile(Sparks, fragments, damage > 120 ? 1.06f : .69f)
            };
        }
    }
}
