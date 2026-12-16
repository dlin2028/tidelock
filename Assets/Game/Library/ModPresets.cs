using System;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static partial class Mods
    {
        internal static ModPreset[] Presets(ModPack pack)
        {
            return (pack?.Presets ?? Array.Empty<ModPreset>()).Where(p=>p!=null && !string.IsNullOrWhiteSpace(p.Name) &&
                (!string.IsNullOrWhiteSpace(p.Map) || !string.IsNullOrWhiteSpace(p.Scenario))).ToArray();
        }

        internal static bool UsePreset(Setup setup,ModPreset preset,out string status)
        {
            bool hasMap=!string.IsNullOrWhiteSpace(preset.Map);
            bool hasScenario=!string.IsNullOrWhiteSpace(preset.Scenario);
            status="This preset has no map or scenario data.";
            if (!hasMap && !hasScenario) return false;

            if (hasMap)
            {
                status="The preset contains an invalid custom map.";
                try
                {
                    if (!IsObject(preset.Map)) return false;
                    var map=JsonUtility.FromJson<CustomMap>(preset.Map);
                    if (map==null || !Bounded(map.Size,0,8100)) return false;
                    if (map.Heights?.Length>0 && (map.Resolution<2 || map.Resolution>1025 ||
                        map.Heights.Length!=map.Resolution*map.Resolution ||
                        Array.Exists(map.Heights,h=>!Bounded(h,-400,1000)))) return false;
                }
                catch (ArgumentException) { return false; }
            }
            if (hasScenario)
            {
                status="The preset contains an invalid custom scenario.";
                if (!IsObject(preset.Scenario)) return false;
                var mission=ScenarioDefinition.Read(preset.Scenario);
                if (mission==null || !Enum.IsDefined(typeof(ScenarioGoal),mission.Goal)) return false;
            }

            if (hasMap)
            {
                setup.Km=Mathf.Clamp(preset.Km,1,81);
                setup.Custom=preset.Map;
                setup.Map=MapKind.Custom;
                if (!hasScenario && (setup.Mode==Rule.Scenario || setup.Mode==Rule.Campaign))
                {
                    setup.Scenario="";
                    setup.Mode=Rule.Assassination;
                }
            }
            if (hasScenario)
            {
                setup.Scenario=preset.Scenario;
                setup.Mode=Rule.Scenario;
            }
            status="Loaded "+preset.Name+" into match setup.";
            return true;
        }

        static bool IsObject(string json)
        {
            string value=json.Trim();
            return value.Length>=2 && value[0]=='{' && value[value.Length-1]=='}';
        }
    }
}
