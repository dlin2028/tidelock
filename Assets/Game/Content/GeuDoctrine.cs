using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public static partial class Catalog
    {
        internal static void GeuDoctrine(Dictionary<string, Spec> specs)
        {
            specs["0.engineer1"].Description =
                "Park with no orders to repair one armored vehicle at a time within 140 m. Vehicles must be out of fire for 3 seconds.";

            Spec escort = specs["0.frigate1"];
            escort.Capacity = 1;
            escort.Guns[0].Damage *= .9f;
            escort.Description = "Embark one T1 engineer, including a Littoral, and unload near shore. Bring a Sounder for underwater cover.";

            Spec carrier = specs["0.tank2"];
            carrier.Capacity = 2;
            carrier.Guns[0].Damage *= .60f;
            carrier.Description = "Amphibious carrier for two light T1 units. Ferry a Rivet and a Hearth across water, then unload on dry ground.";

            Spec recovery = specs["0.mobileshield2"];
            recovery.Name = "Quartermaster";
            recovery.Shield = recovery.Bubble = recovery.Recharge = recovery.Drain = 0;
            recovery.Capacity = 3; // One tow, up to the weight of a Stone Regiment.
            recovery.Speed = 6.6f;
            recovery.Accel = recovery.Speed * 1.65f;
            recovery.Description = "Load one damaged combat vehicle. It returns to the nearest parked Rivet I, or use Unload to choose a destination.";

            Spec leader = specs["0.heavy3"];
            leader.Guns[0].Damage *= .8f;
            leader.Description = "Hearths and Lockplates within 240 m reload 25% faster. Extra leaders give no further bonus.";

            Spec tender = specs["0.carrier3"];
            tender.Name = "Fleet Tender";
            tender.Factory = Branch.None;
            tender.Power = tender.Staging = 0;
            tender.Support = false;
            tender.Description = "Anchor with no orders to repair one ship at a time within 240 m. Bring damaged ships out of fire for 3 seconds.";

            // A mobile factory must survive the crossing before it can start production.
            var forge = specs["0.breakwater4"];
            forge.HP *= 1.36f;
            forge.Guns[0].Damage *= 1.24f;
            forge.Speed = 4.7f;
            forge.Accel = forge.Speed * 1.65f;
            forge.Sonar = 88;
            forge.Guns[1].Damage *= 1.48f;
            forge.Guns[1].Reload *= .68f;
            specs["0.bastion4"].Shield *= 1.22f;
            specs["0.supergun4"].Guns[0].Reload *= .90f;
            forge.Guns[0].Range = 66;
            forge.Guns[1].Range = 78;
            specs["0.arty1"].Guns[0].Damage *= .91f;
            specs["0.arty2"].Guns[0].Damage *= .90f;
            specs["0.submarine2"].Guns[0].Damage *= 1.08f;

            Spec lift = specs["0.bomber4"];
            lift.Role = Role.Transport;
            lift.Guns = Array.Empty<Gun>();
            lift.Capacity = 10;
            lift.Description = "Heavy airlift with ten cargo slots for a mechanized reserve. Escort it to a clear landing zone or set a ferry route.";
        }
    }

    public partial class World
    {
        // Derived each step. Never used as an iteration order for simulation decisions.
        private readonly HashSet<int> geuCompany = new HashSet<int>();
        private readonly HashSet<int> geuRepairing = new HashSet<int>();
        private readonly List<Unit> geuWorkshops = new List<Unit>();
        private readonly List<Unit> geuReturns = new List<Unit>();
        private readonly List<Vector2> geuRoute = new List<Vector2>();

        private static bool GeuArmor(Unit u) => !u.Def.Building && u.Def.Tier <= 3 &&
            u.Role is Role.Tank or Role.Heavy or Role.AA or Role.Artillery;

        private static bool GeuParked(Unit u) => u.Powered && !u.Paused && u.First == null &&
            u.Launch == null && u.Velocity.sqrMagnitude < .01f;

        private void GeuStep()
        {
            geuCompany.Clear();
            geuRepairing.Clear();
            geuWorkshops.Clear();
            geuReturns.Clear();
            foreach (Unit u in Units)
            {
                if (u.Def.Faction != 0 || !u.Powered || u.Paused || u.Def.Building) continue;
                if (UnitClasses)
                {
                    if (u.Launch != null) continue;
                    // A single group move keeps the workshops with the column. Idle
                    // workshops still provide fixed destinations for explicit tows.
                    if (u.Role == Role.Engineer)
                    {
                        bool shore = u.Def.MadeAt == Branch.Naval;
                        if (!shore && GeuParked(u)) geuWorkshops.Add(u);
                        if (u.First?.Kind is null or ActionKind.Move or ActionKind.Guard or ActionKind.Patrol or ActionKind.Advance)
                            GeuRepair(u, shore);
                        continue;
                    }
                    if (u.Def.Id == "0.mobileshield2" && u.Cargo.Count == 0)
                    {
                        GeuRepair(u, false);
                        continue;
                    }
                }
                switch (u.Def.Id)
                {
                    case "0.airscout3" when UnitClasses:
                        GeuRefuel(u);
                        break;
                    case "0.engineer1" when GeuParked(u):
                        geuWorkshops.Add(u);
                        GeuRepair(u, false);
                        break;
                    case "0.carrier3" when UnitClasses || GeuParked(u):
                        GeuRepair(u, true);
                        break;
                    case "0.mobileshield2" when u.Cargo.Count > 0:
                        if (u.First == null ? Tick % 10 == u.Id % 10 : u.First.Kind == ActionKind.Unload && u.First.Target != 0)
                            geuReturns.Add(u);
                        break;
                    case "0.heavy3":
                        foreach (Unit tank in Nearby(u.Pos, 24))
                        {
                            if (!tank.Ready || tank.Def.Id is not ("0.tank1" or "0.heavy2") ||
                                !Allies(u.Owner, tank.Owner) || !geuCompany.Add(tank.Id)) continue;
                            foreach (Mount mount in tank.Mounts)
                                if (mount.Burst == 0 && mount.Cooldown > 0)
                                    mount.Cooldown = Mathf.Max(0, mount.Cooldown - Dt * .25f);
                        }
                        break;
                }
            }
            foreach (Unit tow in geuReturns) GeuReturn(tow);
        }

        private void GeuRefuel(Unit tanker)
        {
            float reserve = tanker.Def.Fuel * .25f;
            if (tanker.Fuel <= reserve || FlightPhase(tanker) != FlightMode.Cruise) return;
            Unit target = null;
            foreach (Unit plane in Nearby(tanker.Pos, 24))
            {
                if (plane.Layer != Layer.Air || !plane.Ready || plane.Def.Id == "0.airscout3" ||
                    plane.Launch != null || plane.Fuel >= plane.Def.Fuel || !Allies(tanker.Owner, plane.Owner) ||
                    FlightPhase(plane) != FlightMode.Cruise) continue;
                if (target == null || plane.Fuel * target.Def.Fuel < target.Fuel * plane.Def.Fuel) target = plane;
            }
            if (target == null) return;
            float transfer = Mathf.Min(12 * Dt, Mathf.Min(tanker.Fuel - reserve, target.Def.Fuel - target.Fuel));
            target.Fuel += transfer;
            tanker.Fuel -= transfer;
        }

        private void GeuRepair(Unit workshop, bool naval)
        {
            Unit target = null;
            bool tender = naval && workshop.Role == Role.Carrier;
            foreach (Unit candidate in Nearby(workshop.Pos, tender ? 24 : workshop.Def.Reach))
            {
                if (candidate == workshop || !candidate.Ready || candidate.HP >= candidate.MaxHP ||
                    candidate.LastHit + 30 > Tick || geuRepairing.Contains(candidate.Id) ||
                    !Allies(workshop.Owner, candidate.Owner)) continue;
                if (naval ? candidate.Layer != Layer.Naval || candidate.Def.Building : !GeuArmor(candidate))
                    continue;
                if (target == null || candidate.HP * target.MaxHP < target.HP * candidate.MaxHP)
                    target = candidate;
            }
            if (target == null) return;
            float rate = tender ? Mathf.Min(210, target.MaxHP * .05f) : Mathf.Min(52, target.MaxHP * .08f);
            if (UnitClasses && workshop.Role == Role.Engineer && !GeuParked(workshop)) rate *= .5f;
            target.HP = Mathf.Min(target.MaxHP, target.HP + Dt * rate);
            geuRepairing.Add(target.Id);
        }

        private void GeuReturn(Unit tow)
        {
            // Only an automatic unload carries a workshop target. Leave manual orders alone.
            if (tow.First != null)
            {
                Unit stop = Get(tow.First.Target);
                if (stop != null && GeuParked(stop) && Allies(tow.Owner, stop.Owner) &&
                    (stop.Pos - tow.First.Pos).sqrMagnitude < 1) return;
                tow.Orders.RemoveAt(0);
                if (tow.First != null) return;
            }
            // A nearer workshop may be on a different island. Check the actual route end
            // before assigning a tow and stagger retries when no stop is accessible.
            Unit nearest = null;
            float best = float.PositiveInfinity;
            foreach (Unit shop in geuWorkshops)
            {
                float distance = (shop.Pos - tow.Pos).sqrMagnitude;
                if (distance >= best || !Allies(tow.Owner, shop.Owner)) continue;
                if (distance > 16)
                {
                    Map.Path(tow.Pos, shop.Pos, tow.Layer, tow.Def.Radius, geuRoute);
                    if (geuRoute.Count == 0 || (geuRoute[geuRoute.Count - 1] - shop.Pos).sqrMagnitude > 16)
                        continue;
                }
                nearest = shop;
                best = distance;
            }
            // An isolated recovery truck can unload locally and service the vehicle itself.
            if (nearest == null && !UnitClasses) return;
            tow.Orders.Add(new Order
            {
                Kind = ActionKind.Unload, Target = nearest?.Id ?? 0, Pos = nearest?.Pos ?? tow.Pos, Origin = tow.Pos,
                Started = Tick, Stamp = NextOrderStamp()
            });
        }

        internal string GeuStatus(Unit u)
        {
            if (!Doctrines || u == null || !u.Ready) return "";
            if (geuRepairing.Contains(u.Id)) return "Under repair";
            if (geuCompany.Contains(u.Id)) return "Reload +25%";
            if (UnitClasses && u.Def.Faction == 0 && u.Role == Role.Engineer)
                return u.Def.MadeAt == Branch.Naval ? "Ship repair" : GeuParked(u) ? "Receiving tows" : "Field repair";
            return u.Def.Id switch
            {
                "0.engineer1" => GeuParked(u) ? "Workshop 140 m" : "Park to repair",
                "0.airscout3" when UnitClasses => u.Fuel <= u.Def.Fuel * .25f ? "Reserve fuel" : "Refuel 240 m",
                "0.mobilejammer2" when UnitClasses => "Intercept 200 m",
                "0.frigate1" => "One T1 engineer",
                "0.tank2" => "Two light T1 units",
                "0.mobileshield2" when u.Cargo.Count == 0 => UnitClasses ? "Repair & tow" : "Ready to tow",
                "0.mobileshield2" when u.First == null => UnitClasses ? "Finding workshop" : "Park a Rivet I",
                "0.mobileshield2" when u.First.Kind == ActionKind.Unload && u.First.Target != 0 => "To workshop",
                "0.heavy3" => "Leader 240 m",
                "0.carrier3" => UnitClasses || GeuParked(u) ? "Repairs 240 m" : "Stop to repair",
                "0.bomber4" => "Airlift 10 slots",
                _ => ""
            };
        }
    }
}
