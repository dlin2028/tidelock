using System;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class Commanders
    {
        public static void Run()
        {
            Opening();
            Assault();
            Engineering();
            Weapons();
            Intel();
            Abilities();
            Factories();
            EngineerConstruction();
            EngineerOrders();
            Rush();
        }

        static World Battlefield(int faction = 0, bool fog = false, Rule mode = Rule.Sandbox)
        {
            const int n = 17;
            var heights = new float[n*n];
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++) heights[z*n+x] = x < 12 ? 2 : -8;
            var map = new CustomMap {
                Size = 320, Resolution = n, Heights = heights,
                Starts = new[] {new Vector2(50,50), new Vector2(60,265)},
                Deposits = new[] {new Deposit {Pos = new Vector2(64,52)}},
                Trees = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>(), Rocks = Array.Empty<Vector2>()
            };
            return new World(new Setup {
                Army = 0, Fog = fog, Mode = mode, Map = MapKind.Custom, Custom = JsonUtility.ToJson(map),
                Seats = new[] {new Seat {Faction = faction}, new Seat {Faction = 0, Team = 1, Spawn = 1}}
            });
        }

        static Unit Hero(World w) => w.Get(w.Players[0].Commander);

        static void Give(World w, Unit actor, ActionKind kind, string blueprint = "", int value = 0,
            Unit target = null, Vector2 position = default)
        {
            w.Issue(new Command {Ids = new[] {actor.Id}, Player = actor.Owner, Kind = kind,
                Target = target?.Id ?? 0, Text = blueprint, Pos = target?.Pos ?? position, Value = value});
        }

        static void FundTick(World w)
        {
            w.Players[0].Mass = 10000;
            w.Players[0].Energy = 100000;
            w.Industry();
        }

        static void Install(World w, Unit hero, Enhancement e)
        {
            Give(w, hero, ActionKind.Enhance, value:(int)e);
            for (int i = 0; hero.Enhancing != Enhancement.None && i < 3000; i++) FundTick(w);
            if (!hero.Has(e)) throw new InvalidOperationException($"Could not install {e} on {hero.Def.Name}");
        }

        static void Remove(World w, Unit hero, Enhancement e) =>
            Give(w, hero, ActionKind.RemoveEnhancement, value:(int)e);

        static void Opening()
        {
            using var w = Battlefield(mode:Rule.Assassination);
            var a = Hero(w);
            int count = w.Units.Count(u => u.Owner == 0);
            Test.Check("08.01", count == 1 && a != null && a.Role == Role.Commander, $"Commander-only start deployed {count} asset, {a.Def.Name}");
            var p = w.Players[0];
            p.Mass = p.Energy = 0;
            w.Industry();
            Test.Check("08.03 08.07", p.Mass > 0 && p.Energy > 0 && p.MassRate == a.Def.MassIn && p.EnergyRate == a.Def.EnergyIn,
                $"The lone commander supplied {p.MassRate} mass/s and {p.EnergyRate} energy/s from empty storage");
            var build = w.Find(0, Role.Generator);
            Give(w, a, ActionKind.Build, build.Id, position:a.Pos + Vector2.up * 9);
            for (int i = 0; i < 780 && p.Built < 1; i++) w.Step(null);
            var plant = w.Units.Find(u => u.Owner == 0 && u.Def == build && u.Ready);
            Test.Check("08.02", plant != null && p.Built == 1,$"Commander completed {p.Built} generators from starting income");
            var tank = w.Add(w.Find(0,Role.Tank),1,a.Pos + Vector2.up * 6);
            float tankHP = tank.HP;
            w.Kill(a);
            w.Step(null);
            Test.Check("08.29", tank.Dead || tank.HP < tankHP, $"Commander blast changed nearby tank HP from {tankHP:F0} to {tank.HP:F0}");
            Test.Check("08.09 08.10", w.Winner == 1 && p.Out && plant != null && plant.Dead, $"Assassination awarded team {w.Winner} victory and removed the defeated base");
        }

        static void Assault()
        {
            using var w = Battlefield();
            var hero = Hero(w);
            Vector2 start = hero.Pos;
            var intruder = w.Add(w.Find(0, Role.Tank),1,start + Vector2.up * 20);
            for (int i = 0; i < 150 && !intruder.Dead; i++) w.Step(null);
            Test.Check("08.05", intruder.Dead && !hero.Dead && (hero.Pos-start).sqrMagnitude < 1,
                $"Idle home commander destroyed the raider and retained {hero.HP:F0} HP");
            var baseTarget = w.Add(w.Find(0,Role.Factory,2,Branch.Land),1,start + new Vector2(72,75));
            float xp = hero.Experience, maxHp = hero.MaxHP;
            Give(w,hero,ActionKind.Attack,target:baseTarget);
            for (int i = 0; i < 1300 && !baseTarget.Dead; i++) w.Step(null);
            Test.Check("08.04 08.06", baseTarget.Dead && Vector2.Distance(start,hero.Pos)>20 && !hero.Dead,
                $"Commander advanced {Vector2.Distance(start,hero.Pos):F1} and destroyed enemy factory {baseTarget.Dead}");
            Test.Check("08.28", hero.Level>0 && hero.Experience>xp && hero.MaxHP>maxHp,
                $"Factory battle advanced commander to level {hero.Level} with {hero.Experience:F0} XP and {hero.MaxHP:F0} maximum HP");
        }

        static void Engineering()
        {
            using var w = Battlefield();
            var a = Hero(w);
            var generator = w.Find(0,Role.Generator,2);
            var advanced = w.Find(0,Role.Generator,3);
            bool before = w.CanMake(a,generator) || w.CanEnhance(a,Enhancement.Industry);
            Give(w,a,ActionKind.Enhance,value:(int)Enhancement.Engineering);
            FundTick(w);
            float invested = a.Project;
            for (int i = 0; i < 1600 && a.Enhancing != Enhancement.None; i++) FundTick(w);
            bool unlocked = w.CanMake(a,generator);
            Test.Check("08.08 08.11 20.09", invested>0 && invested<1 && !before && unlocked && a.Has(Enhancement.Engineering),
                $"Commander engineering streamed {invested:P2} in its first tick and unlocked {generator.Name}");
            Test.Check("08.24", !w.CanMake(a, advanced) && w.CanEnhance(a, Enhancement.Industry),
                "T2 engineering opens the T3 upgrade and keeps T3 construction locked.");
            var cheap = w.Find(0,Role.Generator,1);
            Give(w,a,ActionKind.Build,cheap.Id,position:a.Pos+Vector2.up*9);
            FundTick(w);
            float powerBefore=a.Power;
            Install(w,a,Enhancement.Industry);
            FundTick(w);
            Test.Check("08.12 08.25", !a.Has(Enhancement.Engineering) && a.Has(Enhancement.Industry) && a.Power>powerBefore && w.CanMake(a,advanced),
                $"T3 engineering raised build power from {powerBefore:F1} to {a.Power:F1} and opened T3 generator construction");
            Give(w,a,ActionKind.Stop);
            Remove(w,a,Enhancement.Industry);
            FundTick(w);
            float mass=w.Players[0].MassRate, energy=w.Players[0].EnergyRate;
            Install(w,a,Enhancement.Resource);
            FundTick(w);
            Test.Check("08.20", w.Players[0].MassRate>mass && w.Players[0].EnergyRate>energy,
                $"Resource allocation raised income from {mass:F0}/{energy:F0} to {w.Players[0].MassRate:F0}/{w.Players[0].EnergyRate:F0} mass/energy per second");
        }

        static void Weapons()
        {
            using var w = Battlefield();
            var a = Hero(w);
            var b = w.Add(w.Find(0,Role.Factory,1,Branch.Land),1,a.Pos+Vector2.up*52);
            var gun = a.Def.Guns[0];
            bool before = w.CommanderProbeCanShoot(a,gun,b);
            Install(w,a,Enhancement.Range);
            bool after = w.CommanderProbeCanShoot(a,gun,b);
            Test.Check("08.13",!before && after,$"Range enhancement changed eligibility at {Vector2.Distance(a.Pos,b.Pos):F1} from {before} to {after}");
            Remove(w,a,Enhancement.Range);
            var close = w.Add(w.Find(0,Role.Factory,1,Branch.Land),1,a.Pos+Vector2.up*20);
            float plain=w.CommanderProbeShot(a,close);
            Install(w,a,Enhancement.Damage);
            float improved=w.CommanderProbeShot(a,close);
            Test.Check("08.14",plain>0 && improved>plain,$"Recorded commander projectile damage before and after upgrade was {plain:F1} and {improved:F1}");
            Remove(w,a,Enhancement.Damage);
            Install(w,a,Enhancement.Missile);
            Give(w,a,ActionKind.Ammo);
            for(int i=0;i<720 && a.Ammo==0;i++) FundTick(w);
            int ammo=a.Ammo;
            Give(w,a,ActionKind.Missile,target:b);
            Test.Check("08.21",ammo==1 && a.Ammo==0 && w.Shots.Exists(s=>s.Gun.Kind==ShotKind.Tactical && s.Source==a.Id),
                $"Built {ammo} tactical round and launched it at range {Vector2.Distance(a.Pos,b.Pos):F0}");
            Remove(w,a,Enhancement.Missile);
            var sub = w.Add(w.Find(0,Role.Submarine,1,Branch.Naval),1,new Vector2(266,90));
            var seaHero=w.Add(a.Def,0,new Vector2(266,72));
            Install(w,seaHero,Enhancement.Torpedo);
            Give(w,seaHero,ActionKind.Dive);
            float torpedo=w.CommanderProbeShot(seaHero,sub,ShotKind.Torpedo);
            Test.Check("08.22",seaHero.Layer==Layer.Sub && torpedo>0,$"Submerged commander launched a {torpedo:F0}-damage torpedo at a submerged enemy");
            float stored=w.Players[0].Energy=16000;
            Give(w,a,ActionKind.Overcharge,target:close);
            float spent=stored-w.Players[0].Energy;
            bool manual=w.Shots.Exists(s=>s.Source==a.Id && s.Damage>=600);
            Test.Check("08.26",manual && spent==7500,$"Manual overcharge fired for {spent:F0} energy and set {a.Cooldown:F1}s cooldown");
            Give(w,a,ActionKind.AutoCharge);
            a.Cooldown=0;
            w.Shots.Clear();
            float prior=w.Players[0].Energy;
            w.CommanderProbeArm(a);
            Test.Check("08.27",a.AutoCharge && w.Shots.Exists(s=>s.Source==a.Id && s.Damage>=600) && prior>w.Players[0].Energy,
               $"Automatic overcharge selected an enemy and consumed {prior-w.Players[0].Energy:F0} energy");
        }

        static void Intel()
        {
            using var w=Battlefield(1,true);
            var a=Hero(w);
            var enemy=w.Get(w.Players[1].Commander);
            var radar=w.Add(w.Specs["0.radar2"],1,a.Pos+Vector2.up*180);
            w.UpdateIntel();
            Visibility exposed=w.Seen(1,a);
            Install(w,a,Enhancement.Stealth);
            w.UpdateIntel();
            Visibility concealed=w.Seen(1,a);
            Test.Check("08.17",exposed==Visibility.Unknown && concealed==Visibility.Hidden,$"Enemy radar changed from {exposed} to {concealed} after stealth installation");
            Remove(w,a,Enhancement.Stealth);
            w.Remove(radar);
            enemy.Pos=a.Pos+Vector2.up*21;
            w.UpdateIntel();
            Visibility sight=w.Seen(1,a);
            Give(w,a,ActionKind.Cloak);
            Test.Check("08.18",sight==Visibility.Visible && !a.Cloaked && !w.CanEnhance(a,Test.RetiredCloak),
                "The commander remains visible in optical range and has no cloak option.");
        }

        static void Abilities()
        {
            using var w=Battlefield();
            var hero=Hero(w);
            Install(w,hero,Enhancement.Shield);
            for(int i=0;i<120;i++){w.Combat();w.Tick++;}
            float shield=hero.Shield, hp=hero.HP;
            w.CommanderProbeImpact(hero,100);
            Test.Check("08.15",shield>=100 && hero.Shield<shield && hero.HP==hp,
                $"Personal shield absorbed {shield-hero.Shield:F0}, retaining {hero.HP:F0} hull HP");
            Remove(w,hero,Enhancement.Shield);
            hero.HP-=300;
            hp=hero.HP;
            w.Combat();
            bool healing=hero.HP>hp;
            hp=hero.HP;
            w.Tick+=50;
            w.Combat();
            float regular=hero.HP-hp;
            Install(w,hero,Enhancement.Regen);
            hp=hero.HP;
            w.Combat();
            float enhanced=hero.HP-hp;
            Test.Check("08.16",healing && regular>0 && enhanced>regular,$"Regeneration healed {regular:F2} then {enhanced:F2} HP per tick");
            Remove(w,hero,Enhancement.Regen);
            var start=hero.Pos;
            Give(w,hero,Test.RetiredTeleportOrder,position:start+new Vector2(65,15));
            Test.Check("08.19",!w.CanEnhance(hero,Test.RetiredTeleport) && hero.Pos==start,
                "An unsupported teleport order leaves the commander in place.");
            bool[] special=new bool[4];
            float[] effects=new float[4];
            for(int faction=0;faction<4;faction++)
            {
                using var arena=Battlefield(faction);
                var a=Hero(arena);
                Install(arena,a,Enhancement.Special);
                switch(faction)
                {
                    case 0:
                        effects[0]=arena.ShieldCapacity(a);
                        special[0]=effects[0]>0;
                        break;
                    case 1:
                        a.HP-=100;
                        float initial=a.HP;
                        arena.Combat();
                        effects[1]=(a.HP-initial)/World.Dt;
                        special[1]=effects[1]>a.Def.Regen+20;
                        break;
                    case 2:
                        var foe=arena.Add(arena.Find(0,Role.Tank),1,a.Pos+Vector2.up*19);
                        float prior=arena.Players[0].Energy;
                        Give(arena,a,ActionKind.Overcharge,target:foe);
                        effects[2]=prior-arena.Players[0].Energy;
                        special[2]=arena.Shots.Exists(s=>s.Damage>650) && effects[2]==3750;
                        break;
                    case 3:
                        var target=arena.Add(arena.Find(0,Role.Tank),1,a.Pos+Vector2.up*16);
                        for(int i=0;i<8;i++) arena.CommanderProbeArm(a);
                        effects[3]=target.MaxHP-target.HP;
                        special[3]=effects[3]>0 && arena.Flashes.Exists(f=>f.Kind=="beam");
                        break;
                }
            }
            Test.Check("08.23",special.All(x=>x),$"Faction specials supplied {effects[0]:F0} shield, {effects[1]:F1} HP/s, {effects[2]:F0}-energy overcharge and {effects[3]:F0} instant beam damage");
        }

        static void FundAndStep(World w, Func<bool> finished, int max)
        {
            for (int i = 0; i < max && !finished(); ++i)
            {
                w.Players[0].Mass = 10000;
                w.Players[0].Energy = 100000;
                w.Step(null);
            }
        }

        static void Until(World w,Func<bool> finished,int max=3300)
        {
            for(int i=0;i<max && !finished();i++) FundTick(w);
        }

        static Vector2 FactorySite(World w, Unit commander, Spec factory)
        {
            for (int i = 0; i < 48; i++)
            {
                float angle = i * Mathf.PI / 24;
                var point = w.Snap(factory, commander.Pos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 17);
                if (w.CanPlace(factory, point)) return point;
            }
            throw new InvalidOperationException("No legal factory site near commander");
        }

        static void Rush()
        {
            using var w = Battlefield();
            var a = Hero(w);
            var factorySpec = w.Find(0, Role.Factory, 1, Branch.Land);
            Give(w, a, ActionKind.Build, factorySpec.Id, position:FactorySite(w, a, factorySpec));
            var p = w.Players[0];
            float startMass = p.Mass;
            int ticks = 0;
            Unit factory = null;
            while (ticks < 48000)
            {
                w.Industry();
                ticks++;
                factory ??= w.Units.FirstOrDefault(u => u.Owner == 0 && u.Role == Role.Factory && u.Ready);
                if (factory == null) continue;
                if (factory.Def.Tier == 3) break;
                if (factory.Upgrade.Length == 0) Give(w, factory, ActionKind.Upgrade);
            }
            int military = w.Units.Count(u => u.Owner == 0 && !u.Def.Building && u != a);
            Test.Check("20.12", factory?.Def.Tier == 3 && military == 0 && ticks < 48000,
                $"Commander rushed T{factory?.Def.Tier} land HQ from {startMass:F0} starting mass and ordinary income in {ticks*World.Dt:F1}s without producing a military unit");
        }

        static void EngineerConstruction()
        {
            int paid = 0, trained = 0, extracting = 0, restrictions = 0;
            for (int faction = 0; faction < 4; faction++)
            foreach (var branch in new[] { Branch.None, Branch.Land, Branch.Air, Branch.Naval })
            {
                using var w = Battlefield(faction);
                bool mine = branch == Branch.None;
                Branch source = mine ? Branch.Land : branch;
                var plan = mine ? w.Find(faction, Role.Extractor, 2)
                    : w.Specs.Values.Single(d => d.Faction == faction && d.Factory == branch && d.Tier == 2 && d.HQ);
                var site = mine ? w.Map.Deposits.Single().Pos : w.Snap(plan, new Vector2(branch == Branch.Naval ? 275 : 135, 105));
                var worker = w.Add(w.Find(faction, Role.Engineer, 2, source), 0, site + Vector2.up * 10);
                var basic = w.Add(w.Find(faction, Role.Engineer, 1, source), 0, site + Vector2.up * 16);
                var elite = w.Add(w.Find(faction, Role.Engineer, 3, source), 0, site + Vector2.up * 20);
                var next = w.Specs[plan.Upgrade];
                Give(w, basic, ActionKind.Build, plan.Id, position:site);
                bool gated = basic.First == null && !w.CanMake(Hero(w), plan) && w.CanMake(elite, plan) == mine && w.CanMake(worker, plan) == mine
                    && !w.CanMake(worker, next) && !w.CanMake(elite, next)
                    && !w.CanMake(worker, w.Find((faction + 1) % 4, plan.Role, 2, branch));
                w.Config.MaxTier = 1;
                gated &= !w.CanMake(worker, plan);
                w.Config.MaxTier = 4;
                w.Config.Banned = new[] { plan.Id };
                Give(w, worker, ActionKind.Build, plan.Id, position:site);
                gated &= worker.First == null;
                w.Config.Banned = Array.Empty<string>();

                if (mine)
                {
                    var empty = site + Vector2.right * 10;
                    Give(w, worker, ActionKind.Build, plan.Id, position:empty);
                    FundTick(w);
                    gated &= !w.CanPlace(plan, empty) && w.Units.All(u => u.Def != plan);
                }
                else gated &= !w.CanPlace(plan, new Vector2(branch == Branch.Naval ? 135 : 275, 105));
                if (gated) restrictions++;

                FundTick(w);
                var player = w.Players[0];
                float previous = player.MassRate, mass = 0, energy = 0;
                Unit built = null;
                float price = plan.Mass, power = plan.Energy;
                if (mine) Give(w, worker, ActionKind.Build, plan.Id, position:site + Vector2.right * 2);
                else
                {
                    built = w.Add(w.Find(faction, Role.Factory, 1, branch), 0, site);
                    w.UpgradeCost(built, plan, out price, out power, out _);
                    Give(w, built, ActionKind.Upgrade, plan.Id);
                }
                for (int i = 0; i < 2600 && (built?.Def != plan || !built.Ready); i++)
                {
                    FundTick(w);
                    mass += player.MassSpend * World.Dt;
                    energy += player.EnergySpend * World.Dt;
                    built ??= w.Units.Find(u => u.Def == plan && u.Owner == 0);
                }
                if (built?.Def != plan || !built.Ready || built.Pos != site || w.CanPlace(plan, site)) continue;
                if (Mathf.Abs(mass - price) < price * .001f && Mathf.Abs(energy - power) < power * .001f)
                    paid++;
                if (mine)
                {
                    FundTick(w);
                    if (Mathf.Abs(player.MassRate - previous - plan.MassIn) < .01f && w.CanUpgrade(built, next.Id)) extracting++;
                }
                else
                {
                    Give(w, built, ActionKind.Train, worker.Def.Id);
                    bool Delivered() => w.Units.Any(u => u != worker && u.Def == worker.Def && u.Ready && u.Owner == 0);
                    Until(w, Delivered, 400);
                    if (Delivered() && w.CanUpgrade(built, next.Id)) trained++;
                }
            }
            Test.Check("20.08 20.03", trained == 12 && paid == 16,
                $"{trained}/12 upgraded land, air and naval HQs delivered T2 engineers and retained T3 upgrades. {paid}/16 projects charged their full mass and energy costs");
            Test.Check("04.03 20.08", extracting == 4 && restrictions == 16,
                $"{extracting}/4 direct T2 extractors snapped to deposits, earned their rated income and retained upgrades. {restrictions}/16 projects enforced terrain, faction, tier and ban restrictions");
        }

        static void EngineerOrders()
        {
            bool Accepts()
            {
                using var w = Battlefield();
                Unit worker = w.Add(w.Find(0, Role.Engineer, 2), 0, new Vector2(66, 62));
                var generator = w.Find(0, Role.Generator, 2);
                foreach (Spec d in w.Specs.Values.Where(s => s.Faction == 0 && s.Tier == 2 && (s.HQ || s.Role == Role.Extractor)))
                {
                    Give(w, worker, ActionKind.Build, generator.Id, position:new Vector2(76, 62));
                    if (worker.First?.Text != generator.Id) return false;
                    Give(w, worker, ActionKind.Build, d.Id, position:w.Map.Deposits.Single().Pos);
                    if (worker.First?.Text != (d.HQ ? generator.Id : d.Id)) return false;
                }
                return true;
            }
            Test.Check("29.21", Accepts(), "Engineers accept direct T2 extractor orders and reject direct HQ construction.");
        }

        static void Factories()
        {
            using var w=Battlefield();
            var a=Hero(w);
            var landSpec=w.Find(0,Role.Factory,1,Branch.Land);
            var airSpec=w.Find(0,Role.Factory,1,Branch.Air);
            var navalSpec=w.Find(0,Role.Factory,1,Branch.Naval);
            var firstPos=FactorySite(w,a,landSpec);
            Give(w,a,ActionKind.Build,landSpec.Id,position:firstPos);
            Until(w,()=>w.Units.Any(u=>u.Def==landSpec && u.Ready));
            var secondPos=FactorySite(w,a,landSpec);
            Give(w,a,ActionKind.Build,landSpec.Id,position:secondPos);
            Until(w,()=>w.Units.Count(u=>u.Def==landSpec && u.Ready)==2);
            var land=w.Units.First(u=>u.Def==landSpec && u.Ready);
            var spare=w.Units.Last(u=>u.Def==landSpec && u.Ready);
            var tank=w.Find(0,Role.Tank,1,Branch.Land);
            Give(w,land,ActionKind.Train,tank.Id);
            Give(w,spare,ActionKind.Train,tank.Id);
            FundTick(w);
            Test.Check("20.13",land!=spare && land.Project>0 && spare.Project>0,
                $"Factories {land.Id} and {spare.Id} streamed separate tank orders at {land.Project:P2} and {spare.Project:P2}");
            Give(w,land,ActionKind.RemoveProduction,value:0);
            Give(w,spare,ActionKind.RemoveProduction,value:0);
            var air=w.Add(airSpec,0,new Vector2(145,56));
            var navy=w.Add(navalSpec,0,new Vector2(275,60));
            var engineers=new[] {w.Find(0,Role.Engineer,1,Branch.Land),w.Find(0,Role.Engineer,2,Branch.Land),w.Find(0,Role.Engineer,3,Branch.Land)};
            int[] built=new int[3];
            bool nextLocked=!w.CanMake(land,engineers[1]);
            for(int tier=1;tier<=3;tier++)
            {
                if(tier>1)
                {
                    Give(w,land,ActionKind.Upgrade);
                    Until(w,()=>land.Upgrade.Length==0);
                }
                var spec=engineers[tier-1];
                Give(w,land,ActionKind.Train,spec.Id);
                FundAndStep(w,()=>w.Units.Any(u=>u.Owner==0 && u.Def==spec && u.Ready && u.Launch==null),2300);
                built[tier-1]=w.Units.Count(u=>u.Owner==0 && u.Def==spec && u.Ready);
            }
            Test.Check("20.01 20.08",nextLocked && built.All(n=>n==1),$"Land production unlocked and built engineering tiers I, II and III: {string.Join(",",built)}");
            Test.Check("20.04 20.14",land.Def.Tier==3 && spare.Def.Tier==1 && land.Pos==firstPos,
                $"Concentrating upgrades on factory {land.Id} left it at tier {land.Def.Tier} and its neighbor {spare.Id} at {spare.Def.Tier}");
            bool branchesSeparate=land.Def.Tier==3 && !w.CanMake(air,w.Find(0,Role.Engineer,2,Branch.Air)) && !w.CanMake(navy,w.Find(0,Role.Engineer,2,Branch.Naval));
            var advanced=w.Units.First(u=>u.Def==engineers[2]);
            var prototype=w.Find(0,Role.Behemoth,4);
            var basic=w.Units.First(u=>u.Def==engineers[0]);
            var site=advanced.Pos+Vector2.right*15;
            for(int i=0;i<12 && !w.CanPlace(prototype,w.Snap(prototype,site));i++)
                site=advanced.Pos+new Vector2(Mathf.Cos(i*.53f),Mathf.Sin(i*.53f))*16;
            bool oldLocked=!w.CanMake(basic,prototype);
            Give(w,advanced,ActionKind.Build,prototype.Id,position:site);
            FundAndStep(w,()=>w.Units.Any(u=>u.Def==prototype && u.Ready),15500);
            var experimental=w.Units.Find(u=>u.Def==prototype && u.Ready);
            Test.Check("20.02",oldLocked && experimental!=null,$"T3 engineer built {experimental?.Def.Name ?? "no experimental"} and T1 eligibility was {!oldLocked}");
            var scout=w.Find(0,Role.Scout,1,Branch.Land);
            Give(w,land,ActionKind.Train,scout.Id);
            FundAndStep(w,()=>w.Units.Any(u=>u.Def==scout && u.Ready),2300);
            var recon=w.Units.FirstOrDefault(u=>u.Def==scout && u.Ready);
            w.Config.Fog=true;
            var enemy=w.Add(w.Find(0,Role.Tank),1,new Vector2(202,265));
            experimental.Stance=2;
            w.UpdateIntel();
            bool unseen=w.Seen(0,enemy)<Visibility.Visible;
            if(recon!=null)
            {
                Give(w,recon,ActionKind.Move,position:new Vector2(194,244));
                for(int i=0;i<450 && w.Seen(0,enemy)<Visibility.Visible;i++) w.Step(null);
            }
            var spotted=w.Seen(0,enemy);
            Test.Check("20.15",recon!=null && unseen && spotted==Visibility.Visible && recon.Def.Speed>tank.Speed,
                $"After T4 construction, T3 HQ produced a T1 scout that identified an enemy at {Vector2.Distance(recon?.Pos??Vector2.zero,enemy.Pos):F1} units with {scout.Vision:F0} sight and {scout.Speed:F1} speed");
            w.Config.Fog=false;
            var mex=w.Add(w.Find(0,Role.Extractor),0,w.Map.Deposits.First(d=>d.Kind==DepositKind.Mass).Pos);
            int mexId=mex.Id; Vector2 mexPos=mex.Pos;
            Give(w,mex,ActionKind.Upgrade);
            Until(w,()=>mex.Upgrade.Length==0);
            Give(w,mex,ActionKind.Upgrade);
            Until(w,()=>mex.Upgrade.Length==0);
            Test.Check("20.10 20.11",mex.Id==mexId && mex.Pos==mexPos && mex.Def.Tier==3 && navy.Def.Tier==1 && air.Def.Tier==1,
                $"Extractor {mexId} reached T{mex.Def.Tier} in place at {mex.Pos} while air and naval remained T1");
            Give(w,air,ActionKind.Upgrade);
            Until(w,()=>air.Upgrade.Length==0);
            bool airAlone=air.Def.Tier==2 && navy.Def.Tier==1;
            Give(w,navy,ActionKind.Upgrade);
            Until(w,()=>navy.Upgrade.Length==0);
            var shared=w.Find(0,Role.Engineer,2,Branch.Air);
            int beforeTraining=w.Units.Count(u=>u.Def==shared && u.Ready);
            var naval=w.Find(0,Role.Engineer,2,Branch.Naval);
            Give(w,air,ActionKind.Train,shared.Id);
            Give(w,navy,ActionKind.Train,naval.Id);
            bool BothDelivered() => w.Units.Count(u=>u.Def==shared && u.Ready)==beforeTraining+2;
            Until(w,BothDelivered);
            bool supplied=shared==naval && BothDelivered();
            Test.Check("20.03 20.16",branchesSeparate && airAlone && shared==engineers[1] && supplied && land.Def.Tier==3,
                $"Branch upgrades separately reached land/air/naval T{land.Def.Tier}/{air.Def.Tier}/{navy.Def.Tier}, then the air and naval yards both delivered regular T2 engineers");
            var support=w.Specs[spare.Def.SupportUpgrade];
            var hq=w.Specs[spare.Def.Upgrade];
            w.UpgradeCost(spare,support,out float sm,out float se,out _);
            w.UpgradeCost(spare,hq,out float hm,out float he,out _);
            bool granted=w.CanUpgrade(spare,support.Id);
            Give(w,spare,ActionKind.Upgrade,support.Id);
            Until(w,()=>spare.Upgrade.Length==0);
            Test.Check("20.05 20.06",land.Def.HQ && granted && spare.Def.Support && sm<hm && se<he,
                $"Land HQ enabled support conversion for {sm:F0}/{se:F0} mass/energy versus HQ conversion {hm:F0}/{he:F0}");
            Give(w,spare,ActionKind.Train,engineers[1].Id);
            FundTick(w);
            float paid=spare.Project;
            w.Kill(land);
            for(int i=0;i<4;i++) FundTick(w);
            Test.Check("20.07",paid>0 && spare.Project==paid && !w.CanMake(spare,engineers[1]) && w.CanMake(spare,tank),
                $"Losing HQ froze T2 production at {spare.Project:P2} while T1 tank remained available");
        }
    }

    public partial class World
    {
        internal bool CommanderProbeCanShoot(Unit a,Gun gun,Unit b) => CombatCanAttack(a,gun,b);
        internal void CommanderProbeArm(Unit a) => CombatArmament(a,Units.IndexOf(a));
        internal void CommanderProbeImpact(Unit a,float damage) =>
            CombatImpact(combatOvercharge,CombatCenter(a),damage,0,1,a);

        internal float CommanderProbeShot(Unit a,Unit target,ShotKind kind=ShotKind.Bolt)
        {
            Shots.Clear();
            foreach(var mount in a.Mounts) mount.Cooldown=0;
            Issue(new Command {Ids=new[]{a.Id},Player=a.Owner,Kind=ActionKind.Attack,Target=target.Id,Pos=target.Pos});
            for(int i=0;i<30;i++)
            {
                CombatArmament(a,Units.IndexOf(a));
                var shot=Shots.Find(s=>s.Source==a.Id && s.Gun.Kind==kind && s.Target==target.Id);
                if(shot!=null) return shot.Damage;
            }
            return 0;
        }
    }
}
