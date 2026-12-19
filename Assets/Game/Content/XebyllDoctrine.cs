using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public static partial class Catalog
    {
        internal static void XebyllDoctrine(Dictionary<string, Spec> specs)
        {
            Spec seeder = specs["3.arty1"];
            seeder.Name = "Spore Seeder";
            seeder.Guns[0].Hits = Targets.Ground;
            seeder.Guns[0].Damage = 8;
            seeder.Guns[0].Splash = 4.75f;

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

            Spec ox = specs["3.heavy2"];
            ox.Speed *= .82f;

            Spec nurse = specs["3.mobileshield2"];
            nurse.Shield = nurse.Bubble = nurse.Recharge = 0;

            specs["3.mobilejammer2"].Jamming = 0;

            Spec reef = specs["3.destroyer2"];
            reef.Guns[0].Damage *= .75f;

            Spec crown = specs["3.gunship4"];
            crown.Guns[0].Damage *= .85f;
        }
    }

    public partial class Unit
    {
        internal float Biomass;
    }

    public partial class World
    {
        const float CarryLimit = 126, ReserveLimit = 252;

        void XebyllCollect(Unit carrier, float capacity, float radius)
        {
            float room = capacity - carrier.Biomass;
            if (room < .001f) return;
            foreach (Unit wreck in Nearby(carrier.Pos, radius))
            {
                if (wreck.Role != Role.Wreck || wreck.Salvage <= 0 || Seen(carrier.Owner, wreck) != Visibility.Visible) continue;
                if (!Alongside(carrier, wreck)) continue;
                carrier.ServiceTarget = wreck.Id;
                float fraction = Mathf.Min(1, Mathf.Min(room, 16 * Dt) / wreck.Salvage);
                IndustryTakeSalvage(wreck, fraction, out float mass, out _);
                carrier.Biomass += mass;
                wreck.HP *= 1 - fraction;
                if (wreck.HP <= .01f || wreck.Salvage <= 0) Remove(wreck);
                break;
            }
        }

        static bool XebyllStore(Unit u, int owner) => u.Owner == owner && u.Powered && !u.Paused && u.Launch == null &&
            u.Def.Id is "3.mobileshield2" or "3.mobilejammer2" or "3.destroyer2";
    }
}
