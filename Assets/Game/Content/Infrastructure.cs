namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void Economy()
            {
                string extractor = F("Derrick", "Silt Tap", "Vein Bore", "Ore Maw");
                Spec mex1 = Structure("mex1", extractor + " I", Role.Extractor, 1, 2, 410,
                    46, 145, 61, "Extracts mass from a fixed deposit. Build storage along its sides to increase production.");
                Spec mex2 = Structure("mex2", extractor + " II", Role.Extractor, 2, 2, 850,
                    255, 1560, 305, "Build on a free mass deposit with a T2 or T3 engineer, or upgrade a T1 extractor in place.");
                Spec mex3 = Structure("mex3", extractor + " III", Role.Extractor, 3, 2, 1710,
                    980, 7800, 1030, "Maximum extraction and a prime target for enemy raids.");
                mex1.MassIn = 3;
                mex2.MassIn = F(9.3f, 9.2f, 9f, 9.1f);
                mex3.MassIn = F(26f, 24f, 25f, 25f);
                Link(mex1, mex2);
                Link(mex2, mex3);

                string generator = F("Drum Dynamo", "Flux Spindle", "Light Cell", "Bloom Kiln");
                Spec gen1 = Structure("gen1", generator + " I", Role.Generator, 1, 2, 360,
                    67, 190, 83, "Basic power plant. Nearby production costs less energy.");
                Spec gen2 = Structure("gen2", generator + " II", Role.Generator, 2, 2, 920,
                    420, 2150, 463, "Dense power generation with an explosive core.");
                Spec gen3 = Structure("gen3", generator + " III", Role.Generator, 3, 2, 2210,
                    1650, 13200, 1700, "Industrial power plant. Space it out to avoid destructive chain reactions.");
                gen1.EnergyIn = 30;
                gen2.EnergyIn = F(218, 204, 227, 212);
                gen3.EnergyIn = F(910, 885, 990, 921);
                gen1.DeathBlast = 5;
                gen2.DeathBlast = 9;
                gen3.DeathBlast = 14;
                gen1.Explosive = gen2.Explosive = gen3.Explosive = true;
                Link(gen1, gen2);
                Link(gen2, gen3);

                Spec hydro = Structure("hydro1", F("Floodwheel", "Headwater", "Weir Cell", "Hot Spring"),
                    Role.Hydro, 1, 3, 735, 139, 285, 153,
                    "Taps a fixed hydro deposit for steady power and forms an efficient industrial anchor.");
                hydro.EnergyIn = F(117, 107, 112, 120);

                Spec fab = Structure("fab2", F("Sinter Press", "Matter Stitch", "Lattice Forge", "Coal Bloom"),
                    Role.Fabricator, 2, 2, 490, 245, 1200, 267,
                    "Converts energy to mass. Switch it off if your power grid is overloaded.");
                Spec fab3 = Structure("fab3", F("Sinter Combine", "Matter Loom", "Grid Crucible", "Pitch Bloom"),
                    Role.Fabricator, 3, 2, 1280, 815, 6000, 810,
                    "Industrial mass fabrication that consumes a large and steady power surplus.");
                fab.MassIn = F(10, 9, 10, 11);
                fab.Drain = F(189, 169, 182, 235);
                fab3.MassIn = F(38, 33, 38, 41);
                fab3.Drain = F(702, 620, 673, 843);
                Link(fab, fab3);

                Spec mass = Structure("massstore1", F("Stockpile", "Hopper", "Balance Vault", "Ore Node"),
                    Role.MassStorage, 1, 1, 315, 52, 190, 56, "Stores mass and boosts adjacent extractors.");
                mass.MassStore = F(550, 480, 510, 490);
                Spec energy = Structure("energystore1", F("Power Bank", "Flux Cache", "Capacitor Rack", "Coal Cell"),
                    Role.EnergyStorage, 1, 1, 360, 57, 215, 61, "Stores energy and boosts adjacent power generation.");
                energy.EnergyStore = F(3820, 3300, 4000, 3400);

                Spec station = Structure("station2", F("Machine Gantry", "Stitch Bay", "Auxiliary Lens", "Handroot"),
                    Role.Station, 2, 2, 640, 182, 1180, 210,
                    "Stationary engineering platform. Order it to build, assist, repair, or reclaim within reach.");
                Spec station3 = Structure("station3", F("Industrial Gantry", "Loom Bay", "Array Gantry", "Manyhand Root"),
                    Role.Station, 3, 2, 1120, 475, 3540, 445,
                    "High-output engineering platform. Place it close to factories or large projects.");
                station.Power = F(27, 23, 25, 24);
                station3.Power = F(46, 41, 43, 40);
                station.Reach = F(23, 25, 23, 22);
                station3.Reach = F(28, 33, 32, 28);
                Link(station, station3);

                string apron = F("Service Apron", "Rooftop Berth", "Runway Cell", "Nectar Pool");
                Spec staging = Structure("staging1", apron + " I", Role.Staging, 1, 2, 460, 81, 450, 94,
                    "Repairs and refuels nearby friendly aircraft. Protect it on exposed fronts.");
                Spec staging2 = Structure("staging2", apron + " II", Role.Staging, 2, 2, 890, 149, 1200, 163,
                    "Expanded staging facility with more berths for concurrent refueling.");
                staging.Staging = 3;
                staging2.Staging = F(8, 7, 8, 7);
                Link(staging, staging2);
            }

            private void Installations()
            {
                Sensors();
                Defenses();
                Launchers();
            }

            private void Sensors()
            {
                Spec radar = Structure("radar1", F("Contact Mast", "Raster Spike", "Survey Lens", "Spore Eye"),
                    Role.Radar, 1, 1, 230, 53, 475, 67, "Tracks distant targets beyond visual sight while powered.");
                Spec radar2 = Structure("radar2", F("Range Mast", "Wide Raster", "Horizon Glass", "Brittle Eye"),
                    Role.Radar, 2, 1, 490, 139, 1190, 172, "Longer radar coverage for army movement and artillery.");
                radar.Radar = F(69, 84, 76, 64);
                radar.Drain = F(11, 10, 10, 12);
                radar2.Radar = F(155, 187, 171, 140);
                radar2.Drain = F(40, 36, 36, 41);
                Link(radar, radar2);

                Spec sonar = Structure("sonar1", F("Sound Buoy", "Echo Node", "Depth Lens", "Gill Disc"),
                    Role.Sonar, 1, 1, 205, 60, 430, 74, "Powered underwater detection for coasts and channels.", Layer.Naval);
                Spec sonar2 = Structure("sonar2", F("Sound Array", "Echo Lattice", "Depth Grid", "Gilt Gills"),
                    Role.Sonar, 2, 1, 660, 165, 1430, 187, "Long-range sonar to protect naval yards and waterways.", Layer.Naval);
                sonar.Sonar = F(66, 77, 68, 64);
                sonar.Drain = 10;
                sonar2.Sonar = F(134, 157, 141, 125);
                sonar2.Drain = 29;
                Link(sonar, sonar2);

                Spec omni = Structure("omni3", F("Far Survey", "Counterveil", "Total Lens", "Ternary Eye"),
                    Role.Omni, 3, 3, 1230, 425, 4670, 484,
                    "Exposes cloaked and stealth units close to the array. Expensive to keep powered.");
                omni.Radar = F(186, 208, 196, 172);
                omni.Sonar = F(115, 141, 129, 103);
                omni.Omni = F(60, 69, 77, 59);
                omni.Drain = F(115, 105, 120, 125);

                Spec jammer = Structure("jammer2", F("Ghost Mast", "Dead Air", "False Prism", "Crow Caller"),
                    Role.Jammer, 2, 1, 425, 116, 1050, 140, "Disrupts enemy reconnaissance with false radar contacts.");
                jammer.Jamming = F(56, 80, 62, 53);
                jammer.Drain = F(22, 24, 24, 26);

                Spec veil = Structure("stealth3", F("Blanket", "Spindle Veil", "Blank Lens", "Soot Screen"),
                    Role.Stealth, 3, 2, 840, 262, 2670, 309,
                    "Hides nearby friendly radar and sonar signatures. Countered by direct reconnaissance or Omni.");
                veil.Veil = F(24, 36, 28, 23);
                veil.Drain = F(54, 43, 49, 55);
            }

            private void Defenses()
            {
                Structure("wall1", F("Breakwall", "Meshwall", "Faceplate", "Cinderwall"),
                    Role.Wall, 1, 1, F(1160, 790, 880, 995), 10, 22, 17,
                    "Blocks ground movement and direct fire. Vulnerable to indirect fire.");

                Spec turret = Structure("turret1", F("Coast Pin", "Rasp", "Optical Pin", "Burn Pit"),
                    Role.Turret, 1, 1, F(805, 610, 675, 804), 89, 370, 106,
                    "Local point defense. Light artillery can outrange it.");
                turret.Vision = 39;
                turret.Guns = new[] {
                    Arm(F(ShotKind.Bolt, ShotKind.Rocket, ShotKind.Beam, ShotKind.Shell), Surface,
                        F(38, 36, 42, 36), F(44, 31, 39, 58), 1.12f, 83, splash: F(0f, 0f, 0f, 1.5f),
                        turn: 82, salvo: F(1, 2, 1, 1)) };

                Spec turret2 = Structure("turret2", F("Watch Fort", "Razor Coil", "Farsight Pin", "Fire Vent"),
                    Role.Turret, 2, 1, F(1720, 1260, 1400, 1780), 265, 1910, 302,
                    "Hardened direct-fire defense for a contested approach.");
                turret2.Vision = 52;
                turret2.Guns = new[] {
                    Arm(F(ShotKind.Bolt, ShotKind.Rocket, ShotKind.Beam, ShotKind.Shell), Surface,
                        F(54, 49, 58, 48), F(92, 76, 132, 157), 1.65f, 93, splash: F(0f, .9f, 0f, 2.6f),
                        turn: 85, salvo: F(2, 2, 1, 1)) };
                Link(turret, turret2);

                Spec aa = Structure("aaturret1", F("Roof Hook", "Air Snare", "Star Pin", "Cinder Hook"),
                    Role.AA, 1, 1, 420, 71, 430, 89, "Air defense for production sites and exposed extractors.");
                Spec aa2 = Structure("aaturret2", F("Skyward", "Wire Cage", "Star Point", "Ash Catcher"),
                    Role.AA, 2, 1, 840, 167, 1270, 203, "Extended-range air defense with a tracking rocket salvo.");
                Spec aa3 = Structure("aaturret3", F("Ceiling Rail", "Bright Needle", "North Star", "Burning Halo"),
                    Role.AA, 3, 1, 1790, 445, 4810, 552, "Long-range air denial for late-game bases and firing positions.");
                aa.Guns = new[] { Arm(ShotKind.Rocket, Targets.Air, 34, 32, 1.07f, 84, turn: 145) };
                aa2.Guns = new[] { Arm(ShotKind.Rocket, Targets.Air, F(51, 49, 55, 48), 52, 1.8f, 103, salvo: 3, turn: 160) };
                aa3.Guns = new[] { Arm(ShotKind.Rocket, Targets.Air, F(66, 64, 70, 59), 74, 2, 119, splash: 1.4f, salvo: 4, turn: 184) };
                Link(aa, aa2);
                Link(aa2, aa3);

                Spec torpedo = Structure("torpedo1", F("Coast Fang", "Weed Hook", "Depth Pin", "Brine Hook"),
                    Role.Torpedo, 1, 1, 555, 92, 510, 107, "Shoreline defense against ships and submarines.", Layer.Naval);
                Spec torpedo2 = Structure("torpedo2", F("Harbor Chain", "Sea Stitch", "Counterdepth", "Fang Shoal"),
                    Role.Torpedo, 2, 1, 1165, 222, 1415, 254, "Fires torpedoes and intercepts incoming torpedoes.", Layer.Naval);
                torpedo.Guns = new[] { Arm(ShotKind.Torpedo, Water, 41, 119, 2.45f, 30, turn: 110) };
                torpedo2.Guns = new[] {
                    Arm(ShotKind.Torpedo, Water, 57, 133, 2.3f, 36, turn: 135, salvo: 2),
                    Arm(ShotKind.AntiTorpedo, Targets.None, 23, 1, 1, 100) };
                torpedo.Sonar = 38;
                torpedo2.Sonar = 54;
                Link(torpedo, torpedo2);

                Spec battery = Structure("howitzer3", F("High Battery", "Riven Mortar", "Zenith Gun", "Ash Mortar"),
                    Role.Artillery, 3, 3, 1740, 740, 6880, 835,
                    "Long-range defensive artillery. Needs intelligence to fire accurately beyond visual range.");
                battery.Guns = new[] { Arm(ShotKind.Shell, Surface, F(150, 133, 177, 139),
                    F(430, 400, 500, 535), F(6.1f, 5.7f, 6.3f, 6.9f), 60, min: 26,
                    splash: F(6.2f, 5.6f, 4.6f, 7.8f), spread: F(2f, 2f, .76f, 2.1f), friendlyFire: true) };
            }

            private void ShieldInstallations()
            {
                Spec shield = Structure("shield2", F("Fort Dome", "Quiet Cover", "Lens Shield", "Cloister"),
                    Role.Shield, 2, 2, 655, 237, 2110, 272,
                    "Powered area shield against concentrated projectile fire. Size and recharge vary by faction.");
                Spec shield3 = Structure("shield3", F("Holdfast", "Silence Vault", "Great Facet", "Halo Root"),
                    Role.Shield, 3, 2, 1490, 585, 6080, 645,
                    "Stronger area shield with a larger footprint and a higher power draw.");
                shield.Shield = F(1790, 1260, 1440, 1570);
                shield3.Shield = F(3950, 2860, 3250, 3740);
                shield.Bubble = F(15, 14, 18, 14);
                shield3.Bubble = F(23, 21, 27, 22);
                shield.Recharge = F(90, 125, 96, 112);
                shield3.Recharge = F(175, 235, 186, 211);
                shield.Drain = F(63, 52, 68, 60);
                shield3.Drain = F(145, 127, 168, 141);
                Link(shield, shield3);
            }

            private void Launchers()
            {
                Spec tactical = Structure("missile2", F("Signal Pike", "Throwing Hook", "Vector Cell", "Spore Lance"),
                    Role.Missile, 2, 2, 900, 288, 2960, 325,
                    "Load tactical ammunition and designate a unit or ground target. Enemy interceptors can stop it.");
                tactical.AmmoMax = 3;
                tactical.Guns = new[] { Arm(ShotKind.Tactical, Surface, F(165, 150, 190, 157), F(820, 780, 815, 935),
                    3.5f, 61, min: 12, splash: 6.6f, turn: 120, friendlyFire: true) };

                Spec interceptor = Structure("interceptor2", F("Screen Coil", "Break Needle", "Counterphase", "Snip Nest"),
                    Role.Interceptor, 2, 1, 490, 112, 1210, 143,
                    "Automatically shoots down incoming tactical missiles. Cannot intercept strategic warheads.");
                interceptor.Guns = new[] { Arm(ShotKind.AntiMissile, Targets.None, F(35, 34, 38, 33), 1, 1.25f, 125) };

                Spec strategic = Structure("silo3", F("Long Dispatch", "Mute Silo", "Azimuth Silo", "Red Berth"),
                    Role.Silo, 3, 4, 2240, 1660, 15300, 2075,
                    "Strategic warheads can cross the entire map. Stockpile ammunition and launch manually.");
                strategic.AmmoMax = 2;
                strategic.Guns = new[] { Strategic(F(4150, 3650, 4000, 4500), F(25, 23, 22, 28), 18) };

                Spec defense = Structure("antinuke3", F("Overwatch", "Wide Needle", "Aegis Lens", "Bright Gill"),
                    Role.AntiNuke, 3, 3, 1470, 835, 8900, 950,
                    "Build interceptor rounds to defend this area from incoming strategic warheads.");
                defense.AmmoMax = 4;
                defense.Guns = new[] { Arm(ShotKind.AntiNuke, Targets.None, F(76, 73, 82, 69), 1, 3.2f, 230) };
            }
        }
    }
}
