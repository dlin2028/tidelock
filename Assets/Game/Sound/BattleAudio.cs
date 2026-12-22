using UnityEngine;

namespace Tide
{
    public sealed partial class Soundscape
    {
        // Use the emitter, as DrawRupture does. The owner's faction can differ
        // after capture, and a commander core isn't the silo's warhead.
        private static readonly string[] Warheads = { "geuWarhead", "brigadeWarhead", "iskurWarhead", "xebyllWarhead" };
        private static readonly string[] Cores = { "geuCore", "brigadeCore", "iskurCore", "xebyllCore" };

        private void DefineBattleSounds()
        {
            foreach (string name in Warheads) Combat(name, .65f, 5f, .8f);
            foreach (string name in Cores) Combat(name, .61f, 4.8f, .6f);

            Combat("copperRain", .62f, 2.95f, .17f);
            Combat("driver", .62f, 2.95f, .17f);
            Combat("foundry", .62f, 2.95f, .17f);
            Combat("breakwater", .57f, 2.5f, .08f);
            Combat("broadside", .6f, 2.43f, .09f);
            Combat("estuary", .57f, 2.5f, .075f);
            Combat("hive", .51f, 2.25f, .1f);
            Combat("deepTube", .56f, 2.35f, .09f);
            Combat("furnace", .58f, 2.48f, .085f);
            Combat("caldera", .62f, 2.95f, .17f);
            Combat("spore", .55f, 1.9f, .085f);
            Combat("spine", .54f, 1.86f, .075f);
            Combat("scoriac", .59f, 2.56f, .09f);
            Combat("acidImpact", .48f, 1.62f, .11f);
            Combat("incendiary", .55f, 2.4f, .19f);
            Combat("cluster", .5f, 1.93f, .12f);
            Combat("penetrator", .57f, 2.45f, .21f);
            Combat("flak", .43f, 1.45f, .07f);
            Combat("airburst", .41f, 1.26f, .1f);
            Combat("seeker", .48f, 1.72f, .08f);
            Combat("pod", .52f, 1.84f, .075f);
            Combat("burstGun", .44f, 1.48f, .07f);
            Combat("torpedoHit", .49f, 1.61f, .12f);
            Combat("jetLoss", .61f, 1.82f, .2f);
            Combat("rotorLoss", .61f, 1.82f, .2f);
            Combat("ditch", .49f, 1.7f, .21f);
            Combat("scrap", .36f, 1.15f, .12f);

            foreach (var clip in Resources.LoadAll<AudioClip>("Loss"))
                field.Add(clip.name, new Cue
                {
                    Variants = new[] { clip }, Gain = .54f, Importance = 2.35f, Interval = .14f
                });
        }

        private static string Discharge(in Flash flash)
        {
            Gun gun = flash.Gun;
            if (gun == null) return flash.Kind;
            Spec unit = flash.Emitter;
            // Follow the same payload classification as the muzzle and trail.
            switch (ProjectileLook.CueFor(unit, gun))
            {
                case PayloadCue.Overcharge: return "overcharge";
                case PayloadCue.CopperRain: return "copperRain";
                case PayloadCue.MeridianDriver: return "driver";
                case PayloadCue.FoundrySiege: return "foundry";
                case PayloadCue.Breakwater: return "breakwater";
                case PayloadCue.Broadside: return "broadside";
                case PayloadCue.EstuarySalvo: return "estuary";
                case PayloadCue.HiveScreen: return "hive";
                case PayloadCue.HeavyTorpedo: return "deepTube";
                case PayloadCue.Furnace: return "furnace";
                case PayloadCue.Caldera: return "caldera";
                case PayloadCue.Scoriac: return "scoriac";
                case PayloadCue.Spore: return "spore";
                case PayloadCue.Corrosive when gun.Kind == ShotKind.Shell: return "spore";
                case PayloadCue.Corrosive when gun.Kind == ShotKind.Rocket:
                    return unit?.Role == Role.Gunship && unit.Tier == 4 ? "scoriac" : "spine";
            }

            bool heavy = Spectacle.Force(gun, unit) >= HeavyDischarge;
            return gun.Kind switch
            {
                ShotKind.Bolt when flash.Kind == "launch" => "overcharge",
                ShotKind.Bolt or ShotKind.Shell when heavy => "colossus",
                ShotKind.Beam or ShotKind.Disruptor when heavy => "lance",
                ShotKind.Bolt when gun.Hits == Targets.Air => "flak",
                ShotKind.Bolt when gun.Salvo >= 3 && gun.Damage < 100 => "burstGun",
                ShotKind.Bolt => gun.Damage * gun.Salvo >= 100 ? "heavybolt" : "bolt",
                ShotKind.Shell => gun.Damage >= 180 || gun.Splash >= 4 ? "siege" : "shell",
                ShotKind.Beam => gun.Damage >= 100 ? "heavybeam" : "beam",
                ShotKind.Rocket when gun.Hits == Targets.Air => "seeker",
                ShotKind.Rocket when heavy || gun.Splash >= 4 || gun.Salvo >= 5 => "cascade",
                ShotKind.Rocket when unit?.Layer == Layer.Air => "pod",
                ShotKind.Rocket => "rocket",
                ShotKind.Torpedo => "torpedo",
                ShotKind.Bomb => "bomb",
                ShotKind.Disruptor => "disruptor",
                ShotKind.Tractor => "tractor",
                ShotKind.Tactical => "tactical",
                ShotKind.Nuke => "strategic",
                ShotKind.AntiMissile => "antimissile",
                ShotKind.AntiTorpedo => "antitorpedo",
                ShotKind.AntiNuke => "antinuke",
                _ => flash.Kind
            };
        }

        private string LossSound(Spec unit)
        {
            if (unit.Role == Role.Commander) return Cores[Mathf.Clamp(unit.Faction, 0, 3)];
            if (unit.Id != null && field.ContainsKey(unit.Id)) return unit.Id;
            return unit.Layer == Layer.Air ? "fall" : "collapse";
        }

        private string ContactSound(in Flash flash)
        {
            Gun gun = flash.Gun;
            if (gun?.Kind is ShotKind.Torpedo or ShotKind.AntiTorpedo && flash.Pos.y < -.65f) return "torpedoHit";
            if (gun?.Kind is ShotKind.Torpedo or ShotKind.AntiTorpedo ||
                flash.Pos.y <= .12f && world.Map.Height(new Vector2(flash.Pos.x, flash.Pos.z)) < -.1f)
                return "splash";
            if (gun?.Hits == Targets.Air || gun?.Kind == ShotKind.AntiMissile) return "airburst";
            switch (ProjectileLook.CueFor(flash.Emitter, gun))
            {
                case PayloadCue.MeridianDriver: return "penetrator";
                case PayloadCue.EstuarySalvo: return "cluster";
                case PayloadCue.Furnace:
                case PayloadCue.Caldera: return "incendiary";
                case PayloadCue.Corrosive:
                case PayloadCue.Scoriac:
                case PayloadCue.Spore: return "acidImpact";
            }
            if (gun?.Kind is ShotKind.Beam or ShotKind.Tractor or ShotKind.Disruptor) return "scorch";
            if (ExplosiveHit(flash)) return "blast";
            if (flash.Kind == "blast" && Spectacle.Force(gun, flash.Emitter) >= HeavyDischarge) return "eruption";
            if (gun == null && flash.Radius >= 9) return "detonation";
            return flash.Kind;
        }
    }
}
