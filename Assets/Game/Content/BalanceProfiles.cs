using System;

namespace Tide
{
    public static partial class Catalog
    {
        internal const float CommanderReach = 10 * MapScale;

        // FAF 3841. GEU / Brigade / Iskur / Xebyll follow UEF / Cybran / Aeon / Seraphim.
        // Costs and build rates are in simulation seconds. Convert distances just once,
        // using the same world scale as RangeProfiles. Preserve time to cruising speed.
        static void ApplyBalance(Spec d)
        {
            float F(float geu, float brigade, float iskur, float xebyll) =>
                d.Faction switch { 0 => geu, 1 => brigade, 2 => iskur, _ => xebyll };

            void Cost(float mass, float energy, float work, float power = 0, float drain = 0)
            {
                d.Mass = mass;
                d.Energy = energy;
                d.Work = work;
                d.Power = power;
                d.Drain = drain;
            }

            void Move(float speed, float fuel = 0)
            {
                if (d.Speed <= 0) return;
                d.Accel *= speed * MapScale / d.Speed;
                d.Speed = speed * MapScale;
                d.Fuel = fuel;
            }

            void Regen(float rate) => d.Regen = d.Faction == 1 ? rate : 0;
            void Splash(float radius)
            {
                foreach (var gun in d.Guns)
                    if (gun.Hits != Targets.None) gun.Splash = radius * MapScale;
            }

            string id = d.Id.Substring(2);
            switch (id)
            {
                case "commander":
                    // The commander is deployed for free. Its service costs stay separate from construction.
                    Cost(2000, d.Energy, d.Work, 10);
                    d.MassIn = 1;
                    d.EnergyIn = 20;
                    d.MassStore = Setup.InitialMass;
                    d.EnergyStore = Setup.InitialEnergy;
                    d.Reach = CommanderReach;
                    d.Regen = F(10, 18, 10, 10);
                    Move(1.7f);
                    Splash(0);
                    break;
                case "engineer1": Cost(52, 260, 260, 5); Move(1.9f); d.Reach = 5 * MapScale; d.MassStore = 10; break;
                case "engineer2": Cost(130, 650, 650, 13); Move(1.9f); d.Reach = 6 * MapScale; d.MassStore = 20; break;
                case "engineer3": Cost(312, 1560, 1560, 32.5f); Move(1.9f); d.Reach = 7 * MapScale; d.MassStore = 40; break;
                case "deputy3":
                    Cost(F(2100, 2000, 1950, 2400), F(25200, 26400, 27100, 30200), 14400, 56, d.Drain);
                    d.HP = F(16000, 19000, 15000, 15500);
                    d.Regen = F(20, 25, 17, 15);
                    d.MassIn = F(1, 1, 1, 3);
                    d.EnergyIn = F(20, 20, 20, 300);
                    d.MassStore = 275;
                    d.EnergyStore = 500;
                    d.Reach = 10 * MapScale;
                    Move(2.2f);
                    break;

                case "land1": Cost(240, 2100, 300, 20); Regen(9); break;
                case "air1": Cost(210, 2400, 300, 20); Regen(9); break;
                case "naval1": Cost(300, 1500, 300, 20); Regen(10); break;
                case "land2hq": Cost(1410, 11200, 2300, 40); Regen(15); break;
                case "air2hq": Cost(920, 18000, 2300, 40); Regen(15); break;
                case "naval2hq": Cost(2000, 10000, 3200, 90); Regen(40); break;
                case "land3hq": Cost(5220, 47400, 12000, 90); Regen(40); break;
                case "air3hq": Cost(4090, 99400, 12000, 120); Regen(40); break;
                case "naval3hq": Cost(9500, 45000, 21600, 150); Regen(60); break;
                case "land2support": Cost(580, 4800, 1200, 40); Regen(9); break;
                case "air2support": Cost(510, 8000, 1200, 40); Regen(9); break;
                case "naval2support": Cost(1100, 5500, 2000, 90); Regen(20); break;
                case "land3support": Cost(1440, 11600, 3200, 90); Regen(20); break;
                case "air3support": Cost(1510, 34000, 3200, 120); Regen(20); break;
                case "naval3support": Cost(2200, 11000, 10800, 150); Regen(40); break;
                case "cell": Cost(120, 1050, 150, 10); break;
                case "station2":
                    if (d.Faction == 1) Cost(350, 2100, 880, 20);
                    else Cost(525, 2625, 1000, 20);
                    break;
                case "station3":
                    if (d.Faction == 1) Cost(1050, 6300, 1120, 50);
                    else Cost(1050, 5250, 2000, 30);
                    break;
                case "staging1": Cost(175, 2100, 350); break;
                case "staging2": Cost(350, 4200, 700); break;

                case "mex1": Cost(36, 360, 60, 10, 2); d.MassIn = 2; Regen(2); break;
                case "mex2": Cost(900, 5400, 900, 15, 9); d.MassIn = 6; Regen(6); break;
                case "mex3": Cost(4600, 31625, 2875, drain: 54); d.MassIn = 18; Regen(20); break;
                case "gen1": Cost(75, 750, 125); d.EnergyIn = 20; Regen(2); break;
                case "gen2": case "tidal2": Cost(1200, 12000, 2198); d.EnergyIn = 500; Regen(6); break;
                case "gen3": Cost(3240, 57600, 6824); d.EnergyIn = 2500; Regen(20); break;
                case "hydro1": Cost(160, 800, 400); d.EnergyIn = 100; Regen(5); break;
                case "fab2": Cost(200, 4000, 500, drain: 100); d.MassIn = 1; break;
                case "fab3": Cost(4000, 120000, 5000, drain: 1500); d.MassIn = 16; break;
                case "massstore1": Cost(200, 1500, 250); d.MassStore = 500; Regen(3); break;
                case "energystore1": Cost(250, 1200, 200); d.EnergyStore = 10000; break;
                case "radar1": Cost(80, 720, 80, 13, 20); break;
                case "radar2": Cost(180, 3600, 780, 20, 150); break;
                case "omni3": Cost(2400, 30000, 2400, drain: 2000); break;
                case "sonar1": Cost(150, 1250, 125, 13, 20); break;
                case "sonar2": case "mobilesonar2":
                    if (d.Faction == 3) Cost(400, 9600, 1040, drain: 200);
                    else Cost(300, 7200, 780, drain: 100);
                    Move(2.8f);
                    break;
                case "jammer2": case "stealth3":
                    Cost(F(360, 320, 400, 378), F(5400, 4000, 6000, 5670), F(664, 400, 726, 626),
                        drain: F(125, 100, 125, 125));
                    break;

                case "shield2":
                    Cost(F(600, 160, 480, 700), F(6000, 2000, 5760, 7000), F(1150, 700, 950, 1250),
                        F(20, 19.2f, 20, 20), F(200, 100, 150, 250));
                    d.Bubble = F(13, 9, 10, 14) * MapScale;
                    break;
                case "shield3":
                    Cost(F(3300, 4260, 2400, 3600), F(55000, 67666, 44000, 60000), F(5000, 7100, 4097, 5800),
                        drain: F(400, 500, 300, 500));
                    d.Bubble = F(22, 20, 17.5f, 23) * MapScale;
                    break;
                case "wall1": Cost(3, 20, 15); break;
                case "turret1": Cost(250, 2000, 250); Splash(0); break;
                case "turret2":
                    if (d.Faction == 1) Cost(480, 3360, 600);
                    else Cost(540, 3780, 675);
                    Splash(F(2, 0, 2, 0));
                    break;
                case "aaturret1": Cost(150, 1500, 188); Splash(0); break;
                case "aaturret2": Cost(400, 4000, 540); Splash(F(3.5f, 5, 3, 4)); break;
                case "aaturret3": Cost(800, 8000, 1400); Splash(1.5f); break;
                case "torpedo1": Cost(450, 3600, 450); break;
                case "torpedo2": Cost(1080, 9000, 1446); break;
                case "howitzer3":
                    Cost(F(76000, 70000, 79000, 73000), F(1424000, 1313000, 1481000, 1369000),
                        F(121400, 105600, 129500, 113400));
                    Splash(F(6, 9, 5, 7));
                    break;
                case "missile2":
                    Cost(F(800, 850, 700, 825), F(4000, 5100, 3500, 4500), F(800, 850, 700, 700), 80);
                    d.AmmoMax = d.Faction == 1 ? 4 : d.Faction == 3 ? 8 : 6;
                    Splash(2);
                    break;
                case "interceptor2": Cost(280, 3200, 400); break;
                case "silo3": Cost(16500, 412500, 25000, 1500); d.AmmoMax = 5; break;
                case "antinuke3": Cost(7500, 105000, 5841, 1080); d.AmmoMax = 7; break;

                case "scout1":
                    Cost(F(12, 8, 8, 20), F(80, 60, 60, 80), F(60, 60, 60, 90), drain: F(0, 1, 0, 1));
                    Move(F(4.5f, 4.8f, 4.6f, 3.8f));
                    break;
                case "raider1":
                    Cost(F(30, 35, 42, 35), F(120, 140, 165, 140), F(120, 140, 160, 140));
                    Move(F(4.2f, 4, 3.8f, 4));
                    d.HP = F(60, 90, 115, 100);
                    break;
                case "tank1":
                    Cost(F(56, 56, 54, 54), F(266, 273, 270, 270), F(300, 285, 290, 290));
                    Move(F(3.4f, 3.7f, 3, 3.5f));
                    Splash(0);
                    break;
                case "tank2":
                    Cost(F(320, 297, 180, 220), F(1650, 1980, 1080, 1320), F(1420, 1320, 900, 1050));
                    Move(F(3.7f, 3.7f, 4, 4));
                    Splash(0);
                    break;
                case "heavy2":
                    Cost(F(198, 290, 360, 360), F(990, 1500, 1800, 1800), F(880, 1300, 1600, 1600),
                        drain: F(0, 0, 10, 0));
                    Move(F(3.1f, 2.9f, 2.7f, 2.6f));
                    if (d.Faction == 2) { d.Shield = 1500; d.Recharge = 2; }
                    Splash(0);
                    break;
                case "heavy3":
                    Cost(F(1280, 1280, 840, 840), F(14000, 14000, 9600, 9600), F(4800, 4800, 3600, 3600),
                        drain: F(0, 0, 30, 0));
                    Move(F(2.2f, 2.4f, 2.95f, 2.85f));
                    Splash(0);
                    if (d.Faction == 3) d.Guns[0].Splash = 1.2f * MapScale;
                    break;
                case "arty1":
                    Cost(F(36, 36, 36, 54), 180, F(200, 200, 200, 290), drain: d.Drain);
                    Move(F(2.8f, 2.9f, 2.7f, 2.7f));
                    Splash(F(1, 2, .5f, 1.5f));
                    break;
                case "arty2": Cost(180, 1350, 800); Move(F(2.9f, 3, 2.8f, 2.95f)); Splash(d.Faction == 3 ? .5f : 1); break;
                case "arty3":
                    Cost(800, 8000, 4300);
                    Move(2.2f);
                    d.HP = F(950, 850, 900, 925);
                    d.Guns[0].SetRange(90 * MapScale, d.Guns[0].Min);
                    Splash(F(4, 6, 3, 5));
                    MatchCycle(d.Guns[0], F(750, 450, 1425, 700), F(10, 6.7f, 20, 10));
                    break;
                case "aa1": Cost(55, 275, 220); Move(F(3.3f, 2.9f, 2.8f, 3.4f)); Splash(0); break;
                case "aa2": Cost(160, 800, 800); Move(F(3.1f, 2.9f, 2.7f, 2.6f)); Splash(4); break;
                case "aa3":
                    Cost(F(600, 600, 600, 720), F(7500, 7500, 7500, 9600), F(3000, 3000, 3000, 3600));
                    Move(F(3.5f, 3.6f, 3.3f, 3.4f));
                    break;
                case "mobileshield2":
                    if (d.Shield > 0)
                    {
                        Cost(220, F(900, 900, 1080, 900), F(660, 660, 792, 660), drain: F(80, 80, 55, 80));
                        d.Bubble = F(8.5f, 8.5f, 7.5f, 10) * MapScale;
                    }
                    else Cost(160, 1600, 800, drain: d.Drain);
                    Move(F(3.5f, 3.5f, 4, 4));
                    break;
                case "mobileradar2": case "mobilejammer2": Cost(160, 1600, 800, drain: 40); Move(4); break;
                case "assault3":
                    switch (d.Faction)
                    {
                        case 0: Cost(1280, 14000, 4800); Move(2.2f); break;
                        case 1: Cost(480, 5250, 2400); Move(3.8f); d.HP = 3000; break;
                        case 2:
                            Cost(700, 25000, 4950);
                            Move(2.3f);
                            d.HP = 500;
                            MatchCycle(d.Guns[0], 950, 6.7f);
                            break;
                        default: Cost(1280, 14000, 4800); Move(3.4f); break;
                    }
                    break;
                case "specialist2":
                    switch (d.Faction)
                    {
                        case 0:
                            Cost(225, 1000, 1000, 17.5f, 15);
                            d.HP = 1040;
                            d.MassStore = 30;
                            d.EnergyStore = 200;
                            Move(3);
                            break;
                        case 1: Cost(270, 8850, 1600); Move(13, 400); break;
                        case 2: Cost(420, 4800, 3600); Move(3.5f); break;
                        default: Cost(190, 1300, 700); Move(3.8f); break;
                    }
                    break;

                case "airscout1": Cost(40, 580, 200); Move(19, 500); break;
                case "airradar2": Cost(160, 5400, 800, drain: d.Drain); Move(18, 800); break;
                case "airscout3": Cost(195, 7500, 900); Move(27, d.Faction == 1 ? 1000 : 1500); break;
                case "fighter1": Cost(50, 2250, 500); Move(15, 300); Splash(0); break;
                case "fighter2":
                    if (d.Faction == 3) { Cost(500, 10000, 2700); Move(11, 600); }
                    else
                    {
                        Cost(F(360, 420, 235, 420), F(12600, 8400, 6750, 8400), F(2800, 2400, 1800, 2400), drain: d.Drain);
                        Move(d.Faction == 2 ? 18 : 15, 500);
                    }
                    Splash(0);
                    break;
                case "fighter3" when d.Role == Role.Gunship:
                    Cost(1500, 65000, 6300, drain: 50); Move(10, 800); break;
                case "fighter3":
                    Cost(450, 51200, 3840, drain: d.Faction == 1 ? 30 : 0);
                    Move(22, 1000);
                    Splash(0);
                    break;
                case "bomber1": Cost(90, 2050, 500); Move(10, 400); Splash(F(3, 3, 4, 4)); break;
                case "bomber3":
                    Cost(1750, 180000, 12000, drain: F(25, 150, 0, 0));
                    Move(17, d.Faction == 1 ? 1000 : 1500);
                    Splash(F(5.5f, 6.5f, 5.25f, 6));
                    break;
                case "strike2":
                    if (d.Faction == 0) Cost(360, 12600, 2800);
                    else Cost(420, 8400, 2400);
                    Move(15, 500);
                    d.HP = F(1200, 1100, 1000, 1000);
                    break;
                case "torpedobomber2": case "navalbomber2": Cost(270, 8000, 1600); Move(15, 600); break;
                case "gunship2":
                    Cost(F(192, 270, 270, 500), F(3840, 5400, 5400, 10000), F(1280, 1800, 1800, 2700));
                    Move(F(13.5f, 12, 12, 11), d.Faction == 3 ? 600 : 400);
                    break;
                case "gunship3":
                    if (d.Faction == 2) Cost(1200, 64000, 6000);
                    else Cost(1500, 65000, 6300, drain: F(25, 50, 0, 0));
                    d.HP = F(6000, 5900, 6000, 6000);
                    Move(10, 800);
                    break;
                case "transport1": Cost(120, 4800, 800); Move(10.75f, 800); break;
                case "transport2": Cost(330, 13200, 2640); Move(14.5f, 800); break;

                case "frigate1":
                    Cost(F(280, 250, 290, 270), F(2800, 2500, 2900, 2700), F(1400, 1250, 1450, 1350),
                        drain: d.Faction == 0 ? 5 : 0);
                    Move(6);
                    break;
                case "submarine1": Cost(360, 2880, 1440); Move(6); break;
                case "submarine2": Cost(1100, 8800, 4400, drain: d.Faction == 1 ? 45 : 0); Move(6.5f); break;
                case "destroyer2": Cost(2250, 15000, 10000); Move(d.Faction == 0 ? 5.5f : 5); break;
                case "cruiser2": Cost(2000, 18000, 8000); Move(4.5f); break;
                case "battleship3":
                    Cost(F(10000, 8000, 9500, 9000), F(62000, 54000, 58000, 54000), F(31600, 25200, 30300, 28800),
                        drain: d.Drain);
                    Move(F(2.75f, 3.2f, 3.7f, 3.2f));
                    break;
                case "battlecruiser3": Cost(7000, 60000, 25200); Move(4.25f); break;
                case "carrier3":
                    Cost(F(4000, 3600, 4000, 4400), F(40000, 36000, 40000, 44000), F(12000, 10800, 12000, 13200),
                        d.Factory == Branch.None ? 0 : 120);
                    Move(3);
                    break;
                case "missilesub3":
                    Cost(d.Faction == 1 ? 10500 : 9500, 152000, 20000, 1080, d.Faction == 1 ? 200 : 0);
                    d.AmmoMax = 3;
                    Move(3.3f);
                    break;
                case "escort3":
                    switch (d.Faction)
                    {
                        case 0: Cost(900, 9000, 3600, drain: 100); Move(5); d.Shield = 5500; d.Recharge = 80; break;
                        case 1: Cost(4000, 40000, 16000); Move(3); d.HP = 7500; break;
                        default: Cost(3000, 24000, 14400); Move(4.8f); break;
                    }
                    break;

                // Match experimental roles after the faction-specific conversions.
                case "bastion4":
                    Cost(28000, 350000, 47500, 135, 600);
                    d.MassStore = 200;
                    d.EnergyStore = 1000;
                    d.Regen = 20;
                    Move(1.75f);
                    break;
                case "breakwater4": Cost(25000, 400000, 40000, 225); Move(2.5f); break;
                case "bomber4" when d.Role == Role.Transport: Cost(1400, 52500, 5250, drain: 400); Move(17.5f, 800); break;
                case "bomber4": Cost(48000, 1920000, 67500); Move(18); d.Regen = 25; break;
                case "supergun4":
                    if (d.Faction == 0) Cost(202500, 5400000, 100000);
                    else Cost(224775, 5994000, 300000);
                    break;
                case "walker4" when d.Faction == 1: Cost(20000, 260000, 27500, drain: 400); Move(2.5f); d.Regen = 10; break;
                case "walker4": Cost(26500, 330000, 46875); Move(2.5f); d.Regen = 20; break;
                case "carrier4": Cost(12000, 150000, 20500, 180); Move(3.3f); break;
                case "missile4": case "omni4": Cost(4800, 60000, 1195, drain: 3000); break;
                case "ark4": Cost(25000, 400000, 40000, 225, d.Drain); Move(2.5f); break;
                case "flyingcarrier4": Cost(42750, 1453500, 48094, 180, 500); Move(8); d.Regen = 15; break;
                case "silo4": Cost(3000, 48000, 2575, drain: 5000); d.EnergyStore = 10000; break;
                case "behemoth4": Cost(27500, 343750, 51500); Move(2.4f); d.Regen = 10; break;
                case "gunship4": Cost(29000, 812000, 48000, drain: 600); Move(9); d.Regen = 75; break;
                case "reactor4":
                    Cost(250200, 7506000, 325000);
                    // A finite output keeps the local economy and overflow accounting intact.
                    d.MassIn = 1000;
                    d.EnergyIn = 100000;
                    d.EnergyStore = 100000;
                    break;
                default: throw new InvalidOperationException($"Missing balance profile for {d.Id}");
            }

            if (d.Role == Role.Factory && id != "cell") d.MassStore = 80 << (d.Tier - 1);
        }
    }
}
