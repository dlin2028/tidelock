using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public enum ScenarioGoal { Eliminate, Hold, Destroy, Escort }

    [Serializable]
    public class ScenarioUnit
    {
        public int Seat, Count=1;
        public string Spec="";
        public Vector2 Position;
    }

    [Serializable]
    public class ScenarioWave
    {
        public int Second;
        public ScenarioUnit[] Units=Array.Empty<ScenarioUnit>();
    }

    [Serializable]
    public class ScenarioDefinition
    {
        public string Title="Custom operation", Brief="";
        public ScenarioGoal Goal;
        public Rule Elimination=Rule.Assassination;
        public int Team, TargetSeat=1, Seconds=240;
        public string ObjectiveSpec="";
        public Vector2 Destination;
        public float Radius=14;
        public ScenarioUnit[] Units=Array.Empty<ScenarioUnit>();
        public ScenarioWave[] Waves=Array.Empty<ScenarioWave>();

        public static ScenarioDefinition Read(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                var definition=new ScenarioDefinition();
                JsonUtility.FromJsonOverwrite(json,definition);
                return definition;
            }
            catch (ArgumentException) { return null; }
        }
    }

    public static class Campaign
    {
        public static readonly string[] Names =
        {
            "The Siltreach Crossing",
            "Cargo of Glass",
            "Holdfast at Dusk",
            "The Orison Cut"
        };
        public static readonly string[] Briefs =
        {
            "Cybraig has occupied the far bank of Siltreach. Secure the fords, reinforce with air cover, and destroy the opposing commander.",
            "Carry the marked engineer to the beacon on the opposing shore. Your starter transport can fly above the strait while the fleet draws fire.",
            "Keep an allied commander alive for four minutes. Enemy land, air and coastal forces arrive in waves.",
            "Destroy Orison's reactor. Restore the old landing line, then build up air or indirect fire to crack the Xebyll defenses."
        };

        public static void Configure(Setup config, int mission)
        {
            mission=Mathf.Clamp(mission,0,Names.Length-1);
            var allyFaction=new[] { 0, 2, 0, 1 };
            var enemyFaction=new[] { 1, 0, 2, 3 };
            var map=new[] { MapKind.Estuary,MapKind.Strait,MapKind.Survival,MapKind.Asymmetric };
            var seeds=new[] { 144, 416, 713, 1031 };
            var allies=new List<Seat>(4);
            if (config.Seats!=null)
            {
                foreach (var seat in config.Seats)
                {
                    if (seat==null || seat.AI || allies.Count==4) continue;
                    allies.Add(new Seat { Name=seat.Name, Faction=allies.Count==0 ? allyFaction[mission] : seat.Faction,
                        Team=0, Spawn=allies.Count==0 ? 0 : 1+allies.Count });
                }
            }
            if (allies.Count==0) allies.Add(new Seat { Name="Commander", Faction=allyFaction[mission] });
            allies.Add(new Seat { Team=1, Faction=enemyFaction[mission], Spawn=1,
                Name=new[] { "Vigil", "Harbor watch", "Iskur expedition", "Orison bastion" }[mission], AI=true });
            config.Seats=allies.ToArray();
            config.Mode=Rule.Campaign;
            config.Mission=mission;
            config.Map=map[mission];
            config.Seed=seeds[mission];
            config.Km=mission==3 ? 6 : 5;
            config.Army=mission==3 ? 2 : 1;
            config.Scenario="";
        }
    }
}
