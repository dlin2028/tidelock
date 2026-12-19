using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public static partial class Catalog
    {
        static void FieldProfiles(Dictionary<string, Spec> specs)
        {
            foreach (var d in specs.Values)
            {
                if (d.Debris || d.Building) continue;
                if (d.Guns.Length > 0 && World.PrecisionBattery(d))
                {
                    d.Guns[0].Range *= 1.12f;
                    d.Description += " Optical contact unlocks the outer 12% of base range.";
                }
            }

            specs["0.airscout3"].Sonar = 68;
            specs["0.airscout3"].Fuel *= 1.4f;
            specs["0.heavy3"].Radar = 82;

            specs["1.scout1"].Sonar = 34;
            specs["1.airscout3"].Veil = 19;
            specs["1.tank1"].Turn *= 1.35f;
            Interceptor(specs["1.heavy2"], ShotKind.AntiMissile, 15);
            specs["1.destroyer2"].Sonar = 62;
            specs["1.missile4"].ClassName = "Colony screen";
            specs["1.missile4"].Description = "Covers a group of forward nests with radar concealment and decoys. Keep it powered.";
            specs["1.missile4"].Veil = 48;
            specs["1.missile4"].Jamming = 82;

            specs["2.silo4"].ClassName = "Optical observatory";
            specs["2.silo4"].Description = "Identifies contacts within 1100 m for precision batteries and detects stealth at closer range.";
            specs["2.silo4"].Vision = 110;
            specs["2.silo4"].Omni = 70;
            specs["2.fighter2"].Veil = 16;

            specs["3.scout1"].Vision = 65;
            specs["3.heavy2"].HP *= 1.3f;
            Interceptor(specs["3.heavy3"], ShotKind.AntiMissile, 17);
            Interceptor(specs["3.battleship3"], ShotKind.AntiTorpedo, 24);
            Interceptor(specs["3.gunship4"], ShotKind.AntiMissile, 22);
            var pod = specs["3.arty1"].Guns[0];
            pod.Damage = 32;
            pod.Debuff = Debuff.Corrode;
            var coil = specs["3.behemoth4"].Guns[0];
            coil.Splash = 0;
            coil.Speed = 65;
            coil.Debuff = Debuff.Slow;
            foreach (var d in specs.Values)
                if (!d.Building && d.Factory != Branch.None)
                    d.Description += " Production is limited to hulls that fit the deck, up to T2.";
        }

        static Gun PulsePair(Gun gun)
        {
            gun.Kind = ShotKind.Beam;
            gun.Damage *= .5f;
            gun.Salvo *= 2;
            gun.SalvoDelay = .15f;
            return gun;
        }

        static float BurstRadius(float radius) => Math.Max(1.25f, radius * 1.12f);

        static void Interceptor(Spec unit, ShotKind kind, float range)
        {
            Array.Resize(ref unit.Guns, unit.Guns.Length + 1);
            unit.Guns[^1] = new Gun { Kind = kind, Hits = Targets.None, Range = range, Speed = 98, Reload = 2.2f, Turn = 240 };
        }
    }

    public partial class Unit
    {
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

        const float RepairGap = 2;
        readonly float largestRepairRadius;

        static float RepairReach(Unit worker, Unit patient) =>
            MotionClearance(MotionReadBody(worker), MotionReadBody(patient), MotionXY(patient.Pos - worker.Pos)) + RepairGap;

        bool NavalRepair(Unit worker) => worker.Def.Faction == 0
            ? worker.Role == Role.Carrier || worker.Role == Role.Engineer && Map.Height(worker.Pos) < 0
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

                bool parked = Settled(u) && (u.First == null || u.First.Kind == ActionKind.Guard && u.Power <= .03f);
                bool available = u.First?.Kind is null or ActionKind.Move or ActionKind.Formation or ActionKind.Guard or
                        ActionKind.Patrol or ActionKind.Advance or ActionKind.Attack or ActionKind.Ground or ActionKind.Coordinate;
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
            float search = MotionRadius(worker) + largestRepairRadius + RepairGap;
            Unit patient = null;
            foreach (var u in Nearby(worker.Pos, search))
            {
                if (u == worker || !u.Ready || u.Launch != null || u.HP >= u.MaxHP ||
                    geuRepairing.Contains(u.Id) || !RepairCompatible(worker, u)) continue;
                float reach = RepairReach(worker, u);
                if ((worker.Pos - u.Pos).sqrMagnitude > reach * reach) continue;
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
            if (u.Def.Id is "0.mobileshield2" or "0.carrier3") return "Guard to stay alongside";
            if (PrecisionBattery(u.Def)) return "Optical range · +12%";
            return "";
        }
    }
}
