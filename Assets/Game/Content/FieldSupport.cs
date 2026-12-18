using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public static partial class Catalog
    {
        // Apply after class tuning so the historical catalogs remain replayable.
        static void FieldProfiles(Dictionary<string, Spec> specs)
        {
            Spec Job(string id, string title, string notes)
            {
                var d = specs[id];
                d.ClassName = title;
                d.Description = notes;
                return d;
            }

            foreach (var d in specs.Values)
            {
                if (d.Debris || d.Building) continue;
                FieldNotes(d);
                if (d.Faction == 0 && d.Role == Role.Engineer)
                    d.Description = d.MadeAt == Branch.Naval
                        ? "Builds coastal bases. Repairs nearby ships while moving or under fire."
                        : "Builds on land. Repairs nearby armor while moving or under fire.";
                if (d.Faction == 1 && d.Role == Role.Engineer)
                    d.Description = d.Description.Replace(" A surfaced Cutwater speeds coastal Brood Cell construction.", "");
                if (d.Guns.Length > 0 && World.PrecisionBattery(d))
                {
                    d.Guns[0].Range *= 1.12f;
                    d.Description += " Optical contact unlocks the outer 12% of base range.";
                }
                foreach (var g in d.Guns)
                {
                    if (g.Kind == ShotKind.Disruptor) PulsePair(g);
                    if (g.Debuff is not (Debuff.Expose or Debuff.Suppress)) continue;
                    // A hit affects the actual impact area. No modifier to later shots.
                    if (d.Faction == 3) g.Debuff = Debuff.Corrode;
                    else
                    {
                        g.Debuff = Debuff.None;
                        g.Splash = Math.Max(1.25f, g.Splash * 1.12f);
                    }
                }
            }

            Job("0.mobileshield2", "Field repair truck",
                "Repairs one nearby armored vehicle at a time, even on the move and under fire. Guard it to stay alongside.").Capacity = 0;
            Job("0.carrier3", "Fleet workshop", "Repairs a nearby ship while underway or under fire. Guard it to stay alongside.");
            Job("0.airscout3", "Maritime patrol aircraft",
                "Long-endurance patrols find submerged contacts for torpedo aircraft and coastal escorts.").Sonar = 68;
            specs["0.airscout3"].Fuel *= 1.4f;
            Job("0.heavy3", "Armored radar picket",
                "Tracks approaching columns for mortar crews. Its main battery covers the forward screen.").Radar = 82;
            specs["0.tank1"].Description = "Alternates two autocannons on the move. Screen mortar half-tracks and radar vehicles.";
            specs["0.breakwater4"].Description = "Crosses underwater. Stop on dry land to assemble light reinforcements.";
            specs["0.bastion4"].Description = "Stop to assemble light reinforcements under the shield. Siege guns cover the approach.";

            Job("1.scout1", "Picket rover", "Screens the approaches to a Brood Cell and detects submerged raiders.").Sonar = 34;
            Job("1.airscout3", "Stealth pathfinder", "Scouts landing sites and conceals the pack under its flight path from radar.").Veil = 19;
            Job("1.tank1", "Pack runner", "Fast-turning escort. Flank heavy targets while Ghost Rams screen the approach.").Turn *= 1.35f;
            Job("1.heavy2", "Armored escort", "A short-range interceptor covers the pack against incoming missiles. Two mounts engage independently.");
            Interceptor(specs["1.heavy2"], ShotKind.AntiMissile, 15);
            Job("1.destroyer2", "Coastal picket", "Dives to scout a crossing. Wide sonar coverage protects coastal builders.").Sonar = 62;
            specs["1.cell"].Description = "A forward workshop for Latches and Needlebacks. Assign engineers to assist production.";
            Job("1.missile4", "Colony screen", "Covers a group of forward nests with radar concealment and decoys. Keep it powered.").Veil = 48;
            specs["1.missile4"].Jamming = 82;
            specs["1.walker4"].Cloak = false;
            specs["1.walker4"].Description = "Stealth ambusher. Dives to evade visual contact and screens nearby allies from radar.";

            Job("2.silo4", "Optical observatory", "Identifies contacts within 1100 m for precision batteries and detects stealth at closer range.").Vision = 110;
            specs["2.silo4"].Omni = 70;
            specs["2.tank2"].ClassName = "Twin pulse raider";
            specs["2.battlecruiser3"].ClassName = "Pulse battlecruiser";
            specs["2.gunship2"].ClassName = "Landing escort";
            specs["2.fighter2"].Veil = 16;
            specs["2.scout1"].Description = "Skims over water to identify targets for precision batteries.";
            specs["2.mobileradar2"].Description = "Radar tracks contacts at 910 m. Close visual identification extends precision engagement range.";
            specs["2.heavy2"].Description = "A long pulse slows fleeing targets. Optical identification extends its reach beyond 490 m.";
            specs["2.ark4"].Description = "Stop on open water to build light ships. A sweeping laser and three air defense cells guard the yard.";

            Job("3.scout1", "Horizon sentry", "Wide visual coverage while moving. Scout wreck sites for the brood.").Vision = 65;
            Job("3.tank1", "Pack biter", "Fires paired shots. Withdraw alongside a nurse to mend damaged armor.");
            Job("3.tank2", "Carrion diver", "Stop beside a wreck to strip it. Park alongside a nurse or reef to deliver the remains.");
            Job("3.fighter2", "Carrion moth", "Hover beside wrecks to collect remains. Fly back and stop beside a nurse or reef to unload.");
            Job("3.mobileshield2", "Herd nurse", "Uses delivered remains to mend nearby ground kin, even while moving or under fire.");
            Job("3.mobilejammer2", "Carrion grazer", "Stop by a wreck to feed directly, then mend adjacent ground kin from the stored remains.");
            Job("3.destroyer2", "Mobile reef", "Stop beside wrecks to feed. Uses local stores to mend nearby ships while underway or under fire.");
            Job("3.heavy2", "Herd bulwark", "Thick frontal mass leads the herd. Independent mounts scatter corrosive volleys.").HP *= 1.3f;
            Job("3.heavy3", "Spine bastion", "Linked acid volleys and a dorsal air screen defend the herd. Intercepts approaching missiles.");
            Interceptor(specs["3.heavy3"], ShotKind.AntiMissile, 17);
            Job("3.battleship3", "Reef guardian", "Intercepts torpedoes aimed at the shoal. Slowing volleys hold prey within reach of acid jets.");
            Interceptor(specs["3.battleship3"], ShotKind.AntiTorpedo, 24);
            Job("3.gunship4", "Canopy guardian", "A broad corrosive volley covers ground kin. Intercepts missiles above the herd.");
            Interceptor(specs["3.gunship4"], ShotKind.AntiMissile, 22);
            var pod = Job("3.arty1", "Acid sower", "Burst pods coat targets at impact. Clean ground is safe to cross immediately.").Guns[0];
            pod.Damage = 32;
            pod.Debuff = Debuff.Corrode;
            var coil = Job("3.behemoth4", "Furnace crawler", "A barbed volley slows prey for the following four-port barrage.").Guns[0];
            coil.Kind = ShotKind.Bolt;
            coil.Speed = 65;
            coil.Debuff = Debuff.Slow;
            specs["3.walker4"].Description = "Dives to hunt ships. Rests to regrow its shell away from fire. Ruptures violently on death.";
            specs["3.airscout1"].Description = "Tight-turning lookout with wide visual coverage.";
            specs["3.transport1"].Description = "Ferries two light passengers across cliffs and open water.";
            foreach (var d in specs.Values)
                if (!d.Building && d.Factory != Branch.None)
                    d.Description += " Production is limited to hulls that fit the deck, up to T2.";
        }

        internal static void PulsePair(Gun gun)
        {
            // Split the existing shot budget into visible, separately absorbed hits.
            gun.Kind = ShotKind.Beam;
            gun.Damage *= .5f;
            gun.Salvo *= 2;
            gun.SalvoDelay = .15f;
        }

        static void FieldNotes(Spec d)
        {
            d.Description = d.Id switch
            {
                "0.commander" => "Builds, dives and covers a landing with short area bursts.",
                "0.tank2" => "Ferries two light T1 units along the seabed. Covers disembarkation with short bursts.",
                "0.gunship2" => "Loiters over the column. A swiveling chin gun fires short bursts at surface groups.",
                "0.battlecruiser3" => "Rapid bow fire covers the pursuit. Separate mounts defend against submarines and aircraft.",
                "1.commander" => "Amphibious builder and radar picket. Paired rockets cover the landing. Can dive.",
                "1.arty2" => "Stops to ripple four rockets across an area. Keep allies clear.",
                "1.fighter3" => "Conceals allies from radar. A dorsal emitter covers the sky and linked torpedoes hunt submerged contacts.",
                "1.bomber1" => "Drops a wide blast charge. Keep allies clear.",
                "1.frigate1" => "Fast surface picket. Two burst tubes cover the waterline. A rear pod covers aircraft.",
                "1.battleship3" => "Amphibious blockade platform. Ripple rockets cover the beach while heavy torpedoes control the channel.",
                "2.tank2" => "Independent mounts engage separate targets. Paired pulses cover the close approach.",
                "2.gunship2" => "Paired downward pulses cover a landing while a dorsal interceptor screens incoming missiles.",
                "2.cruiser2" => "Independent air, missile and torpedo defenses. A paired pulse covers the stern.",
                "2.battlecruiser3" => "Paired area pulses sweep the surface. Torpedoes and a separate laser cover sea and air.",
                "2.commander" => "Builds on shore and underwater. Its pulses strike tightly grouped targets.",
                "2.arty1" => "Identifies targets at 680 m for precision batteries. Fires tracking darts at surface groups.",
                "2.arty2" => "Three high arcs land in sequence. Can fire on radar contacts or ground orders while moving.",
                "2.fighter2" => "Masks nearby allies on radar, projects decoys and intercepts incoming missiles.",
                "2.bomber1" => "One light strike scatters fragments across a cluster of ground targets.",
                "2.bomber3" => "A concentrated strike against industry. The blast can hit allies.",
                "2.frigate1" => "Surface pulses cover a tight group. Twin launch rails alternate against aircraft.",
                "2.battleship3" => "A floating shield covers the fleet. Paired pulses and three independent mounts guard the perimeter.",
                "3.commander" => "Amphibious builder. Corrosive spines soften a target. Stop away from fire to regrow armor.",
                "3.arty2" => "Launches staggered corrosive pods on the move. The clouds spare friendly units.",
                "3.aa2" => "Opens four cones together to coat tight flights in corrosive pollen.",
                "3.fighter3" => "A corrosive discharge covers close targets. Paired homing spines pursue fleeing aircraft.",
                "3.bomber1" => "Scatters a trail of three corrosive pods that spare friendly troops.",
                "3.torpedobomber2" => "Tracks submerged prey with sonar and drops two linked corrosive swimmers.",
                "3.frigate1" => "Fires bursts of three corrosive spines. Paired air hooks protect the shoal.",
                _ => d.Description
            };
        }

        static void Interceptor(Spec unit, ShotKind kind, float range)
        {
            Array.Resize(ref unit.Guns, unit.Guns.Length + 1);
            unit.Guns[^1] = new Gun { Kind = kind, Hits = Targets.None, Range = range, Speed = 98, Reload = 2.2f, Turn = 240 };
        }
    }

    public partial class Unit
    {
        // Render hint only. Service decisions are recomputed from positions and supplies.
        internal int ServiceTarget;
        internal int ShieldBreakTick = -1;
    }

    public partial class World
    {
        static bool Settled(Unit u) => u.Ready && u.Launch == null && u.Velocity.sqrMagnitude < .01f &&
            (u.Pos - u.Prev).sqrMagnitude < .0001f;

        static bool Alongside(Unit a, Unit b)
        {
            float reach = a.Def.Radius + b.Def.Radius + 2;
            return (a.Pos - b.Pos).sqrMagnitude <= reach * reach;
        }

        static bool RepairProvider(Unit u) => (u.Def.Faction == 0 && u.Role == Role.Engineer) ||
            u.Def.Id is "0.mobileshield2" or "0.carrier3" or "3.mobilejammer2" or "3.destroyer2" or "3.mobileshield2";

        // Measure from the same surfaces as collision avoidance. A ship's stern
        // can be much farther from its centre than its sides.
        const float RepairGap = 2;
        readonly float largestRepairRadius;

        static float RepairReach(Unit worker, Unit patient) =>
            MotionClearance(MotionReadBody(worker), MotionReadBody(patient), MotionXY(patient.Pos - worker.Pos)) + RepairGap;

        static bool NavalRepair(Unit worker) => worker.Def.Faction == 0
            ? worker.Def.MadeAt == Branch.Naval || worker.Role == Role.Carrier
            : worker.Role == Role.Destroyer;

        bool RepairCompatible(Unit worker, Unit patient)
        {
            if (patient.Def.Building || patient.Owner < 0) return false;
            bool naval = NavalRepair(worker);
            if (naval != (patient.Layer is Layer.Naval or Layer.Sub || patient.Layer == Layer.Amphibious && patient.Y < -.65f))
                return false;
            return worker.Def.Faction == 3
                ? patient.Owner == worker.Owner && patient.Def.Faction == 3 && patient.Layer != Layer.Air
                : Allies(worker.Owner, patient.Owner) && (naval || GeuArmor(patient));
        }

        void ServiceStep()
        {
            geuRepairing.Clear();
            foreach (var u in Units)
            {
                u.ServiceTarget = 0;
                if (u.Owner < 0 || !u.Powered || u.Paused || u.Launch != null || u.Def.Building ||
                    u.Def.Faction is not (0 or 3)) continue;
                bool courier = u.Def.Id is "3.tank2" or "3.fighter2";
                if (!courier && !RepairProvider(u)) continue;

                // Salvage transfer and collection still require a stop. Keep the same
                // restriction for repairs in recordings through v43.
                bool parked = Settled(u) && (u.First == null || u.First.Kind == ActionKind.Guard && u.Power <= .03f);
                // Engineers doing construction, manual repairs or salvage use their work tools.
                bool available = mobileRepairs
                    ? u.First?.Kind is null or ActionKind.Move or ActionKind.Formation or ActionKind.Guard or
                        ActionKind.Patrol or ActionKind.Advance or ActionKind.Attack or ActionKind.Ground or ActionKind.Coordinate
                    : parked;
                if (!courier && available && (u.Def.Faction == 0 || u.Biomass > 0)) ServiceNeighbor(u);
                if (!parked || u.Def.Faction != 3 || u.ServiceTarget != 0) continue;
                if (courier && u.Biomass > 0) Deliver(u);
                if (u.ServiceTarget == 0 && u.Def.Id != "3.mobileshield2")
                    XebyllCollect(u, courier ? CarryLimit : ReserveLimit, u.Def.Radius + 7);
            }
        }

        void Deliver(Unit carrier)
        {
            foreach (var store in Nearby(carrier.Pos, carrier.Def.Radius + 9))
            {
                if (!XebyllStore(store, carrier.Owner) || !Settled(store) || !Alongside(carrier, store)) continue;
                float amount = Mathf.Min(20 * Dt, Mathf.Min(carrier.Biomass, ReserveLimit - store.Biomass));
                if (amount <= 0) continue;
                carrier.Biomass -= amount;
                store.Biomass += amount;
                carrier.ServiceTarget = store.Id;
                return;
            }
        }

        void ServiceNeighbor(Unit worker)
        {
            float search = mobileRepairs ? MotionRadius(worker) + largestRepairRadius + RepairGap : worker.Def.Radius + 12;
            Unit patient = null;
            foreach (var u in Nearby(worker.Pos, search))
            {
                if (u == worker || !u.Ready || u.Launch != null || u.HP >= u.MaxHP ||
                    geuRepairing.Contains(u.Id) || !RepairCompatible(worker, u)) continue;
                if (mobileRepairs)
                {
                    float reach = RepairReach(worker, u);
                    if ((worker.Pos - u.Pos).sqrMagnitude > reach * reach) continue;
                }
                else if (Tick - u.LastHit < 30 || !Settled(u) || !Alongside(worker, u)) continue;
                if (patient == null || u.HP * patient.MaxHP < patient.HP * u.MaxHP) patient = u;
            }
            if (patient == null) return;
            float rate = NavalRepair(worker) ? 155 : worker.Role == Role.Engineer ? 35 : 68;
            float heal = Mathf.Min(patient.MaxHP - patient.HP, rate * Dt);
            if (worker.Def.Faction == 3)
            {
                heal = Mathf.Min(heal, worker.Biomass * 8);
                worker.Biomass -= heal / 8;
            }
            patient.HP += heal;
            worker.ServiceTarget = patient.Id;
            geuRepairing.Add(patient.Id);
        }

        internal string ServiceStatus(Unit u)
        {
            if (u.ServiceTarget != 0) return Get(u.ServiceTarget)?.Role == Role.Wreck ? "Feeding" : "Servicing";
            if (u.Def.Id is "3.tank2" or "3.fighter2" or "3.mobilejammer2" or "3.destroyer2" or "3.mobileshield2")
                return $"Local salvage · {u.Biomass:0.0}";
            if (u.Def.Id is "0.mobileshield2" or "0.carrier3") return mobileRepairs ? "Guard to stay alongside" : "Stop alongside for repairs";
            if (PrecisionBattery(u.Def)) return "Optical range · +12%";
            return "";
        }
    }
}
