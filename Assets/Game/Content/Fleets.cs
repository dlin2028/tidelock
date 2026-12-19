namespace Tide
{
    public static partial class Catalog
    {
        private static void SizeFleets(System.Collections.Generic.IEnumerable<Spec> roster)
        {
            foreach (Spec ship in roster)
            {
                if (ship.Building || ship.Role is not (Role.Frigate or Role.Destroyer or Role.Cruiser
                    or Role.Battlecruiser or Role.Battleship or Role.Submarine or Role.MissileSub
                    or Role.Sonar or Role.Carrier)) continue;
                if (ship.MadeAt != Branch.Naval && ship.Role != Role.Carrier) continue;
                ship.HullLength = 2.6f * (ship.Tier switch { 1 => 1, 2 => 3, 3 => 10, _ => 13 });
                ship.Radius = ship.HullLength * .25f;
            }
        }

        private sealed partial class Roster
        {
            private void Fleets()
            {
                float cruise = F(1f, 1.06f, 1.03f, .97f);
                float hull = F(1.14f, .86f, .98f, 1.23f);
                Spec frigate = Ship("frigate1", F("Crossing Guard", "Wakehook", "Rill Knife", "Siltfin"),
                    Role.Frigate, 1, 2.2f, 720 * hull, 5.6f * cruise, 145, 870, 175,
                    "Light patrol vessel for coastal raids and the first contested sea lanes.",
                    Arm(F(ShotKind.Shell, ShotKind.Rocket, ShotKind.Beam, ShotKind.Shell), Surface,
                        F(45, 42, 49, 43), F(71, 55, 64, 89), 2.2f, 66, splash: F(1.4f, .8f, 0f, 1.8f), turn: 85),
                    Arm(ShotKind.Rocket, Targets.Air, 24, 25, 1.35f, 82, turn: 120));
                frigate.Radar = 34;
                frigate.Sonar = 20;

                Spec sub = Ship("submarine1", F("Sounder", "Drowse", "Blind Angle", "Gutter Eel"),
                    Role.Submarine, 1, 1.8f, 385 * hull, 4.9f * (faction == 3 ? 1.05f : cruise), 112, 940, 140,
                    "Submerged anti-ship attacker. Detect it with sonar and counter with torpedoes.",
                    Arm(ShotKind.Torpedo, Water, 36, 118, 2.7f, 27, turn: 115));
                sub.Layer = Layer.Sub; sub.CanDive = true;
                sub.Sonar = 40;
                sub.Stealth = faction == 1;

                Spec hunter = Ship("submarine2", F("Lockjaw", "Keening Knife", "Ghost Foil", "Glass Eel"),
                    Role.Submarine, 2, 2.6f, 1190 * hull, 5.2f * cruise, 276, 2590, 304,
                    "Fast hunter-killer submarine with an extended sonar screen.",
                    Arm(ShotKind.Torpedo, Water, F(49, 49, 56, 45), F(156, 132, 145, 202), 3.05f, 33,
                        splash: 1.2f, turn: 145, salvo: 2));
                hunter.Layer = Layer.Sub; hunter.CanDive = true;
                hunter.Sonar = F(58, 69, 66, 56);
                hunter.Stealth = faction == 1;

                Spec destroyer = Ship("destroyer2", F("Stonewake", "Cutwater", "Shelf Walker", "Black Spume"),
                    Role.Destroyer, 2, 3.2f, 1780 * hull, 5 * cruise, 338, 2690, 378,
                    F("A hard-hitting escort that brings naval fire inland.",
                        "A shallow-draft raider that can take the amphibious route.",
                        "A precisely aimed rail battery supports both landings and sea fights.",
                        "Heavily protected bombardment ship with wide blast damage."),
                    Arm(F(ShotKind.Shell, ShotKind.Rocket, ShotKind.Beam, ShotKind.Shell), Surface,
                        F(64, 58, 70, 60), F(151, 115, 191, 193), F(2.8f, 2.7f, 2.4f, 3.3f), 74,
                        splash: F(2.4f, 1.7f, 0f, 3.2f), turn: 85, salvo: F(2, 2, 1, 2)),
                    Arm(ShotKind.Torpedo, Water, 39, 99, 1.9f, 29, turn: 120));
                destroyer.Sonar = 49;
                if (faction == 1)
                {
                    destroyer.Layer = Layer.Amphibious;
                    destroyer.CanDive = true;
                    destroyer.Sonar = 58;
                }

                Spec cruiser = Ship("cruiser2", F("Channel Bastion", "Flickerwake", "Sextant", "Coilback"),
                    Role.Cruiser, 2, 3.3f, 1380 * hull, 5.2f * cruise, 294, 2510, 352,
                    "Anti-air and interception escort. Screen heavier ships against air and missile attack.",
                    Arm(ShotKind.Rocket, Targets.Air, F(58, 54, 62, 49), 62, 1.9f, 106, splash: 1.9f, turn: 185, salvo: 3),
                    Arm(ShotKind.AntiMissile, Targets.None, 24, 1, .95f, 132),
                    Arm(ShotKind.AntiTorpedo, Targets.None, 18, 1, 1.3f, 87),
                    Arm(ShotKind.Bolt, Surface, 33, 56, 1.8f, 72));
                cruiser.Radar = 59;
                cruiser.Sonar = 43;

                Spec battle = Ship("battleship3", F("Hinterland", "Quiet Thunder", "Prize Angle", "Black Caldera"),
                    Role.Battleship, 3, 5.25f, 5300 * hull, 3.8f * cruise, 1030, 9400, 1090,
                    "A heavy offshore gun platform. Screen it against submarines and aircraft.",
                    Arm(ShotKind.Shell, Surface, F(110, 99, 118, 97), F(350, 262, 407, 485), F(5.5f, 5.1f, 5.3f, 6.3f), 65,
                        min: 14, splash: F(5.9f, 4.5f, 4.1f, 6.9f), spread: F(1.5f, 2.1f, .65f, 1.8f),
                        salvo: F(3, 3, 2, 2), friendlyFire: true),
                    Arm(ShotKind.Bolt, Surface, 35, 88, 1.25f, 78),
                    Arm(ShotKind.Rocket, Targets.Air, 34, 48, 1.85f, 105, turn: 142, salvo: 2));
                battle.Radar = 79;
                battle.Regen = F(0, 0, 0, 19);

                Spec outrider = Ship("battlecruiser3", F("Forty Fathoms", "Break Pulse", "Pale Current", "Smeltstorm"),
                    Role.Battlecruiser, 3, 4.2f, 3200 * hull, 5.4f * cruise, 775, 6950, 915,
                    "Fast heavy ship for fighting at the edge of the fleet and pursuing damaged vessels.",
                    Arm(F(ShotKind.Bolt, ShotKind.Rocket, ShotKind.Beam, ShotKind.Shell), Surface,
                        F(65, 61, 70, 62), F(179, 131, 187, 252), F(2.3f, 2.5f, 2.2f, 2.8f), 90,
                        splash: F(1.7f, 1.4f, 0f, 3.2f), turn: 104, salvo: F(2, 3, 2, 1)),
                    Arm(ShotKind.Torpedo, Water, 40, 191, 2.6f, 29, turn: 125),
                    Arm(ShotKind.Rocket, Targets.Air, 44, 75, 2.4f, 106, turn: 154, salvo: 2));
                outrider.Sonar = 48;
                outrider.Regen = F(0, 0, 0, 13);

                Spec carrier = Ship("carrier3", F("Landing Light", "Silent Tender", "Long Beam", "Soot Brood"),
                    Role.Carrier, 3, 5.4f, 4400 * hull, 3.95f * cruise, 985, 8900, 1010,
                    "Mobile air factory and refueling base. Maintains light air defenses.",
                    Arm(ShotKind.Rocket, Targets.Air, 43, 57, 2.2f, 99, turn: 145, salvo: 3));
                carrier.Factory = Branch.Air;
                carrier.Power = 28;
                carrier.Support = true;
                carrier.Staging = F(8, 7, 9, 7);
                carrier.Radar = 65;
                carrier.Sonar = 28;

                Spec missileSub = Ship("missilesub3", F("Unseen Signal", "Black Telegram", "Low Meridian", "Ash Borough"),
                    Role.MissileSub, 3, 4.35f, 2850 * hull, 4.45f * cruise, 1310, 11800, 1385,
                    "A strategic missile sub. Build ammunition and choose the launch target manually.",
                    Strategic(3050, 20, 15),
                    Arm(ShotKind.Torpedo, Water, 34, 129, 2.8f, 29, turn: 110));
                missileSub.Layer = Layer.Sub; missileSub.CanDive = true;
                missileSub.Sonar = 55;
                missileSub.AmmoMax = 2;
                missileSub.Stealth = faction == 1;

                Spec sonar = Ship("mobilesonar2", F("Listening Post", "Echo Knot", "Hydroline", "Tide Ear"),
                    Role.Sonar, 2, 1.85f, 565 * hull, 4.8f * cruise, 127, 1310, 174,
                    "A mobile sonar screen for spotting submarines before they reach the fleet.");
                sonar.Sonar = F(85, 112, 94, 82);
                sonar.Drain = 18;

                Spec tidal = Structure("tidal2", F("Deep Dynamo", "Undertow Cell", "Current Coil", "Brine Heart"),
                    Role.EnergyStorage, 2, 2, 840, 465, 2350, 490,
                    "A submerged power plant and energy reserve for offshore bases. Defend it against torpedoes.", Layer.Sub);
                tidal.EnergyIn = F(202, 193, 212, 197);
                tidal.EnergyStore = 1800;

                Airframe("navalbomber2", F("Harbor Gull", "Black Skimmer", "Crest Diver", "Brine Moth"),
                    Role.Bomber, 2, 1.9f, 410, 13, 184, 2070, 220, 217, 13,
                    "Coastal strike bomber. Drops paired charges on surface ships and floating yards.",
                    Arm(ShotKind.Bomb, Targets.Sea, 28, 152, 5.8f, 31, splash: 3, spread: .7f,
                        salvo: 2, arc: 160, friendlyFire: true));
            }

            private Spec Ship(string id, string name, Role role, int tier, float radius, float hp, float speed,
                float mass, float energy, float work, string description, params Gun[] guns)
            {
                Spec d = Mobile(id, name, role, tier, tier == 4 ? Branch.None : Branch.Naval, Layer.Naval,
                    radius, hp, speed, mass, energy, work, description, guns);
                d.Accel = speed * (role == Role.Battlecruiser && faction == 0 ? .62f : .58f);
                d.Turn = role switch
                {
                    Role.Frigate => F(68, 73, 70, 67),
                    Role.Submarine when tier == 1 => F(60, 64, 62, 65),
                    Role.Submarine => F(64, 69, 66, 63),
                    Role.Battlecruiser => F(72, 74, 69, 75),
                    Role.Battleship or Role.Carrier => F(51, 55, 53, 50),
                    _ => F(55, 59, 57, 54)
                };
                d.Vision = tier >= 3 ? 55 : 41;
                return d;
            }

            private static Gun Strategic(float damage, float splash, float reload)
            {
                return Arm(ShotKind.Nuke, Surface, 11456, damage, reload, 142,
                    min: 12, splash: splash, turn: 60, friendlyFire: true);
            }
        }
    }
}
