using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Tide
{
    [Serializable] public sealed class ModIncome
    {
        public string Faction="", Blueprint="";
        public int StartSecond, EveryTicks=10, MinUnits=0;
        public bool PerUnit;
        public float Mass, Energy;
    }

    public enum ModMetric { Units, Zone, Mass, Energy }
    [Serializable] public sealed class ModCriterion
    {
        public ModMetric Metric;
        public string Blueprint="";
        public Vector2 Position;
        public float Radius, Amount;
    }

    [Serializable] public sealed class ModWin
    {
        public string Name="";
        public int Team, StartSecond, HoldSeconds;
        public ModCriterion[] When;
    }

    public static partial class Mods
    {
        readonly struct IncomeRule
        {
            public readonly ModIncome Value;
            public readonly int Faction;
            public IncomeRule(ModIncome value,int faction) { Value=value; Faction=faction; }
        }

        sealed class WinRule
        {
            public ModWin Value;
            public int QualifiedAt=-1;
        }

        static bool KnowsBlueprint(string key,Dictionary<string,Spec> specs,Dictionary<string,Spec> staged)
        {
            return string.IsNullOrEmpty(key) || staged.ContainsKey(key) || specs.ContainsKey(key);
        }

        static List<IncomeRule> CompileIncome(ModPack pack,Dictionary<string,Spec> specs,Dictionary<string,Spec> staged,
            Dictionary<string,int> factions,int existing)
        {
            var result=new List<IncomeRule>();
            if (existing+(pack.Economy?.Length ?? 0)>64) throw new InvalidDataException("A match allows up to 64 mod income rules.");
            foreach (var income in pack.Economy ?? Array.Empty<ModIncome>())
            {
                if (income==null || income.StartSecond<0 || income.StartSecond>86400 || income.EveryTicks<1 || income.EveryTicks>864000 ||
                    income.MinUnits<0 || income.MinUnits>50000 || !Bounded(income.Mass,0,100000) || !Bounded(income.Energy,0,100000) ||
                    !KnowsBlueprint(income.Blueprint,specs,staged))
                    throw new InvalidDataException("Invalid income rule or blueprint.");
                int faction=string.IsNullOrEmpty(income.Faction) ? -1 : ResolveFaction(factions,income.Faction);
                result.Add(new IncomeRule(income,faction));
            }
            return result;
        }

        static List<WinRule> CompileVictory(ModPack pack,Dictionary<string,Spec> specs,Dictionary<string,Spec> staged,int existing)
        {
            var result=new List<WinRule>();
            if (existing+(pack.Victory?.Length ?? 0)>24) throw new InvalidDataException("A match allows up to 24 mod victory rules.");
            foreach (var win in pack.Victory ?? Array.Empty<ModWin>())
            {
                if (win==null || win.Team<0 || win.Team>15 || win.StartSecond<0 || win.StartSecond>86400 ||
                    win.HoldSeconds<0 || win.HoldSeconds>86400 || win.When==null || win.When.Length<1 || win.When.Length>8)
                    throw new InvalidDataException("Invalid mod victory rule.");
                foreach (var criterion in win.When)
                {
                    if (criterion==null || !Enum.IsDefined(typeof(ModMetric),criterion.Metric) ||
                        !KnowsBlueprint(criterion.Blueprint,specs,staged) || !Bounded(criterion.Amount,.01f,10000000) ||
                        !Bounded(criterion.Radius,0,500) || (criterion.Metric==ModMetric.Zone && criterion.Radius<1) ||
                        !Bounded(criterion.Position.x,0,8100) || !Bounded(criterion.Position.y,0,8100))
                        throw new InvalidDataException("Invalid mod victory condition.");
                }
                if (win.Name?.Length>100) throw new InvalidDataException("Victory names may contain up to 100 characters.");
                result.Add(new WinRule { Value=win });
            }
            return result;
        }

        public static void Economy(World world,Player player,out float mass,out float energy)
        {
            mass=energy=0;
            if (!Rules.TryGetValue(world,out var data)) return;
            foreach (var rule in data.Income)
            {
                var grant=rule.Value;
                int elapsed=world.Tick-grant.StartSecond*10;
                if ((rule.Faction!=-1 && rule.Faction!=player.Seat.Faction) || elapsed<0 || elapsed%grant.EveryTicks!=0) continue;
                int units=1;
                if (grant.MinUnits>0 || grant.PerUnit || !string.IsNullOrEmpty(grant.Blueprint))
                {
                    units=0;
                    foreach (Unit u in world.Units)
                    {
                        if (u.Owner!=player.Id || !u.Ready || u.Off ||
                            (!string.IsNullOrEmpty(grant.Blueprint) && u.Def.Id!=grant.Blueprint)) continue;
                        units++;
                        if (!grant.PerUnit && units>=Math.Max(1,grant.MinUnits)) break;
                    }
                    if (units<Math.Max(1,grant.MinUnits)) continue;
                }
                int multiplier=grant.PerUnit ? units : 1;
                mass+=Mathf.Min(100000,grant.Mass*multiplier);
                energy+=Mathf.Min(100000,grant.Energy*multiplier);
            }
        }

        public static void EnhancementApplied(World world,Unit unit,Enhancement slot,bool installed)
        {
            var profile=Enhance(world,unit.Def.Faction,slot);
            if (unit.Has(slot)!=installed) return;
            if (!unit.Def.StagedEngineering && (profile==null || profile.Hull==0 || profile.Hull==1)) return;
            RecalculateHull(world,unit);
        }

        public static void RecalculateHull(World world,Unit unit)
        {
            float multiplier=1, bonus=0;
            foreach (var slot in unit.Enhancements)
            {
                var profile=Enhance(world,unit.Def.Faction,slot);
                if (profile!=null && profile.Hull>0) multiplier*=profile.Hull;
                else if (unit.Def.StagedEngineering) bonus+=World.CommanderBonus(unit,slot);
            }
            float fraction=unit.HP/Mathf.Max(1,unit.MaxHP);
            unit.MaxHP=Mathf.Max(1,(unit.Def.HP*(1+unit.Level*.1f)+bonus)*multiplier);
            unit.HP=unit.MaxHP*fraction;
        }

        public static void Victory(World world)
        {
            EvaluateSource(world);
            if (world.Winner!=-1 || !Rules.TryGetValue(world,out var data)) return;
            foreach (var rule in data.Victory)
            {
                var objective=rule.Value;
                if (world.Tick<objective.StartSecond*10) continue;
                if (!Qualifies(world,objective))
                {
                    rule.QualifiedAt=-1;
                    continue;
                }
                if (rule.QualifiedAt<0) rule.QualifiedAt=world.Tick;
                if (world.Tick-rule.QualifiedAt<objective.HoldSeconds*10) continue;
                world.Winner=objective.Team;
                if (!string.IsNullOrWhiteSpace(objective.Name))
                    foreach (var player in world.Players)
                        world.Notify(player.Id,objective.Name,world.Map.Starts[player.Seat.Spawn]);
                return;
            }
        }

        static bool Qualifies(World world,ModWin rule)
        {
            bool hasPlayer=false;
            float mass=0,energy=0;
            foreach (var player in world.Players)
            {
                if (player.Out || player.Seat.Team!=rule.Team) continue;
                hasPlayer=true;
                mass+=player.Mass;
                energy+=player.Energy;
            }
            if (!hasPlayer) return false;
            foreach (var check in rule.When)
            {
                switch (check.Metric)
                {
                    case ModMetric.Mass: if (mass<check.Amount) return false; break;
                    case ModMetric.Energy: if (energy<check.Amount) return false; break;
                    default: if (!HasUnits(world,rule.Team,check)) return false; break;
                }
            }
            return true;
        }

        static bool HasUnits(World world,int team,ModCriterion check)
        {
            int count=0;
            float radiusSquared=check.Radius*check.Radius;
            foreach (var unit in world.Units)
            {
                if (!unit.Ready || unit.Owner<0 || world.Players[unit.Owner].Out || world.Players[unit.Owner].Seat.Team!=team ||
                    (!string.IsNullOrEmpty(check.Blueprint) && unit.Def.Id!=check.Blueprint) ||
                    (check.Metric==ModMetric.Zone && (unit.Pos-check.Position).sqrMagnitude>radiusSquared)) continue;
                if (++count>=check.Amount) return true;
            }
            return false;
        }
    }
}
