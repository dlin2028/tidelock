using System;
using System.Collections.Generic;

namespace Tide
{
    public static partial class Catalog
    {
        // Applied to final barrel counts and velocities. Ranges are in tens of metres.
        static void SiegeProfiles(Dictionary<string, Spec> specs)
        {
            foreach (Spec d in specs.Values)
            {
                if (d.Tier == 4 && !d.Building && d.Speed > 0)
                {
                    bool crawler = d.Role == Role.Behemoth;
                    d.Accel = d.Speed / (crawler ? 4.5f : d.Layer == Layer.Air ? 3f : 4f);
                    d.Turn = 180 / (crawler ? 7f : d.Layer == Layer.Air ? 5f : 6f);
                }
                if (d.Role == Role.Artillery && d.Building && d.Tier == 3)
                {
                    Gun g = d.Guns[0];
                    g.Range *= 1.55f;
                    g.Traverse = 25;
                    g.Spread *= .65f;
                }
            }

            // Keep the factory's anti-air rack at slot 2 for firing poses and replay models.
            Spec foundry = specs["0.bastion4"];
            Gun siege = foundry.Guns[0];
            siege.Range = 200;
            siege.Reload = 10;
            siege.Traverse = 18;
            siege.Spread = .65f;
            foundry.Guns = new[] { siege, Guard(-62), foundry.Guns[2], Guard(62) };
            foundry.Description = "Stop to assemble vehicles. Twin siege guns cover 200 m to 2 km. Side autocannons leave the stern exposed.";

            Gun Guard(float bearing) => new Gun
            {
                Kind = ShotKind.Bolt, Range = 30, Damage = 24, Salvo = 3, SalvoDelay = .1f,
                Barrels = 2, Speed = 54, Reload = .8f, Arc = 166, Bearing = bearing, Traverse = 140
            };

            Gun plow = specs["0.heavy2"].Guns[1];
            plow.Range = 22;
            plow.Speed = 68;
            plow.Reload = .36f;
            plow.Damage *= .55f;
            Gun patrol = specs["0.tank1"].Guns[0];
            patrol.Range = 30;
            Gun monitor = specs["0.destroyer2"].Guns[0];
            monitor.Range = 85;
            monitor.Speed = 45;
            Spec ship = specs["0.battleship3"];
            // Fore and aft arcs overlap on either beam. A bow-on ship gives up its stern battery.
            Battery(ship.Guns[0], 180, 7, 5.5f, 22, .85f);
            Battery(ship.Guns[3], 165, 6, 5, 23, .95f);
            ship.Guns[3].Bearing = 180;
            ship.Description = "Turn broadside to bring both triple batteries to bear. Scout the shore and escort against submarines.";
            Gun secondary = ship.Guns[1];
            secondary.Range = 65;
            secondary.Speed = 41;
            secondary.Reload = 2.4f;
            secondary.Damage *= 2;
            // Keep the different targeting constraints of the other capital ships.
            Gun rockets = specs["1.battleship3"].Guns[0];
            rockets.Range = 145;
            rockets.Speed = 55;
            rockets.Reload = 4.8f;
            rockets.Damage *= 1.22f;
            specs["2.battleship3"].Guns[0].Range = 110 * 1.12f;
            Gun reef = specs["3.battleship3"].Guns[0];
            reef.Min = 12;
            Battery(reef, 155, 6, 4.7f, 27, 1);
            specs["3.battlecruiser3"].Guns[0].Range = 82;

            Battery(specs["0.supergun4"].Guns[0], 850, 20, 17, 12, .37f);
            Battery(specs["2.supergun4"].Guns[0], 1400, 32, 26, 9, .18f);
        }

        static void Battery(Gun gun, float range, float reload, float seconds, float traverse, float spread)
        {
            // Concentrate more damage in a volley without scaling one-shot damage by the entire reload ratio.
            gun.Damage *= MathF.Sqrt(reload / gun.Reload);
            gun.Range = range;
            gun.Reload = reload;
            gun.HighArc = true;
            gun.Speed = range / (.6f * seconds);
            gun.Traverse = traverse;
            gun.Spread = spread;
        }
    }
}
