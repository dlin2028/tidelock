namespace Tide
{
    public static partial class Catalog
    {
        static void ApplyFactionBalance(Spec d)
        {
            // Armor resists light tank fire regardless of the projectile or the original mount range.
            if (d.Tier == 1 && d.Role == Role.Tank)
                foreach (Gun gun in d.Guns) gun.LightAntiSurface = true;

            switch (d.Id)
            {
                // Faster bolts give the short-range tanks a chance to hit moving skimmers.
                case "0.tank1":
                    d.Guns[0].Speed = 35 * MapScale;
                    MatchCycle(d.Guns[0], 26, 1);
                    break;
                case "1.tank1":
                    d.Guns[0].Speed = 35 * MapScale;
                    MatchCycle(d.Guns[0], 9, .3f);
                    break;
                case "2.tank1":
                    d.Guns[0].SetRange(23 * MapScale);
                    break;

                case "0.heavy2":
                    MatchCycle(d.Guns[0], 135, 2.4f);
                    break;
                case "1.tank2":
                    d.HP = 1550;
                    break;
                case "1.heavy2":
                    d.HP = 2100;
                    MatchCycle(d.Guns[0], 195, 2.4f);
                    break;
                case "2.tank2":
                    d.Guns[0].SetRange(21 * MapScale);
                    d.HP = 850;
                    d.Mass = 210;
                    d.Work = 1050;
                    break;
                case "2.heavy2":
                    d.Shield = 900;
                    MatchCycle(d.Guns[0], 270, 3);
                    break;
                case "2.mobileshield2":
                    d.Shield = 2300;
                    break;
                case "3.heavy2":
                    d.Guns[0].SetRange(24 * MapScale);
                    break;

                case "1.heavy3":
                    MatchCycle(d.Guns[0], 1300, 3.2f);
                    break;
                case "2.heavy3":
                case "3.heavy3":
                    d.Mass = 940;
                    d.Work = 4000;
                    if (d.Faction == 3) MatchCycle(d.Guns[0], 950, 3.4f);
                    break;
                // Brigade's escort splits its armament between aircraft and submarines.
                case "1.fighter3":
                    d.Mass = 1100;
                    d.Work = 5400;
                    MatchCycle(d.Guns[0], 350, 1);
                    break;

                // Use every main turret when changing a naval battery's cycle.
                case "0.submarine2":
                    d.Guns[0].Salvo = 2;
                    d.Guns[0].SalvoDelay = .4f;
                    MatchCycle(d.Guns[0], 420, 4);
                    break;
                case "0.destroyer2":
                    foreach (var gun in d.Guns)
                        if (gun.Deck.Main)
                        {
                            gun.SetRange(75 * MapScale);
                            gun.Speed = 45 * MapScale;
                        }
                    MatchCycle(d.Guns[1], 320, 4);
                    break;
                case "0.battleship3":
                    foreach (var gun in d.Guns)
                        if (gun.Deck.Main) MatchCycle(gun, 3600, 20);
                    break;
                case "2.destroyer2":
                    foreach (var gun in d.Guns)
                        if (gun.Deck.Main) MatchCycle(gun, 425, 5);
                    break;
                case "2.battleship3":
                    foreach (var gun in d.Guns)
                        if (gun.Deck.Main) MatchCycle(gun, 750, 6);
                    break;

                case "0.bastion4":
                    d.HP = 27500;
                    break;
                case "1.walker4":
                    d.HP = 52000;
                    break;
                case "0.breakwater4":
                    // The main battery cannot fire submerged. Stagger shots past torpedo screens.
                    d.Guns[1].Salvo = 6;
                    d.Guns[1].SalvoDelay = .2f;
                    MatchCycle(d.Guns[1], 3600, 6);
                    break;
                case "2.ark4":
                    d.Guns[0].SetRange(75 * MapScale);
                    d.Guns[0].Splash = 2 * MapScale;
                    break;
                case "2.flyingcarrier4":
                    // Keep 3,330 sustained DPS without front-loading a full sweep into eight pulses.
                    d.Guns[0].BeamTicks = int.MaxValue;
                    d.Guns[0].Splash = 2 * MapScale;
                    MatchCycle(d.Guns[0], 333, .1f);
                    break;
            }
        }

        static void BrigadeShieldStages(System.Collections.Generic.Dictionary<string, Spec> specs)
        {
            var first = specs["1.shield2"];
            var last = specs["1.shield3"];
            last.UpgradeOnly = true;
            last.Name = "Silence Vault V";
            var previous = first;
            Stage("1.shieldII", "Quiet Cover II", 460, 5000, 775, 21, 200, 7000, 88, 22, 11);
            Stage("1.shieldIII", "Quiet Cover III", 1260, 17000, 2200, 29.3f, 300, 10000, 112, 25, 14);
            Stage("1.shieldIV", "Silence Vault IV", 2460, 41000, 3515, 50.7f, 400, 13000, 130, 25, 17, true);
            previous.Upgrade = last.Id;

            void Stage(string id, string name, float mass, float energy, float work, float power, float drain,
                float capacity, float recharge, float restart, float radius, bool direct = false)
            {
                var stage = (direct ? last : first).ShieldStage(id, name, !direct);
                stage.Mass = mass;
                stage.Energy = energy;
                stage.Work = work;
                stage.Power = power;
                stage.Drain = drain;
                stage.Shield = capacity;
                stage.Recharge = recharge;
                stage.ShieldRestart = restart;
                stage.Bubble = radius * MapScale;
                previous.Upgrade = id;
                specs.Add(id, stage);
                previous = stage;
            }
        }

        // Patch 3841. Keep distances and velocities in reference units until assignment.
        // Match the primary battery to the closest role and retain unique secondary mounts.
        static void ApplySimulationProfile(Spec d)
        {
            void Drive(float degrees, float acceleration)
            {
                d.Turn = degrees;
                d.Accel = acceleration * MapScale;
            }

            void Flight(float turn, float minimum, float breakOff)
            {
                d.Turn = turn * UnityEngine.Mathf.Rad2Deg;
                d.MinAirspeed = minimum * MapScale;
                d.BreakOff = breakOff * MapScale;
            }

            void Shield(float capacity, float rate, float delay, float restart)
            {
                d.Shield = capacity;
                d.Recharge = rate;
                d.ShieldDelay = delay;
                d.ShieldRestart = restart;
            }

            void Battery(float velocity, float traverse, float spread, float radius)
            {
                if (d.Guns.Length == 0) return;
                foreach (var gun in d.Guns)
                {
                    if (gun != d.Guns[0] && !gun.Deck.Main) continue;
                    if (traverse > 0) gun.Traverse = traverse;
                    if (velocity >= 10 && gun.Kind is ShotKind.Bolt or ShotKind.Shell)
                        gun.Speed = velocity * MapScale;
                    gun.Spread = spread;
                    gun.Splash = radius * MapScale;
                }
            }

            void Charge(float energy, float rate)
            {
                d.Guns[0].ChargeCost = energy;
                d.Guns[0].ChargeRate = rate;
            }

            void Nuclear(float outerDamage)
            {
                var gun = d.Guns[0];
                gun.InnerRadius = 30 * MapScale;
                gun.Splash = 40 * MapScale;
                gun.OuterDamage = outerDamage;
            }

            foreach (var gun in d.Guns) gun.ReferenceBallistics = true;
            switch (d.Id)
            {
                case "0.commander": case "1.commander": case "2.commander": case "3.commander":
                    d.StagedEngineering = true; Drive(90, 1.7f); Battery(35, 90, 0, 0); break;
                case "0.land1": case "0.land2hq": case "0.land3hq": case "0.land2support":
                case "0.land3support": case "0.air1": case "0.air2hq": case "0.air3hq":
                case "0.air2support": case "0.air3support": case "0.gen3": case "2.land1":
                case "2.land2hq": case "2.land3hq": case "2.land2support": case "2.land3support":
                case "2.air1": case "2.air2hq": case "2.air3hq": case "2.air2support":
                case "2.air3support": case "2.gen3": case "3.land1": case "3.land2hq":
                case "3.land3hq": case "3.land2support": case "3.land3support": case "3.air1":
                case "3.air2hq": case "3.air3hq": case "3.air2support": case "3.air3support":
                case "3.gen3":
                    d.AdjacencySize = 16; d.Regen = 0; break;
                case "0.naval1": case "0.naval2hq": case "0.naval3hq": case "0.naval2support":
                case "0.naval3support": case "2.naval1": case "2.naval2hq": case "2.naval3hq":
                case "2.naval2support": case "2.naval3support": case "3.naval1": case "3.naval2hq":
                case "3.naval3hq": case "3.naval2support": case "3.naval3support":
                    d.AdjacencySize = 24; d.Regen = 0; break;
                case "0.engineer1": case "1.engineer1": case "2.engineer1": case "3.engineer1":
                    Drive(180, 3.8f); d.Regen = 0; break;
                case "0.engineer2":
                    Drive(150, 3.8f); d.Regen = 0; break;
                case "0.engineer3":
                    Drive(120, 3.8f); d.Regen = 0; break;
                case "0.shield2":
                    d.AdjacencySize = 12; d.Regen = 0; Shield(9000, 120, 3, 23); break;
                case "0.shield3":
                    d.AdjacencySize = 12; d.Regen = 0; Shield(17000, 131, 3, 23); break;
                case "0.scout1":
                    Drive(90, 4.5f); d.Regen = 0; Battery(25, 360, 0, 0); break;
                case "0.tank1":
                    Drive(90, 3.4f); d.Regen = 0; Battery(25, 100, 0, 0); break;
                case "0.arty1":
                    Drive(90, 2.8f); d.Regen = 0; Battery(14, 70, 0.5f, 1); break;
                case "0.aa1":
                    Drive(80, 3.3f); d.Regen = 0; Battery(45, 180, 0, 0); break;
                case "0.tank2":
                    Drive(90, 3.7f); d.Regen = 0; Battery(60, 90, 0, 0); break;
                case "0.heavy2":
                    Drive(90, 3.1f); d.Regen = 0; Battery(30, 90, 0, 0); break;
                case "0.heavy3":
                    Drive(70, 2.2f); d.Regen = 0; Battery(36, 90, 0, 0); break;
                case "0.arty2":
                    Drive(90, 2.9f); d.Regen = 0; break;
                case "0.aa2":
                    Drive(90, 3.1f); d.Regen = 0; Battery(20, 180, 2.5f, 4); break;
                case "0.aa3":
                    Drive(100, 3.5f); d.Regen = 0; break;
                case "0.mobileshield2":
                    Drive(120, 3.5f); d.Regen = 0; break;
                case "1.mobileshield2":
                    Drive(120, 3.5f); d.Regen = 0; Shield(3000, 55, 3, 24); break;
                case "0.mobileradar2": case "0.mobilejammer2": case "1.mobileradar2": case "1.mobilejammer2":
                case "2.mobileradar2": case "2.mobilejammer2": case "3.mobileradar2": case "3.mobilejammer2":
                    Drive(120, 4); break;
                case "0.airscout1": case "1.airscout1": case "2.airscout1": case "3.airscout1":
                    Flight(0.8f, 17, 0); d.Regen = 0; break;
                case "0.airradar2": case "1.airradar2": case "2.airradar2": case "3.airradar2":
                    Flight(0.8f, 25, 0); break;
                case "0.airscout3": case "1.airscout3": case "2.airscout3": case "3.airscout3":
                    Flight(0.8f, 25, 0); d.Regen = 0; break;
                case "0.fighter1": case "1.fighter1": case "2.fighter1": case "3.fighter1":
                    Flight(1.7f, 10, 10); d.Regen = 0; Battery(90, 360, 0, 0); break;
                case "0.fighter2": case "1.fighter2":
                    Flight(1.5f, 10, 5); d.Regen = 0; break;
                case "0.fighter3": case "2.fighter3": case "3.fighter3":
                    Flight(1.9f, 8, 15); d.Regen = 0; Battery(90, 360, 0, 0); break;
                case "0.bomber1": case "1.bomber1": case "2.bomber1": case "3.bomber1":
                    Flight(1.5f, 10, 32); d.Regen = 0; break;
                case "0.bomber3": case "1.bomber3": case "2.bomber3": case "3.bomber3":
                    Flight(1.2f, 15, 50); d.Regen = 0; break;
                case "0.gunship2": case "0.transport1": case "1.gunship2": case "1.transport1":
                case "2.gunship2": case "2.transport1": case "3.fighter2": case "3.gunship2":
                case "3.transport1": case "2.gunship3":
                    d.Regen = 0; break;
                case "0.torpedobomber2": case "0.navalbomber2": case "1.torpedobomber2": case "1.navalbomber2":
                case "2.torpedobomber2": case "2.navalbomber2": case "3.torpedobomber2": case "3.navalbomber2":
                    Flight(1, 13, 45); d.Regen = 0; break;
                case "0.transport2":
                    d.Regen = 0; Battery(80, 90, 0, 0); break;
                case "0.frigate1": case "1.frigate1":
                    Drive(60, 6); d.Regen = 0; Battery(30, 90, 0.2f, 1); break;
                case "0.submarine1": case "1.submarine1": case "2.submarine1": case "3.submarine1":
                    Drive(80, 6); d.Regen = 0; break;
                case "0.submarine2": case "1.submarine2": case "2.submarine2": case "3.submarine2":
                    Drive(80, 6.5f); d.Regen = 0; break;
                case "0.destroyer2":
                    Drive(55, 5.5f); d.Regen = 0; Battery(30, 90, 0.35f, 1); break;
                case "0.cruiser2":
                    Drive(40, 4.5f); d.Regen = 0; break;
                case "0.battleship3":
                    Drive(27.5f, 2.75f); d.Regen = 0; Battery(30, 25, 0.3f, 2); break;
                case "0.battlecruiser3": case "1.battlecruiser3": case "2.battlecruiser3": case "3.battlecruiser3":
                    Drive(35, 4.25f); Battery(0, 90, 0, 1); break;
                case "0.carrier3": case "1.carrier3": case "2.carrier3": case "3.carrier3":
                    Drive(30, 3); d.Regen = 0; break;
                case "0.missilesub3": case "1.missilesub3": case "2.missilesub3": case "3.missilesub3":
                    Drive(50, 3.3f); d.Regen = 0; Nuclear(3000); break;
                case "0.mobilesonar2": case "0.sonar1": case "0.sonar2": case "0.wall1":
                case "0.torpedo1": case "1.mobilesonar2": case "1.sonar1": case "1.sonar2":
                case "1.wall1": case "1.torpedo1": case "2.mobilesonar2": case "2.sonar1":
                case "2.sonar2": case "2.wall1": case "2.torpedo1": case "3.sonar1":
                case "3.wall1": case "3.torpedo1":
                    d.AdjacencySize = 2; d.Regen = 0; break;
                case "0.tidal2": case "0.staging2": case "1.tidal2": case "1.staging2":
                case "2.tidal2": case "2.staging2": case "3.tidal2": case "3.staging2":
                    d.AdjacencySize = 12; break;
                case "0.mex1": case "0.mex2": case "0.mex3": case "0.gen1":
                case "0.fab2": case "0.massstore1": case "0.energystore1": case "0.radar1":
                case "0.radar2": case "0.omni3": case "0.missile2": case "0.interceptor2":
                case "1.fab2": case "1.energystore1": case "1.radar1": case "1.radar2":
                case "1.omni3": case "1.missile2": case "1.interceptor2": case "2.mex1":
                case "2.mex2": case "2.mex3": case "2.gen1": case "2.fab2":
                case "2.massstore1": case "2.energystore1": case "2.radar1": case "2.radar2":
                case "2.omni3": case "2.missile2": case "2.interceptor2": case "3.mex1":
                case "3.mex2": case "3.mex3": case "3.gen1": case "3.fab2":
                case "3.massstore1": case "3.energystore1": case "3.radar1": case "3.radar2":
                case "3.omni3": case "3.missile2": case "3.interceptor2":
                    d.AdjacencySize = 4; d.Regen = 0; break;
                case "0.gen2": case "0.hydro1": case "0.fab3": case "0.staging1":
                case "0.jammer2": case "0.stealth3": case "1.fab3": case "1.staging1":
                case "1.jammer2": case "1.stealth3":
                case "2.gen2": case "2.hydro1": case "2.fab3": case "2.staging1":
                case "2.jammer2": case "2.stealth3": case "3.gen2":
                case "3.hydro1": case "3.fab3": case "3.staging1": case "3.jammer2":
                case "3.stealth3":
                    d.AdjacencySize = 12; d.Regen = 0; break;
                case "0.station2": case "0.station3": case "1.station2": case "1.station3":
                case "2.station2": case "2.station3": case "3.station2": case "3.station3":
                    d.AdjacencySize = 4; break;
                case "0.turret1": case "1.turret1": case "2.turret1": case "3.turret1":
                    d.AdjacencySize = 2; d.Regen = 0; Battery(35, 180, 0, 0); break;
                case "0.turret2":
                    d.AdjacencySize = 4; d.Regen = 0; Battery(35, 130, 0.1f, 2); break;
                case "0.aaturret1": case "1.aaturret1": case "2.aaturret1": case "3.aaturret1":
                    d.AdjacencySize = 2; d.Regen = 0; Battery(45, 180, 0, 0); break;
                case "0.aaturret2":
                    d.AdjacencySize = 4; d.Regen = 0; Battery(35, 180, 2, 3.5f); break;
                case "0.aaturret3": case "1.aaturret3": case "2.aaturret3":
                    d.AdjacencySize = 4; d.Regen = 0; Battery(45, 180, 0, 1.5f); break;
                case "0.torpedo2": case "0.antinuke3": case "1.torpedo2": case "1.antinuke3":
                case "2.torpedo2": case "2.antinuke3": case "3.torpedo2": case "3.antinuke3":
                    d.AdjacencySize = 6; d.Regen = 0; break;
                case "0.howitzer3":
                    d.AdjacencySize = 16; d.Regen = 0; Battery(75, 3, 0.467f, 6); Charge(16000, 4000); break;
                case "0.silo3": case "1.silo3": case "2.silo3": case "3.silo3":
                    d.AdjacencySize = 12; d.Regen = 0; Nuclear(500); break;
                case "0.bastion4":
                    Drive(30, 1.75f); d.Regen = 20;
                    Shield(20000, 200, 1, 75); d.Bubble = 12 * MapScale;
                    Battery(25, 50, 1.1f, 3);
                    d.Guns[1].Speed = d.Guns[3].Speed = 60 * MapScale;
                    break;
                case "0.breakwater4":
                    Drive(35, 2.5f); d.HP = 60000;
                    d.Guns[0].SetRange(150 * MapScale);
                    MatchCycle(d.Guns[0], 10000, 12.5f);
                    d.Guns[1].SetRange(65 * MapScale);
                    d.Guns[1].Splash = 1.5f * MapScale;
                    MatchCycle(d.Guns[1], 2100, 6);
                    Battery(35, 40, 0.2f, 5); break;
                case "0.bomber4":
                    // Kingspan is an unarmed T4 airlift. Give it room for a full armoured group.
                    d.Mass = 5600; d.Energy = 210000; d.Work = 12000;
                    d.Capacity = 24; d.HP = 13500; d.Regen = 0;
                    Shield(6000, 60, 1, 35);
                    d.Description = "Carry up to 24 cargo slots of ground units under a personal shield. Escort it over contested ground.";
                    break;
                case "0.supergun4":
                    d.AdjacencySize = 20; d.Regen = 0; Battery(150, 6, 0.25f, 5); Charge(15000, 10714); break;
                case "1.land1": case "1.land2support": case "1.air1": case "1.air2support":
                    d.AdjacencySize = 16; d.Regen = 9; break;
                case "1.land2hq": case "1.air2hq":
                    d.AdjacencySize = 16; d.Regen = 15; break;
                case "1.land3hq": case "1.air3hq":
                    d.AdjacencySize = 16; d.Regen = 40; break;
                case "1.land3support": case "1.air3support": case "1.gen3":
                    d.AdjacencySize = 16; d.Regen = 20; break;
                case "1.naval1":
                    d.AdjacencySize = 24; d.Regen = 10; break;
                case "1.naval2hq": case "1.naval3support":
                    d.AdjacencySize = 24; d.Regen = 40; break;
                case "1.naval3hq":
                    d.AdjacencySize = 24; d.Regen = 60; break;
                case "1.naval2support":
                    d.AdjacencySize = 24; d.Regen = 20; break;
                case "1.engineer2": case "2.engineer2": case "3.engineer2":
                    Drive(160, 3.8f); d.Regen = 0; break;
                case "1.engineer3": case "2.engineer3": case "3.engineer3":
                    Drive(140, 3.8f); d.Regen = 0; break;
                case "1.shield2":
                    d.AdjacencySize = 12; d.Regen = 0; Shield(4000, 45, 3, 20); break;
                case "1.shield3":
                    d.AdjacencySize = 12; d.Regen = 0; Shield(16500, 140, 3, 22); break;
                case "1.scout1":
                    Drive(180, 4.8f); d.Regen = 0; break;
                case "1.tank1":
                    Drive(80, 3.6f); d.Regen = 0; d.Guns[0].Kind = ShotKind.Bolt; d.Guns[0].Turn = 0; d.Guns[0].Salvo = 1; MatchCycle(d.Guns[0], 8, .3f); Battery(25, 100, 0, 0); break;
                case "1.arty1":
                    Drive(90, 2.9f); d.Regen = 0; Battery(14, 70, 1.35f, 2); break;
                case "1.aa1":
                    Drive(90, 2.9f); d.Regen = 0; Battery(20, 180, 1.5f, 0); break;
                case "1.tank2":
                    Drive(90, 3.7f); d.Regen = 0; Battery(15, 90, 0, 0); break;
                case "1.heavy2":
                    Drive(90, 2.9f); d.Regen = 0; Battery(100, 90, 0, 0); break;
                case "1.heavy3":
                    Drive(75, 2.4f); d.Regen = 0; Battery(38, 90, 0, 0); break;
                case "1.arty2":
                    Drive(90, 3); d.Regen = 0; break;
                case "1.aa2":
                    Drive(90, 2.9f); d.Regen = 0; Battery(20, 180, 2.5f, 4); break;
                case "1.aa3":
                    Drive(120, 3.6f); d.Regen = 0; break;
                case "1.fighter3":
                    Drive(100, 10); d.Regen = 0; Battery(35, 180, 0, 0); break;
                case "1.transport2":
                    d.Regen = 0; Battery(20, 90, 0, 0); break;
                case "1.destroyer2":
                    Drive(50, 5); d.Regen = 0; Battery(30, 90, 0.3f, 1); break;
                case "1.cruiser2":
                    Drive(40, 4.5f); d.Regen = 0; Battery(30, 90, 0.3f, 1); break;
                case "1.battleship3":
                    Drive(30, 3); d.Regen = 0; Battery(30, 45, 0.3f, 2); break;
                case "1.mex1": case "1.gen1":
                    d.AdjacencySize = 4; d.Regen = 2; break;
                case "1.mex2":
                    d.AdjacencySize = 4; d.Regen = 6; break;
                case "1.mex3":
                    d.AdjacencySize = 4; d.Regen = 20; break;
                case "1.gen2":
                    d.AdjacencySize = 12; d.Regen = 6; break;
                case "1.hydro1":
                    d.AdjacencySize = 12; d.Regen = 5; break;
                case "1.massstore1":
                    d.AdjacencySize = 4; d.Regen = 3; break;
                case "1.turret2":
                    d.AdjacencySize = 4; d.Regen = 0; Battery(100, 120, 0, 0); break;
                case "1.aaturret2":
                    d.AdjacencySize = 4; d.Regen = 0; Battery(30, 180, 4, 5); break;
                case "1.howitzer3":
                    d.AdjacencySize = 16; d.Regen = 0; Battery(75, 3, 0.646f, 9); Charge(14000, 3500); break;
                case "1.missile4":
                    d.AdjacencySize = 12; d.HP = 3000; d.Veil = 80 * MapScale; d.Jamming = 140 * MapScale; break;
                case "1.omni4":
                    d.AdjacencySize = 12; d.HP = 3000; break;
                case "2.silo4":
                    d.AdjacencySize = 12; d.HP = 2500; d.Vision = 160 * MapScale; d.Omni = 60 * MapScale; break;
                case "1.walker4":
                    Drive(25, 2.5f); d.Regen = 10; Battery(0, 40, 0, 2);
                    d.Guns[1].Splash = .5f * MapScale;
                    break;
                case "1.carrier4":
                    Drive(18, 2.8f);
                    d.Guns[1].Splash = 2 * MapScale;
                    break;
                case "2.shield2":
                    d.AdjacencySize = 12; d.Regen = 0; Shield(11000, 138, 3, 24); break;
                case "2.shield3":
                    d.AdjacencySize = 12; d.Regen = 0; Shield(18000, 150, 3, 24); break;
                case "2.scout1":
                    Drive(90, 4.6f); d.Regen = 0; Battery(25, 360, 0, 0); break;
                case "2.tank1":
                    Drive(310, 3); d.Regen = 0; Battery(25, 60, 0, 0); break;
                case "2.arty1":
                    Drive(90, 2.7f); d.Regen = 0; Battery(14, 70, 0.35f, 0.5f); break;
                case "2.aa1":
                    Drive(80, 2.8f); d.Regen = 0; Battery(45, 240, 0.2f, 0); break;
                case "2.tank2":
                    Drive(90, 4); d.Regen = 0; Battery(45, 135, 0, 0); break;
                case "2.heavy2":
                    Drive(90, 2.7f); d.Regen = 0; Shield(1500, 2, 3, 75); Battery(30, 75, 0, 0); break;
                case "2.heavy3":
                    Drive(130, 3.3f); d.Regen = 0; Shield(1000, 30, 2, 30); Battery(40, 180, 0, 0); break;
                case "2.arty2":
                    Drive(90, 2.8f); d.Regen = 0; break;
                case "2.aa2":
                    Drive(120, 2.7f); d.Regen = 0; Battery(20, 180, 2.5f, 4); break;
                case "2.aa3":
                    Drive(120, 3.3f); d.Regen = 0; break;
                case "2.mobileshield2":
                    Drive(150, 4); d.Regen = 0; Shield(3500, 58, 3, 26); break;
                case "2.fighter2":
                    Flight(1.8f, 8, 10); d.Regen = 0; break;
                case "2.transport2":
                    d.Regen = 0; Battery(35, 360, 0, 0); break;
                case "2.frigate1": case "3.frigate1":
                    Drive(60, 6); d.Regen = 0; Battery(30, 90, 0.1f, 1); break;
                case "2.destroyer2":
                    Drive(50, 5); d.Regen = 0; Battery(30, 100, 0.2f, 1.4f); break;
                case "2.cruiser2":
                    Drive(40, 4.5f); d.Regen = 0; Battery(40, 90, 0.5f, 1); break;
                case "2.battleship3":
                    Drive(40, 3.7f); d.Regen = 0; Battery(50, 60, 0.2f, 2); break;
                case "2.turret2":
                    d.AdjacencySize = 4; d.Regen = 0; Battery(45, 120, 0.1f, 2); break;
                case "2.aaturret2":
                    d.AdjacencySize = 4; d.Regen = 0; Battery(35, 180, 1.5f, 3); break;
                case "2.howitzer3":
                    d.AdjacencySize = 16; d.Regen = 0; Battery(75, 3, 0.35f, 5); Charge(17000, 4250); break;
                case "2.ark4":
                    Drive(35, 2.5f); d.Regen = 0;
                    Battery(35, 40, 0.2f, 5);
                    d.Guns[1].Splash = 1.5f * MapScale;
                    MatchCycle(d.Guns[1], 2100, 6);
                    break;
                case "2.flyingcarrier4":
                    Drive(20, 1); d.Regen = 15;
                    Shield(30000, 240, 2, 100); d.Bubble = 13 * MapScale;
                    d.Guns[0].Splash = 4 * MapScale;
                    // Only the four missile cells can cover distant aircraft.
                    // The close-in flak battery has its own firing cycle and range.
                    var missiles = d.Guns[1];
                    missiles.Splash = 2 * MapScale;
                    missiles.Traverse = 360;
                    missiles.Speed = 100 * MapScale;
                    MatchCycle(missiles, 4 * 300, 1.2f);
                    var flak = new Gun
                    {
                        Kind = ShotKind.Bolt, Hits = Targets.Air, Range = 44 * MapScale,
                        Splash = 3 * MapScale, Speed = 20 * MapScale, Traverse = 180,
                        Damage = 4 * 240, Barrels = 4, Linked = true, Reload = .5f,
                        ReferenceBallistics = true
                    };
                    d.Guns = new[] { d.Guns[0], missiles, flak };
                    break;
                case "2.supergun4":
                    d.AdjacencySize = 16; d.Regen = 0; Battery(160, 3, 0.22f, 7); Charge(30000, 7500); break;
                case "3.shield2":
                    d.AdjacencySize = 12; d.Regen = 0; Shield(13000, 153, 3, 25); break;
                case "3.shield3":
                    d.AdjacencySize = 12; d.Regen = 0; Shield(21000, 168, 3, 25); break;
                case "3.scout1":
                    Drive(80, 3.8f); d.Regen = 0; Battery(25, 130, 0, 0); break;
                case "3.tank1":
                    Drive(90, 3.6f); d.Regen = 0; Battery(25, 100, 0, 0); break;
                case "3.arty1":
                    Drive(90, 2.7f); d.Regen = 0; Battery(14, 70, 1, 1.5f); break;
                case "3.aa1":
                    Drive(90, 3.4f); d.Regen = 0; Battery(45, 240, 0, 0); break;
                case "3.tank2":
                    Drive(90, 4); d.Regen = 0; Battery(30, 110, 0, 0); break;
                case "3.heavy2":
                    Drive(90, 2.6f); d.Regen = 0; Battery(30, 85, 0, 0); break;
                case "3.heavy3":
                    Drive(90, 3.55f); d.Regen = 0; Battery(30, 170, 0, 0); break;
                case "3.arty2":
                    Drive(90, 2.95f); d.Regen = 0; break;
                case "3.aa2":
                    Drive(120, 2.6f); d.Regen = 0; Battery(20, 180, 2.5f, 4); break;
                case "3.aa3":
                    Drive(75, 3.4f); d.Regen = 0; break;
                case "3.mobileshield2":
                    Drive(150, 4); d.Regen = 0; break;
                case "3.transport2":
                    d.Regen = 0; Battery(60, 90, 0, 0); break;
                case "3.destroyer2":
                    Drive(50, 5); d.Regen = 0; Battery(0, 60, 0, 1); break;
                case "3.cruiser2":
                    Drive(40, 4.5f); d.Regen = 0; Battery(12, 0, 0, 2); break;
                case "3.battleship3":
                    Drive(30, 3); d.Regen = 0; Battery(40, 45, 0.25f, 2); break;
                case "3.mobilesonar2": case "3.sonar2":
                    Drive(60, 2.8f); d.Regen = 0; break;
                case "3.turret2":
                    d.AdjacencySize = 4; d.Regen = 0; Battery(0, 120, 0, 0); break;
                case "3.aaturret2":
                    d.AdjacencySize = 4; d.Regen = 0; Battery(35, 180, 2, 4); break;
                case "3.aaturret3":
                    d.AdjacencySize = 4; d.Regen = 0; Battery(100, 180, 0, 1.5f); break;
                case "3.howitzer3":
                    d.AdjacencySize = 16; d.Regen = 0; Battery(75, 3, 0.56f, 7); Charge(15000, 3750); break;
                case "3.walker4":
                    Drive(60, 2.5f); d.Regen = 20; Battery(8, 70, 0, 4); break;
                case "3.behemoth4":
                    Drive(40, 2.4f); d.Regen = 10; Battery(0, 70, 0, 0.5f); break;
                case "3.gunship4":
                    d.AdjacencySize = 16; d.Regen = 75; Battery(35, 360, 2, 3); break;
                case "3.reactor4":
                    d.AdjacencySize = 20; d.Regen = 0;
                    d.MassIn = 10000;
                    d.EnergyIn = 1000000;
                    break;
                case "0.assault3":
                    Drive(70, 2.2f); break;
                case "0.arty3":
                    Drive(75, 2.2f); d.Regen = 0; Battery(24, 30, 1.25f, 4); break;
                case "0.raider1":
                    Drive(50, 4.2f); d.Regen = 0; Battery(25, 200, 0, 0); break;
                case "0.strike2": case "1.strike2": case "2.strike2": case "3.strike2":
                    Flight(1.5f, 10, 5); break;
                case "0.specialist2":
                    Drive(160, 4.5f); break;
                case "0.gunship3": case "1.gunship3": case "3.gunship3":
                    Drive(100, 10); d.Regen = 0; break;
                case "0.escort3":
                    Drive(45, 5); Shield(5500, 80, 3, 30); break;
                case "0.deputy3":
                    Drive(150, 2.2f); d.Regen = 20; Battery(25, 180, 0, 0); break;
                case "1.assault3":
                    Drive(120, 4.2f); break;
                case "1.arty3":
                    Drive(75, 2.2f); d.Regen = 0; Battery(24, 30, 2, 6); break;
                case "1.raider1": case "3.raider1":
                    Drive(45, 4); d.Regen = 0; Battery(25, 180, 0, 0); break;
                case "1.deputy3":
                    Drive(150, 2.2f); d.Regen = 25; Battery(18, 180, 0, 0); break;
                case "2.assault3":
                    Drive(110, 2.3f); break;
                case "2.arty3":
                    Drive(75, 2.2f); d.Regen = 0; Battery(24, 30, 1, 3); break;
                case "2.raider1":
                    Drive(45, 3.8f); d.Regen = 0; Battery(25, 180, 0, 0); break;
                case "2.specialist2":
                    Drive(90, 3.5f); break;
                case "2.deputy3":
                    Drive(150, 2.2f); d.Regen = 17; Battery(25, 180, 0, 0); break;
                case "3.assault3":
                    Drive(75, 2.4f); break;
                case "3.arty3":
                    Drive(75, 2.2f); d.Regen = 0; Battery(24, 30, 1.75f, 5); break;
                case "3.specialist2":
                    Drive(200, 7); break;
                case "3.escort3":
                    Drive(80, 5.5f); break;
                case "3.deputy3":
                    Drive(150, 2.2f); d.Regen = 15; Battery(25, 180, 0, 0); break;
            }
        }
    }
}
