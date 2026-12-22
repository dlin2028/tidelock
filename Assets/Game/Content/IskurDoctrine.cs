using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public static partial class Catalog
    {
        internal static void IskurDoctrine(Dictionary<string, Spec> specs)
        {
            var vane = specs["2.tank1"];
            vane.Layer = Layer.Hover;
            vane.HP = 160;
            vane.Guns[0].Damage = 26;
            vane.Guns[0].Range = 35;

            var hunter = specs["2.submarine1"];
            hunter.Sonar = 57;
            hunter.HP *= 1.12f;
            hunter.Guns[0].Range = 44;
            hunter.Guns[0].Salvo = 2;
            hunter.Guns[0].Damage *= 1.06f;
            specs["2.submarine2"].Guns[0].Damage *= 1.20f;
            specs["2.destroyer2"].Guns[1].Range = 46;

            var prism = specs["2.arty1"];
            prism.Name = "Prism";
            prism.Role = Role.Radar;
            prism.Guns = Array.Empty<Gun>();
            prism.Vision = 68;
            prism.Drain = 6;

            var truss = specs["2.heavy2"];
            truss.Guns[0].Range = 51;
            truss.Guns[0].Damage *= .93f;
            specs["2.tank2"].Guns[0].Damage *= .9f;

            var rule = specs["2.arty2"];
            rule.Guns[0].Spread = .18f;

            var hydro = specs["2.mobilesonar2"];
            hydro.Vision = 76;
            hydro.Sonar = 64;

            var clock = specs["2.heavy3"];
            clock.Speed = 3.9f;
            clock.Accel = clock.Speed * 1.65f;
            clock.Shield = 1560;
            clock.Recharge = 54;
            clock.Drain = 38;
            clock.Guns[0].Range = 59;

            var prize = specs["2.battleship3"];
            prize.HP = Mathf.Round(prize.HP * .92f);
            prize.Guns[0].Range = 134;

            var skyline = specs["2.silo4"];
            skyline.Role = Role.Radar;
            skyline.Guns = Array.Empty<Gun>();
            skyline.AmmoMax = 0;
            skyline.Drain = 260;
        }
    }

    public partial class World
    {
        internal static bool PrecisionBattery(Spec d) => d.Id is "2.heavy2" or "2.heavy3" or "2.arty2" or
            "2.assault3" or "2.arty3" or
            "2.frigate1" or "2.destroyer2" or "2.battlecruiser3" or "2.battleship3";

        float IskurRange(Unit u, Gun gun, Unit target)
        {
            float max = CombatRange(u, gun);
            if (PrecisionBattery(u.Def) && (gun == u.Def.Guns[0] || gun.Deck.Main) &&
                (target == null || Seen(u.Owner, target) != Visibility.Visible)) return max / 1.12f;
            return max;
        }
    }
}
