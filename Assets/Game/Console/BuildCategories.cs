using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        enum BuildCategory { All, Production, Eco, Offense, Defense, Support, Intel, Special }
        static readonly string[] categoryNames = Enum.GetNames(typeof(BuildCategory));
        readonly bool[] categoryAvailable = new bool[categoryNames.Length];
        BuildCategory hudCategory;

        static BuildCategory HudCategory(Spec d)
        {
            if (d.Tier >= 4 || d.Role == Role.Commander) return BuildCategory.Special;
            if (d.Factory != Branch.None) return BuildCategory.Production;

            if (!string.IsNullOrEmpty(d.ClassName))
            {
                switch (d.Id)
                {
                    case "1.escort3": return BuildCategory.Offense;
                    case "1.fighter2": case "1.fighter3": case "2.battleship3": return BuildCategory.Defense;
                    case "1.destroyer2": case "2.fighter2": return BuildCategory.Intel;
                    case "3.destroyer2": case "3.tank2": case "3.fighter2": return BuildCategory.Support;
                }
            }
            return SignalGlyph.Symbol(d) switch
            {
                Role.Factory => BuildCategory.Production,
                Role.Extractor or Role.Generator or Role.Hydro or Role.Fabricator or
                    Role.MassStorage or Role.EnergyStorage or Role.Reactor => BuildCategory.Eco,
                Role.Tank or Role.Heavy or Role.Artillery or Role.Bomber or Role.Gunship or Role.TorpedoBomber or
                    Role.Frigate or Role.Destroyer or Role.Battleship or Role.Battlecruiser or Role.Submarine or
                    Role.MissileSub or Role.Missile or Role.Silo or Role.Supergun => BuildCategory.Offense,
                Role.AA or Role.Shield or Role.Fighter or Role.Cruiser or Role.Wall or Role.Turret or
                    Role.Torpedo or Role.Interceptor or Role.AntiNuke => BuildCategory.Defense,
                Role.Engineer or Role.Transport or Role.Carrier or Role.Station or Role.Staging => BuildCategory.Support,
                Role.Scout or Role.Radar or Role.Sonar or Role.Omni or Role.Jammer or Role.Stealth => BuildCategory.Intel,
                _ => BuildCategory.Special
            };
        }

        // Forged Alliance groups structures by construction, economy, defense,
        // strategic and intel. Keep these slots independent of the role filters.
        static readonly Role[] structureOrder =
        {
            Role.Factory, Role.Station,
            Role.Extractor, Role.Fabricator, Role.MassStorage, Role.Generator, Role.Hydro, Role.EnergyStorage,
            Role.Turret, Role.AA, Role.Torpedo, Role.Wall, Role.Interceptor, Role.AntiNuke, Role.Shield,
            Role.Artillery, Role.Missile, Role.Silo, Role.Staging,
            Role.Radar, Role.Sonar, Role.Jammer, Role.Stealth, Role.Omni
        };

        static readonly Role[] landOrder =
        {
            Role.Engineer, Role.Scout, Role.Heavy, Role.Tank, Role.AA, Role.Artillery,
            Role.Shield, Role.Radar, Role.Jammer
        };
        static readonly Role[] airOrder =
        {
            Role.Engineer, Role.Scout, Role.Fighter, Role.TorpedoBomber, Role.Gunship,
            Role.Bomber, Role.Transport, Role.Radar
        };
        static readonly Role[] navalOrder =
        {
            Role.Engineer, Role.MissileSub, Role.Submarine, Role.Frigate, Role.Destroyer,
            Role.Cruiser, Role.Battleship, Role.Battlecruiser, Role.Carrier, Role.Sonar, Role.Shield
        };
        static readonly Role[] experimentalOrder =
        {
            Role.Walker, Role.Behemoth, Role.Ark, Role.Carrier, Role.FlyingCarrier, Role.Bomber,
            Role.Gunship, Role.Supergun, Role.Missile, Role.Silo, Role.Omni, Role.Reactor
        };

        static int BuildSlot(Spec d)
        {
            var order = d.MadeAt switch
            {
                Branch.Land => landOrder,
                Branch.Air => airOrder,
                Branch.Naval => navalOrder,
                _ => d.Tier >= 4 ? experimentalOrder : structureOrder
            };
            int index = Array.IndexOf(order, d.Role);
            return index < 0 ? order.Length : index;
        }

        static int CompareCatalogPlans(Spec a, Spec b)
        {
            int tier = a.Tier.CompareTo(b.Tier);
            if (tier != 0) return tier;
            int branch = a.MadeAt.CompareTo(b.MadeAt);
            if (branch != 0) return branch;
            // Preserve the familiar opening shortcuts within each tier.
            int added = a.Reinforcement.CompareTo(b.Reinforcement);
            if (added != 0) return added;
            int slot = BuildSlot(a).CompareTo(BuildSlot(b));
            return slot != 0 ? slot : ComparePlansByTier(a, b);
        }

        static int ComparePlansByTier(Spec a, Spec b)
        {
            int tier = a.Tier.CompareTo(b.Tier);
            if (tier != 0) return tier;
            int role = a.Role.CompareTo(b.Role);
            if (role != 0) return role;
            int branch = a.Factory.CompareTo(b.Factory);
            return branch != 0 ? branch : CompareVariants(a, b);
        }

        // Guide searches and production shortcuts should agree on the default unit for a role.
        static int CompareVariants(Spec a, Spec b)
        {
            int variant = a.Reinforcement.CompareTo(b.Reinforcement);
            return variant != 0 ? variant : string.CompareOrdinal(a.Id, b.Id);
        }

        void SelectCategory(BuildCategory category)
        {
            CancelTool();
            hudCategory = category;
            hudPage = 0;
        }

        void CategoryFilters(Rect r, bool sandbox)
        {
            int first = sandbox ? 0 : 1;
            int weight = 0;
            for (int i = first; i < categoryNames.Length; i++) weight += categoryNames[i].Length + 2;
            float scale = (r.width - 3 * (categoryNames.Length - first - 1)) / weight;
            float x = r.x;
            for (int i = first; i < categoryNames.Length; i++)
            {
                var category = (BuildCategory)i;
                string label = categoryNames[i];
                float width = scale * (label.Length + 2);
                Rect cell = new Rect(Mathf.Round(x), r.y, Mathf.Round(x + width) - Mathf.Round(x), r.height);
                bool active = hudCategory == category;
                bool enabled = active || category == BuildCategory.All || categoryAvailable[i];
                if (HudPress(cell, active, enabled, active ? "Clear category filter" : null))
                    SelectCategory(active ? BuildCategory.All : category);
                Color ink = active ? hudTeal : enabled ? hudText : Ink.Fade(hudMute, .64f);
                Ink.Label(cell, label, r.width < 440 ? 11 : r.width < 490 ? 12 : 13, ink, TextAnchor.MiddleCenter, true);
                x += width + 3;
            }
        }

        bool queueByCategory;
        readonly List<(int Category, int Slot)> queueView = new();

        void GroupQueue(Unit u, List<Order> orders, bool project = false)
        {
            queueView.Clear();
            int count = orders?.Count ?? u.Queue.Count + (project ? 1 : 0);
            for (int slot = 0; slot < count; slot++)
            {
                string id;
                if (orders != null) id = orders[slot].Kind == ActionKind.Build ? orders[slot].Text : null;
                else if (project && slot == 0) id = u.Upgrade;
                else id = u.Queue[slot - (project ? 1 : 0)];
                int category = id != null && W.Specs.TryGetValue(id, out var spec) ? (int)HudCategory(spec) :
                    orders != null ? categoryNames.Length :
                    id == "@ordnance" ? (int)HudCategory(u.Def) : (int)BuildCategory.Special;
                queueView.Add((category, slot));
            }
            queueView.Sort();
        }

        int GroupedSlot(int position, int column, Rect card)
        {
            var (category, slot) = queueView[position];
            if (column == 0 || queueView[position - 1].Category != category)
            {
                string label = category < categoryNames.Length ? categoryNames[category] : "Orders";
                Ink.Label(new Rect(card.x + 2, card.y - 15, card.width, 15), label, 11, hudMute, TextAnchor.MiddleLeft, true);
            }
            return slot;
        }
    }
}
