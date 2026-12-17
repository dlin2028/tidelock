using System;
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
}
