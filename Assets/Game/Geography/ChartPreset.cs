using System.Collections.Generic;

namespace Tide
{
    // MapKind numbers are shared with the relay and old tapes. From v60 on they select
    // generator settings. The suggested seed is only applied when picking a chart.
    internal sealed class ChartPreset
    {
        internal const int FirstReplayVersion = 60;
        internal const int WatershedVersion = 61;
        internal static ChartPreset Default => Coasts[0];

        internal readonly MapKind Id;
        internal readonly string Name, Note;
        internal readonly int Seed;
        internal readonly GenerationSettings Settings;
        readonly MapSymmetry originalSymmetry;

        ChartPreset(MapKind id, string name, int seed, TerrainStyle terrain, Biome biome, int water, string note,
            MountainDensity mountains = MountainDensity.Normal, Chokepoints chokes = Chokepoints.Balanced,
            ResourceDensity resources = ResourceDensity.Normal, ReclaimDensity reclaim = ReclaimDensity.Normal,
            SceneryStyle scenery = SceneryStyle.Automatic, MapSymmetry symmetry = MapSymmetry.Rotational,
            SeabedResources seabed = SeabedResources.Automatic)
        {
            Id = id;
            Name = name;
            Note = note;
            Seed = seed;
            originalSymmetry = symmetry;
            if (id is MapKind.Delta or MapKind.Kestrel or MapKind.Scarcity or MapKind.Archipelago or MapKind.Frontier)
                symmetry = MapSymmetry.Asymmetric;
            Settings = new GenerationSettings
            {
                Terrain = terrain, Biome = biome, WaterPercent = water, Mountains = mountains, Chokes = chokes,
                Resources = resources, Reclaim = reclaim, Scenery = scenery, Symmetry = symmetry, Seabed = seabed
            };
        }

        internal static readonly ChartPreset[] Coasts =
        {
            new(MapKind.Estuary, "Kingfisher Run", 144, TerrainStyle.Rivers, Biome.Temperate, 24,
                "Follow the river bends through the woods. The richest crossing lies in the middle."),
            new(MapKind.Strait, "Glass Narrows", 283, TerrainStyle.Continents, Biome.Frozen, 49,
                "Icebound shores pinch the land route. Dig in before the armor arrives.",
                chokes: Chokepoints.Restricted, scenery: SceneryStyle.Boulders),
            new(MapKind.Delta, "Orchid Delta", 861, TerrainStyle.Rivers, Biome.Tropical, 32,
                "Dense jungle follows the tributaries. Send amphibious columns around the crossings.",
                reclaim: ReclaimDensity.High),
            new(MapKind.Team, "Copper Sound", 428, TerrainStyle.Continents, Biome.Desert, 37,
                "Mirrored shores give allies room to build. Salvage the old ports to fund a push.",
                chokes: Chokepoints.Open, scenery: SceneryStyle.Ruins, symmetry: MapSymmetry.Mirrored),
            new(MapKind.Ares, "Ember Inlet", 922, TerrainStyle.Plateaus, Biome.Volcanic, 34,
                "Basalt shelves overlook the inlets. Mine the seabed below the cliffs.",
                mountains: MountainDensity.High, seabed: SeabedResources.Enabled),
            new(MapKind.Asymmetric, "Crooked Moon", 347, TerrainStyle.Mixed, Biome.Lunar, 29,
                "No two shores match. Scout the dark bays before committing your reserves.",
                scenery: SceneryStyle.Battlefield, symmetry: MapSymmetry.Asymmetric),
            new(MapKind.Kestrel, "Pinewater", 215, TerrainStyle.Mixed, Biome.Temperate, 43,
                "Forested promontories flank the approach. Reclaim timber to support an early rush.",
                mountains: MountainDensity.Low, reclaim: ReclaimDensity.High),
            new(MapKind.Bastion, "Salt Crown", 610, TerrainStyle.Mountains, Biome.Desert, 26,
                "Stone spires rise from salt lakes. Fight for the gaps between the ridges.",
                mountains: MountainDensity.High, chokes: Chokepoints.Restricted)
        };

        internal static readonly ChartPreset[] Inland =
        {
            new(MapKind.Highlands, "Thunderhead", 531, TerrainStyle.Mountains, Biome.Temperate, 7,
                "High wooded ridges split the front. Secure the passes for your heavy columns.",
                mountains: MountainDensity.Extreme, chokes: Chokepoints.Restricted),
            new(MapKind.Desert, "Saffron Flats", 196, TerrainStyle.Mixed, Biome.Desert, 0,
                "Dry, open ground gives fast armor a clear run at exposed miners.",
                mountains: MountainDensity.Low, chokes: Chokepoints.Open, scenery: SceneryStyle.Boulders),
            new(MapKind.Scarcity, "Ashfall", 714, TerrainStyle.Mountains, Biome.Volcanic, 4,
                "Mass is scarce on the ash slopes. Raid the enemy mines early.",
                resources: ResourceDensity.Scarce, reclaim: ReclaimDensity.Low),
            new(MapKind.Bounty, "Jade Steps", 373, TerrainStyle.Plateaus, Biome.Tropical, 12,
                "Six opening mines and rich terraces support a fast climb to heavy industry.",
                resources: ResourceDensity.Abundant, symmetry: MapSymmetry.Mirrored),
            new(MapKind.Frontier, "Ghost Division", 501, TerrainStyle.Plateaus, Biome.Lunar, 0,
                "Wrecks litter the terraces. Send engineers with the first wave to strip the hulls.",
                reclaim: ReclaimDensity.Extreme, scenery: SceneryStyle.Battlefield),
            new(MapKind.Survival, "Winterhold", 970, TerrainStyle.Mountains, Biome.Frozen, 9,
                "Glacial passes narrow the attack. Reclaim the ruins and fortify the approaches.",
                chokes: Chokepoints.Restricted, reclaim: ReclaimDensity.High, scenery: SceneryStyle.Ruins),
            new(MapKind.Umbra, "Night Quarry", 109, TerrainStyle.Mountains, Biome.Lunar, 0,
                "Silver ridges hide rich seams. Use aircraft to spot targets for your batteries.",
                mountains: MountainDensity.High, resources: ResourceDensity.Rich),
            new(MapKind.Viridia, "Cloud Forest", 624, TerrainStyle.Plateaus, Biome.Temperate, 16,
                "Thick forests cover the high ground. Clear a path for flanking forces.",
                mountains: MountainDensity.High, reclaim: ReclaimDensity.High, symmetry: MapSymmetry.Asymmetric)
        };

        internal static readonly ChartPreset[] Oceans =
        {
            new(MapKind.Islands, "Sunbreak Keys", 307, TerrainStyle.Islands, Biome.Tropical, 73,
                "Ferry engineers between palm islands and claim the offshore mines.",
                mountains: MountainDensity.Low),
            new(MapKind.Nix, "Ice Lanterns", 850, TerrainStyle.Islands, Biome.Frozen, 80,
                "A few icy outposts break up the open sea. Protect your deep-water extractors.",
                resources: ResourceDensity.Rich, scenery: SceneryStyle.Ruins),
            new(MapKind.Pelagos, "Fireglass", 466, TerrainStyle.Islands, Biome.Volcanic, 67,
                "Volcanic islands shelter narrow channels. Screen your transports with frigates.",
                mountains: MountainDensity.High),
            new(MapKind.Archipelago, "Drowned Fleet", 732, TerrainStyle.Continents, Biome.Temperate, 62,
                "Wrecks line the broken coast. Salvage crews can bankroll the next fleet.",
                reclaim: ReclaimDensity.High, scenery: SceneryStyle.Battlefield),
            new(MapKind.Neris, "Pearl Banks", 152, TerrainStyle.Islands, Biome.Desert, 76,
                "The sunlit shoals hold no seabed mines. Capture the small islands first.",
                scenery: SceneryStyle.Ruins, seabed: SeabedResources.Disabled),
            new(MapKind.Vela, "Blue Meridian", 382, TerrainStyle.Continents, Biome.Tropical, 58,
                "Matching green coastlines face a mineral-rich sea. Contest the shipping lanes.",
                resources: ResourceDensity.Rich, symmetry: MapSymmetry.Mirrored)
        };

        static readonly Dictionary<MapKind, ChartPreset> ById = new();

        static ChartPreset()
        {
            foreach (var group in new[] { Coasts, Inland, Oceans })
                foreach (var chart in group) ById.Add(chart.Id, chart);
        }

        internal static ChartPreset Find(MapKind id) => ById.TryGetValue(id, out var chart) ? chart : null;

        internal static GenerationSettings SettingsFor(Setup setup, int version = Tape.CurrentVersion)
        {
            if (setup.Map == MapKind.Procedural) return setup.Generation;
            if (setup.Map == MapKind.RandomPlanet) return GenerationSettings.Default;
            var preset = ById[setup.Map];
            var settings = preset.Settings;
            if (version < WatershedVersion) settings.Symmetry = preset.originalSymmetry;
            return settings;
        }

        internal static string Title(MapKind id, Field field = null)
        {
            if (id == MapKind.Custom) return "Custom Chart";
            return Find(id)?.Name ?? (field == null ? "Generated Chart" : $"{field.Climate} {field.TerrainType}");
        }

        internal void Select(Setup setup)
        {
            setup.Map = Id;
            setup.Seed = Seed;
        }
    }
}
