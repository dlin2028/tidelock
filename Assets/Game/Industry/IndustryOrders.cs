using UnityEngine;

namespace Tide
{
    public partial class World
    {
        const string IndustryAmmo = "@ordnance";
        const float DepositSnapRange = 8f;

        public bool CanMake(Unit u, Spec d)
        {
            if (u == null || d == null || !u.CanPlan || u.Owner < 0 || d.Faction != u.Def.Faction
                || d.Debris || d.Role == Role.Commander || !Allowed(d))
                return false;
            if (Doctrines)
            {
                if (d.Id == "1.cell") return u.Role == Role.Engineer && u.Def.Builder;
                if (u.Def.Id == "1.cell") return d.Id is "1.scout1" or "1.tank1";
            }
            if (FieldSupport && !u.Def.Building && u.Def.Factory != Branch.None &&
                (d.Tier > 2 || d.Radius > u.Def.Radius * .55f)) return false;
            if (u.Def.Factory != Branch.None && d.MadeAt == u.Def.Factory)
                return d.Tier <= u.Def.Tier && (!u.Def.Support || d.Tier == 1
                    || IndustryHQ(u.Owner, u.Def.Faction, u.Def.Factory, d.Tier));
            if (!u.Def.Builder || d.MadeAt != Branch.None || (!d.Building && d.Tier != 4))
                return false;
            int tier = u.Role == Role.Commander && u.Has(Enhancement.Engineering) ? 3 : u.Def.Tier;
            if (d.Tier > tier && !(d.Tier == 4 && tier >= 3))
                return false;
            if (u.Role == Role.Engineer && d.Tier == 2
                && (allTier2Structures || (directTier2HQsAndExtractors && (d.HQ || d.Role == Role.Extractor))))
                return true;
            if (d.Role == Role.Extractor && d.Tier > 1)
                return false;
            if (d.Factory != Branch.None && d.Building && d.Tier > 1)
                return d.Support && IndustryHQ(u.Owner, d.Faction, d.Factory, d.Tier);
            return true;
        }

        bool IndustryHQ(int owner, int faction, Branch branch, int tier)
        {
            foreach (var u in Units)
                if (u.Ready && u.Def.HQ && u.Def.Factory == branch && u.Def.Tier >= tier
                    && u.Def.Faction == faction && u.Owner >= 0 && Allies(owner, u.Owner))
                    return true;
            return false;
        }

        public bool CanUpgrade(Unit u, string id)
        {
            if (u == null || !u.Ready || u.Owner < 0 || u.Upgrade.Length != 0
                || u.Enhancing != Enhancement.None)
                return false;
            id = string.IsNullOrEmpty(id) ? u.Def.Upgrade : id;
            return IndustryUpgradeSpec(u, id, out var d) && IndustryUpgradeRoom(u, d);
        }

        bool IndustryUpgradeRoom(Unit u, Spec d)
        {
            return !d.Building || SiteRadius(d) <= SiteRadius(u.Def) + .01f || PlacementIssueAt(d, u.Pos, u) == PlacementIssue.None;
        }

        bool IndustryUpgradeSpec(Unit u, string id, out Spec d)
        {
            d = null;
            return !string.IsNullOrEmpty(id) && (id == u.Def.Upgrade || id == u.Def.SupportUpgrade)
                && Specs.TryGetValue(id, out d) && Allowed(d) && d.Faction == u.Def.Faction
                && (!d.Support || IndustryHQ(u.Owner, d.Faction, d.Factory, d.Tier));
        }

        public void UpgradeCost(Unit u, Spec d, out float mass, out float energy, out float work)
        {
            mass = Mathf.Max(d.Mass * .25f, d.Mass - u.Def.Mass);
            energy = Mathf.Max(d.Energy * .25f, d.Energy - u.Def.Energy);
            work = d.Work * .8f;
        }

        public Vector2 Snap(Spec d, Vector2 p)
        {
            p = Map.Clamp(p);
            bool grid = Map.GridPlacement && d.Building;
            if (grid) p = BuildingGrid.Center(p, d.Radius, Size);
            var kind = IndustryDeposit(d);
            if (kind.HasValue)
            {
                float best = DepositSnapRange * DepositSnapRange;
                Vector2 snapped = p;
                foreach (var deposit in Map.Deposits)
                {
                    if (deposit.Kind != kind.Value)
                        continue;
                    float distance = (deposit.Pos - p).sqrMagnitude;
                    if (distance >= best)
                        continue;
                    best = distance;
                    snapped = deposit.Pos;
                }
                return snapped;
            }
            if (grid) return p;
            // Older recordings used whole-unit snapping plus local grids around deposits.
            if (d.Building && d.Role != Role.Wall && IndustrySnapDepositEdge(d, p, out var edge))
                return Map.Clamp(edge);
            if (TrySnapIndustryEdge(d, p, out var aligned))
                return Map.Clamp(aligned);
            return Map.Clamp(new Vector2(Mathf.Round(p.x), Mathf.Round(p.y)));
        }

        bool IndustrySnapDepositEdge(Spec d, Vector2 p, out Vector2 edge)
        {
            float best = .54f * .54f;
            bool matched = false;
            edge = p;
            foreach (var deposit in Map.Deposits)
            {
                float reach = d.Radius + (deposit.Kind == DepositKind.Mass ? 2 : 3);
                Vector2 delta = p - deposit.Pos;
                if (Mathf.Abs(delta.x) > reach + .54f || Mathf.Abs(delta.y) > reach + .54f)
                    continue;
                var horizontal = new Vector2(Mathf.Sign(delta.x) * reach, Mathf.Round(delta.y));
                var vertical = new Vector2(Mathf.Round(delta.x), Mathf.Sign(delta.y) * reach);
                float distance = (delta - horizontal).sqrMagnitude;
                if (Mathf.Abs(horizontal.y) < reach && distance < best)
                {
                    best = distance;
                    edge = deposit.Pos + horizontal;
                    matched = true;
                }
                distance = (delta - vertical).sqrMagnitude;
                if (Mathf.Abs(vertical.x) < reach && distance < best)
                {
                    best = distance;
                    edge = deposit.Pos + vertical;
                    matched = true;
                }
            }
            return matched;
        }

        static DepositKind? IndustryDeposit(Spec d)
        {
            if (d.Role == Role.Extractor)
                return DepositKind.Mass;
            if (d.Role == Role.Hydro)
                return DepositKind.Hydro;
            return null;
        }

        public bool CanPlace(Spec d, Vector2 p) => PlacementIssueAt(d, p) == PlacementIssue.None;

        internal PlacementIssue PlacementIssueAt(Spec d, Vector2 p, Unit ignore = null)
        {
            // A resource plan already snaps to its deposit, even on authored off-grid sites.
            if (Map.GridPlacement && d?.Building == true && !IndustryDeposit(d).HasValue)
                p = BuildingGrid.Center(p, d.Radius, Size);
            var site = IndustrySiteIssue(d, p);
            if (site != PlacementIssue.None) return site;
            foreach (var other in Units)
                if (other != ignore && !other.Dead && other.Carrier == 0 && other.Role != Role.Tree && other.Role != Role.Wreck
                    && IndustryOverlap(d, p, other))
                    return PlacementIssue.Occupied;
            return PlacementIssue.None;
        }

        PlacementIssue IndustrySiteIssue(Spec d, Vector2 p)
        {
            PlacementIssue terrain = Map.SiteIssue(p, d);
            if (terrain != PlacementIssue.None) return terrain;
            var kind = IndustryDeposit(d);
            bool found = !kind.HasValue;
            foreach (var deposit in Map.Deposits)
            {
                if (kind.HasValue && deposit.Kind == kind.Value && (deposit.Pos - p).sqrMagnitude < .09f)
                    found = true;
                else if (d.Building)
                {
                    // Reserve the whole resource site, allowing edge-to-edge storage.
                    float gap = Mathf.Max(Mathf.Abs(deposit.Pos.x - p.x), Mathf.Abs(deposit.Pos.y - p.y));
                    float spacing = BuildingGrid.DepositRadius(deposit.Kind) +
                        (reserveLanes && !kind.HasValue ? SiteRadius(d) + BuildingGrid.Cell : d.Radius);
                    if (Map.GridPlacement ? gap < spacing : gap <= d.Radius)
                        return deposit.Kind == DepositKind.Mass ? PlacementIssue.CoversMass : PlacementIssue.CoversHydro;
                }
            }
            if (!found)
                return kind == DepositKind.Mass ? PlacementIssue.NeedsMass : PlacementIssue.NeedsHydro;
            return PlacementIssue.None;
        }

        bool IndustryOverlap(Spec d, Vector2 p, Unit other)
        {
            bool airborne = d.Layer == Layer.Air && !Map.BuildsAircraftOnGround(d);
            bool otherAirborne = other.Layer == Layer.Air && !(other.Progress < 1 && Map.BuildsAircraftOnGround(other.Def));
            if (airborne != otherAirborne)
                return false;
            Vector2 delta = other.Pos - p;
            float x = Mathf.Abs(delta.x), z = Mathf.Abs(delta.y);
            float radius = Mathf.Max(0, SiteSpacing(d, other.Def) - .08f);
            if (x >= radius || z >= radius)
                return false;
            if (d.Building && other.Def.Building)
                return true;
            if (d.Building)
                return IndustryOutsideSquare(x, z, d.Radius, other.Def.Radius);
            if (other.Def.Building)
                return IndustryOutsideSquare(x, z, other.Def.Radius, d.Radius);
            return delta.sqrMagnitude < radius * radius;
        }

        static bool IndustryOutsideSquare(float x, float z, float halfSide, float radius)
        {
            float dx = Mathf.Max(0, x - halfSide);
            float dz = Mathf.Max(0, z - halfSide);
            radius = Mathf.Max(.04f, radius - .08f);
            return dx * dx + dz * dz < radius * radius;
        }

        public int AmmoCapacity(Unit u)
        {
            if (u == null)
                return 0;
            if (u.Role == Role.Commander && u.Has(Enhancement.Missile))
                return 4;
            foreach (var gun in u.Def.Guns)
                if (gun.Kind == ShotKind.Tactical || gun.Kind == ShotKind.Nuke || gun.Kind == ShotKind.AntiNuke)
                    return u.Def.AmmoMax;
            return 0;
        }

        public bool CanEnhance(Unit u, Enhancement e)
        {
            if (u == null || u.Role != Role.Commander || u.Owner < 0 || !u.Ready
                || u.Upgrade.Length != 0 || u.Enhancing != Enhancement.None || u.Has(e)
                || u.Enhancements.Count >= u.Def.Slots || e <= Enhancement.None || e > Enhancement.Special)
                return false;
            if (FieldSupport && e is Enhancement.Cloak or Enhancement.Teleport) return false;
            if ((e == Enhancement.Engineering && Config.MaxTier < 2)
                || (e == Enhancement.Cloak && u.Def.Faction == 0)
                || (e == Enhancement.Teleport && u.Def.Faction == 1)
                || (e == Enhancement.Torpedo && u.Def.Faction == 2)
                || (e == Enhancement.Missile && u.Def.Faction == 3))
                return false;
            if (Mods.Enhance(this, u.Def.Faction, e)?.Disabled == true)
                return false;
            int slot = IndustryEnhancementSlot(e);
            foreach (var installed in u.Enhancements)
                if (IndustryEnhancementSlot(installed) == slot)
                    return false;
            return true;
        }

        internal static int IndustryEnhancementSlot(Enhancement e)
        {
            switch (e)
            {
                case Enhancement.Engineering:
                case Enhancement.Industry:
                case Enhancement.Resource:
                    return 0;
                case Enhancement.Range:
                case Enhancement.Damage:
                case Enhancement.Missile:
                case Enhancement.Torpedo:
                    return 1;
                default:
                    return 2;
            }
        }

        public float EnhancementWork(Enhancement e)
        {
            switch (e)
            {
                case Enhancement.Engineering: return 800;
                case Enhancement.Industry: return 490;
                case Enhancement.Resource: return 560;
                case Enhancement.Range: return 400;
                case Enhancement.Damage: return 440;
                case Enhancement.Missile: return 640;
                case Enhancement.Torpedo: return 370;
                case Enhancement.Regen: return 530;
                case Enhancement.Shield: return 760;
                case Enhancement.Stealth: return 460;
                case Enhancement.Cloak: return 1250;
                case Enhancement.Teleport: return 1450;
                case Enhancement.Special: return 1050;
                default: return 0;
            }
        }

        public float EnhancementWork(Unit u, Enhancement e)
        {
            var profile = u == null ? null : Mods.Enhance(this, u.Def.Faction, e);
            return profile != null && profile.Work >= 0 ? profile.Work : EnhancementWork(e);
        }

        public void EnhancementCost(Unit u, Enhancement e, out float mass, out float energy, out float work)
        {
            float baseline = EnhancementWork(e);
            var profile = Mods.Enhance(this, u.Def.Faction, e);
            work = profile != null && profile.Work >= 0 ? profile.Work : baseline;
            mass = profile != null && profile.Mass >= 0 ? profile.Mass : baseline * .56f;
            energy = profile != null && profile.Energy >= 0 ? profile.Energy : baseline * 8f;
        }

        public void EconomicOrder(Unit u, Command c)
        {
            if (u == null || u.Owner < 0 || !u.CanPlan || c == null || c.Player != u.Owner ||
                (!u.Ready && c.Kind != ActionKind.Train && c.Kind != ActionKind.RemoveProduction))
                return;
            switch (c.Kind)
            {
                case ActionKind.Train:
                    if (u.Def.Factory != Branch.None && !string.IsNullOrEmpty(c.Text)
                        && Specs.TryGetValue(c.Text, out var d) && d.MadeAt == u.Def.Factory && CanMake(u, d))
                        u.Queue.Add(d.Id);
                    break;
                case ActionKind.Upgrade:
                    if (CanUpgrade(u, c.Text))
                    {
                        IndustrySuspendProduction(u);
                        u.Upgrade = string.IsNullOrEmpty(c.Text) ? u.Def.Upgrade : c.Text;
                    }
                    break;
                case ActionKind.Enhance:
                    var e = (Enhancement)c.Value;
                    if (CanEnhance(u, e))
                    {
                        IndustrySuspendProduction(u);
                        u.Enhancing = e;
                    }
                    break;
                case ActionKind.RemoveEnhancement:
                    IndustryRemoveEnhancement(u, (Enhancement)c.Value);
                    break;
                case ActionKind.Ammo:
                    int capacity = AmmoCapacity(u);
                    if (capacity > 0 && IndustryAmmoQueued(u) < (u.Repeat ? capacity : capacity - u.Ammo))
                        u.Queue.Add(IndustryAmmo);
                    break;
                case ActionKind.RemoveProduction:
                    bool byType = !string.IsNullOrEmpty(c.Text);
                    int slot = byType ? u.Queue.LastIndexOf(c.Text) : c.Value;
                    if (!byType && slot == -1 && (u.Upgrade.Length != 0 || u.Enhancing != Enhancement.None))
                    {
                        u.Upgrade = "";
                        u.Enhancing = Enhancement.None;
                        IndustryResumeProduction(u);
                    }
                    if (slot >= 0 && slot < u.Queue.Count)
                    {
                        u.Queue.RemoveAt(slot);
                        if (slot == 0)
                        {
                            industrySuspended.Remove(u.Id);
                            if (u.Upgrade.Length == 0 && u.Enhancing == Enhancement.None)
                                u.Project = 0;
                        }
                    }
                    break;
            }
        }

        void IndustryRemoveEnhancement(Unit u, Enhancement e)
        {
            if (u.Enhancing != Enhancement.None && (e == Enhancement.None || u.Enhancing == e))
            {
                u.Enhancing = Enhancement.None;
                IndustryResumeProduction(u);
                return;
            }
            if (!u.Enhancements.Remove(e))
                return;
            Mods.EnhancementApplied(this, u, e, false);
            if (e == Enhancement.Cloak && !u.Def.Cloak)
                u.Cloaked = false;
            if (e == Enhancement.Missile)
            {
                u.Ammo = 0;
                if (u.Queue.Count > 0 && u.Queue[0] == IndustryAmmo)
                {
                    industrySuspended.Remove(u.Id);
                    if (u.Enhancing == Enhancement.None)
                        u.Project = 0;
                }
                u.Queue.RemoveAll(id => id == IndustryAmmo);
            }
        }

        static int IndustryAmmoQueued(Unit u)
        {
            int n = 0;
            foreach (var id in u.Queue)
                if (id == IndustryAmmo)
                    n++;
            return n;
        }
    }
}
