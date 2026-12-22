using System;
using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        void LobbyDrawGenerator(Rect body)
        {
            float y = body.y;
            Rect Row()
            {
                var rect = new Rect(body.x, y, body.width, 28);
                y += 30;
                return rect;
            }

            void Section(string label)
            {
                Ink.Label(new Rect(body.x, y, body.width, 20), label, 11, Ink.Cyan, TextAnchor.MiddleLeft, true);
                y += 23;
            }

            T Option<T>(string label, T current) where T : struct, Enum
            {
                int motion = LobbyStepper(Row(), label, current.ToString());
                if (motion == 0) return current;
                var choices = (T[])Enum.GetValues(typeof(T));
                return choices[(Array.IndexOf(choices, current) + motion + choices.Length) % choices.Length];
            }

            // Keep the chart name and seed until the player actually edits its recipe.
            var original = ChartPreset.SettingsFor(Options);
            var options = original;
            Section("BATTLEFIELD");
            Options.Km = LobbyStep(Row(), "Map width", Options.Km + " km", Options.Km, 2, 81, Shift ? 10 : 1);
            options.Terrain = Option("Terrain", options.Terrain);
            options.Biome = Option("Biome", options.Biome);
            var water = Row();
            int change = LobbyStepper(water, "Water target", options.WaterPercent < 0 ? "Automatic" : options.WaterPercent + "%");
            if (change != 0)
                options.WaterPercent = options.WaterPercent < 0 ? (change > 0 ? 0 : 95) :
                    Mathf.Clamp(options.WaterPercent + change * (Shift ? 1 : 5), -1, 95);
            Ink.Tip(water, "Hold Shift for 1% steps. Bases and routes take priority over the target.");
            options.Mountains = Option("Mountains", options.Mountains);
            options.Chokes = Option("Chokepoints", options.Chokes);
            Section("DEPLOYMENT");
            options.Symmetry = Option("Symmetry", options.Symmetry);
            Options.Formation = Option("Starts", Options.Formation);
            Section("ECONOMY");
            options.Resources = Option("Resources", options.Resources);
            options.MassSites = Option("Opening mass sites", options.MassSites);
            options.Seabed = Option("Seabed mass", options.Seabed);
            options.Reclaim = Option("Reclaim", options.Reclaim);
            options.Scenery = Option("Scenery", options.Scenery);
            LobbyDrawSeed(body, y + 3);
            y += 39;
            if (LobbyPress(new Rect(body.x, y, body.width, 27), "Reset generator", font: 12))
            {
                options = GenerationSettings.Default;
                Options.Formation = StartFormation.Automatic;
            }
            if (!options.Equals(original))
            {
                Options.Generation = options;
                Options.Map = MapKind.Procedural;
            }
            if (Options.Mode == Rule.Scenario &&
                LobbyPress(new Rect(body.x, y + 31, body.width, 26), "Edit custom mission", font: 12))
                LobbyOpenJson(LobbyEditor.Scenario);
            else if (Options.Mode != Rule.Scenario && Options.Formation == StartFormation.Custom)
                Ink.Label(new Rect(body.x, y + 30, body.width, 24), "Use Seats to assign deployment markers.", 12, Ink.Muted);
        }
    }
}
