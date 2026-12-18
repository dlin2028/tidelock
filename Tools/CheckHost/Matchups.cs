using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Linq;
using UnityEngine;
using Tide;

// Editor-only playtest. Compare the four playbook forces in both starting positions.
// No direct HP changes, visibility cheats, scripted hits, or off-map placements.
public static class Matchups
{
    static readonly Dictionary<(MapKind, int, int), string> armies = new();
    static int Setting(string key, int fallback) =>
        int.TryParse(Environment.GetEnvironmentVariable(key), out int n) ? n : fallback;

    public static void Run()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        foreach (string row in File.ReadLines(Environment.GetEnvironmentVariable("MATCH_ARMIES")).Skip(1))
        {
            string[] col = row.Split('\t');
            armies.Add(((MapKind)Enum.Parse(typeof(MapKind), col[0]), int.Parse(col[1]), int.Parse(col[2])), col[3]);
        }
        // Compare one reserve swap at a time. Keep the other side on its original plan.
        var reserves = new HashSet<(MapKind, int, int)>();
        if (Setting("MATCH_ADAPT", 0) != 0)
        {
            foreach (string row in File.ReadLines(Environment.GetEnvironmentVariable("MATCH_RESERVES")).Skip(1))
            {
                string[] col = row.Split('\t');
                var key = ((MapKind)Enum.Parse(typeof(MapKind), col[0]), int.Parse(col[1]), int.Parse(col[2]));
                if (!armies.ContainsKey(key) || !reserves.Add(key)) throw new Exception("Invalid reserve " + key);
                armies[key] = col[3];
            }
        }
        using var report = new StreamWriter(Environment.GetEnvironmentVariable("MATCH_RESULTS")) { AutoFlush = true };
        report.WriteLine("kind,map,seed,tier,left,right,mass0,mass1,remaining0,remaining1,control0,control1,damage0,damage1,ticks,score0,winner,checksum,peakTier0,peakTier1,peakExtractors0,peakExtractors1");
        int count = 0;
        int seed = Setting("MATCH_SEED", 144);
        bool ai = Setting("MATCH_AI", 0) != 0;
        foreach (var map in armies.Keys.Select(k => k.Item1).Distinct())
        {
            if (Environment.GetEnvironmentVariable("MATCH_MAP") is string only && !only.Split(',').Contains(map.ToString())) continue;
            for (int t = Math.Max(1, Setting("MATCH_MIN_TIER", 1)); t <= 4; t++)
            {
                if (Setting("MATCH_TIER", 0) is int tier && tier != 0 && tier != t) continue;
                for (int a = 0; a < 4; a++)
                for (int b = a + 1; b < 4; b++)
                for (int flip = 0; flip < 2; flip++)
                {
                    if (reserves.Count > 0)
                    {
                        bool changeA = reserves.Contains((map,t,a)), changeB = reserves.Contains((map,t,b));
                        if (changeA && changeB) throw new Exception("Change only one side per comparison");
                        if (!changeA && !changeB) continue;
                    }
                    int left = flip == 0 ? a : b, right = flip == 0 ? b : a;
                    Play(report, map, seed, t, left, right, ai);
                    count++;
                }
                Debug.Log($"TIDE matches {count} completed through {map} T{t}");
            }
        }
        if (count == 0) throw new Exception("No matching test cases");
    }

    static List<Spec> Group(World w, MapKind map, int tier, int f)
    {
        var list = new List<Spec>();
        foreach (string item in armies[(map,tier,f)].Split(' '))
        {
            string[] args = item.Split('*');
            Spec d = w.Specs[f + "." + args[1]];
            if (d.Tier > tier || !w.Allowed(d)) throw new Exception("Invalid slot " + d.Id);
            for (int i=0; i<int.Parse(args[0]); i++) list.Add(d);
        }
        return list;
    }

    static void TopUp(World w, List<Spec> group, bool sea, int tier, float target)
    {
        // Keep the playbook's specialist mix. Spend any difference on ordinary line units.
        string[] options = sea ? new[] {"battlecruiser3","destroyer2","frigate1","submarine1"} :
            new[] {"heavy3","heavy2","tank1"};
        int f = group[0].Faction;
        float budget = target - group.Sum(d=>d.Mass);
        foreach (string option in options)
        {
            Spec unit = w.Specs[f + "." + option];
            if (unit.Tier > tier) continue;
            while (unit.Mass <= budget) { group.Add(unit); budget -= unit.Mass; }
        }
    }

    static Vector2 Site(World w, Vector2 pos, Layer layer, float radius, bool vacant)
    {
        for (int i = 0; i < 6400; i++)
        {
            float angle = i * 2.399963f;
            Vector2 p = pos + Mathf.Sqrt(i) * 1.35f * new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            if (!w.Map.Pass(p, layer, radius)) continue;
            if (vacant && w.Units.Any(u => !u.Dead && u.Owner >= 0 && (u.Layer == Layer.Air) == (layer == Layer.Air) &&
                Vector2.Distance(u.Pos,p) < u.Def.Radius+radius+.4f)) continue;
            return p;
        }
        throw new Exception($"No {layer} site near {pos}");
    }

    static void Play(StreamWriter report, MapKind map, int seed, int tier, int a, int b, bool ai)
    {
        var setup = new Setup { Map = map, Seed = seed, Mode = ai ? Rule.Assassination : Rule.Sandbox,
            Km = 3, MaxTier = tier, Army = ai ? 1 : 0, Income = ai ? Setting("MATCH_INCOME", 1) : 1, Fog = true, Difficulty = 2, Cap = 300,
            Seats = new[] {new Seat {Team=0,Spawn=0,Faction=a,AI=ai}, new Seat {Team=1,Spawn=1,Faction=b,AI=ai}} };
        using var w = new World(setup, Setting("MATCH_VERSION", Tape.CurrentVersion));
        if (ai)
        {
            int max = Setting("MATCH_TICKS", 4800);
            var peaks = new int[4];
            var mines = new int[2];
            while (w.Tick < max && w.Winner == -1)
            {
                w.Step(null);
                if (w.Tick % 10 != 0 && w.Winner == -1 && w.Tick != max) continue;
                mines[0] = mines[1] = 0;
                foreach (var u in w.Units)
                {
                    if (u.Owner < 0 || !u.Ready) continue;
                    peaks[u.Owner] = Math.Max(peaks[u.Owner], u.Def.Tier);
                    if (u.Role == Role.Extractor) mines[u.Owner]++;
                }
                for (int i=0; i<2; i++) peaks[i+2] = Math.Max(peaks[i+2],mines[i]);
            }
            var value = new float[2];
            foreach (Unit u in w.Units) if (u.Owner>=0 && !u.Dead) value[u.Owner]+=u.Def.Mass*u.Progress;
            Write(report,"AI",w,map,seed,tier,a,b,new float[2],value,new int[2],w.Winner<0?.5f:1-w.Winner,w.Winner,peaks);
            return;
        }

        foreach (Unit u in w.Units) if (u.Owner>=0) w.Remove(u);
        var groups = new[] { Group(w,map,tier,a), Group(w,map,tier,b) };
        var actors = new[] { new List<Unit>(), new List<Unit>() };
        var mass = new float[2];
        bool sea = map == MapKind.Pelagos;
        var axis = (w.Map.Starts[1]-w.Map.Starts[0]).normalized;
        var center = Site(w, Vector2.one*(w.Size*.5f), sea ? Layer.Naval : Layer.Land, 3, false);
        if (sea)
        {
            // Follow the clearest open channel around the central reef.
            int best = -1;
            for (int j=0; j<20; j++)
            {
                Vector2 dir = new Vector2(Mathf.Cos(j*.15708f),Mathf.Sin(j*.15708f));
                int clear = 0;
                for (int k=-12;k<=12;k++) if (w.Map.Pass(center+dir*k*5,Layer.Naval,3)) clear++;
                if (clear>best) { best=clear; axis=dir; }
            }
        }
        var lateral = new Vector2(-axis.y,axis.x);
        float limit = groups.Max(g=>g.Sum(d=>d.Mass));
        for (int side=0; side<2; side++)
        {
            var army = groups[side];
            TopUp(w,army,sea,tier,limit);
            mass[side] = army.Sum(d=>d.Mass);
            int sign = side==0 ? 1 : -1;
            int slot = 0;
            foreach (Spec d in army)
            {
                float depth = 45 + tier*6 + (slot/5)*5;
                if (d.Building) depth += 28;
                var origin = center - axis*depth*sign + lateral*(slot%5-2)*6*sign;
                var unit = w.Add(d,side,Site(w,origin,d.Layer,d.Radius,true));
                unit.Facing=unit.PrevFacing=Mathf.Atan2(axis.x*sign,axis.y*sign)*Mathf.Rad2Deg;
                foreach (var mount in unit.Mounts) mount.PrevYaw=mount.Yaw=unit.Facing;
                actors[side].Add(unit);
                slot++;
            }
        }
        var control = new int[2];
        int duration = Setting("MATCH_TICKS", 650);
        for (int tick=0; tick<duration; tick++)
        {
            for (int side=0; side<2; side++)
            {
                // Both players have the same off-field upkeep allowance, no reinforcements.
                w.Players[side].Energy=3000;
                if (tick%55==0)
                    Order(w,actors[side],side,center,axis*(side==0?1:-1),lateral*(side==0?1:-1));
            }
            w.Step(null);
            if (tick%10==9)
            {
                for(int side=0;side<2;side++)
                    if(actors[side].Any(u => u.Ready && u.Layer!=Layer.Air && u.Def.Guns.Length>0 &&
                        (u.Pos-center).sqrMagnitude<28*28)) control[side]++;
                if (actors.Any(group=>group.All(u=>!u.Ready || u.Def.Guns.Length==0))) break;
            }
        }
        float[] remaining=actors.Select(group=>group.Sum(u=>u.Dead?0:u.Def.Mass*Mathf.Clamp01(u.HP/u.MaxHP))).ToArray();
        float lead=.7f*(remaining[0]/mass[0]-remaining[1]/mass[1])+
            .3f*(control[0]-control[1])/Math.Max(1,w.Tick/10);
        Write(report,"stage",w,map,seed,tier,a,b,mass,remaining,control,.5f+.5f*lead,Mathf.Abs(lead)<.08f?-1:lead>0?0:1);
    }

    static void Order(World w,List<Unit> group,int side,Vector2 center,Vector2 forward,Vector2 lateral)
    {
        int slot=0;
        foreach(Unit u in group)
        {
            if (!u.Ready || u.Def.Building) continue;
            int index=slot++;
            if (u.First!=null || u.Target!=0) continue;
            bool scout=u.Role==Role.Scout;
            float depth=scout?6:u.Role is Role.Engineer or Role.Artillery or Role.Radar or Role.Sonar ? -19 :
                u.Def.Guns.Length==0 || u.Role==Role.AA ? -12: 7;
            Vector2 goal=center+depth*forward+(index%5-2)*5*lateral;
            ActionKind kind=u.Layer==Layer.Air ? ActionKind.Patrol :
                u.Def.Guns.Length==0 || u.Def.Builder ? ActionKind.Move : ActionKind.Advance;
            if (u.Layer==Layer.Air) goal+=forward*18;
            w.Issue(new Command { Player=side, Ids=new[]{u.Id}, Kind=kind, Pos=Site(w,goal,u.Layer,u.Def.Radius,false) });
        }
    }

    static void Write(StreamWriter output,string kind,World w,MapKind map,int seed,int t,int a,int b,float[] mass,
        float[] remaining,int[] control,float score,int winner,int[] peaks=null)
    {
        output.WriteLine($"{kind},{map},{seed},{t},{a},{b},{mass[0]:0.0},{mass[1]:0.0},{remaining[0]:0.0},{remaining[1]:0.0},"+
            $"{control[0]},{control[1]},{w.Players[0].Damage:0},{w.Players[1].Damage:0},{w.Tick},{score:F5},{winner},{w.Checksum()}," +
            (peaks==null ? ",,," : string.Join(",",peaks)));
    }
}
