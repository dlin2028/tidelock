using System;
using System.Collections.Generic;

namespace Tide
{
    public static partial class Catalog
    {
        internal static void GeuDoctrine(Dictionary<string, Spec> specs)
        {
            Spec escort = specs["0.frigate1"];
            escort.Capacity = 1;
            escort.Guns[0].Damage *= .9f;

            Spec carrier = specs["0.tank2"];
            carrier.Capacity = 2;
            carrier.Guns[0].Damage *= .60f;

            Spec recovery = specs["0.mobileshield2"];
            recovery.Name = "Quartermaster";
            recovery.Shield = recovery.Bubble = recovery.Recharge = recovery.Drain = 0;
            recovery.Speed = 6.6f;
            recovery.Accel = recovery.Speed * 1.65f;

            Spec leader = specs["0.heavy3"];
            leader.Guns[0].Damage *= .8f;

            Spec tender = specs["0.carrier3"];
            tender.Name = "Fleet Tender";
            tender.Factory = Branch.None;
            tender.Power = tender.Staging = 0;
            tender.Support = false;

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
        }
    }

    public partial class World
    {
        private readonly HashSet<int> geuRepairing = new HashSet<int>();

        private static bool GeuArmor(Unit u) => !u.Def.Building && u.Def.Tier <= 3 &&
            u.Role is Role.Tank or Role.Heavy or Role.AA or Role.Artillery;
    }
}
