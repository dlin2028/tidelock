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

    // Zero belongs to the original four-operation recordings. Only the setup
    // carries choices into the simulation, including over multiplayer and replay.
    [Flags]
    public enum CampaignHistory
    {
        Legacy=0, NinthFerry=1, Manifest=2, Pilots=4, Signals=8, Witnesses=16
    }

    public static class Campaign
    {
        public const string Title="The Ninth Ferry";
        public static readonly string[] Names =
        {
            "The Siltreach Crossing",
            "Cargo of Glass",
            "Holdfast at Dusk",
            "The Orison Cut",
            "A Channel for Nine",
            "The Two Bells",
            "Roll Call"
        };
        internal static readonly string[] LegacyBriefs =
        {
            "Cybraig has occupied the far bank of Siltreach. Secure the fords, reinforce with air cover, and destroy the opposing commander.",
            "Carry the marked engineer to the beacon on the opposing shore. Your starter transport can fly above the strait while the fleet draws fire.",
            "Keep an allied commander alive for four minutes. Enemy land, air and coastal forces arrive in waves.",
            "Destroy Orison's reactor. Restore the old landing line, then build up air or indirect fire to crack the Xebyll defenses."
        };

        public static readonly string[] Briefs =
        {
            "Eight ferries made it across Siltreach. Admiral Vale says the ninth sailed empty. Captain Mara Rook heard someone counting children on its radio. She wants the recorder before Vigil wipes it.",
            "Engineer Nia Sen has a glass copy of the port ledger. Her brother signed aboard Nine, but his name is gone. Her only reader is across the strait, behind the harbor patrol.",
            "Nia found 312 names under a freight code. Rook went looking for the passengers and lost contact with her pilots. Her broken radio is still drawing the Iskur patrol toward the evacuation camp.",
            "Admiral Vale offers you his personal air wing. He says Orison's reactor powers the prison holding Nine. Nia wants a look at the signal feeding it before you cut the power.",
            "Vale promised free passage, then held the families aboard Nine to force their deckhands into service. Rook has Nine under tow. Two lines of patrol ships stand between her and open water.",
            "Two bells rang as Nine left port. One meant all aboard. The other sealed the doors. The bell keepers are still at the Viridia exchange. They heard who gave that second order.",
            "Vale is about to transmit one last order from Umbra. Every ship carrying a passenger from Nine will be marked hostile. Nia can trace his command rig through the uplink. His crews still believe Nine ran empty."
        };
        public static readonly string[] Orders =
        {
            "Reach the recorder for a live fix and air support, or rush Vigil. Destroy Vigil's commander.",
            "Load Nia into the transport and unload her inside the beacon. Keep her alive.",
            "Keep a commander alive for four minutes. Repair and guard Rook's mast to rescue her pilots.",
            "Send a ground unit to the side tap to drop the shield, or strike the reactor directly.",
            "Bring two or more warships. Outnumber the patrol in each channel for 12 uninterrupted seconds.",
            "Take both passes with ground units. Capture the exchange to save the witnesses or destroy it.",
            "Capture the uplink for extra time or destroy it. Eliminate Vale before his broadcast."
        };

        static readonly (int ally, int enemy, string rival, MapKind map, int seed, int km, int army)[] deployments =
        {
            (0, 1, "Vigil", MapKind.Estuary, 144, 5, 1),
            (2, 0, "Harbor watch", MapKind.Strait, 416, 5, 1),
            (0, 2, "Iskur expedition", MapKind.Survival, 713, 5, 1),
            (1, 3, "Orison bastion", MapKind.Asymmetric, 1031, 6, 2),
            (2, 1, "Vale's blockade", MapKind.Pelagos, 572, 5, 1),
            (3, 0, "Exchange guard", MapKind.Viridia, 825, 4, 2),
            (0, 1, "Admiral Vale", MapKind.Umbra, 1203, 4, 2)
        };

        public static CampaignHistory Outcome(int mission) => mission switch
        {
            0 => CampaignHistory.Manifest,
            2 => CampaignHistory.Pilots,
            3 => CampaignHistory.Signals,
            5 => CampaignHistory.Witnesses,
            _ => CampaignHistory.Legacy
        };

        public static void Configure(Setup config, int mission)
        {
            mission=Mathf.Clamp(mission,0,Names.Length-1);
            var plan=deployments[mission];
            var seats=new List<Seat>(6);
            if (config.Seats!=null)
            {
                foreach (var seat in config.Seats)
                {
                    if (seat==null || seat.AI || seats.Count==4) continue;
                    seats.Add(new Seat { Name=seat.Name, Faction=seats.Count==0 ? plan.ally : seat.Faction,
                        Team=0, Spawn=seats.Count==0 ? 0 : 1+seats.Count });
                }
            }
            if (seats.Count==0) seats.Add(new Seat { Name="Commander", Faction=plan.ally });
            seats.Add(new Seat { Team=1, Faction=plan.enemy, Spawn=1, Name=plan.rival, AI=true });
            if (mission is 2 or 3)
                seats.Add(new Seat { Team=0, Faction=mission==2 ? 0 : 1, Spawn=seats.Count,
                    Name=mission==2 ? "Capt. Rook" : "Vale's wing", AI=true });
            config.Seats=seats.ToArray();
            config.Mode=Rule.Campaign;
            config.Mission=mission;
            config.History|=CampaignHistory.NinthFerry;
            for (int i=mission;i<Names.Length;i++) config.History&=~Outcome(i);
            config.Guided=false;
            config.Map=plan.map;
            config.Formation=StartFormation.Clustered;
            config.Seed=plan.seed;
            config.Km=plan.km;
            config.Army=plan.army;
            config.Scenario="";
        }
    }
}
