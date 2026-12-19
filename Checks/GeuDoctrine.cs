using System;
using UnityEngine;

namespace Tide
{
    public static class GeuDoctrine
    {
        public static void Run()
        {
            Shore();
            Crossing();
            HeavyLift();
        }

        private static World Fixture()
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
            });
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

        private static void Shore()
        {
            using var w = Fixture();
            var escort = Add(w, "frigate1", 91);
            var rivet = Add(w, "engineer1", 82);
            bool types = w.CanCarry(escort, rivet)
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

        private static void HeavyLift()
        {
            using var w = Fixture();
            Fleet.CheckGeuModels(w);
            var lift = Add(w, "bomber4", 45);
            var armor = Add(w, "heavy3", 50);
            Send(w, lift, ActionKind.Load, armor);
            Send(w, lift, ActionKind.Unload, x: 215, append: true);
            Step(w, 360);
            Test.Check("08.23 14.15 14.16", lift.Role == Role.Transport && lift.Def.Guns.Length == 0 &&
                lift.Def.Capacity == 10 && armor.Ready && armor.Pos.x > 200,
                $"Kingspan {lift.Role}, slots {lift.Def.Capacity}, heavy armor landed {armor.Pos}");
        }

    }

    public sealed partial class Fleet
    {
        internal static void CheckGeuModels(World w)
        {
            var fleet = new Fleet(w);
            try
            {
                int models = 0, mounts = 0, floats = 0;
                string mismatches = "";
                foreach (Spec spec in w.Specs.Values)
                {
                    if (spec.Faction != 0 || spec.Building || spec.Debris) continue;
                    Design design = fleet.GetDesign(spec, 0);
                    if (design.Body.Mesh.vertexCount > 0 && design.SelectionBounds.size.sqrMagnitude > 0 &&
                        design.Parts.Count > 0) models++;
                    int pods = design.Parts.FindAll(p => p.Motion == Motion.Pontoon).Count;
                    floats += pods;
                    bool builder = spec.Role == Role.Engineer;
                    if (pods != (builder ? 2 : 0)) mismatches += $" {spec.Id} floats={pods}";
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
                Test.Check("08.23 10.05", models == 43 && floats == 6 && mismatches.Length == 0,
                    $"GEU built {models} articulated models with {floats} folding floats and checked {mounts} mounts." +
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
