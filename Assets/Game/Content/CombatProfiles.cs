using System;

namespace Tide
{
    public static partial class Catalog
    {
        // FAF 3841. Columns follow GEU / Brigade / Iskur / Xebyll. Each pair
        // is total damage for one battery and seconds from first shot to first
        // shot. Blueprints.md lists the reference units and role substitutions.
        static void ApplyCombatProfile(Spec d, int replayVersion)
        {
            int F(int geu, int brigade, int iskur, int xebyll) =>
                d.Faction switch { 0 => geu, 1 => brigade, 2 => iskur, _ => xebyll };

            (float, float) Volley((float, float) geu, (float, float) brigade, (float, float) iskur, (float, float) xebyll)
                => d.Faction switch { 0 => geu, 1 => brigade, 2 => iskur, _ => xebyll };

            void Shield(int health, int recharge)
            {
                if (d.Shield <= 0) return;
                d.Shield = health;
                d.Recharge = recharge;
            }

            (float damage, float seconds) main = default, air = default, torpedo = default, secondary = default;
            string id = d.Id.Substring(2);
            switch (id)
            {
                // Production, engineering, and utility structures.
                case "commander":
                    d.HP = F(12000, 10000, 11000, 11500);
                    main = (100, 1);
                    break;
                case "engineer1": case "airengineer1": case "navalengineer1":
                    d.HP = F(150, 145, 120, 125); break;
                case "engineer2": case "airengineer2": case "navalengineer2":
                    d.HP = F(400, 390, 340, 350); break;
                case "engineer3": case "airengineer3": case "navalengineer3":
                    d.HP = F(800, 740, 680, 700); break;
                case "cell": d.HP = 1375; break; // Half-size Brigade satellite factory.
                case var _ when d.Role == Role.Factory:
                    bool dock = d.Factory == Branch.Naval;
                    d.HP = d.Tier switch
                    {
                        1 => dock ? F(4500, 3200, 3700, 4000) : F(4000, 2750, 3200, 3500),
                        2 when d.Support => (dock ? 2 : 1) * F(4000, 2750, 3200, 3500),
                        3 when d.Support => (dock ? 2 : 1) * F(8000, 5500, 6400, 7000),
                        2 => dock ? F(16000, 11000, 12800, 14000) : F(8000, 6100, 6600, 7200),
                        _ => dock ? F(26000, 17000, 21000, 23000) : F(16000, 11000, 12800, 14000)
                    };
                    break;
                case "station2": d.HP = 1000; break;
                case "station3": d.HP = F(2500, 2000, 2500, 2500); break;
                case "staging1": case "staging2": d.HP = 500; break;
                case "mex1": d.HP = F(400, 360, 370, 380); break;
                case "mex2": d.HP = F(2000, 1800, 1900, 1950); break;
                case "mex3": d.HP = F(7000, 6250, 6500, 6750); break;
                case "gen1": d.HP = F(600, 500, 525, 550); break;
                case "gen2": case "tidal2": d.HP = F(2500, 2200, 2300, 2400); break;
                case "gen3": d.HP = F(9000, 6000, 6200, 7000); break;
                case "hydro1": d.HP = F(1800, 1400, 1600, 1700); break;
                case "fab2": d.HP = 360; break;
                case "fab3": d.HP = 6000; break;
                case "massstore1": d.HP = F(800, 600, 650, 700); break;
                case "energystore1": d.HP = 500; break;
                case "radar1": d.HP = 10; break;
                case "radar2": d.HP = 50; break;
                case "omni3": d.HP = 100; break;
                case "sonar1": d.HP = F(400, 400, 400, 500); break;
                case "sonar2": d.HP = F(800, 800, 800, 1400); break;
                case "jammer2": case "stealth3": d.HP = F(225, 150, 175, 200); break;

                // Static defenses and strategic weapons.
                case "wall1": d.HP = 500; break;
                case "shield2":
                    d.HP = F(250, 500, 150, 400);
                    Shield(F(9000, 4000, 11000, 13000), F(120, 45, 138, 153));
                    break;
                case "shield3":
                    d.HP = F(500, 500, 300, 600);
                    Shield(F(17000, 16500, 18000, 21000), F(131, 140, 150, 168));
                    break;
                case "turret1": d.HP = 1300; main = (50, .3f); break;
                case "turret2":
                    d.HP = F(2250, 2000, 2000, 2100);
                    main = Volley((210, 1.7f), (30 * 6, 1.8f), (560, 4), (550, 4));
                    break;
                case "aaturret1":
                    d.HP = 800;
                    air = Volley((46, .7f), (28, .4f), (45, .7f), (20, .3f));
                    break;
                case "aaturret2":
                    d.HP = F(2590, 2380, 2450, 2520);
                    air = Volley((125, .8f), (152, 1), (150, 1), (100, .7f));
                    break;
                case "aaturret3": d.HP = 5000; air = (1200, 3.6f); break;
                case "torpedo1":
                    d.HP = F(1700, 1600, 1625, 1650);
                    torpedo = (F(360, 450, 360, 360), 4);
                    break;
                case "torpedo2":
                    d.HP = F(6400, 5800, 6100, 4800);
                    torpedo = (F(720, 900, 720, 726), 4);
                    break;
                case "interceptor2": d.HP = F(1000, 950, 500, 975); break;
                case "antinuke3": d.HP = 3800; break;
                case "missile2": d.HP = 900; main = (6000, 1.6f); break;
                case "silo3": d.HP = 4000; main = (70500, 1); break;
                case "howitzer3":
                    d.HP = F(15000, 10500, 12000, 13500);
                    main = Volley((7840, 13.3f), (3800, 7.5f), (12000, 20), (5800, 10.4f));
                    break;

                // Mobile land forces.
                case "scout1": d.HP = F(29, 15, 20, 35); break;
                case "tank1":
                    d.HP = F(300, 270, 155, 280);
                    main = Volley((24, 1), (8, .3f), (40, 1.7f), (32, 1.3f));
                    if (d.Faction == 2) d.Description = "A light skimmer with a long-range laser. Keep its thin hull behind a screen.";
                    break;
                case "tank2":
                    d.HP = F(1800, 1200, 1000, 1350);
                    main = Volley((27, .3f), (400, 4), (15, .3f), (200, 3.3f));
                    break;
                case "heavy2":
                    d.HP = F(1500, 1900, 1250, 2500);
                    // Group rapid cannons into the slower heavy volleys. A
                    // separate close-defense mount keeps the original cadence.
                    main = Volley((70 * 2, 2.4f), (50 * 4, 2.4f), (360, 3), (35 * 8, 2.4f));
                    if (d.Guns.Length > 1)
                    {
                        secondary = Volley((70, 1.2f), (50, .6f), (360, 3), (35, .3f));
                        secondary.damage *= .25f;
                        main.damage *= .75f;
                    }
                    break;
                case "heavy3":
                    // Percival, Brick, Harbinger and Othuum. The latter has
                    // two bolters and one slower cannon sharing a single mount here.
                    d.HP = F(7200, 7500, 3600, 4700);
                    main = Volley((1450, 4.3f), (118 * 8, 3.2f), (160, .5f), (625 + 114 * 3.4f / .5f, 3.4f));
                    air = (150, 4);
                    if (d.Faction == 2) Shield(1000, 30);
                    break;
                case "arty1":
                    d.HP = F(205, 140, 150, 170);
                    // A GEU or Xebyll shell stands in for five fragments.
                    main = Volley((500, 8.3f), (230, 6), (200, 2), (225, 2.9f));
                    if (d.Role == Role.Radar) main = (2, 2); // Observer's marker dart.
                    break;
                case "arty2":
                    d.HP = F(825, 700, 750, 800);
                    main = Volley((600, 10), (200, 3.3f), (600, 10), (405, 6));
                    break;
                case "aa1":
                    d.HP = F(310, 260, 265, 310);
                    air = Volley((26, 1), (14, .5f), (24, 1), (13, .5f));
                    break;
                case "aa2":
                    d.HP = 1000;
                    air = d.Faction == 1 ? (90, .6f) : (72, .5f);
                    break;
                case "aa3":
                    d.HP = F(1900, 1900, 1700, 1800);
                    air = Volley((1400, 6.8f), (1200, 5.1f), (1200, 6), (1400, 5.1f));
                    break;
                case "mobileshield2":
                    // Shieldless field medics use an engineering chassis.
                    d.HP = d.Shield > 0 ? F(150, 150, 100, 400) : F(400, 390, 340, 350);
                    Shield(F(3000, 3000, 3500, 10000), F(55, 55, 58, 133));
                    break;
                case "mobileradar2": case "mobilejammer2": d.HP = 350; break;

                // Aircraft. Bombers spend a whole volley on each attack run.
                case "airscout1": d.HP = F(35, 26, 25, 32); break;
                case "airradar2": d.HP = 500; break;
                case "airscout3": d.HP = F(1150, 700, 1050, 1100); break;
                case "fighter1":
                    d.HP = F(295, 280, 285, 290);
                    air = (F(50, 48, 48, 51), 1);
                    break;
                case "fighter2":
                    d.HP = F(1200, 1100, 800, 1000);
                    air = d.Faction == 1 ? (152, 2.3f) : (150, 1);
                    if (d.Faction == 3 && d.Role == Role.Gunship)
                    {
                        d.HP = 1800;
                        main = (80, .8f);
                    }
                    break;
                case "fighter3":
                    d.HP = F(2300, 2225, 2250, 2275);
                    air = (F(500, 500, 505, 505), 1);
                    if (d.Faction == 1 && d.Role == Role.Gunship)
                    {
                        d.HP = 5900;
                        air = (142, 1);
                        torpedo = (5004, 10);
                    }
                    break;
                case "bomber1": d.HP = F(215, 200, 205, 210); main = (F(350, 300, 200, 250), 5); break;
                case "bomber3": d.HP = F(4000, 3700, 3800, 3900); main = (F(3100, 2750, 3000, 3000), 8); break;
                case "gunship2":
                    d.HP = F(700, 832, 848, 1800);
                    main = Volley((16, .3f), (60, 1), (312, 4.8f), (80, .8f));
                    break;
                case "navalbomber2": case "torpedobomber2":
                    d.HP = F(860, 800, 820, 840);
                    main = torpedo = (750, 10);
                    break;
                case "transport1": d.HP = 500; break;
                case "transport2": d.HP = F(1675, 1525, 1575, 1625); break;

                // One surface volley covers the entire main battery. The short
                // range secondaries on capitals use the matching frigate guns.
                case "frigate1":
                    d.HP = F(2120, 1900, 1850, 2000);
                    main = Volley((85, 1.7f), (45, .7f), (100, 1.7f), (60, 1.1f));
                    air = Volley((10, 1), (16, 1), (10, 1), (6, .5f));
                    break;
                case "submarine1": d.HP = F(800, 775, 775, 610); torpedo = (150, 4); break;
                case "submarine2":
                    d.HP = d.Faction == 1 ? 1430 : 1800;
                    torpedo = (d.Faction == 1 ? 450 : 360, 4);
                    break;
                case "destroyer2":
                    d.HP = F(7200, 6500, 7200, 6900);
                    main = Volley((1220, 4), (230 * 3, 3), (1060, 5), (781, 4));
                    torpedo = (F(120, 400, 650, 378), 4);
                    break;
                case "cruiser2":
                    d.HP = F(2500, 3000, 3250, 2700);
                    main = Volley((200, 4), (184 * 2, 2), (280, 4), (300, 2));
                    air = Volley((1000, 2), (690, 1.2f), (750, 1), (240, .5f));
                    break;
                case "battleship3":
                    d.HP = F(51000, 44500, 48000, 49000);
                    main = Volley((9000, 20), (1800, 4), (3000, 6), (1800, 4));
                    secondary = Volley((85, 1.7f), (45, .7f), (100, 1.7f), (60, 1.1f));
                    air = Volley((96, 1.7f), (48, .8f), (96, 1.7f), (32, 1.1f));
                    torpedo = (200, 10);
                    break;
                case "battlecruiser3":
                    d.HP = 25000;
                    main = (4620, 6.7f);
                    torpedo = (200, 10);
                    air = (96, 1.7f);
                    break;
                case "carrier3":
                    d.HP = F(22000, 20000, 22000, 24000);
                    air = Volley((600, 1), (320, .5f), (600, 1), (240, .5f));
                    break;
                case "missilesub3":
                    d.HP = F(4000, 3500, 3750, 3600);
                    main = (25000, d.Faction == 0 ? 4.1f : 3.1f);
                    torpedo = (450, 2);
                    break;
                case "mobilesonar2": d.HP = F(800, 800, 800, 1400); break;

                // Experimentals. Match by job where the four factions diverge.
                case "bastion4":
                    d.HP = 12500;
                    Shield(20000, 200);
                    main = (3000 * 2, 2);
                    // Each guard fires three shots and needs a clear interval
                    // of three ticks before the opposite guard can start.
                    secondary = (300 * 3, .9f);
                    air = (160, .7f);
                    break;
                case "breakwater4": d.HP = 40000; main = (4620, 6.7f); torpedo = (1500, 5); break;
                case "bomber4":
                    d.HP = d.Role == Role.Transport ? 4500 : 52000;
                    main = (11000, 14);
                    break;
                case "supergun4":
                    d.HP = d.Faction == 0 ? 9000 : 8000;
                    main = d.Faction == 0 ? (220 * 6 * 6, 3.1f) : (16000, 8);
                    break;
                case "walker4" when d.Faction == 1:
                    d.HP = 45000;
                    main = (300 * 4, 2.8f);
                    secondary = (400, .1f);
                    torpedo = (200, 4);
                    break;
                case "walker4":
                    d.HP = 67000;
                    main = (6000 + 1850 * 5 / 3.3f, 5);
                    secondary = (610, .3f);
                    torpedo = (1500, 5);
                    break;
                case "carrier4": d.HP = 40000; air = (1920, 2); torpedo = (1500, 5); break;
                case "missile4": d.HP = d.Role == Role.Radar ? 500 : 12000; main = (6000, 1.6f); break;
                case "omni4": d.HP = 500; break;
                case "ark4":
                    d.HP = 60000;
                    main = (10000, 12.5f);
                    secondary = (3000, 6);
                    air = (2100, 6);
                    if (replayVersion >= 42)
                    {
                        d.Guns[0].BeamTicks = int.MaxValue;
                        d.Description = "Stop on open water to build ships. The center laser sweeps between surface targets without reloading. A separate disruptor and three air defense cells guard the yard.";
                    }
                    break;
                case "flyingcarrier4":
                    d.HP = 40000;
                    main = (333, .1f);
                    air = (1000 + 75 + 1920, 1);
                    break;
                case "silo4": d.HP = d.Role == Role.Radar ? 250 : 12000; main = (70500, 1); break;
                case "behemoth4":
                    d.HP = 99999;
                    main = (500 * 2, 2);
                    secondary = (2000 * 2, 2);
                    air = (150, 1.3f);
                    break;
                case "gunship4":
                    d.HP = 75000;
                    main = (900 + 1300 * 2 / .7f, 2);
                    air = (600, 2.5f);
                    break;
                case "reactor4": d.HP = 5000; break;
                default: throw new InvalidOperationException($"Missing combat profile for {d.Id}");
            }

            // The final roster can add mounts to a base chassis. Count each
            // battery separately so a third turret never triples a ship's DPS.
            BatteryGroup Group(Gun g)
            {
                if (g.Hits == Targets.None) return BatteryGroup.Defense;
                if (g.Kind == ShotKind.Torpedo) return BatteryGroup.Torpedo;
                if (g.Hits == Targets.Air) return BatteryGroup.Air;
                if (secondary.seconds > 0 && g != d.Guns[0] && !g.Deck.Main) return BatteryGroup.Secondary;
                return BatteryGroup.Main;
            }

            foreach (var gun in d.Guns)
            {
                BatteryGroup group = Group(gun);
                if (group == BatteryGroup.Defense)
                {
                    // Interception is binary. Damage values here never hit a unit.
                    gun.Reload = gun.Kind switch
                    {
                        ShotKind.AntiNuke => 1.7f,
                        ShotKind.AntiTorpedo => 2,
                        _ when d.Role == Role.Cruiser => d.Faction switch { 1 => 1.9f, 2 => 2.5f, _ => 1 },
                        _ => d.Faction == 2 ? 4 : 1.8f
                    };
                    continue;
                }
                var volley = group switch
                {
                    BatteryGroup.Secondary => secondary,
                    BatteryGroup.Torpedo => torpedo,
                    BatteryGroup.Air => air,
                    _ => main
                };
                if (volley.seconds <= 0) throw new InvalidOperationException($"Missing {group} volley for {d.Id}");
                int count = 0;
                foreach (var other in d.Guns)
                    if (Group(other) == group) count++;
                MatchCycle(gun, volley.damage / count, volley.seconds);
            }
        }

        enum BatteryGroup { Main, Secondary, Torpedo, Air, Defense }

        // Linked barrels already split one firing event in CombatFire. Only
        // successive events and beam pulses need a share of the salvo here.
        internal static void MatchCycle(Gun gun, float damage, float seconds)
        {
            if (gun.ContinuousBeam)
            {
                // The interval describes a damage sample. The mount never enters a reload cycle.
                gun.Salvo = 1;
                gun.Reload = World.Dt;
                gun.Damage = damage / seconds * World.Dt;
                return;
            }
            int ticks = (int)MathF.Round(seconds / World.Dt);
            int gaps = gun.Salvo - 1;
            int interval = (int)MathF.Ceiling((gun.SalvoDelay - .001f) / World.Dt);
            if (gaps > 0 && !gun.Sweeping)
            {
                interval = Math.Max(1, Math.Min(interval, (ticks - 1) / gaps));
                gun.SalvoDelay = interval * World.Dt;
            }

            // A continuous reference laser may have a much shorter cycle than
            // our visible burst. Keep its downtime and match sustained damage.
            int minimum = gun.Sweeping ? (int)MathF.Round(gun.Reload / World.Dt) : 1;
            int reload = Math.Max(minimum, ticks - gaps * interval);
            gun.Reload = reload * World.Dt;
            gun.Damage = damage * (reload + gaps * interval) / (ticks * gun.Salvo);
        }
    }
}
