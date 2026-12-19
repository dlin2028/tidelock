using System;
using System.Collections.Generic;

namespace Tide
{
    public static partial class Catalog
    {
        internal static void BrigadeDoctrine(Dictionary<string, Spec> specs)
        {
            specs.Add("1.cell", new Spec
            {
                Id = "1.cell", Name = "Brood Cell", Faction = 1, Tier = 1, Role = Role.Factory,
                Factory = Branch.Land, Layer = Layer.Land, Building = true, Speed = 0, Accel = 0,
                Radius = 3, HP = 520, Power = 10, Mass = 105, Energy = 470, Work = 120, Vision = 20,
                Description = "A forward workshop for Latches and Needlebacks. Assign engineers to assist production."
            });

            specs["1.arty1"].Guns[0].Range = 52;
            specs["1.arty1"].Guns[0].Damage *= 1.28f;
            var dogleg = specs["1.arty2"].Guns[0];
            dogleg.Range = 72;
            dogleg.Damage *= 1.34f;
            dogleg.Splash = 3.3f;
            Spec skim = specs["1.tank2"];
            skim.HP *= 1.33f;
            skim.Guns[0].Range = 34;
            skim.Guns[0].Damage *= 1.30f;

            Spec guard = specs["1.heavy2"];
            guard.Guns[0].Damage *= .70f;
            guard.Guns[0].Range = 38;
            guard.HP *= 1.55f;

            Spec shore = specs["1.destroyer2"];
            shore.Guns[0].Damage *= .85f;

            Spec raker = specs["1.heavy3"];
            raker.Capacity = 3;
            raker.HP *= 1.27f;
            raker.Guns[0].Range = 45;
            raker.Guns[0].Damage *= .86f;
            raker.Guns[0].Reload *= .92f;

            specs["1.battlecruiser3"].HP *= 1.12f;
            specs["1.battlecruiser3"].Guns[0].Range = 67;
            specs["1.submarine2"].Guns[0].Damage *= .9f;
            specs["1.walker4"].HP *= .90f;
            specs["1.walker4"].Guns[0].Reload *= 1.2f;
            specs["1.carrier4"].HP *= .66f;
            specs["1.carrier4"].Guns[1].Damage *= .66f;
            specs["1.carrier4"].Guns[2].Reload *= 1.4f;
            Spec command = specs["1.missile4"];
            command.Role = Role.Radar;
            command.Guns = Array.Empty<Gun>();
            command.AmmoMax = 0;
            command.Drain = 180;
        }
    }

    public partial class Unit
    {
        internal bool CellOperational;
    }

    public partial class World
    {
        const float DecoyRange = 14;

        static bool BrigadeReady(Unit u) => u.Powered && !u.Paused && u.Launch == null;

        void UpdateBroodCells()
        {
            foreach (Unit u in Units)
                if (u.Def.Id == "1.cell") u.CellOperational = BrigadeReady(u);
        }

        static bool BrigadeEchoSource(Unit jammer, Unit other) => other != jammer &&
            other.Owner == jammer.Owner && BrigadeReady(other) && !other.Def.Building &&
            other.Layer is Layer.Land or Layer.Hover or Layer.Amphibious;
    }
}
