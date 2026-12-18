using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public static partial class Catalog
    {
        internal static void XebyllDoctrine(Dictionary<string, Spec> specs)
        {
            specs["3.scout1"].Description = "Burrows while idle for wider sight. Any movement order lifts it out.";

            Spec seeder = specs["3.arty1"];
            seeder.Name = "Spore Seeder";
            seeder.Description = "Seed a path for five seconds with ground fire. Spores harm enemy land units every half second and leave structures intact.";
            seeder.Guns[0].Hits = Targets.Ground;
            seeder.Guns[0].Damage = 8;
            seeder.Guns[0].Splash = World.SporeRadius;

            // Regeneration, armor sharing and the brood replace part of the original raw durability.
            specs["3.tank1"].HP = 244;
            specs["3.tank1"].Guns[0].Damage *= .90f;
            specs["3.heavy2"].Guns[0].Damage *= .86f;
            specs["3.heavy3"].HP *= .90f;
            specs["3.submarine1"].HP *= .88f;
            specs["3.submarine2"].Guns[0].Damage *= .84f;
            specs["3.battleship3"].HP *= .80f;
            var caldera = specs["3.battleship3"].Guns[0];
            caldera.Reload *= 1.16f;
            caldera.Damage *= .82f;
            caldera.Splash = 5.1f;
            var coil = specs["3.behemoth4"];
            coil.Speed = 3.1f;
            coil.Accel = coil.Speed * 1.65f;
            coil.Guns[1].Range = 58;

            Spec fenjaw = specs["3.tank2"];
            fenjaw.Guns[0].Damage *= .75f;
            fenjaw.Description = "Amphibious scavenger. Pass close to wrecks, then return to a nurse, incubator or reef to unload salvage.";

            Spec ox = specs["3.heavy2"];
            ox.Speed *= .82f;
            ox.Description = "Slow herd protector. Takes 35% of the damage dealt to smaller Xebyll ground units nearby. Rotate wounded protectors.";

            Spec nurse = specs["3.mobileshield2"];
            nurse.Shield = nurse.Bubble = nurse.Recharge = 0;
            nurse.Description = "Nurse organism. Uses local salvage to repair nearby ground units after three seconds out of contact. Supply it with Fenjaws.";

            Spec incubator = specs["3.mobilejammer2"];
            incubator.Jamming = 0;
            incubator.Description = "Brood incubator. Grows a Cindermaw from 63 local salvage every 14 seconds. Nurses have first claim on supplies.";

            Spec reef = specs["3.destroyer2"];
            reef.Guns[0].Damage *= .75f;
            reef.Description = "Mobile reef. Gathers wrecks, repairs nearby ships after contact and feeds returning Scoriac Crowns. Needs submarine escorts.";

            specs["3.heavy3"].Description = "Sheds a pair of temporary Cindermaws once when wounded below half strength. The screen lasts 18 seconds and leaves no salvage.";

            Spec crown = specs["3.gunship4"];
            crown.Guns[0].Damage *= .85f;
            crown.Description = "Airborne nursery. Launches three short-lived Kiln Swifts on contact. Return to a reef or nurse with 30 salvage to replenish the flight.";
        }
    }

    public partial class Unit
    {
        internal float Biomass;
        internal int BroodExpiry, BroodNext;
        internal bool Burrowed;
    }

    public partial class World
    {
        internal const float SporeRadius = 4.75f;
        internal const int SporeLifetime = 50;
        const float RecoveryRange = 13, ReefRange = 18, HerdRange = 9, ScavengeRange = 6;
        const float CarryLimit = 126, ReserveLimit = 252, FlightCost = 30, ClutchCost = 38;
        const int BroodLimit = 16;

        internal struct SporePatch
        {
            internal int Owner, Source, Until;
            internal Vector2 Pos;
        }

        internal readonly List<SporePatch> SporePatches = new List<SporePatch>();
        readonly HashSet<int> sporeVictims = new HashSet<int>();
        readonly List<Unit> xebyllHospitals = new List<Unit>();
        readonly List<Unit> xebyllNurseries = new List<Unit>();
        int[] xebyllBrood;

        // A transient index into the units' existing hashed stock. Build it in unit
        // order once per pulse so even a large herd only walks its stores once.
        sealed class XebyllReserve
        {
            readonly Queue<Unit> stores = new Queue<Unit>();
            public float Stock { get; private set; }

            public void Reset()
            {
                stores.Clear();
                Stock = 0;
            }

            public void Share(Unit unit)
            {
                if (unit.Biomass <= 0) return;
                stores.Enqueue(unit);
                Stock += unit.Biomass;
            }

            public float Draw(float cost, bool spend)
            {
                if (!spend) return Mathf.Min(Stock, cost);
                float taken = 0;
                while (taken < cost && stores.Count > 0)
                {
                    Unit unit = stores.Peek();
                    float amount = Mathf.Min(unit.Biomass, cost - taken);
                    unit.Biomass -= amount;
                    taken += amount;
                    if (unit.Biomass > 0) break;
                    stores.Dequeue();
                }
                Stock = stores.Count == 0 ? 0 : Mathf.Max(0, Stock - taken);
                return taken;
            }
        }

        XebyllReserve[] xebyllReserves;

        void HashXebyll(ref ReplayHash hash)
        {
            hash.Add(SporePatches.Count);
            foreach (var patch in SporePatches)
            {
                hash.Add(patch.Owner);
                hash.Add(patch.Source);
                hash.Add(patch.Until);
                hash.Add(patch.Pos);
            }
        }

        void SeedSpores(Vector2 pos, int source, int owner)
        {
            // A single seeder can have two fields in flight at its normal reload.
            int count = 0, oldest = -1;
            for (int i = 0; i < SporePatches.Count; i++)
            {
                var patch = SporePatches[i];
                if (patch.Owner != owner) continue;
                if (oldest == -1) oldest = i;
                count++;
                if ((pos - patch.Pos).sqrMagnitude < 4)
                {
                    SporePatches.RemoveAt(i);
                    count--;
                    break;
                }
            }
            if (count >= 32) SporePatches.RemoveAt(oldest);
            SporePatches.Add(new SporePatch { Pos = pos, Owner = owner, Source = source, Until = Tick + SporeLifetime });
        }

        void XebyllSpores()
        {
            // The oldest field takes credit for an overlap. Stacking fields never multiplies damage.
            if (Tick % 5 == 0)
            {
                sporeVictims.Clear();
                float damage = Specs["3.arty1"].Guns[0].Damage;
                foreach (var patch in SporePatches)
                {
                    foreach (var victim in Nearby(patch.Pos, SporeRadius))
                    {
                        if (victim.Owner < 0 || Allies(patch.Owner, victim.Owner) || victim.Def.Building ||
                            CombatCategory(victim) != Targets.Ground || !sporeVictims.Add(victim.Id)) continue;
                        float hit = CombatAbsorb(victim, damage, 1, CombatCenter(victim));
                        CombatDamage(victim, hit, patch.Source, patch.Owner);
                    }
                }
            }
            // Patches are always appended in expiry order.
            int expired = 0;
            while (expired < SporePatches.Count && SporePatches[expired].Until <= Tick) expired++;
            if (expired > 0) SporePatches.RemoveRange(0, expired);
        }

        float XebyllProtect(Unit u, float damage, int attacker, int owner)
        {
            // Oxen cannot themselves qualify, so redirecting a hit cannot recurse.
            if (u.Def.Faction != 3 || !u.Ready || u.Def.Building || u.Def.Tier > 2 ||
                u.Def.Radius >= 2 || u.Role is Role.Heavy or Role.Commander || CombatCategory(u) != Targets.Ground)
                return damage;
            float nearest = float.MaxValue;
            Unit ox = null;
            foreach (var candidate in Nearby(u.Pos, HerdRange))
            {
                if (candidate.Owner != u.Owner || candidate.Def.Id != "3.heavy2" || !candidate.Powered ||
                    candidate.Paused || candidate.Launch != null) continue;
                float distance = (candidate.Pos - u.Pos).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                ox = candidate;
            }
            if (ox == null) return damage;
            float share = Mathf.Min(damage * .35f, ox.HP);
            CombatDamage(ox, share, attacker, owner);
            return damage - share;
        }

        static bool XebyllActive(Unit u) => u.Powered && !u.Paused && u.Launch == null;

        void XebyllStep()
        {
            if (SporePatches.Count > 0) XebyllSpores();
            bool pulse = Tick % 5 == 0;
            if (pulse)
            {
                xebyllBrood ??= new int[Players.Length];
                System.Array.Clear(xebyllBrood, 0, xebyllBrood.Length);
                xebyllHospitals.Clear();
                xebyllNurseries.Clear();
                if (UnitClasses)
                {
                    xebyllReserves ??= new XebyllReserve[Players.Length];
                    foreach (var reserve in xebyllReserves) reserve?.Reset();
                }
            }
            foreach (Unit u in Units)
            {
                if (u.Dead || u.Owner < 0 || u.Def.Faction != 3) continue;
                if (u.BroodExpiry != 0)
                {
                    if (Tick >= u.BroodExpiry) Remove(u);
                    else if (pulse) xebyllBrood[u.Owner]++;
                    continue;
                }
                if (u.Def.Id == "3.scout1")
                    u.Burrowed = XebyllActive(u) && u.First == null && u.Velocity.sqrMagnitude < .0001f &&
                        (u.Pos - u.Prev).sqrMagnitude < .0001f;
                if (!pulse || !XebyllActive(u) || Players[u.Owner].Out) continue;
                switch (u.Def.Id)
                {
                    case "3.tank1" when UnitClasses && u.HP < u.MaxHP:
                        XebyllCollect(u, Mathf.Min(4, (u.MaxHP - u.HP) / 4), 5);
                        u.HP = Mathf.Min(u.MaxHP, u.HP + 4 * u.Biomass);
                        u.Biomass = 0;
                        break;
                    case "3.fighter2" when UnitClasses:
                        XebyllCollect(u, CarryLimit, 13);
                        break;
                    case "3.tank2":
                        XebyllCollect(u, CarryLimit, UnitClasses ? 10 : ScavengeRange);
                        if (!UnitClasses && u.Biomass > 0) XebyllUnload(u);
                        break;
                    case "3.destroyer2":
                        XebyllCollect(u, ReserveLimit, UnitClasses ? ReefRange : 10);
                        xebyllHospitals.Add(u);
                        break;
                    case "3.mobileshield2":
                        xebyllHospitals.Add(u);
                        break;
                    case "3.mobilejammer2":
                    case "3.heavy3":
                    case "3.gunship4":
                    case "3.battleship3" when UnitClasses:
                        xebyllNurseries.Add(u);
                        break;
                }
                if (UnitClasses && u.Biomass > 0 && (u.Def.Id is "3.tank2" or "3.fighter2" || XebyllStore(u, u.Owner)))
                    (xebyllReserves[u.Owner] ??= new XebyllReserve()).Share(u);
            }
            if (!pulse) return;
            // Collection, recovery, then births. Priority never depends on who was built first.
            foreach (var hospital in xebyllHospitals) XebyllHeal(hospital);
            foreach (var nursery in xebyllNurseries) XebyllHatch(nursery);
        }

        void XebyllCollect(Unit carrier, float capacity, float radius)
        {
            float room = capacity - carrier.Biomass;
            if (room < .001f) return;
            foreach (Unit wreck in Nearby(carrier.Pos, radius))
            {
                if (wreck.Role != Role.Wreck || wreck.Salvage <= 0 || Seen(carrier.Owner, wreck) != Visibility.Visible) continue;
                if (FieldSupport)
                {
                    if (!Alongside(carrier, wreck)) continue;
                    carrier.ServiceTarget = wreck.Id;
                }
                float fraction = Mathf.Min(1, Mathf.Min(room, FieldSupport ? 16 * Dt : 8) / wreck.Salvage);
                IndustryTakeSalvage(wreck, fraction, out float mass, out _);
                carrier.Biomass += mass;
                wreck.HP *= 1 - fraction;
                if (wreck.HP <= .01f || wreck.Salvage <= 0) Remove(wreck);
                break;
            }
        }

        static bool XebyllStore(Unit u, int owner) => u.Owner == owner && XebyllActive(u) &&
            u.Def.Id is "3.mobileshield2" or "3.mobilejammer2" or "3.destroyer2";

        void XebyllUnload(Unit carrier)
        {
            foreach (Unit depot in Nearby(carrier.Pos, RecoveryRange))
            {
                if (!XebyllStore(depot, carrier.Owner)) continue;
                float amount = Mathf.Min(carrier.Biomass, ReserveLimit - depot.Biomass);
                depot.Biomass += amount;
                carrier.Biomass -= amount;
                if (carrier.Biomass <= 0) break;
            }
        }

        // Through v24 a consumer can draw only from stores in its direct reach.
        float XebyllSupply(Unit user, float cost, bool spend)
        {
            if (UnitClasses) return xebyllReserves?[user.Owner]?.Draw(cost, spend) ?? 0;
            float taken = 0;
            foreach (Unit store in Nearby(user.Pos, user.Role == Role.Destroyer ? ReefRange : RecoveryRange))
            {
                if (store.Biomass <= 0 || !XebyllStore(store, user.Owner) ||
                    (user.Role == Role.Gunship && store.Role == Role.Jammer)) continue;
                float portion = Mathf.Min(store.Biomass, cost - taken);
                if (spend) store.Biomass -= portion;
                taken += portion;
                if (taken >= cost) break;
            }
            return taken;
        }

        void XebyllHeal(Unit hospital)
        {
            bool reef = hospital.Role == Role.Destroyer;
            Unit patient = null;
            float worst = 1;
            foreach (Unit unit in Nearby(hospital.Pos, reef ? ReefRange : RecoveryRange))
            {
                if (unit == hospital || unit.Owner != hospital.Owner || unit.Def.Faction != 3 || unit.Def.Building ||
                    !unit.Ready || unit.BroodExpiry != 0 || unit.Layer == Layer.Air || Tick - unit.LastHit < 30 ||
                    unit.HP >= unit.MaxHP || (unit.Layer is Layer.Naval or Layer.Sub || unit.Layer == Layer.Amphibious && unit.Y < -.65f) != reef)
                    continue;
                float fraction = unit.HP / unit.MaxHP;
                if (fraction >= worst) continue;
                worst = fraction;
                patient = unit;
            }
            if (patient == null) return;
            float cost = Mathf.Min(reef ? 6 : 4, (patient.MaxHP - patient.HP) / 8);
            float spent = XebyllSupply(hospital, cost, true);
            if (spent <= 0) return;
            patient.HP = Mathf.Min(patient.MaxHP, patient.HP + 8 * spent);
            if (Tick % 15 == 0) Fx("build", CombatCenter(patient), patient.Def.Radius * .55f, patient.Owner);
        }

        bool XebyllContact(Unit crown)
        {
            foreach (var other in Nearby(crown.Pos, 55))
                if (other.Owner >= 0 && !Allies(crown.Owner, other.Owner) && Seen(crown.Owner, other) == Visibility.Visible)
                    return true;
            return false;
        }

        void XebyllHatch(Unit parent)
        {
            bool crown = parent.Role == Role.Gunship;
            bool screen = parent.Role == Role.Heavy;
            bool anemone = UnitClasses && parent.Role == Role.Battleship;
            bool temporary = screen || crown || anemone;
            if (screen && (parent.BroodNext != 0 || parent.HP >= parent.MaxHP * .5f)) return;
            if (crown && parent.BroodNext != 0 && parent.Biomass < FlightCost)
            {
                // A Crown starts provisioned and can reload during cooldown.
                parent.Biomass += XebyllSupply(parent, FlightCost - parent.Biomass, true);
                if (parent.Biomass < FlightCost) return;
            }
            int owner = parent.Owner;
            if (parent.BroodNext > Tick || Players[owner].Count >= Config.Cap ||
                temporary && xebyllBrood[owner] >= BroodLimit) return;
            var child = Specs[crown ? "3.fighter1" : anemone ? "3.submarine1" : "3.tank1"];
            bool feed = anemone && parent.BroodNext != 0;
            if (!Allowed(child) || (crown || anemone) && !XebyllContact(parent) ||
                feed && XebyllSupply(parent, ClutchCost, false) < ClutchCost ||
                !temporary && (child.Mass <= 0 || XebyllSupply(parent, child.Mass, false) < child.Mass)) return;

            int count = crown ? 3 : screen || anemone ? 2 : 1;
            float ring = parent.Def.Radius + child.Radius + 1;
            for (int i = 0; i < 12 && count > 0; i++)
            {
                if (Players[owner].Count >= Config.Cap || temporary && xebyllBrood[owner] >= BroodLimit) break;
                float angle = (parent.Facing + (i * 5 % 12) * 30) * Mathf.Deg2Rad;
                Vector2 pos = parent.Pos + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * ring;
                if (!XebyllBirthSite(child, pos)) continue;
                Unit young = Add(child, owner, pos);
                young.Facing = young.PrevFacing = parent.Facing;
                young.Orders.Add(new Order { Kind = ActionKind.Guard, Target = parent.Id, Pos = parent.Pos,
                    Origin = pos, Started = Tick, Stamp = NextOrderStamp() });
                if (temporary)
                {
                    if (feed)
                    {
                        XebyllSupply(parent, ClutchCost, true);
                        feed = false;
                    }
                    if (screen) young.HP *= .6f;
                    young.BroodExpiry = Tick + (crown ? 240 : anemone ? 280 : 180);
                    xebyllBrood[owner]++;
                    parent.BroodNext = crown ? Tick + 340 : anemone ? Tick + 360 : -1;
                    parent.Biomass = 0;
                    Fx("build", CombatCenter(young), child.Radius, owner);
                }
                else
                {
                    XebyllSupply(parent, child.Mass, true);
                    parent.BroodNext = Tick + 140;
                    IndustryBuilt(parent, young);
                }
                count--;
            }
        }

        bool XebyllBirthSite(Spec child, Vector2 pos)
        {
            if (!Map.Pass(pos, child.Layer, child.Radius)) return false;
            foreach (var unit in Nearby(pos, 16))
            {
                if ((unit.Layer == Layer.Air) != (child.Layer == Layer.Air) || unit.Def.Debris) continue;
                float clearance = unit.Def.Radius + child.Radius;
                if ((unit.Pos - pos).sqrMagnitude < clearance * clearance) return false;
            }
            return true;
        }

        internal static float XebyllRange(Unit u) => u.Def.Id switch
        {
            "3.tank1" when !string.IsNullOrEmpty(u.Def.ClassName) => 5,
            "3.fighter2" when !string.IsNullOrEmpty(u.Def.ClassName) => 13,
            "3.battleship3" when !string.IsNullOrEmpty(u.Def.ClassName) => 55,
            "3.tank2" => string.IsNullOrEmpty(u.Def.ClassName) ? ScavengeRange : 10,
            "3.gunship4" when !string.IsNullOrEmpty(u.Def.ClassName) => 55,
            "3.mobilejammer2" when !string.IsNullOrEmpty(u.Def.ClassName) => 0,
            "3.heavy2" => HerdRange,
            "3.mobileshield2" or "3.mobilejammer2" or "3.gunship4" => RecoveryRange,
            "3.destroyer2" => ReefRange,
            _ => 0
        };

        internal string XebyllStatus(Unit u)
        {
            if (!Doctrines || u == null || u.Def.Faction != 3 || !u.Ready) return "";
            if (u.BroodExpiry != 0) return $"Temporary · {Mathf.CeilToInt((u.BroodExpiry - Tick) * Dt)}s";
            if (UnitClasses && u.Owner >= 0)
            {
                float stock = XebyllSupply(u, float.MaxValue, false);
                switch (u.Def.Id)
                {
                    case "3.battleship3" when u.BroodNext > Tick: return $"Clutch cooldown · {Mathf.CeilToInt((u.BroodNext - Tick) * Dt)}s";
                    case "3.battleship3": return u.BroodNext == 0 || stock >= ClutchCost ? "Eel clutch ready" : $"Eel clutch · {stock:0}/{ClutchCost} shared salvage";
                    case "3.fighter2":
                    case "3.tank2": return $"Shared salvage · {stock:0} · Carrying {u.Biomass:0}/{CarryLimit}";
                    case "3.mobileshield2": return $"Nurse · {stock:0} shared salvage";
                    case "3.mobilejammer2" when u.BroodNext <= Tick: return $"Incubator · {stock:0} shared salvage";
                    case "3.destroyer2": return $"Reef · {stock:0} shared salvage";
                    case "3.gunship4" when u.BroodNext != 0 && u.Biomass < FlightCost:
                        return $"Growing escorts · {u.Biomass:0}/{FlightCost} salvage";
                }
            }
            return u.Def.Id switch
            {
                "3.scout1" => u.Burrowed ? "Burrowed · extended sight" : "Idle to burrow",
                "3.arty1" => "Spores · 5s ground denial",
                "3.tank2" => $"Salvage aboard · {u.Biomass:0}/{CarryLimit}",
                "3.heavy2" => "Herd cover · 35%",
                "3.mobileshield2" => $"Nurse · {XebyllSupply(u, float.MaxValue, false):0} local salvage",
                "3.mobilejammer2" when u.BroodNext > Tick => $"Incubator cooldown · {Mathf.CeilToInt((u.BroodNext - Tick) * Dt)}s",
                "3.mobilejammer2" => $"Incubator · {XebyllSupply(u, float.MaxValue, false):0} local salvage",
                "3.destroyer2" => $"Reef · {XebyllSupply(u, float.MaxValue, false):0} local salvage",
                "3.heavy3" => u.BroodNext == 0 ? "Screen ready" : "Screen spent",
                "3.gunship4" when u.BroodNext != 0 && u.Biomass < FlightCost => $"Feed at reef or nurse · {u.Biomass:0}/{FlightCost}",
                "3.gunship4" => u.BroodNext > Tick ? $"Escort cooldown · {Mathf.CeilToInt((u.BroodNext - Tick) * Dt)}s" : "Escort ready",
                _ => ""
            };
        }
    }
}
