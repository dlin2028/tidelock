using System;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class Strategies
    {
        static Vector2 P(float x, float z) => new Vector2(x,z);
        static World SetupField(bool water=false, bool intel=false, int faction=0, Rule rule=Rule.Sandbox, int size=320)
        {
            var map = new CustomMap { Size=size, Resolution=33, Heights=new float[33*33],
                Starts=new[]{P(24,24),P(288,288),P(24,288)}, Deposits=Array.Empty<Deposit>(),
                Rocks=Array.Empty<Vector2>(), Trees=Array.Empty<Vector2>(), Ruins=Array.Empty<Vector2>() };
            for (int i=0;i<map.Heights.Length;i++)
                map.Heights[i]=water && i%33>=13 && i%33<=19 ? -4 : 2;
            var w=new World(new Setup { Army=0, Fog=intel, Share=false, Mode=rule, Map=MapKind.Custom,
                Custom=JsonUtility.ToJson(map),Seats=new[]{new Seat{Faction=faction}, new Seat{Team=1,Spawn=1,Faction=1},new Seat{Spawn=2}}});
            w.Map.Deposits.Clear();
            w.Map.Deposits.Add(new Deposit {Kind=DepositKind.Mass,Pos=P(230,210)});
            foreach(var u in w.Units) if(u.Def.Debris) w.Remove(u);
            w.Step(null);
            return w;
        }
        static Unit Add(World w,string id,int seat,float x,float y) => w.Add(w.Specs[id],seat,P(x,y));
        static void Order(World w,Unit u,ActionKind k,Unit target=null,Vector2 pos=default,string text="",int value=0)
            => w.Issue(new Command {Player=u.Owner, Kind=k, Ids=new[]{u.Id}, Target=target?.Id??0, Pos=target?.Pos??pos, Text=text, Value=value});
        static bool Until(World w,int cap,Func<bool> end)
        {
            for(int n=0;n<cap && w.Winner==-1 && !end();n++) w.Step(null);
            return end();
        }
        static Unit Build(World w,Unit engineer,Spec d,Vector2 pos,int limit=900)
        {
            var snapped=w.Snap(d,pos);
            Order(w,engineer,ActionKind.Build,pos:pos,text:d.Id);
            Unit Find()=>w.Units.Find(u=>u.Def==d && u.Ready && u.Owner==engineer.Owner && (u.Pos-snapped).sqrMagnitude<9);
            Until(w,limit,()=>Find()!=null);
            w.Step(null);
            return Find();
        }
        public static void Run()
        {
            Commander();
            Raids();
            Infrastructure();
            Crossings();
            Escalation();
            Recovery();
        }
        static void Commander()
        {
            using (var w=SetupField())
            {
                var leader=w.Get(w.Players[0].Commander);
                var site=Add(w,"1.mex1",1,230,210);
                Vector2 start=leader.Pos;
                Order(w,leader,ActionKind.Attack,site);
                Until(w,1200,()=>site.Dead);
                Test.Check("27.01",site.Dead && (start-leader.Pos).magnitude>180 && w.Players[0].Built==0,
                    $"A starting commander crossed {(start-leader.Pos).magnitude:0} units and removed the distant extractor before building anything.");
            }
            using(var w=SetupField(rule:Rule.Assassination))
            {
                var a=w.Get(w.Players[0].Commander);
                var b=w.Get(w.Players[1].Commander);
                Vector2 start=a.Pos;
                Order(w,a,ActionKind.Attack,b);
                Until(w,1800,()=>b.HP<b.MaxHP);
                Test.Check("27.03",Vector2.Distance(start,a.Pos)>180 && b.HP<b.MaxHP,
                    $"Commander physically advanced {Vector2.Distance(start,a.Pos):0} units before engaging.");
                for(int i=0;i<7;i++)
                {
                    var tank=Add(w,"0.tank1",0,274+i*4,272);
                    Order(w,tank,ActionKind.Attack,b);
                }
                Until(w,500,()=>w.Winner!=-1);
                Test.Check("27.02",b.Dead && w.Winner==0,$"Focused orders on the enemy commander ended assassination with team {w.Winner} at tick {w.Tick}.");
            }
            using(var w=SetupField())
            {
                var hero=w.Get(w.Players[0].Commander);
                Add(w,"0.gen2",0,52,30);
                Add(w,"0.mex2",0,70,30);
                Add(w,"0.energystore1",0,90,30);
                Order(w,hero,ActionKind.Enhance,value:(int)Enhancement.Damage);
                Until(w,900,()=>hero.Has(Enhancement.Damage) && w.Players[0].Energy>=7500);
                var unit=Add(w,"1.tank1",1,hero.Pos.x,hero.Pos.y+24);
                float before=w.Players[0].Energy;
                Order(w,hero,ActionKind.Overcharge,unit);
                float spent=before-w.Players[0].Energy;
                Until(w,4,()=>unit.Dead);
                Test.Check("27.05",unit.Dead && spent>0 && hero.Cooldown>0,$"Manual overcharge spent {spent:0} energy and eliminated a tank in four ticks or less.");
                var post=Add(w,"1.turret1",1,hero.Pos.x,hero.Pos.y+102);
                var origin=hero.Pos;
                Order(w,hero,ActionKind.Attack,post);
                Until(w,390,()=>post.Dead);
                Test.Check("27.04",hero.Has(Enhancement.Damage) && post.Dead && !hero.Dead && (hero.Pos-origin).magnitude>20,
                    $"Damage-enhanced commander advanced {(hero.Pos-origin).magnitude:0} units and broke the turret with {hero.HP:0} health left.");
            }
        }
        static void Raids()
        {
            using(var w=SetupField())
            {
                var site=Add(w,"1.mex1",1,230,210);
                w.Step(null);
                float before=w.Players[1].MassRate;
                var a=Add(w,"0.tank1",0,167,210);
                var b=Add(w,"0.tank1",0,167,206);
                Order(w,a,ActionKind.Attack,site);
                Order(w,b,ActionKind.Attack,site);
                Until(w,350,()=>site.Dead);
                w.Step(null);
                Test.Check("27.08",site.Dead && before>w.Players[1].MassRate,$"Two tanks crossed to a remote extractor. Income went from {before} to {w.Players[1].MassRate} mass/s.");
                var eng=Add(w,"0.engineer1",0,220,215);
                var capture=Build(w,eng,w.Specs["0.mex1"],site.Pos);
                Test.Check("27.07",capture!=null && !w.CanPlace(w.Specs["1.mex1"],site.Pos),$"Seat {capture?.Owner} rebuilt over the contested deposit, blocking its former owner.");
            }
            using(var w=SetupField())
            {
                var aircraft=Add(w,"0.bomber1",0,154,210);
                var mine=Add(w,"1.mex1",1,230,210);
                Order(w,aircraft,ActionKind.Attack,mine);
                Until(w,260,()=>mine.HP<mine.MaxHP);
                Test.Check("27.16",mine.HP<mine.MaxHP && aircraft.Def.Tier==1,$"Tier 1 bombing pass reached an expansion in {w.Tick} ticks and dealt {mine.MaxHP-mine.HP:0} damage.");
            }
            using(var w=SetupField())
            {
                var wreck=Add(w,"wreck",-1,150,150);
                wreck.Salvage=180;
                var our=Add(w,"0.engineer3",0,144,150);
                var their=Add(w,"1.engineer1",1,156,150);
                Order(w,our,ActionKind.Reclaim,wreck);
                Order(w,their,ActionKind.Reclaim,wreck);
                Until(w,450,()=>wreck.Dead);
                float a=w.Players[0].Reclaimed,b=w.Players[1].Reclaimed;
                Test.Check("27.09 27.10",wreck.Dead && a>b && b>0 && Mathf.Abs(a+b-180)<.1f,
                    $"Two competing engineers divided one 180-mass wreck. The faster one secured {a:0.0} and denied the rival all but {b:0.0}.");
            }
        }
        static void Infrastructure()
        {
            using var w=SetupField(size:600);
            var home=w.Get(w.Players[0].Commander).Pos;
            var enemy=w.Get(w.Players[1].Commander).Pos;
            var builder=Add(w,"0.engineer3",0,115,140);
            Add(w,"0.gen2",0,34,40);
            Add(w,"0.mex2",0,230,210);
            var yard=Build(w,builder,w.Specs["0.land1"],P(174,166));
            if(yard!=null) Order(w,yard,ActionKind.Train,text:"0.tank1");
            Until(w,180,()=>w.Units.Any(u=>u.Owner==0 && u.Role==Role.Tank));
            var tank=w.Units.Find(u=>u.Owner==0 && u.Role==Role.Tank);
            Test.Check("27.11 27.12",tank!=null && Vector2.Distance(home,tank.Pos)>160 && Vector2.Distance(enemy,tank.Pos)<Vector2.Distance(home,tank.Pos),
                $"An engineer built a factory nearer to the opposing base and trained the first tank at {tank?.Pos}.");
            var gen=Build(w,builder,w.Specs["0.gen1"],P(174,152));
            var t1=Build(w,builder,w.Specs["0.turret1"],P(192,170));
            var t2=Build(w,builder,w.Specs["0.turret1"],P(207,170));
            Test.Check("27.13",t1!=null && t2!=null && t2.Pos.x>t1.Pos.x,$"Extended the forward perimeter from {t1?.Pos} to {t2?.Pos} with two finished turrets.");
            var shield=Build(w,builder,w.Specs["0.shield2"],P(208,182));
            var extra=Build(w,builder,w.Specs["0.shield2"],P(220,180));
            Test.Check("27.15",shield?.Powered==true && extra?.Powered==true && (extra.Pos-shield.Pos).magnitude<shield.Def.Bubble+extra.Def.Bubble,
                $"Added overlapping powered cover to the new line at {shield?.Pos} and {extra?.Pos}.");
            Add(w,"0.gen3",0,40,70);
            Add(w,"0.mex3",0,72,70);
            var arty=Build(w,builder,w.Find(0,Role.Artillery,3),P(201,197),39000);
            var outpost=Add(w,"1.land1",1,202,530);
            if(arty!=null) Order(w,arty,ActionKind.Attack,outpost);
            Until(w,400,()=>outpost.HP<outpost.MaxHP);
            Test.Check("27.14",arty!=null && outpost.HP<outpost.MaxHP,$"A new forward battery at {arty?.Pos} reached a previously safe factory for {outpost.MaxHP-outpost.HP:0} damage.");
            var leader=w.Get(w.Players[0].Commander);
            Order(w,leader,ActionKind.Move,pos:P(164,154));
            Until(w,900,()=>Vector2.Distance(leader.Pos,P(164,154))<4);
            Test.Check("27.29",yard?.Ready==true && gen?.Powered==true && Vector2.Distance(leader.Pos,yard.Pos)<24,
                $"Commander moved from {home} to {leader.Pos}, next to the replacement factory and generator.");
        }
        static void Crossings()
        {
            using(var w=SetupField(water:true,intel:true))
            {
                var lift=Add(w,"0.transport2",0,75,215);
                var eng=Add(w,"0.engineer1",0,78,215);
                var tank=Add(w,"0.tank1",0,72,215);
                Order(w,lift,ActionKind.Load,eng);
                Until(w,100,()=>eng.Carrier==lift.Id);
                Order(w,lift,ActionKind.Load,tank);
                Until(w,160,()=>tank.Carrier==lift.Id);
                int seats=lift.Cargo.Count;
                Order(w,lift,ActionKind.Unload,pos:P(215,215));
                Until(w,350,()=>lift.Cargo.Count==0);
                var gen=Build(w,eng,w.Specs["0.gen1"],P(205,213));
                Test.Check("27.06 27.17",seats==2 && gen?.Powered==true && eng.Pos.x>195 && tank.Pos.x>195,
                    $"The transport unloaded an engineer and tank on the far bank at x={eng.Pos.x:0} and {tank.Pos.x:0}. Generator online {gen?.Powered}.");
                var hero=w.Get(w.Players[0].Commander);
                Order(w,hero,ActionKind.Move,pos:P(160,25));
                Until(w,500,()=>hero.Y<-2);
                Test.Check("27.19",hero.Y<-2 && hero.Ready,$"The retreating commander crossed the shore and reached height {hero.Y:0.0}.");
                var raider=Add(w,"1.walker4",0,98,135);
                var escort=Add(w,"0.engineer1",0,96,145);
                var radar=Add(w,"1.radar2",1,102,265);
                Add(w,"0.gen2",0,47,45);
                w.Step(null);
                for(int n=0;n<10;n++) w.Step(null);
                var hidden=w.Seen(1,escort);
                var target=Add(w,"1.gen1",1,211,116);
                Order(w,raider,ActionKind.Move,pos:P(203,135));
                bool submerged=false;
                for(int n=0;n<550 && (!target.Dead || raider.Pos.x<195);n++)
                {
                    w.Step(null);
                    if(raider.Y<-1) submerged=true;
                }
                Test.Check("27.18",submerged && target.HP<target.MaxHP,
                    $"The amphibious walker traversed a submerged route and reached the far bank. Target damage {target.MaxHP-target.HP:0}.");
                Test.Check("27.20",hidden==Visibility.Hidden && w.Seen(1,escort)>=Visibility.Unknown && radar.Powered,
                    $"Escort contact {hidden} under mobile veil and {w.Seen(1,escort)} after departure. Radar powered {radar.Powered}, walker {raider.Pos}, escort {escort.Pos}.");
            }
            using(var w=SetupField(water:true,faction:2))
            {
                var sky=Add(w,"2.flyingcarrier4",0,82,160);
                var heavy=Add(w,"0.bastion4",0,88,160);
                Order(w,sky,ActionKind.Load,heavy);
                var boarded=Until(w,600,()=>heavy.Carrier==sky.Id);
                Order(w,sky,ActionKind.Unload,pos:P(233,163));
                Until(w,650,()=>heavy.Carrier==0 && heavy.Ready);
                Test.Check("27.25",boarded && heavy.Pos.x>200 && heavy.Ready,
                    $"Sunline loaded the Marching Foundry in {heavy.Def.Slots} of {sky.Def.Capacity} slots and delivered it to {heavy.Pos}.");
            }
        }
        static void Escalation()
        {
            using var w=SetupField();
            var p=w.Players[0];
            var com=w.Get(p.Commander);
            // Accelerate resource income only. All projects must still pay the full build time.
            w.Config.Income = 10;
            var start=p.MassRate;
            var eng=Add(w,"0.engineer1",0,222,211);
            var mine=Build(w,eng,w.Specs["0.mex1"],P(230,210));
            Build(w,com,w.Specs["0.gen1"],P(32,20));
            if(mine!=null)
            {
                Order(w,mine,ActionKind.Upgrade);
                Until(w,950,()=>mine.Def.Tier>=2);
            }
            w.Step(null);
            Test.Check("27.21",mine?.Def.Tier>=2 && p.MassRate>start && p.Count==4,
                $"Before training any army the opening extractor reached tier {mine?.Def.Tier}, raising mass from {start} to {p.MassRate}/s.");
            Order(w,com,ActionKind.Enhance,value:(int)Enhancement.Engineering);
            Until(w,1900,()=>com.Has(Enhancement.Engineering));
            Order(w,com,ActionKind.Enhance,value:(int)Enhancement.Industry);
            Until(w,2400,()=>com.Has(Enhancement.Industry));
            var power=Build(w,com,w.Specs["0.gen3"],P(40,42),3200);
            if(mine!=null)
            {
                Order(w,mine,ActionKind.Upgrade);
                Until(w,2050,()=>mine.Def.Tier==3);
            }
            Test.Check("27.22",power?.Powered==true && mine?.Def.Tier==3 && !w.Units.Any(u=>u.Role==Role.Factory),
                $"Engineering unlocked a tier {power?.Def.Tier} grid and tier {mine?.Def.Tier} economy while land production was still absent.");
            var late=Build(w,com,w.Specs["0.bastion4"],P(55,28),12000);
            Test.Check("27.23",late?.Ready==true && !w.Units.Any(u=>u.Role==Role.Tank),
                $"An economy-first build completed {late?.Def.Name} before any tanks, by tick {w.Tick}.");
            var silo=Build(w,com,w.Specs["0.silo3"],P(72,40),6500);
            if(silo!=null)
            {
                Order(w,silo,ActionKind.Ammo);
                Until(w,3500,()=>silo.Ammo==1);
            }
            Test.Check("27.24",silo?.Ammo==1 && !w.Units.Any(u=>u.Role==Role.Factory),
                $"An economy without a conventional factory completed a silo and produced {silo?.Ammo} round by tick {w.Tick}.");
            var rival=Add(w,"1.silo3",1,215,180);
            if(silo!=null) Order(w,silo,ActionKind.Missile,pos:rival.Pos);
            Until(w,240,()=>rival.Dead);
            Test.Check("27.31",rival.Dead,$"Remote strategic installation removed at tick {w.Tick}, enemy losses {w.Players[1].Lost}.");
        }
        static void Recovery()
        {
            using(var w=SetupField())
            {
                var builder=Add(w,"0.engineer3",0,135,145);
                var rival=Add(w,"1.engineer1",1,140,145);
                Order(w,builder,ActionKind.Capture,rival);
                Until(w,400,()=>rival.Owner==0);
                var yard=Build(w,rival,w.Specs["1.land1"],P(149,151));
                if(yard!=null) Order(w,yard,ActionKind.Train,text:"1.tank1");
                Until(w,200,()=>w.Units.Any(u=>u.Owner==0 && u.Def.Id=="1.tank1"));
                var gift=w.Units.Find(u=>u.Owner==0 && u.Def.Id=="1.tank1");
                Test.Check("27.26",rival.Owner==0 && gift!=null,
                    $"A captured faction {rival.Def.Faction} engineer built its native factory and trained {gift?.Def.Name} for seat 0.");
                if(gift!=null) Order(w,gift,ActionKind.Gift,value:2);
                Test.Check("27.28",gift?.Owner==2,$"An explicit gift transferred the trained unit to seat {gift?.Owner}.");
                var income=Add(w,"0.mex3",0,230,210);
                w.Step(null);
                float then=w.Players[2].MassRate;
                Order(w,income,ActionKind.Gift,value:2);
                w.Step(null);
                Test.Check("27.27",w.Players[2].MassRate>then && income.Owner==2,
                    $"Transferring a late extractor changed the new economic player's income from {then} to {w.Players[2].MassRate} mass/s.");
            }
            using(var w=SetupField())
            {
                var baseUnit=Add(w,"0.gen1",0,120,120);
                var engineer=Add(w,"0.engineer3",0,124,130);
                var enemy=Add(w,"1.tank1",1,124,173);
                Order(w,enemy,ActionKind.Attack,baseUnit);
                var turret=Build(w,engineer,w.Specs["0.turret1"],P(122,137));
                Until(w,200,()=>enemy.Dead);
                Test.Check("27.30",turret?.Ready==true && enemy.Dead && baseUnit.Ready,
                    $"A turret ordered after the raid began eliminated the intruder. Generator health {baseUnit.HP:0}.");
            }
        }
    }
}
