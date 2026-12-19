using System;
using System.Collections.Generic;
using System.Globalization;

namespace Tide
{
    public static partial class Catalog
    {
        private static readonly string[] CoalitionNames = { "Galactic Earth Union GEU", "Brigade", "Iskur", "Xebyll" };

        internal static string FactionKey(List<string> factions, int index) => index switch
        {
            0 => "Murican",
            1 => "Cybraig",
            _ => factions[index]
        };

        internal static bool FactionBanned(Setup setup, List<string> factions, int index)
        {
            var bans = setup.BannedFactions;
            if (bans == null || bans.Length == 0) return false;
            string key = FactionKey(factions, index);
            return Array.IndexOf(bans, key) >= 0 || key != factions[index] && Array.IndexOf(bans, factions[index]) >= 0;
        }

        public static void Fill(Dictionary<string, Spec> specs, List<string> factions, int replayVersion = Tape.CurrentVersion)
        {
            for (int i = 0; i < CoalitionNames.Length; i++)
            {
                factions.Add(CoalitionNames[i]);
                new Roster(i, specs).Fill();
            }

            if (replayVersion >= 4)
                foreach (Spec spec in specs.Values) ApplyCombatTier(spec);
            if (replayVersion >= 24)
            {
                GeuDoctrine(specs);
                BrigadeDoctrine(specs);
                IskurDoctrine(specs);
                XebyllDoctrine(specs);
            }
            if (replayVersion >= 10)
                foreach (Spec spec in specs.Values) ApplyMountArcs(spec);
            if (replayVersion >= 13)
                foreach (Spec spec in specs.Values) WidenBlasts(spec, replayVersion);
            if (replayVersion >= 18)
                foreach (Spec spec in specs.Values)
                    if (spec.FixedWing) ConfigurePlane(spec);
            if (replayVersion >= 25)
            {
                GeuClasses(specs);
                BrigadeClasses(specs);
                IskurClasses(specs);
                XebyllClasses(specs);
                if (replayVersion >= 26) FieldProfiles(specs);
            }
            foreach (Spec spec in specs.Values)
                foreach (Gun gun in spec.Guns)
                    ConfigureGunMotion(gun, spec.Role, replayVersion);

            if (replayVersion >= 28) SiegeProfiles(specs);
            if (replayVersion >= 29) CalderaAutocannon(specs["3.walker4"]);
            if (replayVersion >= 30) SizeFleets(specs.Values);
            if (replayVersion >= 32)
                foreach (Spec spec in specs.Values) ApplyRanges(spec);
            else if (replayVersion == 31) ExtendRanges(specs);

            if (replayVersion >= 34)
                foreach (Spec spec in specs.Values) ArrangeDeckGuns(spec, replayVersion);
            if (replayVersion >= 35)
                foreach (Spec spec in specs.Values) ConfigureHeavyWeapons(spec);
            if (replayVersion >= 41)
                foreach (Spec spec in specs.Values) ApplyCombatProfile(spec, replayVersion);
            if (replayVersion >= Gun.AuthoredSpeedVersion)
                foreach (Spec spec in specs.Values)
                    foreach (Gun gun in spec.Guns)
                        if (gun.Kind is (ShotKind.Bolt or ShotKind.Shell) && !gun.UsesHighArc(spec, replayVersion))
                            gun.Speed = Gun.DirectFireSpeed;
            if (replayVersion >= BuildingGrid.Version) BuildingGrid.SizeBuildings(specs.Values, replayVersion);

            if (replayVersion >= 52)
            {
                for (int i = 0; i < CoalitionNames.Length; i++)
                {
                    Spec light = specs[$"{i}.transport1"], heavy = specs[$"{i}.transport2"];
                    light.Capacity = 4;
                    light.MaxPassengerSlots = 2;
                    heavy.Capacity = 8;
                    heavy.MaxPassengerSlots = 3;
                    light.Description = "Carries four light units or two medium vehicles. " + (i switch
                    {
                        1 => "Four lift fans carry workers over cliffs or water.",
                        2 => "Its optical sensors scout the landing site.",
                        _ => "Use Ferry for repeat crossings over cliffs or water."
                    });
                    heavy.Description = "Eight slots. A commander or T3 heavy tank uses three. " + (i switch
                    {
                        2 => "A personal shield protects the approach.",
                        3 => "Sonar checks the landing area during ferry runs.",
                        _ => "Use Ferry for repeat crossings."
                    });
                }
            }

            if (replayVersion >= 53)
                foreach (Spec spec in specs.Values) ApplyBuildTimes(spec);

            Debris("rock", "Basalt", "A deposit of reclaimable mass.", Role.Rock, 1.8f, 360, 34, 0);
            Debris("tree", "Saltwood", "A saltwater tree with reclaimable mass and energy.", Role.Tree, .7f, 90, 6, 35);
            Debris("wreck", "Wreckage", "Salvage from a destroyed unit or building.", Role.Wreck, 1.3f, 250, 135, 130);

            void Debris(string id, string name, string description, Role role, float radius, float hp, float mass, float energy)
            {
                specs.Add(id, new Spec
                {
                    Id = id, Name = name, Faction = -1, Role = role, Description = description,
                    Radius = radius, HP = hp, Mass = mass, Energy = energy, Speed = 0, Vision = 0,
                    Work = 0
                });
            }
        }

        private static void ExtendRanges(Dictionary<string, Spec> specs)
        {
            foreach (var d in specs.Values)
            {
                d.Vision *= 2;
                d.Omni *= 2;
                d.Radar *= 3;
                d.Sonar *= 3;
                d.Veil *= 2;
                d.Jamming *= 2;

                if (d.Role is Role.Supergun or Role.Bomber or Role.TorpedoBomber) continue;
                foreach (var gun in d.Guns)
                    if (gun.Hits != Targets.None && gun.Kind is not (ShotKind.Nuke or ShotKind.Bomb))
                        gun.ExtendRange();
            }

            specs["0.bastion4"].Description = "Stop to assemble vehicles. Twin siege guns cover 200 m to 4 km. Side autocannons leave the stern exposed.";
            specs["2.silo4"].Description = "Identifies targets for precision batteries out to 2.2 km and detects stealth at closer range.";
            specs["2.arty1"].Description = "Identifies targets out to 1.36 km for precision batteries. Fires tracking darts at surface groups.";
            specs["2.heavy2"].Description = "A long pulse slows fleeing targets. Optical identification extends its reach beyond 980 m.";
            specs["2.mobileradar2"].Description = "Tracks contacts up to 2.73 km away. Move closer for visual identification to extend precision fire.";
            specs["2.airradar2"].Description = "Searches for distant contacts. Its optical array identifies targets within 1.22 km.";
            specs["2.airscout3"].Description = "A long-endurance observer with a small radar signature and 1.72 km of direct sight.";
        }

        private static void ApplyBuildTimes(Spec spec)
        {
            // Preserve repair, reclaim and capture rates. The opening targets use
            // 22 commander power and 14 basic factory power before faction bonuses.
            spec.BaseWork = spec.Work;
            spec.Work = (spec.Tier, spec.Role) switch
            {
                (_, Role.Commander) => spec.Work,
                (1, Role.Factory) => spec.Work * (30 * 22 / 190f),
                (1, Role.Generator) => 12.5f * 22,
                (1, Role.Extractor) => 6 * 22,
                (1, Role.Engineer) => 13 * 14 * (spec.MadeAt == Branch.Naval ? 1.1f : 1),
                (1, Role.Tank) => 15 * 14,
                (1, Role.Scout) when spec.MadeAt == Branch.Land => 3 * 14,
                // Higher tiers already carry extra work from combat scaling.
                (1, _) => spec.Work * 3,
                (2, _) => spec.Work * 2.5f,
                (3, _) => spec.Work * 2,
                _ => spec.Work * 1.5f
            };
        }

        private static void ConfigureHeavyWeapons(Spec spec)
        {
            if (spec.Tier < 2) return;
            foreach (Gun gun in spec.Guns)
            {
                if ((gun.Hits & Targets.Surface) == 0 || gun.Kind is not
                    (ShotKind.Bolt or ShotKind.Shell or ShotKind.Rocket or ShotKind.Bomb or ShotKind.Beam or ShotKind.Disruptor))
                    continue;
                bool heavy = spec.Role switch
                {
                    Role.Destroyer or Role.Cruiser or Role.Battleship or Role.Battlecruiser => gun.Deck.Main,
                    Role.Artillery or Role.Supergun or Role.Turret => true,
                    Role.Heavy => gun == spec.Guns[0],
                    Role.Bomber => spec.Tier >= 3,
                    Role.Walker or Role.Behemoth or Role.Ark or Role.FlyingCarrier or Role.Gunship =>
                        spec.Tier == 4 && (gun == spec.Guns[0] || gun.Splash >= 4),
                    _ => false
                };
                if (!heavy) continue;

                static float Ticks(float delay) => MathF.Ceiling((delay - .001f) / World.Dt);
                float Cycle() => Ticks(gun.Reload) + (gun.Salvo - 1) * Ticks(gun.SalvoDelay);
                float output = gun.Damage * gun.Salvo / Cycle();
                gun.Splash = MathF.Max(gun.Splash * 1.25f, spec.Tier == 2 ? 2 : spec.Tier == 3 ? 3 : 5);
                gun.Reload *= gun.Reload >= 5 ? 1.25f : 1.6f;
                if (gun.Kind is ShotKind.Beam or ShotKind.Disruptor)
                {
                    gun.Sweeping = true;
                    gun.Salvo = spec.Tier == 2 ? 4 : spec.Tier == 3 ? 6 : 8;
                    gun.SalvoDelay = 3 * World.Dt;
                    gun.BeamTicks = 3 * gun.Salvo;
                    gun.Reload = MathF.Max(gun.Reload, spec.Tier == 2 ? 2 : spec.Tier == 3 ? 2.5f : 3);
                }
                gun.Reload = Ticks(gun.Reload) * World.Dt;
                gun.Damage = output * Cycle() / gun.Salvo;
            }
        }

        private static void ConfigurePlane(Spec spec)
        {
            var (speed, secondsToCruise, turn) = spec.Role switch
            {
                Role.Fighter => (2f, 1.35f, 100f),
                Role.Scout => (1.9f, 1.5f, 85f),
                Role.Bomber when spec.Tier >= 3 => (1.8f, 2f, 64f),
                Role.Radar => (1.8f, 1.9f, 68f),
                _ => (1.8f, 1.7f, 75f)
            };
            spec.Speed *= speed;
            spec.Accel = spec.Speed / secondsToCruise;
            spec.Turn = turn;
        }

        internal const float BowClearance = 125f, CrawlerClearance = 97f;

        private static void ApplyMountArcs(Spec spec)
        {
            if (spec.Guns.Length < 2) return;
            switch (spec.Role)
            {
                case Role.Battleship:
                    spec.Guns[0].Arc = spec.Guns[1].Arc = 2 * BowClearance;
                    break;
                case Role.Destroyer:
                case Role.Battlecruiser:
                    spec.Guns[0].Arc = 2 * BowClearance;
                    break;
                case Role.Ark:
                case Role.Behemoth:
                    spec.Guns[0].Arc = 2 * CrawlerClearance;
                    break;
            }

            if (spec.Role is Role.Destroyer or Role.Battlecruiser or Role.Ark or Role.Walker)
                foreach (Gun gun in spec.Guns)
                    if (gun.Kind == ShotKind.Torpedo) gun.Arc = 180;
        }

        private static void ApplyCombatTier(Spec spec)
        {
            if (spec.Tier < 2 || spec.Guns.Length == 0 ||
                spec.Role is Role.Interceptor or Role.AntiNuke or Role.Missile or Role.Silo) return;

            var (hull, damage, reload, radius) = spec.Tier switch
            {
                2 => (1.65f, 1.95f, .8f, 1.9f),
                3 when spec.Role == Role.Heavy && spec.Guns[0].Kind == ShotKind.Rocket => (3.2f, 3.4f, .72f, 3.8f),
                3 when spec.Role == Role.Heavy && spec.Guns[0].Kind == ShotKind.Beam => (3.25f, 2.8f, .7f, 3.5f),
                3 when spec.Role == Role.Bomber => (2.7f, 2.1f, .75f, 3.5f),
                3 => (2.7f, 2.8f, .7f, 3.5f),
                4 when spec.Role == Role.Supergun => (6f, 1.85f, .8f, 10f),
                4 when spec.Role == Role.Bomber => (7.8f, 4f, .22f, 15f),
                4 when spec.Role == Role.Carrier => (8f, 6.5f, .45f, 16f),
                4 when spec.Role == Role.FlyingCarrier => (2.6f, 5f, .6f, 8f),
                4 when spec.Role == Role.Gunship => (3.8f, 5f, .6f, 9f),
                4 when spec.Shield > 0 => (2.2f, 4.5f, .6f, 6.25f),
                4 when spec.Role == Role.Behemoth => (3.4f, 4.5f, .6f, 7.3f),
                4 when spec.Role == Role.Walker && spec.HP >= 12000 => (3.1f, 4.5f, .6f, 6.4f),
                4 when spec.Role == Role.Walker => (3.25f, 4.5f, .6f, 6.5f),
                _ => (3.7f, 4.5f, .6f, 6.5f)
            };
            var (mass, energy, work) = spec.Tier switch
            {
                2 => (1.2f, 1.2f, 1.15f),
                3 when spec.Building => (1.2f, 1.2f, 1.2f),
                3 => (1.4f, 1.25f, 1.3f),
                4 when spec.Building => (1.7f, 1.7f, 1.55f),
                4 when spec.Layer is Layer.Air or Layer.Naval => (2.65f, 2.65f, 2.1f),
                _ => (2.1f, 2.1f, 1.8f)
            };
            spec.HP = MathF.Round(spec.HP * hull);
            spec.Shield *= hull;
            spec.Recharge *= MathF.Sqrt(hull);
            spec.Regen *= MathF.Sqrt(hull);
            spec.Mass = MathF.Round(spec.Mass * mass);
            spec.Energy = MathF.Round(spec.Energy * energy);
            spec.Work = MathF.Round(spec.Work * work);

            foreach (Gun gun in spec.Guns)
            {
                if (gun.Hits == Targets.None || gun.Kind is ShotKind.Tractor or ShotKind.Nuke or ShotKind.Tactical) continue;
                gun.Damage = MathF.Min(6500f, MathF.Round(gun.Damage * damage));
                gun.Reload = MathF.Max(.35f, gun.Reload * reload);
                float area = gun.Hits == Targets.Air ? radius * .55f : radius;
                gun.Splash = MathF.Max(gun.Splash, area);
            }
        }

        private static void WidenBlasts(Spec spec, int replayVersion)
        {
            if (spec.Tier < 3) return;
            float scale = replayVersion >= 15
                ? (spec.Tier == 4 ? 1.5f : 1.35f)
                : (spec.Tier == 4 ? 1.35f : 1.25f);
            foreach (Gun gun in spec.Guns)
                if (gun.Hits != Targets.None && gun.Kind is not (ShotKind.Nuke or ShotKind.Tractor))
                    gun.Splash *= scale;
        }

        internal const float MobileScale = .72f;

        private static float BattlefieldSpeed(Gun gun, Role role)
        {
            float speed = gun.Speed;
            return gun.Kind switch
            {
                ShotKind.Shell when role == Role.Supergun => .8f * MathF.Sqrt(60f * speed),
                ShotKind.Shell => .8f * speed,
                ShotKind.Bolt => gun.Hits == Targets.Air ? speed : .85f * speed,
                ShotKind.Rocket => gun.Hits == Targets.Air ? speed : .8f * speed,
                ShotKind.Torpedo or ShotKind.AntiTorpedo => .9f * speed,
                ShotKind.Tactical => .8f * speed,
                ShotKind.Nuke => .72f * speed,
                ShotKind.AntiMissile => 1.1f * speed,
                ShotKind.AntiNuke => .8f * speed,
                _ => speed
            };
        }

        internal static void ConfigureGunMotion(Gun gun, Role role, int replayVersion)
        {
            bool legacy = replayVersion < 17;
            bool air = gun.Hits == Targets.Air;
            float legacyRate = gun.Kind switch
            {
                ShotKind.Bolt or ShotKind.Shell when legacy => 1.65f,
                ShotKind.Bolt => air ? 1.4f : 1.25f,
                ShotKind.Shell => 1.2f,
                ShotKind.Rocket when !legacy => air ? 1.35f : 1.2f,
                ShotKind.Rocket or ShotKind.Torpedo or ShotKind.AntiMissile or ShotKind.AntiTorpedo => 1.5f,
                ShotKind.Tactical => 1.35f,
                ShotKind.Nuke or ShotKind.AntiNuke => 1.2f,
                _ => 1f
            };
            gun.Speed = replayVersion >= 19 ? BattlefieldSpeed(gun, role) : gun.Speed * legacyRate;

            if (gun.Kind is ShotKind.AntiMissile or ShotKind.AntiTorpedo or ShotKind.AntiNuke)
                gun.Traverse *= legacyRate;
            else if (!legacy && gun.Kind is not (ShotKind.Torpedo or ShotKind.Bomb or ShotKind.Tactical or ShotKind.Nuke))
            {
                float degreesPerSecond = air ? 150f : role switch
                {
                    Role.Supergun or Role.Battleship or Role.Behemoth => 60f,
                    Role.Artillery or Role.Battlecruiser or Role.Walker or Role.Ark => 75f,
                    Role.Heavy or Role.Destroyer => 90f,
                    Role.Gunship or Role.FlyingCarrier => 135f,
                    _ => 110f
                };
                gun.Traverse = MathF.Min(gun.Traverse, degreesPerSecond);
            }
        }

        private sealed partial class Roster
        {
            private const Targets Surface = Targets.Surface;
            private const Targets Water = Targets.Sea | Targets.Sub;
            private readonly int faction;
            private readonly string prefix;
            private readonly Dictionary<string, Spec> specs;

            public Roster(int faction, Dictionary<string, Spec> specs)
            {
                this.faction = faction;
                this.specs = specs;
                prefix = faction.ToString(CultureInfo.InvariantCulture) + ".";
            }

            public void Fill()
            {
                Command();
                Production();
                ShieldInstallations();
                LandForces();
                AirForces();
                Fleets();
                Economy();
                Installations();
                Experimentals();
            }

            private T F<T>(T murican, T cybraig, T iskur, T xebyll)
            {
                return faction switch
                {
                    0 => murican,
                    1 => cybraig,
                    2 => iskur,
                    _ => xebyll
                };
            }

            private Spec Register(string id, string name, Role role, int tier, float radius, float hp,
                float mass, float energy, float work, string description)
            {
                var d = new Spec
                {
                    Id = prefix + id, Name = name, Role = role, Tier = tier, Faction = faction, Radius = radius,
                    HP = hp, Mass = mass, Energy = energy, Work = work, Description = description
                };
                specs.Add(d.Id, d);
                return d;
            }

            private Spec Structure(string id, string name, Role role, int tier, float radius, float hp,
                float mass, float energy, float work, string description, Layer layer = Layer.Land)
            {
                Spec d = Register(id, name, role, tier, radius, hp, mass, energy, work, description);
                d.Building = true;
                d.Layer = layer;
                d.Speed = 0;
                d.Accel = 0;
                d.Vision = 26;
                return d;
            }

            private Spec Mobile(string id, string name, Role role, int tier, Branch madeAt, Layer layer,
                float radius, float hp, float speed, float mass, float energy, float work, string description, params Gun[] guns)
            {
                Spec d = Register(id, name, role, tier, radius * MobileScale, hp, mass, energy, work, description);
                d.MadeAt = madeAt;
                d.Layer = layer;
                d.Speed = speed;
                d.Accel = speed * (layer == Layer.Naval || layer == Layer.Sub ? .58f : 1.65f);
                d.Turn = layer == Layer.Naval || layer == Layer.Sub ? 55 : 135;
                d.Guns = guns;
                d.Slots = Math.Max(1, (int)Math.Ceiling(radius - .4f));
                return d;
            }

            private Spec Airframe(string id, string name, Role role, int tier, float radius, float hp, float speed,
                float mass, float energy, float work, float fuel, float altitude, string description, params Gun[] guns)
            {
                Spec d = Mobile(id, name, role, tier, tier == 4 ? Branch.None : Branch.Air, Layer.Air, radius, hp,
                    speed, mass, energy, work, description, guns);
                d.Fuel = fuel;
                d.Altitude = altitude;
                d.Accel = speed * .6f;
                d.Turn = role == Role.Gunship ? 170 : 75;
                return d;
            }

            private static Gun Arm(ShotKind kind, Targets hits, float range, float damage, float reload,
                float speed, float min = 0, float splash = 0, float turn = 0, float spread = 0,
                int salvo = 1, float arc = 360, float traverse = 180, float elevation = 90,
                bool stationary = false, bool friendlyFire = false)
            {
                return new Gun
                {
                    Kind = kind, Hits = hits, Range = range, Damage = damage, Reload = reload, Speed = speed,
                    Min = min, Splash = splash, Turn = turn, Spread = spread, Salvo = salvo, Arc = arc,
                    Traverse = traverse, Elevation = elevation, Stationary = stationary, FriendlyFire = friendlyFire
                };
            }

            private static void Link(Spec source, Spec upgrade) => source.Upgrade = upgrade.Id;

            private void Command()
            {
                Gun weapon = F(
                    Arm(ShotKind.Bolt, Surface, 32, 66, 1.15f, 74),
                    Arm(ShotKind.Rocket, Surface, 32, 70, 1.35f, 61, turn: 80),
                    Arm(ShotKind.Beam, Surface, 36, 53, 1.05f, 110),
                    Arm(ShotKind.Shell, Surface, 31, 80, 1.35f, 57, splash: 1.5f));

                Spec d = Mobile("commander", F("Grant Command Rig", "Veil Marshal", "Lattice Envoy", "Sere Regent"),
                    Role.Commander, 1, Branch.None, Layer.Amphibious, 2.3f, F(1830, 1520, 1620, 1980),
                    F(4.1f, 4.8f, 4.4f, 4f), 720, 3000, 800,
                    F("An armored forward base with a long-lived hull and a heavy repeater.",
                        "An amphibious command rig built for reconnaissance and rapid redeployment.",
                        "A precise beam weapon holds targets at the edge of engagement range.",
                        "A living command chassis with self-repair and a wide-impact plasma shell."), weapon);
                d.Power = 22;
                d.Reach = 15;
                d.MassIn = 4;
                d.EnergyIn = 35;
                d.MassStore = 240;
                d.EnergyStore = 1200;
                d.Regen = F(3f, 2.5f, 2.5f, 6.5f);
                d.Vision = 42;
                d.Radar = F(35, 47, 39, 33);
                d.CanDive = true;
                d.Slots = 3;
                d.DeathBlast = 25;
                d.Explosive = true;
            }

            private void Production()
            {
                FactoryTrack("land", F("Foundry", "Assembly Den", "Keelworks", "Scoriary"),
                    Branch.Land, Layer.Land, 1);
                FactoryTrack("air", F("Flight Works", "Aerie", "Spindle", "Afar Hatch"),
                    Branch.Air, Layer.Land, 1.12f);
                FactoryTrack("naval", F("Tidal Wharf", "Deep Berth", "Shoal Yard", "Brine Forge"),
                    Branch.Naval, Layer.Naval, 1.28f);

                for (int tier = 1; tier <= 3; tier++)
                {
                    float radius = .83f + .2f * tier;
                    float hp = 95 + 55 * tier * tier;
                    float speed = F(4.4f, 5.2f, 4.65f, 4.2f);
                    float mass = 32 * tier * tier, energy = 160 * tier * tier, work = 44 * tier * tier;
                    float power = tier == 1 ? 10 : (tier == 2 ? 18 : 30) * F(1.15f, 1f, .98f, .94f);
                    string name = F("Rivet", "Threader", "Caliper", "Kilnback") + " " + TierMark(tier);
                    Layer ground = F(Layer.Land, Layer.Amphibious, Layer.Hover, Layer.Amphibious);
                    Spec engineer = Mobile("engineer" + tier, name, Role.Engineer, tier, Branch.Land, ground,
                        radius, hp, speed, mass, energy, work, "Builds, assists, repairs and reclaims on the front line.");
                    Spec airEngineer = Mobile("airengineer" + tier, name + " Airworks", Role.Engineer, tier, Branch.Air,
                        ground, radius, hp, speed, mass, energy, work,
                        "An engineering rover supplied by air factories. Deploy it by transport.");
                    Spec fleetEngineer = Mobile("navalengineer" + tier, name + " Littoral", Role.Engineer, tier,
                        Branch.Naval, Layer.Amphibious, radius, hp * 1.12f, speed * .94f, mass * 1.1f,
                        energy * 1.15f, work * 1.1f, "An amphibious engineer for docks and island bases.");
                    engineer.Power = airEngineer.Power = fleetEngineer.Power = power;
                    float reach = tier == 1 ? 0 : F(0f, 0f, 2f, 0f);
                    engineer.Reach = airEngineer.Reach = 13 + tier + reach;
                    fleetEngineer.Reach = 16 + tier + reach;
                    engineer.Vision = airEngineer.Vision = fleetEngineer.Vision = 27;
                }
            }

            private static string TierMark(int tier) => tier == 1 ? "I" : tier == 2 ? "II" : "III";

            private void FactoryTrack(string id, string name, Branch branch, Layer layer, float cost)
            {
                Spec basic = Factory(id + "1", name + " I", 1, 5, 1520, 200 * cost, 900 * cost, 190, 14,
                    "Produces basic units. Upgrades into the headquarters for this production branch.", false, false);
                Spec hq2 = Factory(id + "2hq", name + " HQ II", 2, 5, 2540, 780 * cost, 5200 * cost,
                    880 * F(.86f, .98f, 1.08f, 1.06f), 23,
                    "Unlocks advanced production for allied support factories of the same faction and branch.", true, false);
                Spec hq3 = Factory(id + "3hq", name + " HQ III", 3, 5, 4130, 2350 * cost, 17800 * cost,
                    2450 * F(.98f, 1.02f, .81f, 1.05f), 36,
                    "Unlocks elite production for allied support factories of the same faction and branch.", true, false);
                Spec support2 = Factory(id + "2support", name + " Annex II", 2, 5, 2080, 440 * cost, 3100 * cost, 555, 18,
                    "A cheaper advanced factory. Requires an allied headquarters for advanced production.", false, true);
                Spec support3 = Factory(id + "3support", name + " Annex III", 3, 5, 3150, 1230 * cost, 11200 * cost, 1460, 30,
                    "A cheaper elite factory. Requires an allied headquarters for elite production.", false, true);

                Link(basic, hq2);
                Link(hq2, hq3);
                Link(support2, support3);
                basic.SupportUpgrade = support2.Id;
                hq2.SupportUpgrade = support3.Id;

                Spec Factory(string key, string display, int tier, float radius, float hp, float mass, float energy,
                    float work, float power, string description, bool hq, bool support)
                {
                    Spec d = Structure(key, display, Role.Factory, tier, radius, hp * F(1.12f, .91f, .96f, 1.1f),
                        mass, energy, work, description, layer);
                    d.Factory = branch;
                    d.Power = power * F(1f, 1.04f, 1f, .95f);
                    d.HQ = hq;
                    d.Support = support;
                    return d;
                }
            }
        }
    }
}
