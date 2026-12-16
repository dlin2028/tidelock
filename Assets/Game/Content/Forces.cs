namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void LandForces()
            {
                Spec scout = Mobile("scout1", F("Waymark", "Latch", "Pinlight", "Hushling"), Role.Scout, 1, Branch.Land,
                    F(Layer.Land, Layer.Amphibious, Layer.Hover, Layer.Land),
                    .85f, F(85, 72, 68, 105), F(8.4f, 9.5f, 8.9f, 7.9f), 22, 85, 30,
                    "Fast terrain scout with wide vision. Fragile under fire.");
                scout.Vision = F(51, 57, 52, 49);
                scout.Radar = F(0, 28, 0, 0);

                Gun tankGun = F(
                    Arm(ShotKind.Bolt, Surface, 29, 28, 1.05f, 58),
                    Arm(ShotKind.Rocket, Surface, 27, 17, 1.18f, 50, turn: 110, salvo: 2),
                    Arm(ShotKind.Beam, Surface, 32, 21, .96f, 96),
                    Arm(ShotKind.Shell, Surface, 26, 40, 1.4f, 51, splash: 1.25f));
                Spec tank = Mobile("tank1", F("Hearth", "Needleback", "Vane", "Cindermaw"), Role.Tank, 1, Branch.Land,
                    Layer.Land, 1.3f, F(230, 183, 175, 278), F(5f, 6.1f, 5.4f, 4.5f),
                    F(55, 53, 55, 63), F(255, 235, 295, 265), 65,
                    F("Durable mainline tank with a reliable turret.",
                        "Quick raider with twin tracking rockets.",
                        "A long-range beam tank that is strongest when it keeps its distance.",
                        "Slow armored bruiser with a small splash weapon and regenerative plating."), tankGun);
                tank.Regen = F(0f, 0f, 0f, .9f);

                Mobile("arty1", F("Barrow", "Shrapnel Kite", "Quadrant", "Ashbell"), Role.Artillery, 1, Branch.Land,
                    Layer.Land, 1.3f, F(130, 105, 105, 155), F(4.3f, 4.9f, 4.5f, 4f), 68, 340, 76,
                    "Light indirect fire for breaking walls and turrets from behind the main line.",
                    Arm(ShotKind.Shell, Surface, F(49, 47, 54, 44), F(62, 53, 57, 78), F(3.2f, 2.8f, 3.15f, 3.5f),
                        44, min: 10, splash: F(2.6f, 2.4f, 1.9f, 3.3f), spread: F(2.4f, 2.9f, 1.2f, 2.2f)));

                Mobile("aa1", F("Clearspan", "Wispnet", "Reflex", "Sporewind"), Role.AA, 1, Branch.Land,
                    Layer.Land, 1.2f, 176, F(5.2f, 6.1f, 5.4f, 4.6f), 49, 245, 65,
                    "Fast mobile anti-air escort. Cannot attack ground targets.",
                    Arm(F(ShotKind.Bolt, ShotKind.Rocket, ShotKind.Beam, ShotKind.Rocket), Targets.Air, 26,
                        F(17, 24, 18, 27), F(.52f, .7f, .54f, .84f), 82, turn: 125));

                Spec raider = Mobile("tank2", F("Marshline", "Skimblade", "Foil", "Fenjaw"), Role.Tank, 2, Branch.Land,
                    F(Layer.Amphibious, Layer.Amphibious, Layer.Hover, Layer.Amphibious), 1.65f,
                    F(540, 380, 410, 625), F(5.4f, 6.9f, 7.3f, 4.7f), 147, 1060, 168,
                    "Fast water-crossing raider for vulnerable coastal industry and flanking attacks.",
                    Arm(F(ShotKind.Bolt, ShotKind.Rocket, ShotKind.Beam, ShotKind.Shell), Surface,
                        F(30, 29, 36, 28), F(70, 57, 51, 88), 1.42f, 78, splash: F(0f, 0f, 0f, 1.7f), turn: 90));
                raider.Sonar = F(12, 21, 0, 16);
                raider.Regen = F(0, 0, 0, 3);
                raider.Stealth = faction == 1;

                Spec heavy = Mobile("heavy2", F("Lockplate", "Ghost Ram", "Truss Lancer", "Mire Ox"),
                    Role.Heavy, 2, Branch.Land, Layer.Land, 2, F(885, 690, 705, 1010),
                    F(4.2f, 5.3f, 4.7f, 3.8f), 205, 1450, 217,
                    "Heavy line breaker with concentrated direct fire.",
                    Arm(F(ShotKind.Bolt, ShotKind.Rocket, ShotKind.Beam, ShotKind.Shell), Surface,
                        F(36, 33, 41, 34), F(58, 55, 125, 84), F(1.6f, 1.55f, 1.9f, 2.03f), 75,
                        splash: F(0f, .8f, 0f, 1.5f), turn: 95, salvo: F(2, 2, 1, 2)));
                heavy.Regen = F(0f, 0f, 0f, 4.4f);

                Spec elite = Mobile("heavy3", F("Stone Regiment", "Raker", "Clockwork", "Red Caldera"),
                    Role.Heavy, 3, Branch.Land, Layer.Land, 2.65f, F(2430, 1660, 1760, 2790),
                    F(4.5f, 5.9f, 5.2f, 3.9f), 610, 4400, 640,
                    F("Assault tank with independent main and anti-air turrets.",
                        "High-speed strike chassis with concealed movement and staggered rocket salvos.",
                        "Precision long gun with a secondary anti-air mount.",
                        "Armored plasma engine that recovers during a drawn-out fight."),
                    Arm(F(ShotKind.Bolt, ShotKind.Rocket, ShotKind.Beam, ShotKind.Shell), Surface,
                        F(44, 39, 50, 39), F(116, 74, 156, 196), F(1.75f, 1.85f, 1.6f, 2.3f), 94,
                        splash: F(1.2f, 1.4f, 0f, 2.6f), turn: 100, salvo: F(2, 3, 1, 1)),
                    Arm(ShotKind.Rocket, Targets.Air, 25, 35, 1.25f, 95, turn: 145, salvo: 2));
                elite.Stealth = faction == 1;
                elite.Regen = F(0f, 0f, 0f, 15f);

                Mobile("arty2", F("Rail Cart", "Dogleg", "Rule of Three", "Cloud Kiln"), Role.Artillery, 2,
                    Branch.Land, Layer.Land, 1.7f, 330, 4.4f, 162, 1190, 195,
                    "Medium-range field artillery. Use radar or scouts to direct its fire.",
                    Arm(F(ShotKind.Shell, ShotKind.Rocket, ShotKind.Shell, ShotKind.Shell), Surface,
                        F(68, 62, 73, 66), F(144, 70, 122, 175), F(4.5f, 4.8f, 4.25f, 5.1f),
                        47, min: 14, splash: F(4.2f, 2.8f, 3.4f, 5.7f), turn: 50,
                        spread: F(2.6f, 1.8f, .8f, 2.3f), salvo: F(1, 2, 1, 1), stationary: true, friendlyFire: true));

                Mobile("aa2", F("Airgap", "Stitch", "Glint", "Thistlepod"), Role.AA, 2, Branch.Land,
                    Layer.Land, 1.6f, 390, 4.9f, 126, 980, 156, "Mobile burst anti-air for formations in open ground.",
                    Arm(ShotKind.Rocket, Targets.Air, F(40, 38, 44, 38), 37, 1.8f, 90,
                        splash: 1.3f, turn: 160, salvo: 3));
                Mobile("aa3", F("Skyblock", "Tripwire", "Divergence", "Coal Wasp"), Role.AA, 3, Branch.Land,
                    Layer.Land, 2.25f, 910, 4.7f, 425, 3000, 422, "Heavy mobile anti-air with paired tracking batteries.",
                    Arm(ShotKind.Rocket, Targets.Air, F(56, 54, 61, 50), 61, 2.3f, 100, splash: 2.8f, turn: 180, salvo: 4),
                    Arm(ShotKind.Beam, Targets.Air, 30, 39, .65f, 110));

                Spec shield = Mobile("mobileshield2", F("Pavise", "Silkdome", "Facet", "Lantern Carapace"),
                    Role.Shield, 2, Branch.Land, F(Layer.Land, Layer.Amphibious, Layer.Hover, Layer.Land), 1.75f,
                    360, 4.6f, 176, 1720, 218, "Mobile area shield. Keep it near the units it protects and supply steady energy.");
                shield.Shield = F(850, 590, 750, 860);
                shield.Bubble = F(9, 8, 11, 8);
                shield.Recharge = F(48, 67, 57, 53);
                shield.Drain = F(33, 29, 40, 35);

                Spec sensors = Mobile("mobileradar2", F("Farwatch", "Raster", "Beryl Eye", "Crest Ear"),
                    Role.Radar, 2, Branch.Land, Layer.Land, 1.4f, 270, 5.15f, 107, 890, 139,
                    "Mobile radar maps contacts ahead of a moving army.");
                sensors.Radar = F(83, 108, 91, 76);
                sensors.Drain = F(18, 16, 18, 15);
                sensors.Vision = 35;

                Spec jammer = Mobile("mobilejammer2", F("Crosswire", "False Flag", "Scatterplate", "Bleached Eye"),
                    Role.Jammer, 2, Branch.Land, Layer.Land, 1.4f, 250, 5, 123, 950, 160,
                    "Projects misleading contacts around a moving group.");
                jammer.Jamming = F(39, 60, 44, 36);
                jammer.Drain = F(24, 19, 24, 26);
                jammer.Stealth = faction == 1;
            }

            private void AirForces()
            {
                float cruise = F(1f, 1.12f, 1.06f, .9f);
                float hull = F(1.13f, .85f, .92f, 1.19f);
                Spec scout = Airframe("airscout1", F("Kiteglass", "Brisk", "Lensbird", "Ember Kite"),
                    Role.Scout, 1, 1, 55 * hull, 16 * cruise, 36, 440, 56, 125, 14,
                    "Cheap, fast visual reconnaissance. It carries no weapons.");
                scout.Vision = 58;

                Spec scanner = Airframe("airradar2", F("Channel Eye", "Blue Static", "Farpoint", "Brine Seer"),
                    Role.Radar, 2, 1.6f, 225 * hull, 12 * cruise, 157, 2100, 215, 230, 19,
                    "Airborne early-warning radar. Keep fighters nearby.");
                scanner.Radar = F(126, 150, 135, 113);
                scanner.Drain = 25;
                scanner.Vision = 52;

                Spec ghost = Airframe("airscout3", F("Glacier", "Night Braid", "Needleglass", "Ash Moth"),
                    Role.Scout, 3, 1.6f, 270 * hull, 19 * cruise, 267, 3450, 330, 300, 19,
                    "An elite reconnaissance aircraft with extended fuel and visual range.");
                ghost.Vision = 82;
                ghost.Stealth = faction == 1 || faction == 2;
                ghost.Radar = faction == 1 ? 85 : 0;
                ghost.Drain = faction == 1 ? 12 : 0;

                Airframe("fighter1", F("Spar", "Breathknife", "Isocline", "Kiln Swift"), Role.Fighter, 1,
                    1.25f, 155 * hull, 17 * cruise, 60, 720, 78, 155, 12,
                    "Short-range interceptor. Cheap enough for standing patrols.",
                    Arm(ShotKind.Rocket, Targets.Air, F(27, 26, 31, 25), 27, .94f, 87, turn: 180, arc: 120));
                Airframe("fighter2", F("Wingrail", "Black Stitch", "Isofoil", "Ember Wren"), Role.Fighter, 2,
                    1.4f, 335 * hull, 19 * cruise, 152, 1850, 178, 211, 14,
                    "Extended-range escort with paired tracking missiles.",
                    Arm(ShotKind.Rocket, Targets.Air, F(34, 33, 37, 32), 38, 1.24f, 98, turn: 210, salvo: 2, arc: 140));
                Airframe("fighter3", F("Vigil Lance", "Splinterwing", "Caustic Ray", "Sun Ash"),
                    Role.Fighter, 3, 1.75f, 610 * hull, 23 * cruise, 315, 4200, 355, 315, 16,
                    "Elite air superiority fighter that can pick its engagements.",
                    Arm(F(ShotKind.Rocket, ShotKind.Rocket, ShotKind.Beam, ShotKind.Rocket), Targets.Air,
                        F(46, 44, 50, 42), F(100, 75, 163, 128), 1.7f, 126, turn: 220, salvo: F(2, 3, 1, 2), arc: 160));

                Airframe("bomber1", F("Iron Drizzle", "Cricket", "Parallax", "Whelk"), Role.Bomber, 1,
                    1.5f, 155 * hull, 13 * cruise, 88, 950, 110, 170, 12,
                    "Fast attack bomber for undefended extractors and clustered light units.",
                    Arm(ShotKind.Bomb, Surface, 24, F(120, 110, 111, 135), 4.8f, 22,
                        splash: F(3.6f, 3.5f, 3f, 4.3f), spread: F(1.15f, 1.4f, .7f, 1.1f), arc: 160, friendlyFire: true));
                Spec bomber = Airframe("bomber3", F("Sky Trestle", "Seamripper", "Narrowcast", "Pitch Comet"),
                    Role.Bomber, 3, 2.6f, 890 * hull, 16.6f * cruise, 505, 6600, 530, 275, 18,
                    "Strategic strike aircraft with a heavy blast. Poor at defending itself.",
                    Arm(ShotKind.Bomb, Surface, F(34, 31, 37, 31), F(585, 510, 665, 720), 7, 26,
                        splash: F(7f, 6.1f, 4.7f, 7.8f), spread: F(1.2f, 1.4f, .4f, 1.3f), arc: 160, friendlyFire: true));
                bomber.Stealth = faction == 1;

                Airframe("gunship2", F("Crossbrace", "Needle Rain", "Prism Dart", "Pumice Finch"), Role.Gunship, 2,
                    1.85f, 455 * hull, 10.4f * cruise, 177, 2250, 212, 199, 10,
                    "Loitering fire support. Strong in groups but vulnerable to fighter interception.",
                    Arm(F(ShotKind.Bolt, ShotKind.Rocket, ShotKind.Beam, ShotKind.Rocket), Surface,
                        F(31, 30, 34, 27), F(24, 33, 51, 40), F(.55f, .66f, .86f, .89f), 75,
                        splash: F(0f, .6f, 0f, 1.2f), turn: 100, salvo: F(2, 2, 1, 2)));
                Spec torpedo = Airframe("torpedobomber2", F("Depthline", "Hookwing", "Meniscus", "Nacre Kite"),
                    Role.TorpedoBomber, 2, 1.55f, 315 * hull, 14 * cruise, 152, 1840, 180, 225, 10,
                    "Drops tracking torpedoes against ships and sonar contacts. Cannot attack inland targets.",
                    Arm(ShotKind.Torpedo, Water, 33, F(214, 194, 208, 235), 3.5f, 24, splash: 2.4f, turn: 120, arc: 170));
                torpedo.Sonar = 29;

                Spec lift = Airframe("transport1", F("Tide Sling", "Quickstow", "Lifter", "Kelpwing"),
                    Role.Transport, 1, 1.8f, 345 * hull, 11.3f * cruise, 108, 1030, 145, 220, 9,
                    "Carries two light units. Deploy engineers over water or cliffs.");
                lift.Capacity = 2;
                Spec heavyLift = Airframe("transport2", F("Gantry", "Pathfold", "Hexframe", "Soot Whale"),
                    Role.Transport, 2, 2.6f, 835 * hull, 12 * cruise, 235, 2540, 253, 265, 10,
                    "Long-distance transport for heavier units and commanders. Use ferry orders to automate crossings.");
                heavyLift.Capacity = 5;
            }
        }
    }
}
