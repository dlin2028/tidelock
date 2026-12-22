using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class SoundBank
    {
        public static void Run()
        {
            using var bank = new Soundscape();
            bank.CheckCombatSounds();
            foreach (Soundscape.Family family in Enum.GetValues(typeof(Soundscape.Family)))
            {
                string prefix = "UnitSystems/" + family.ToString().ToLowerInvariant();
                CheckClip(prefix + "Select");
                CheckClip(prefix + "Order");
                CheckClip(prefix + "Drive", loop: true);
            }
            foreach (string laser in new[] { "beam", "meridian" })
            {
                CheckClip("Field/" + laser + "Start");
                CheckClip("Field/" + laser + "End");
                CheckClip("Field/" + laser + "Loop", loop: true);
            }
            CheckClip("Field/siloSiren", loop: true);
            CheckClip("Score/EstuaryWatch", loop: true);
            CheckClip("StrategicLaunch");
            CheckClip("StrategicIntercept");
        }

        static void CheckClip(string path, bool loop = false)
        {
            var clip = Resources.Load<AudioClip>(path);
            bool valid = clip && clip.samples > 0;
            if (valid && loop)
            {
                var first = new float[clip.channels];
                var last = new float[clip.channels];
                valid = clip.GetData(first, 0) && clip.GetData(last, clip.samples - 1) &&
                    first.Zip(last, (a, b) => Mathf.Abs(a - b)).All(delta => delta < .1f);
            }
            Test.Check("10.05", valid, path);
        }
    }

    public sealed partial class Soundscape
    {
        internal void CheckCombatSounds()
        {
            // Batch mode skips audio sources. Load the same resources as the player.
            DefineCues();
            foreach (var pair in orders.Concat(field))
            {
                var cue = pair.Value;
                var takes = Enumerable.Range(0, cue.Variants.Length).Select(_ => cue.Take(shuffle)).ToArray();
                Test.Check("10.05", takes.All(c => c && c.samples > 0) &&
                    takes.Distinct().Count() == takes.Length && (takes.Length == 1 || cue.Take(shuffle) != takes.Last()),
                    $"{pair.Key} plays {takes.Length} distinct clips before repeating");
            }
            string Launch(ShotKind kind) => FieldSound(new Flash {
                Kind = "launch", Gun = new Gun { Kind = kind, Damage = 6000 }
            });
            Test.Check("17.01", Launch(ShotKind.Tactical) == "tactical" && Launch(ShotKind.Rocket) == "cascade",
                "A single tactical missile and a heavy rocket salvo have distinct launches");
            var rack = new Gun { Kind = ShotKind.Rocket, Damage = 145, Splash = 4.6f, Salvo = 8, SalvoDelay = .1f };
            Test.Check("17.01", FieldSound(new Flash { Kind = "fire", Gun = rack }) == "cascade" &&
                field["cascade"].Interval < rack.SalvoDelay && field["cascade"].Variants.All(c => c.length > 1.5f),
                "Each Rattleback discharge can start its own sustained rocket motor");
            string Hit(ShotKind kind) => FieldSound(new Flash {
                Kind = "hit", Gun = new Gun { Kind = kind }, Pos = Vector3.up
            });
            Test.Check("17.01", Hit(ShotKind.Rocket) == "blast" && Hit(ShotKind.Tactical) == "blast" &&
                Hit(ShotKind.Bolt) == "hit", "Direct missile hits explode while bolt hits retain the armor strike");
            Test.Check("10.05", AttackPower(.5f, 0) == .25f && AttackPower(.5f, .1) > 0 &&
                AttackPower(.5f, 2) == 0 && AttackPower(.5f, -2) == 0,
                "A distant blast arriving seconds later leaves headroom for the launch");
            Test.Check("10.05", BattleTrim(.3f, .5f) == 1 && BattleTrim(1, 2.55f) > BattleTrim(1, .5f) &&
                BattleTrim(1, 2.55f) < 1, "Heavy weapons stand out in a barrage without boosting isolated shots");
            CheckRosterSounds();
        }

        private void CheckRosterSounds()
        {
            var specs = new Dictionary<string, Spec>();
            Catalog.Fill(specs, new List<string>());
            var map = new CustomMap { Size = 256, Resolution = 21, Heights = new float[441],
                Starts = new[] { new Vector2(30,30), new Vector2(220,220) },
                Deposits = Array.Empty<Deposit>(), Rocks = Array.Empty<Vector2>(),
                Trees = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>() };
            var terrain = new Field(new Setup { Map = MapKind.Custom, Custom = JsonUtility.ToJson(map) });
            var unique = new HashSet<string>();
            foreach (Spec unit in specs.Values.Where(d => !d.Debris))
            {
                var actor = new Unit { Def = unit, Pos = new Vector2(100,100) };
                var wreck = new Ruin(actor, 0, terrain, false);
                bool commander = unit.Role == Role.Commander;
                string loss = FieldSound(commander
                    ? new Flash { Kind = "nuke", Emitter = unit }
                    : new Flash { Kind = "blast", Ruin = wreck });
                Test.Check("10.05", field.ContainsKey(loss) && unique.Add(loss) &&
                    loss == (commander ? Cores[unit.Faction] : unit.Id), $"{unit.Id} destruction uses {loss}");
                if (unit.Layer == Layer.Air)
                    Test.Check("10.05", FieldSound(new Flash { Kind = "crash", Ruin = wreck }) ==
                        (unit.FixedWing ? "jetLoss" : "rotorLoss"), $"{unit.Id} engine loss before contact");
                foreach (Gun gun in unit.Guns.Where(g => !g.Sweeping))
                {
                    string cue = FieldSound(new Flash { Kind = "fire", Emitter = unit, Gun = gun });
                    Test.Check("10.05", field.ContainsKey(cue), $"{unit.Id} fires {gun.Kind} with {cue}");
                }
            }
            for (int i = 0; i < 4; i++)
            {
                string warhead = FieldSound(new Flash { Kind = "nuke", Owner = (i + 1) % 4,
                    Emitter = specs[i + ".silo3"] });
                Test.Check("17.01", unique.Add(warhead) && warhead == Warheads[i] &&
                    field[warhead].Variants.Length == 3 && field[Cores[i]].Variants.Length == 3,
                    $"Faction {i} warhead and core use independent takes even when captured");
            }
            string Weapon(string id, int slot = 0, string kind = "fire") => FieldSound(new Flash {
                Emitter = specs[id], Gun = specs[id].Guns[slot], Kind = kind, Pos = Vector3.up });
            Test.Check("17.01", Weapon("0.supergun4") == "copperRain" && Weapon("2.supergun4") == "driver" &&
                Weapon("2.supergun4", kind: "blast") == "penetrator", "Superguns follow their payloads");
            Test.Check("17.01", Weapon("1.walker4") == "estuary" && Weapon("1.walker4", 2) == "deepTube" &&
                Weapon("1.gunship3", 1) == "pod" && Weapon("0.aa2") == "seeker", "Rack, pod and torpedo mounts");
            Test.Check("17.01", Weapon("3.gunship4") == "scoriac" && Weapon("3.arty1") == "spore" &&
                Weapon("3.arty1", kind: "blast") == "acidImpact" && Weapon("3.walker4") == "caldera",
                "Xebyll launches, corrosive hits and incendiary shells");
        }
    }
}
