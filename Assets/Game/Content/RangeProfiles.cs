using System;

namespace Tide
{
    public static partial class Catalog
    {
        // FAF 3841 uses 256 map units per 5 km. Tidelock uses 500.
        // Keep the ratios exact, including on maps larger than 5 km.
        internal const float MapScale = 500f / 256f;

        // Values below are in FAF map units. Each Mount follows the finished
        // blueprint's gun order, including secondary guns and interceptors.
        static void ApplyRanges(Spec d)
        {
            int F(int geu, int brigade, int iskur, int xebyll) =>
                d.Faction switch { 0 => geu, 1 => brigade, 2 => iskur, _ => xebyll };

            void Intel(int sight, int radar = 0, int sonar = 0, int omni = 0, int veil = 0, int jam = 0, int underwater = 0)
            {
                d.Vision = sight * MapScale;
                d.Radar = radar * MapScale;
                d.Sonar = sonar * MapScale;
                d.Omni = omni * MapScale;
                d.Veil = veil * MapScale;
                d.Jamming = jam * MapScale;
                d.WaterVision = underwater * MapScale;
            }

            int slot = 0;
            void Mount(int max, int min = 0) => d.Guns[slot++].SetRange(max * MapScale, min * MapScale);

            switch (d.Id.Substring(2))
            {
                case "commander":
                    Intel(26, sonar: F(0, 24, 0, 0), omni: 24, underwater: 24);
                    Mount(22, 1);
                    d.Guns[0].UpgradedRange = 30 * MapScale;
                    if (d.Faction == 1) d.Description = "Amphibious builder and sonar picket. Paired rockets cover the landing. Can dive.";
                    break;

                // Economy, production and support
                case "wall1": case "mex1": case "gen1": case "hydro1": case "fab2":
                case "massstore1": case "energystore1": case "tidal2": case "staging1": case "staging2":
                    Intel(0); break;
                case "mex2": case "mex3": case "gen2": case "gen3": case "fab3":
                case "shield2": case "shield3": case "cell":
                    Intel(20); break;
                case "station2": case "station3":
                    Intel(14); break;
                case "engineer1": case "engineer2": case "engineer3":
                case "airengineer1": case "airengineer2": case "airengineer3":
                case "navalengineer1": case "navalengineer2": case "navalengineer3":
                    Intel(d.Tier == 1 ? 18 : d.Tier == 2 ? 20 : 26,
                        sonar: d.Sonar == 0 ? 0 : d.Tier == 1 ? 16 : d.Tier == 2 ? 24 : 36);
                    break;

                // Fixed sensors and defenses
                case "radar1": Intel(20, 116); break;
                case "radar2": Intel(24, 200); break;
                case "omni3": Intel(30, 600, omni: 200); break;
                case "sonar1": Intel(20, sonar: F(160, 160, 160, 180)); break;
                case "sonar2": Intel(24, sonar: F(288, 288, 288, 348)); break;
                case "jammer2": Intel(20, jam: F(24, 32, 24, 24)); break;
                case "stealth3": Intel(20, veil: F(24, 32, 24, 24)); break;
                case "turret1": Intel(24); Mount(26); break;
                case "turret2": Intel(28); Mount(50); break;
                case "aaturret1": Intel(24); Mount(44); break;
                case "aaturret2": Intel(24); Mount(F(50, 44, 50, 44)); break;
                case "aaturret3": Intel(28); Mount(60); break;
                case "torpedo1": Intel(12, sonar: 36, underwater: 44); Mount(50); break;
                case "torpedo2": Intel(20, sonar: 36, underwater: 44); Mount(60); Mount(32); break;
                case "missile2": Intel(24); Mount(256, 25); break;
                case "interceptor2": Intel(20); Mount(F(31, 31, 24, 31), d.Faction == 2 ? 0 : 2); break;
                case "howitzer3": Intel(28); Mount(825, 150); break;
                case "silo3": Intel(28); Mount(20000); break;
                case "antinuke3": Intel(20); Mount(90); break;

                // Land forces
                case "scout1": Intel(24, F(44, 44, 48, 40), sonar: F(0, 32, 0, 0)); break;
                case "tank1": Intel(20); Mount(F(18, 18, 26, 18)); break;
                case "tank2":
                    Intel(F(18, 20, 22, 18), sonar: F(16, 24, 0, 16), underwater: 20);
                    Mount(F(18, 22, 24, 20));
                    if (d.Faction == 2) Mount(20);
                    break;
                case "heavy2":
                    Intel(F(20, 22, 20, 24));
                    Mount(F(22, 24, 20, 26));
                    if (d.Faction == 2)
                        d.Description = "A long pulse slows fleeing targets. Visual identification unlocks full reach.";
                    else
                    {
                        Mount(F(18, 18, 0, 22));
                        if (d.Faction == 1) Mount(14, 4);
                    }
                    break;
                case "heavy3":
                    Intel(F(26, 26, 22, 22), radar: F(44, 0, 0, 0), underwater: F(24, 24, 0, 24));
                    Mount(F(34, 33, 27, 28));
                    if (d.Faction == 2) Mount(20);
                    Mount(F(32, 32, 35, 32));
                    if (d.Faction == 3) Mount(14, 4);
                    break;
                case "arty1":
                    if (d.Faction == 2)
                    {
                        Intel(42); Mount(30);
                        d.Description = "Identifies targets for precision batteries. Fires tracking darts at surface groups.";
                    }
                    else { Intel(18); Mount(30, d.Faction == 3 ? 8 : 5); }
                    break;
                case "arty2": Intel(18); Mount(65, F(12, 4, 15, 10)); break;
                case "aa1": Intel(20); Mount(F(32, 32, 35, 32)); break;
                case "aa2":
                    Intel(20); Mount(40);
                    if (d.Faction == 2) Mount(20);
                    break;
                case "aa3": Intel(26); Mount(F(60, 62, 64, 58)); Mount(F(32, 32, 35, 32)); break;
                case "mobileshield2": Intel(20); break;
                case "mobileradar2":
                    Intel(d.Faction == 2 ? 32 : 24, 80, omni: F(0, 0, 0, 16));
                    if (d.Faction == 2) d.Description = "Tracks distant contacts. Move closer to identify targets for precision batteries.";
                    break;
                case "mobilejammer2":
                    Intel(20, jam: F(0, 26, 26, 0));
                    if (d.Faction == 0)
                    {
                        Mount(31, 2);
                        d.Description = "Intercepts incoming rockets and tactical missiles. Travels with the convoy.";
                    }
                    break;

                // Aircraft. Bombers still time their release for a crossing pass.
                case "airscout1": Intel(42, 64, 28); break;
                case "airradar2":
                    Intel(d.Faction == 2 ? 60 : 42, F(152, 148, 148, 148), sonar: F(0, 0, 0, 60));
                    if (d.Faction == 2) d.Description = "Searches for distant contacts and identifies targets with an enlarged optical array.";
                    break;
                case "airscout3":
                    Intel(64, F(96, 100, 96, 100), F(96, 96, 0, 96), F(28, 28, 28, 24), veil: F(0, 20, 0, 0));
                    if (d.Faction == 2) d.Description = "A long-endurance observer with a small radar signature and wide direct sight.";
                    break;
                case "fighter1": Intel(28); Mount(25); break;
                case "fighter2":
                    Intel(32, F(64, 64, 0, 64), veil: F(0, 0, 20, 0), jam: F(25, 0, 25, 0));
                    Mount(d.Faction == 3 ? 24 : 30);
                    if (d.Faction is 1 or 2) Mount(20);
                    break;
                case "fighter3":
                    Intel(32, sonar: F(0, 44, 0, 0), veil: F(0, 20, 0, 0));
                    Mount(30);
                    if (d.Faction == 1) Mount(42, 4);
                    if (d.Faction is 0 or 3) Mount(25);
                    break;
                case "bomber1": Intel(32, 44); Mount(40); break;
                case "bomber3": Intel(32, 64); Mount(90); break;
                case "navalbomber2": Intel(32, 64); Mount(F(60, 40, 60, 60)); break;
                case "gunship2":
                    Intel(32); Mount(F(22, 22, 20, 24));
                    if (d.Faction == 1) Mount(22);
                    if (d.Faction == 2) Mount(20);
                    break;
                case "torpedobomber2": Intel(32, sonar: 44); Mount(42, 4); break;
                case "transport1": Intel(32); break;
                case "transport2": Intel(32, sonar: F(0, 0, 0, 44)); break;

                // Fleets
                case "frigate1": Intel(32, 80, 16, underwater: 16); Mount(F(28, 28, 33, 28)); Mount(48); break;
                case "submarine1": Intel(32, sonar: 60, underwater: 32); Mount(32); break;
                case "submarine2":
                    Intel(32, sonar: 60, underwater: F(32, 32, 44, 32)); Mount(45);
                    if (d.Faction == 2) Mount(32, 10);
                    break;
                case "destroyer2":
                    Intel(32, F(40, 36, 40, 40), F(36, 32, 36, 36), underwater: 44);
                    Mount(F(60, 85, 75, 60)); Mount(45);
                    break;
                case "cruiser2":
                    Intel(64, F(152, 148, 148, 148), 120, underwater: 60);
                    Mount(70); Mount(F(60, 44, 20, 60), F(2, 6, 0, 2)); Mount(30, 5); Mount(F(60, 80, 60, 60));
                    break;
                case "battleship3":
                    Intel(50, 48, 20, underwater: 48);
                    Mount(F(150, 128, 110, 128)); Mount(60); Mount(F(60, 45, 60, 40));
                    if (d.Faction == 0) Mount(150);
                    else if (d.Faction == 1) Mount(60);
                    else Mount(32, 5);
                    break;
                case "battlecruiser3": Intel(40, 48, 20, underwater: 48); Mount(80); Mount(60); Mount(60); break;
                case "carrier3": Intel(100, 200, 40, underwater: 100); Mount(100); break;
                case "missilesub3": Intel(16, sonar: 60, underwater: 36); Mount(410, 128); Mount(32); break;
                case "mobilesonar2":
                    Intel(d.Faction == 2 ? 64 : 32, sonar: 120, omni: F(0, 0, 0, 24));
                    if (d.Faction == 2) Mount(32, 10);
                    break;

                // Experimental weapons and support platforms
                case "bastion4":
                    Intel(32, underwater: 32); Mount(100); Mount(45); Mount(55); Mount(45);
                    d.Description = "Stop to assemble vehicles. Scout ahead for the twin siege guns. Side autocannons leave the stern exposed.";
                    break;
                case "breakwater4": Intel(100, 256, 252, underwater: 100); Mount(80); Mount(80); break;
                case "bomber4": Intel(70); break;
                case "supergun4": Intel(28); Mount(4000, 150); break;
                case "walker4":
                    if (d.Faction == 1)
                    {
                        Intel(32, 28, 76, veil: 28, underwater: 32);
                        Mount(64); Mount(30, 4); Mount(45);
                    }
                    else
                    {
                        Intel(50, sonar: 76, underwater: 48);
                        Mount(47, 4); Mount(45); Mount(40, 4);
                    }
                    break;
                case "carrier4": Intel(100, 256, 252, underwater: 100); Mount(100); Mount(80); Mount(45, 10); break;
                case "missile4": Intel(26, veil: 40, jam: 70); break;
                case "omni4": Intel(32, 600, 448, 200, jam: 70); break;
                case "ark4": Intel(100, 148, 248, 28, underwater: 100); Mount(150); Mount(65); Mount(100); break;
                case "flyingcarrier4": Intel(100, 200, 148, 28); Mount(30); Mount(120); break;
                case "silo4":
                    Intel(100, omni: 36);
                    d.Description = "Identifies distant targets for precision batteries and detects stealth at closer range.";
                    break;
                case "behemoth4": Intel(50, underwater: 48); Mount(47, 4); Mount(47); Mount(47); break;
                case "gunship4": Intel(46); Mount(30); Mount(60); Mount(31, 2); break;
                case "reactor4": Intel(14); break;
                default:
                    if (d.Role != Role.Factory) throw new InvalidOperationException($"Missing range profile for {d.Id}");
                    Intel(20);
                    break;
            }
            if (slot != d.Guns.Length) throw new InvalidOperationException($"Missing weapon range for {d.Id}");
        }
    }
}
