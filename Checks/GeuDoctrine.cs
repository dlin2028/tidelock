using System;
using UnityEngine;

namespace Tide
{
    public static class GeuDoctrine
    {
        public static void Run()
        {
            Classes();
            Batteries();
            Column();
            Refuel();
            Workshop();
            Shore();
            Crossing();
            Recovery();
            Company();
            Tender();
            HeavyLift();
            Legacy();
        }

        private static World Fixture(int version = 25)
        {
            const int side = 31;
            var map = new CustomMap
            {
                Size = 300, Resolution = side, Heights = new float[side * side],
                Starts = new[] { new Vector2(35, 245), new Vector2(245, 245) },
                Deposits = Array.Empty<Deposit>(), Rocks = Array.Empty<Vector2>(),
                Trees = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>()
            };
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                    map.Heights[y * side + x] = x >= 10 && x <= 17 ? -8 : x == 9 || x == 18 ? -3 : 2;
            var world = new World(new Setup
            {
                Army = 0, Mode = Rule.Sandbox, Map = MapKind.Custom, Custom = JsonUtility.ToJson(map), Fog = false,
                Seats = new[] { new Seat { Name = "Expedition", Faction = 0, Team = 0 },
                    new Seat { Name = "Opponent", Faction = 1, Team = 1, Spawn = 1 } }
            }, version);
            foreach (Unit unit in world.Units) world.Remove(unit);
            return world;
        }

        private static Unit Add(World w, string key, float x, float y = 48) =>
            w.Add(w.Specs["0." + key], 0, new Vector2(x, y));

        private static void Send(World w, Unit actor, ActionKind kind, Unit target = null,
            float x = 0, bool append = false) => w.Issue(new Command
        {
            Player = 0, Ids = new[] { actor.Id }, Kind = kind, Pos = new Vector2(x, 48),
            Target = target?.Id ?? 0, Append = append
        });

        private static void Step(World w, int ticks)
        {
            for (int i = 0; i < ticks; i++) w.Step(null);
        }

        private static void Workshop()
        {
            using var w = Fixture(24);
            var shop = Add(w, "engineer1", 45);
            var tank = Add(w, "tank1", 49);
            float start = tank.HP *= .5f;
            Step(w, 5);
            float repaired = tank.HP;
            Send(w, shop, ActionKind.Move, x: 21);
            Step(w, 10);
            Test.Check("08.23 10.23", repaired > start && tank.HP == repaired,
                $"Rivet I workshop, parked {start} to {repaired}, packing up {tank.HP}");
        }

        private static void Classes()
        {
            using var w = Fixture();
            using var legacy = Fixture(24);
            int count = 0;
            bool intact = true;
            float Sustained(Spec unit)
            {
                float total = 0;
                foreach (Gun gun in unit.Guns)
                {
                    if (gun.Hits == Targets.None || gun.Kind == ShotKind.Nuke) continue;
                    float ticks = Mathf.Ceil((gun.Reload - .001f) / World.Dt) +
                        (gun.Salvo - 1) * Mathf.Ceil((gun.SalvoDelay - .001f) / World.Dt);
                    total += gun.Damage * gun.Salvo / (ticks * World.Dt);
                }
                return total;
            }
            foreach (Spec unit in w.Specs.Values)
            {
                if (unit.Faction != 0 || unit.Building || unit.Debris) continue;
                Spec old = legacy.Specs[unit.Id];
                count++;
                // Wingrail traded part of its air-to-air armament for the squadron jammer.
                float minimum = unit.Id == "0.fighter2" ? .61f : .89f;
                intact &= Sustained(unit) <= Sustained(old) * 1.001f && Sustained(unit) >= Sustained(old) * minimum;
                intact &= !string.IsNullOrEmpty(unit.ClassName) && string.IsNullOrEmpty(old.ClassName) &&
                    unit.Mass == old.Mass && unit.Energy == old.Energy && unit.Work == old.Work &&
                    unit.Capacity == old.Capacity && unit.Factory == old.Factory && unit.Slots == old.Slots;
            }
            Gun hearth = w.Specs["0.tank1"].Guns[0], plow = w.Specs["0.heavy2"].Guns[0];
            Gun[] siege = w.Specs["0.battleship3"].Guns;
            Fleet.CheckGeuModels(w);
            Test.Check("08.23 10.05", count == 49 && intact && hearth.Barrels == 2 && !hearth.Linked &&
                plow.Barrels == 2 && plow.Linked && siege.Length == 4 && siege[0].Linked &&
                !siege[3].Linked && siege[3].Salvo == 3 && legacy.Specs["0.tank1"].Guns[0].Damage == 28 &&
                w.Specs["0.fighter2"].Jamming > 0 && w.Specs["0.mobilejammer2"].Guns[0].Kind == ShotKind.AntiMissile,
                $"GEU has {count} mobile classes, retained prices, cargo and damage budgets {intact}, offshore mounts {siege.Length}");
        }

        private static void Batteries()
        {
            using var w = Fixture();
            Unit plow = Add(w, "heavy2", 35);
            Unit target = w.Add(w.Specs["0.heavy3"], 1, new Vector2(35, 79));
            target.Stance = 2;
            Step(w, 1);
            int linked = 0;
            float total = 0;
            foreach (Shot shot in w.Shots)
                if (shot.Source == plow.Id)
                {
                    linked |= 1 << shot.Barrel;
                    total += shot.Damage;
                }
            Test.Check("10.05", linked == 3 && Mathf.Abs(total - plow.Def.Guns[0].Damage) < .01f,
                $"Lockplate fired both barrels on the first step for {total:F2} combined damage");

            using var range = Fixture();
            Unit train = Add(range, "arty2", 44);
            Unit yard = range.Add(range.Specs["0.land1"], 1, new Vector2(44, 108));
            int fired = 0;
            for (int i = 0; i < 35; ++i)
            {
                range.Step(null);
                foreach (Shot shot in range.Shots)
                    if (shot.Source == train.Id && shot.Gun.Kind == ShotKind.Rocket)
                        fired |= 1 << shot.Barrel;
            }
            Step(range, 22);
            Test.Check("10.12 12.01", fired == 63 && train.Mounts[0].Sequence >= 6 && yard.HP < yard.MaxHP,
                $"Rocket train fired from six rails {fired == 63}, yard lost {yard.MaxHP - yard.HP:F1} hull");
        }

        private static void Column()
        {
            using var w = Fixture();
            Unit rig = Add(w, "airengineer2", 28);
            Unit tank = Add(w, "heavy2", 33);
            float start = tank.HP *= .45f;
            Send(w, rig, ActionKind.Move, x: 71);
            Step(w, 10);
            bool mobile = rig.Velocity.sqrMagnitude > 0 && tank.HP > start;
            tank.LastHit = w.Tick;
            float held = tank.HP;
            Step(w, 10);
            Test.Check("08.23 10.23", mobile && tank.HP == held && rig.First?.Kind == ActionKind.Move,
                $"Rolling repair {start} to {held}. Taking fire stopped repairs at {tank.HP} without replacing the move order");

            using var island = Fixture();
            var truck = Add(island, "mobileshield2", 50);
            var disabled = Add(island, "heavy3", 53);
            float damaged = disabled.HP *= .3f;
            Send(island, truck, ActionKind.Load, disabled);
            Step(island, 2);
            bool loaded = disabled.Carrier == truck.Id;
            Step(island, 34);
            Test.Check("08.23 21.11", loaded && disabled.Ready && disabled.HP > damaged && truck.Cargo.Count == 0,
                $"Isolated recovery loaded {loaded}, unloaded {disabled.Ready}, hull {damaged} to {disabled.HP}");
        }

        private static void Refuel()
        {
            using var w = Fixture();
            var tanker = Add(w, "airscout3", 40);
            var near = Add(w, "airscout1", 45);
            var far = Add(w, "airscout1", 205);
            float start = near.Fuel = far.Fuel = 55;
            float supply = tanker.Fuel;
            foreach (var aircraft in new[] { tanker, near, far })
                Send(w, aircraft, ActionKind.Move, x: aircraft.Pos.x + 55);
            Step(w, 7);
            Test.Check("08.23 14.15", near.Fuel > start && far.Fuel <= start && supply - tanker.Fuel >= near.Fuel - start,
                $"Tanker reserve {supply} to {tanker.Fuel}, in range {near.Fuel}, distant {far.Fuel}");
        }

        private static void Shore()
        {
            using var w = Fixture();
            var escort = Add(w, "frigate1", 91);
            var rivet = Add(w, "engineer1", 82);
            bool types = w.CanCarry(escort, Add(w, "navalengineer1", 103, 88))
                && !w.CanCarry(escort, Add(w, "tank1", 70, 88))
                && !w.CanCarry(escort, Add(w, "engineer2", 65, 88));
            Send(w, escort, ActionKind.Load, rivet);
            Step(w, 3);
            bool aboard = rivet.Carrier == escort.Id;
            Send(w, escort, ActionKind.Unload, x: 189);
            Step(w, 300);
            Test.Check("08.23 14.19", types && aboard && rivet.Ready && rivet.Pos.x > 185 &&
                w.Map.Pass(rivet.Pos, rivet.Layer, rivet.Def.Radius) && w.Map.Pass(escort.Pos, escort.Layer, escort.Def.Radius),
                $"Crossing Guard filter {types}, embarked {aboard}, shore {rivet.Pos}, escort {escort.Pos}");

            var shuttle = Add(w, "frigate1", 91, 99);
            var first = Add(w, "engineer1", 82, 99);
            w.Issue(new Command { Player = 0, Ids = new[] { shuttle.Id }, Kind = ActionKind.Ferry, Pos = new Vector2(189, 99) });
            Step(w, 210);
            var second = Add(w, "engineer1", 82, 99);
            Step(w, 470);
            Test.Check("14.18", first.Ready && second.Ready && first.Pos.x > 185 && second.Pos.x > 185,
                $"Crossing Guard returned for a second engineer. First {first.Pos}, second {second.Pos}, ship {shuttle.Pos}");
        }

        private static void Crossing()
        {
            using var w = Fixture();
            var ferry = Add(w, "tank2", 58);
            var hearth = Add(w, "tank1", 55);
            var rivet = Add(w, "engineer1", 61);
            var lockplate = Add(w, "heavy2", 58, 54);
            bool types = !w.CanCarry(ferry, lockplate);
            Send(w, ferry, ActionKind.Ferry, x: 215);
            Step(w, 180);
            bool crossed = ferry.Cargo.Count == 2 && hearth.Carrier == ferry.Id && rivet.Carrier == ferry.Id;
            Step(w, 560);
            Test.Check("08.23 12.14 14.18", types && crossed && hearth.Ready && rivet.Ready &&
                hearth.Pos.x > 200 && rivet.Pos.x > 200 && ferry.Pos.x < 70 && lockplate.Pos.x < 70,
                $"Marshline filter {types}, embarked {crossed}, Hearth {hearth.Pos}, Rivet {rivet.Pos}, ferry {ferry.Pos}");
        }

        private static void Recovery()
        {
            using var w = Fixture();
            var shop = Add(w, "engineer1", 23);
            var tow = Add(w, "mobileshield2", 53);
            var heavy = Add(w, "heavy2", 66);
            bool rejectsHealthy = !w.CanCarry(tow, heavy);
            float start = heavy.HP *= .5f;
            Send(w, heavy, ActionKind.Guard, Add(w, "scout1", 70));
            Send(w, tow, ActionKind.Load, heavy);
            Step(w, 35);
            bool aboard = heavy.Carrier == tow.Id;
            Step(w, 90);
            Test.Check("08.23 21.11", tow.Def.Shield == 0 && rejectsHealthy && aboard && heavy.Ready && heavy.First == null &&
                Vector2.Distance(heavy.Pos, shop.Pos) <= shop.Def.Reach && heavy.HP > start,
                $"Quartermaster healthy restriction {rejectsHealthy}, tow {aboard}, returned {heavy.Pos}, hull {start} to {heavy.HP}");
        }

        private static void Company()
        {
            using var w = Fixture();
            var hearth = Add(w, "tank1", 28);
            var lockplate = Add(w, "heavy2", 37);
            var outside = Add(w, "tank1", 77);
            Add(w, "heavy3", 32, 53);
            Add(w, "heavy3", 32, 43);
            hearth.Mounts[0].Cooldown = lockplate.Mounts[0].Cooldown = outside.Mounts[0].Cooldown = 2;
            Step(w, 8);
            Test.Check("08.23", Mathf.Abs(hearth.Mounts[0].Cooldown - 1) < .001f &&
                Mathf.Abs(lockplate.Mounts[0].Cooldown - 1) < .001f && Mathf.Abs(outside.Mounts[0].Cooldown - 1.2f) < .001f,
                $"Two leaders, Hearth {hearth.Mounts[0].Cooldown}, Lockplate {lockplate.Mounts[0].Cooldown}, distant {outside.Mounts[0].Cooldown}");
        }

        private static void Tender()
        {
            using var w = Fixture();
            var tender = Add(w, "carrier3", 130);
            var ship = Add(w, "frigate1", 116);
            float start = ship.HP *= .5f;
            Step(w, 10);
            Test.Check("08.23", tender.Def.Factory == Branch.None && tender.Def.Staging == 0 && ship.HP > start,
                $"Fleet Tender factory {tender.Def.Factory}, berths {tender.Def.Staging}, ship {start} to {ship.HP}");
        }

        private static void HeavyLift()
        {
            using var w = Fixture();
            var lift = Add(w, "bomber4", 45);
            var armor = Add(w, "heavy3", 50);
            Send(w, lift, ActionKind.Load, armor);
            Send(w, lift, ActionKind.Unload, x: 215, append: true);
            Step(w, 360);
            Test.Check("08.23 14.15 14.16", lift.Role == Role.Transport && lift.Def.Guns.Length == 0 &&
                lift.Def.Capacity == 10 && armor.Ready && armor.Pos.x > 200,
                $"Kingspan {lift.Role}, slots {lift.Def.Capacity}, company leader landed {armor.Pos}");
        }

        private static void Legacy()
        {
            using var w = Fixture(23);
            Test.Check("08.23", w.Specs["0.bomber4"].Role == Role.Bomber && w.Specs["0.mobileshield2"].Shield > 0 &&
                w.Specs["0.frigate1"].Capacity == 0 && w.Specs["0.tank2"].Capacity == 0 &&
                w.Specs["0.carrier3"].Factory == Branch.Air, "Version 23 keeps the original GEU roster");
        }
    }

    public sealed partial class Fleet
    {
        internal static void CheckGeuModels(World w)
        {
            var fleet = new Fleet(w);
            try
            {
                int models = 0, mounts = 0, augers = 0;
                string mismatches = "";
                foreach (Spec spec in w.Specs.Values)
                {
                    if (spec.Faction != 0 || spec.Building || spec.Debris) continue;
                    Design design = fleet.GetDesign(spec, 0);
                    if (design.Body.Mesh.vertexCount > 0 && design.SelectionBounds.size.sqrMagnitude > 0 &&
                        design.Parts.Count > 0) models++;
                    int screws = design.Parts.FindAll(p => p.Motion == Motion.Auger).Count;
                    augers += screws;
                    bool shoreCrew = spec.Role == Role.Engineer && spec.MadeAt == Branch.Naval;
                    if (screws != (shoreCrew ? 2 : 0)) mismatches += $" {spec.Id} augers={screws}";
                    if (spec.Id == "0.tank2" && (design.Contact.Kind != Plume.Tread ||
                        !design.Parts.Exists(p => p.Motion == Motion.Drive))) mismatches += " Marshline tracks";
                    if (spec.Id is "0.scout1" or "0.tank1")
                    {
                        int axles = spec.Id == "0.scout1" ? 2 : 4;
                        var wheels = design.Parts.FindAll(p => p.Motion == Motion.Wheel);
                        if (design.Contact.Kind != Plume.Tire || wheels.Count != axles * 2 ||
                            !wheels.TrueForAll(p => Mathf.Abs(Mathf.Abs(p.Pivot.x) - design.Contact.Axle) < .001f &&
                                wheels.Exists(q => q.Pivot.z == p.Pivot.z && q.Pivot.x == -p.Pivot.x)))
                            mismatches += $" {spec.Name} paired wheels";
                    }
                    for (int slot = 0; slot < spec.Guns.Length; slot++)
                    {
                        int outlets = 0;
                        foreach (var outlet in design.Fixed)
                            if (outlet.Slot == slot) outlets += outlet.Tips.Length;
                        foreach (Part part in design.Parts)
                            if (part.Motion == Motion.Gun && part.Index == slot)
                                outlets += part.Barrel < 0 ? part.Tips?.Length ?? 1 : 1;
                        if (outlets != spec.Guns[slot].Barrels) mismatches += $" {spec.Id}/{slot}={outlets}";
                        mounts++;
                    }
                }
                Test.Check("08.23 10.05", models == 49 && augers == 6 && mismatches.Length == 0,
                    $"GEU built {models} articulated models with {augers} screw drives and checked {mounts} mounts." +
                    (mismatches.Length == 0 ? "" : $" Model mismatches{mismatches}"));
            }
            finally
            {
                foreach (Batch batch in fleet.batches) UnityEngine.Object.DestroyImmediate(batch.Mesh);
                UnityEngine.Object.DestroyImmediate(fleet.armorMaterial);
                UnityEngine.Object.DestroyImmediate(fleet.weather);
                if (fleet.shadowMaterial != null) UnityEngine.Object.DestroyImmediate(fleet.shadowMaterial);
            }
        }
    }
}
