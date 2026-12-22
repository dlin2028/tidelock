using System;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class Allies
    {
        static readonly Vector2 Home=new Vector2(60,60);
        static readonly Vector2 Workshop=new Vector2(170,150);
        static readonly Vector2 Forward=new Vector2(230,245);
        static readonly Vector2 Port=new Vector2(455,315);
        static readonly Vector2 TestDeposit=new Vector2(245,252);

        public static void Run()
        {
            Teams();
            SharedVision();
            Supplies();
            Gifts();
            JointIndustry();
            ShieldAndDefenses();
            Lift();
            Communications();
            CoordinatedVolley();
            InheritanceRules();
            Specializations();
        }

        static Setup Fixture(bool fog=false,float income=1)
        {
            const int resolution=11;
            var heights=new float[resolution*resolution];
            for (int z=0;z<resolution;z++)
            for (int x=0;x<resolution;x++)
                heights[z*resolution+x]=x>=8 ? -8 : 2;
            var map=new CustomMap
            {
                Size=500, Resolution=resolution, Heights=heights,
                Starts=new[] { Home,new Vector2(145,60),new Vector2(315,425) },
                Deposits=new[] { new Deposit { Kind=DepositKind.Mass, Pos=TestDeposit } },
                Trees=Array.Empty<Vector2>(), Rocks=Array.Empty<Vector2>(), Ruins=Array.Empty<Vector2>()
            };
            return new Setup
            {
                Fog=fog, Income=income, Army=0, Mode=Rule.Assassination, Map=MapKind.Custom, Custom=JsonUtility.ToJson(map),
                Seats=new[] {new Seat { Name="Yard", Spawn=0 },new Seat { Name="Kite", Spawn=1, Faction=1 },
                    new Seat { Name="Far side", Spawn=2, Faction=2, Team=1 }}
            };
        }

        static void Order(World w,int player,ActionKind kind,Unit actor,int target=0,Vector2 pos=default,string text="",int value=0)
            => w.Issue(new Command { Player=player, Kind=kind, Ids=actor==null ? Array.Empty<int>() : new[] {actor.Id},
                Target=target, Pos=pos, Text=text, Value=value });

        static void StepUntil(World w,int limit,Func<bool> done)
        {
            for (int n=0;n<limit && !done();n++) w.Step(null);
        }

        static Unit UnitOf(World w,int owner,Role role,Vector2 pos,int tier=1,Branch branch=Branch.None)
            => w.Add(w.Find(w.Players[owner].Seat.Faction,role,tier,branch),owner,pos);

        static void Teams()
        {
            var seats=new Seat[16];
            for (int i=0;i<seats.Length;i++) seats[i]=new Seat { Name="Seat "+i, Team=i/8, Faction=i%4, Spawn=i };
            using var w=new World(new Setup { Army=0, Map=MapKind.Team, Seats=seats });
            w.Step(null);
            var friendly=seats.Select((_,i)=>i).Count(i=>w.Allies(0,i) && w.Get(w.Players[i].Commander)!=null);
            var opposing=seats.Select((_,i)=>i).Count(i=>w.Allies(15,i) && w.Get(w.Players[i].Commander)!=null);
            int unique=w.Players.Select(p=>w.Get(p.Commander)?.Pos).Distinct().Count();
            Test.Check("25.01",friendly==8 && opposing==8 && unique==16 && !w.Allies(0,15) && w.Winner==-1,
                $"{friendly} vs {opposing} active commanders across {unique} spawn points at tick {w.Tick}");
        }

        static void SharedVision()
        {
            using var w=new World(Fixture(true));
            Unit hostile=UnitOf(w,2,Role.Tank,Forward);
            w.UpdateIntel();
            var before=w.Seen(0,hostile);
            UnitOf(w,1,Role.Scout,Forward+new Vector2(0,12),1,Branch.Land);
            w.UpdateIntel();
            Test.Check("25.02",before==Visibility.Hidden && w.Seen(0,hostile)==Visibility.Visible && w.Seen(1,hostile)==Visibility.Visible,
                $"Opponent was {before}; ally scouting changed contact to {w.Seen(0,hostile)} for both players");
        }

        static void Supplies()
        {
            using var w=new World(Fixture(income:0));
            var donor=w.Players[0];
            var relief=w.Players[1];
            var hostile=w.Players[2];
            donor.Mass=480; donor.Energy=1700;
            relief.Mass=20; relief.Energy=75;
            Order(w,0,ActionKind.ShareMass,null,120,value:1);
            Order(w,0,ActionKind.ShareEnergy,null,525,value:1);
            float hostileMass=hostile.Mass;
            Order(w,0,ActionKind.ShareMass,null,250,value:2);
            Test.Check("25.03",relief.Mass==140 && donor.Mass==360 && relief.Energy==600 && donor.Energy==1175 && hostile.Mass==hostileMass,
                $"Transferred {relief.Mass-20:F0} mass and {relief.Energy-75:F0} energy; hostile recipient stayed at {hostile.Mass:F0} mass");

            w.Step(null);
            donor.Mass=donor.MassCap+73;
            donor.Energy=donor.EnergyCap+280;
            float mass=relief.Mass, energy=relief.Energy;
            w.Step(null);
            bool shared=Mathf.Abs(relief.Mass-mass-73)<.02f && Mathf.Abs(relief.Energy-energy-280)<.02f;
            float massShared=relief.Mass-mass, energyShared=relief.Energy-energy;
            w.Config.Share=false;
            donor.Mass=donor.MassCap+99;
            mass=relief.Mass;
            w.Step(null);
            Test.Check("25.04",shared && Mathf.Abs(relief.Mass-mass)<.02f && donor.OverflowMass>98,
                $"Overflow supplied ally {massShared:F0} mass and {energyShared:F0} energy; disabling it left {donor.OverflowMass:F0} unshared");
        }

        static void Gifts()
        {
            using var w=new World(Fixture());
            Unit tank=UnitOf(w,0,Role.Tank,Workshop+new Vector2(-11,0));
            Unit factory=UnitOf(w,0,Role.Factory,Workshop+new Vector2(0,13),1,Branch.Land);
            Unit engineer=UnitOf(w,0,Role.Engineer,Workshop);
            w.Issue(new Command { Player=0, Kind=ActionKind.Gift, Ids=new[] {tank.Id,factory.Id,engineer.Id,w.Players[0].Commander}, Value=1 });
            Test.Check("25.05",tank.Owner==1 && w.Get(w.Players[0].Commander)?.Owner==0 && w.Players[1].Count==4,
                $"Tank now owned by seat {tank.Owner}; recipient has {w.Players[1].Count} units and donor still owns its commander");
            Test.Check("25.06",factory.Owner==1 && factory.Ready && factory.Def.Building,
                $"Ready factory {factory.Def.Id} transferred to seat {factory.Owner}");
            Test.Check("25.07",engineer.Owner==1 && engineer.Def.Builder && engineer.OriginalOwner==0,
                $"Builder {engineer.Def.Id} belongs to seat {engineer.Owner} with seat {engineer.OriginalOwner} as the original owner");
            var generator=w.Find(0,Role.Generator);
            bool ownerCan=w.CanMake(engineer,generator);
            bool ownCommanderCan=w.CanMake(w.Get(w.Players[1].Commander),generator);
            Order(w,1,ActionKind.Build,engineer,pos:Workshop+new Vector2(8,0),text:generator.Id);
            Unit built=null;
            StepUntil(w,320,()=> (built=w.Units.Find(u=>u.Owner==1 && u.Role==Role.Generator && u.Ready))!=null);
            Test.Check("25.08",ownerCan && !ownCommanderCan && built?.Def==generator,
                $"Seat 1 used the transferred faction-0 engineer to finish {built?.Def.Id ?? "no generator"} in {w.Tick} ticks");
        }

        static void JointIndustry()
        {
            using var w=new World(Fixture());
            var engineer=UnitOf(w,1,Role.Engineer,Workshop);
            var product=w.Add(w.Find(0,Role.Generator),0,Workshop+new Vector2(8,0),.20f);
            Order(w,1,ActionKind.Assist,engineer,product.Id);
            StepUntil(w,260,()=>product.Ready);
            Test.Check("25.09",product.Ready && product.Owner==0 && engineer.Owner==1,
                $"Allied engineer took seat-0 generator from 20% to {product.Progress:P0} in {w.Tick} ticks");

            var tank=UnitOf(w,0,Role.Tank,Workshop+new Vector2(-8,0));
            tank.HP=tank.MaxHP*.4f;
            float damaged=tank.HP;
            Order(w,1,ActionKind.Repair,engineer,tank.Id);
            StepUntil(w,400,()=>tank.HP>=tank.MaxHP-.05f);
            Test.Check("25.10",tank.HP>=tank.MaxHP-.05f && tank.Owner!=engineer.Owner,
                $"Allied engineer repaired the tank from {damaged:F0} to {tank.HP:F0}/{tank.MaxHP:F0} hull");
        }

        static void ShieldAndDefenses()
        {
            using var w=new World(Fixture());
            var barrier=UnitOf(w,0,Role.Shield,Workshop,2);
            var tank=UnitOf(w,1,Role.Tank,Workshop+new Vector2(5,0));
            var attacker=UnitOf(w,2,Role.Turret,Workshop+new Vector2(barrier.Def.Bubble+9,0),2);
            Order(w,1,ActionKind.Stance,tank,value:2);
            Order(w,2,ActionKind.Attack,attacker,tank.Id);
            float shield=barrier.Shield;
            StepUntil(w,150,()=>barrier.Shield<shield-.1f || tank.HP<tank.MaxHP-.01f);
            float protectedHp=tank.HP, shieldSpent=shield-barrier.Shield;
            Order(w,0,ActionKind.Toggle,barrier);
            StepUntil(w,150,()=>tank.HP<protectedHp-.01f);
            Test.Check("25.11",shieldSpent>0 && protectedHp==tank.MaxHP && tank.HP<protectedHp,
                $"Ally shield absorbed {shieldSpent:F0}; tank remained at {protectedHp:F0} HP and fell to {tank.HP:F0} when shield switched off");

            var defender=UnitOf(w,0,Role.Turret,attacker.Pos+new Vector2(0,-15));
            float enemyHull=attacker.HP;
            Order(w,0,ActionKind.Attack,defender,attacker.Id);
            StepUntil(w,100,()=>attacker.HP<enemyHull-.05f);
            Test.Check("25.17",attacker.HP<enemyHull && w.Allies(defender.Owner,tank.Owner),
                $"Seat-{defender.Owner} defensive turret hit seat-{tank.Owner}'s attacker for {enemyHull-attacker.HP:F0} damage");
        }

        static void Lift()
        {
            using var w=new World(Fixture());
            var lift=UnitOf(w,0,Role.Transport,Workshop,1,Branch.Air);
            var cargo=UnitOf(w,1,Role.Engineer,Workshop+new Vector2(1,0));
            Order(w,1,ActionKind.Load,cargo,lift.Id);
            StepUntil(w,180,()=>cargo.Carrier==lift.Id);
            bool boarded=cargo.Carrier==lift.Id && lift.Cargo.Contains(cargo.Id);
            Vector2 landing=Workshop+new Vector2(35,12);
            if (boarded)
            {
                Order(w,0,ActionKind.Unload,lift,pos:landing);
                StepUntil(w,240,()=>cargo.Carrier==0);
            }
            float error=Vector2.Distance(cargo.Pos,landing);
            Test.Check("25.12",boarded && cargo.Carrier==0 && cargo.Owner==1 && error<12,
                $"Seat {cargo.Owner} engineer boarded seat-{lift.Owner} lift={boarded}; landed {error:F1} units from destination");
        }

        static void Communications()
        {
            using var w=new World(Fixture());
            Order(w,0,ActionKind.Chat,null,text:"Kite, cover the east road.");
            Order(w,0,ActionKind.Ping,null,pos:Forward,text:"East road",value:1);
            Notice chat=w.Notices[w.Notices.Count-2], marker=w.Notices[w.Notices.Count-1];
            Test.Check("25.14",chat.Text=="Kite, cover the east road." && !chat.Ping && w.CanReadNotice(chat,1) && !w.CanReadNotice(chat,2),
                $"Seat {chat.Owner} sent a {chat.Text.Length}-character message; ally sees it and opponent cannot");
            Test.Check("25.15",marker.Ping && marker.Annotation && marker.Text=="East road" && marker.Pos==Forward &&
                    w.CanReadNotice(marker,1) && !w.CanReadNotice(marker,2),
                $"Allied map annotation saved at ({marker.Pos.x:F0}, {marker.Pos.y:F0}); opponent cannot see it");
        }

        static void CoordinatedVolley()
        {
            using var w=new World(Fixture());
            var left=UnitOf(w,0,Role.Artillery,Workshop,1,Branch.Land);
            var right=UnitOf(w,1,Role.Artillery,Workshop+new Vector2(4,0),1,Branch.Land);
            var target=Workshop+new Vector2(2,29);
            Order(w,0,ActionKind.Coordinate,left,pos:target);
            int firstSchedule=left.First?.Started ?? -1;
            StepUntil(w,11,()=>false);
            Order(w,1,ActionKind.Coordinate,right,pos:target);
            int secondSchedule=right.First?.Started ?? -2;
            int firstFire=-1,secondFire=-1;
            for (int i=0;i<100 && (firstFire<0 || secondFire<0);i++)
            {
                int tick=w.Tick;
                w.Step(null);
                if (firstFire<0 && left.Mounts.Any(m=>m.Cooldown>.01f)) firstFire=tick;
                if (secondFire<0 && right.Mounts.Any(m=>m.Cooldown>.01f)) secondFire=tick;
            }
            Test.Check("25.16",firstSchedule==secondSchedule && firstFire==firstSchedule && secondFire==firstFire,
                $"Allied orders 11 ticks apart resolved at tick {firstSchedule}/{secondSchedule}; guns first fired at {firstFire}/{secondFire}");
        }

        static void InheritanceRules()
        {
            using var full=new World(Fixture());
            var factory=UnitOf(full,0,Role.Factory,Workshop,1,Branch.Land);
            var tank=UnitOf(full,0,Role.Tank,Workshop+new Vector2(0,12));
            Order(full,0,ActionKind.SelfDestruct,full.Get(full.Players[0].Commander));
            full.Victory();
            Test.Check("25.18",full.Players[0].Out && factory.Owner==1 && tank.Owner==1,
                $"Commander loss gave ally both {factory.Def.Id} and {tank.Def.Id}; previous seat is marked defeated");
            var engineer=full.Find(0,Role.Engineer,1,Branch.Land);
            Order(full,1,ActionKind.Train,factory,text:engineer.Id);
            StepUntil(full,160,()=>full.Units.Exists(u=>u.Owner==1 && u.Def==engineer && u.Ready));
            var replacement=full.Units.Find(u=>u.Owner==1 && u.Def==engineer && u.Ready);
            Test.Check("25.21",full.Winner==-1 && replacement!=null && full.Get(full.Players[1].Commander)!=null,
                $"Surviving teammate trained replacement engineer {replacement?.Id ?? 0} from inherited factory; match remains active");

            var shortConfig=Fixture();
            shortConfig.Inherit=Inheritance.UntilDeath;
            using var shortened=new World(shortConfig);
            var gift=UnitOf(shortened,0,Role.Tank,Workshop);
            Order(shortened,0,ActionKind.Gift,gift,value:1);
            bool delivered=gift.Owner==1 && !gift.Dead;
            Order(shortened,0,ActionKind.Resign,null);
            Test.Check("25.19",delivered && gift.Dead && shortened.Players[0].Out,
                $"A living ally received the tank, then lost it with its original owner under Until Death={gift.Dead}");

            var destroyConfig=Fixture();
            destroyConfig.Inherit=Inheritance.Destroy;
            using var destroy=new World(destroyConfig);
            var scrapped=UnitOf(destroy,0,Role.Tank,Workshop);
            var kept=UnitOf(destroy,0,Role.Tank,Workshop+new Vector2(0,15));
            Order(destroy,0,ActionKind.Gift,kept,value:1);
            Order(destroy,0,ActionKind.Resign,null);
            Test.Check("25.20",full.Get(tank.Id)!=null && shortened.Get(gift.Id)==null && destroy.Get(scrapped.Id)==null && destroy.Get(kept.Id)!=null,
                $"Full Share inherited={full.Get(tank.Id)!=null}; Until Death kept gift={shortened.Get(gift.Id)!=null}; Destroy kept prior gift={destroy.Get(kept.Id)!=null}");
        }

        static void Specializations()
        {
            using var w=new World(Fixture());
            var crafts=new Unit[10];
            for (int i=0;i<crafts.Length;i++)
                crafts[i]=UnitOf(w,0,Role.Fighter,Workshop+new Vector2(i*6,0),1,Branch.Air);
            UnitOf(w,1,Role.Hydro,Workshop+new Vector2(0,22));
            var yard=UnitOf(w,1,Role.Generator,Workshop+new Vector2(8,22),2);
            var oldOwner=w.GetTeamRole(0);
            var oldAlly=w.GetTeamRole(1);
            Test.Check("25.22",oldOwner==TeamDuty.Air,
                $"{crafts.Length} operational fighters made the first seat specialize in {oldOwner}");
            Test.Check("25.25",oldAlly==TeamDuty.Economy && yard.Def.EnergyIn>0,
                $"Hydro and Tier {yard.Def.Tier} generation yielded {oldAlly} specialization");

            w.Issue(new Command { Player=0, Kind=ActionKind.Gift, Value=1, Ids=crafts.Select(p=>p.Id).ToArray() });
            for (int i=0;i<3;i++) UnitOf(w,0,Role.Tank,Workshop+new Vector2(i*6,-12),1,Branch.Land);
            w.Step(null);
            var front=w.GetTeamRole(0);
            var air=w.GetTeamRole(1);
            Test.Check("25.13",oldOwner==TeamDuty.Air && oldAlly==TeamDuty.Economy && front==TeamDuty.Frontline && air==TeamDuty.Air,
                $"Team changed from {oldOwner}/{oldAlly} to {front}/{air} as aircraft moved and ground forces took their place");
            Test.Check("25.24",front==TeamDuty.Frontline,
                $"Three tanks and a commander produced the {front} specialization after air assets were gifted");

            using var naval=new World(Fixture());
            var frigate=UnitOf(naval,0,Role.Frigate,Port,1,Branch.Naval);
            UnitOf(naval,0,Role.Submarine,Port+new Vector2(0,13),1,Branch.Naval);
            Test.Check("25.23",naval.Map.Pass(frigate.Pos,frigate.Layer,frigate.Def.Radius) && naval.GetTeamRole(0)==TeamDuty.Navy,
                $"Frigate and submarine in {naval.Map.Height(frigate.Pos):F0}-deep water produced {naval.GetTeamRole(0)} specialization");

            using var expansion=new World(Fixture());
            var extractor=expansion.Find(0,Role.Extractor);
            Vector2 start=expansion.Get(expansion.Players[0].Commander).Pos;
            Vector2 enemy=expansion.Get(expansion.Players[2].Commander).Pos;
            var deposit=expansion.Map.Deposits.Where(d=>d.Kind==DepositKind.Mass && expansion.CanPlace(extractor,d.Pos) &&
                Vector2.Distance(start,d.Pos)>65 && Vector2.Distance(enemy,d.Pos)>65)
                .OrderBy(d=>(d.Pos-TestDeposit).sqrMagnitude).FirstOrDefault();
            Unit engineer=null;
            if (deposit!=null)
            {
                engineer=UnitOf(expansion,0,Role.Engineer,deposit.Pos+new Vector2(7,0));
                Order(expansion,0,ActionKind.Build,engineer,pos:deposit.Pos,text:extractor.Id);
            }
            StepUntil(expansion,150,()=>expansion.Units.Exists(u=>u.Owner==0 && u.Def==extractor && u.Ready));
            int expansions=expansion.Units.Count(u=>u.Owner==0 && u.Def==extractor && u.Ready);
            Test.Check("25.26",expansions==1 && expansion.GetTeamRole(0)==TeamDuty.Expansion,
                $"Engineer completed {expansions} extractor {Vector2.Distance(start,deposit?.Pos ?? start):F0} units from home; role is {expansion.GetTeamRole(0)}");

            using var experiment=new World(Fixture());
            var walker=UnitOf(experiment,1,Role.Walker,Workshop,4);
            Test.Check("25.27",walker.Def.Tier==4 && experiment.GetTeamRole(1)==TeamDuty.Experimental,
                $"{walker.Def.Name} at tech {walker.Def.Tier} produced {experiment.GetTeamRole(1)} specialization");

            using var battery=new World(Fixture());
            var gun=UnitOf(battery,0,Role.Supergun,Workshop,4);
            Test.Check("25.28",gun.Def.Guns.Any(g=>g.Range>100) && battery.GetTeamRole(0)==TeamDuty.Artillery,
                $"{gun.Def.Name} can reach {gun.Def.Guns.Max(g=>g.Range):F0} units; specialization {battery.GetTeamRole(0)}");

            using var support=new World(Fixture());
            var shield=UnitOf(support,0,Role.Shield,Workshop,2);
            UnitOf(support,0,Role.Station,Workshop+new Vector2(0,10),2);
            Test.Check("25.29",shield.Def.Bubble>0 && support.GetTeamRole(0)==TeamDuty.Support,
                $"Shield bubble and engineering station produced {support.GetTeamRole(0)} specialization");

            using var signals=new World(Fixture());
            var omni=UnitOf(signals,0,Role.Omni,Workshop,3);
            UnitOf(signals,0,Role.Radar,Workshop+new Vector2(0,10),2);
            Test.Check("25.30",omni.Def.Omni>0 && signals.GetTeamRole(0)==TeamDuty.Intelligence,
                $"Omni sensor range {omni.Def.Omni:F0} with radar infrastructure produced {signals.GetTeamRole(0)} specialization");
        }
    }
}
