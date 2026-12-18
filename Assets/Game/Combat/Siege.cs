using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class World
    {
        // Reservations are derived from live shots, only during weapon assignment.
        // A miss or an intercepted round releases its claim next tick.
        readonly Dictionary<(int team, int target), float> salvos = new();
        bool assigningSalvos;

        void ReserveSalvo(Shot shot)
        {
            if (shot.Dead || shot.Owner < 0 || shot.Target == 0 || !shot.Gun.Battery) return;
            var key = (Players[shot.Owner].Seat.Team, shot.Target);
            salvos.TryGetValue(key, out float committed);
            salvos[key] = committed + shot.Damage;
        }

        bool CoveredBySalvo(Unit shooter, Unit target)
        {
            if (!salvos.TryGetValue((Players[shooter.Owner].Seat.Team, target.Id), out float inbound)) return false;
            float hull = Seen(shooter.Owner, target) == Visibility.Visible ? target.HP + target.Shield :
                target.Def.HP + target.Def.Shield;
            if (inbound < hull) return false;
            foreach (Unit dome in combatBubbles)
                if (dome != target && Allies(dome.Owner, target.Owner) && dome.Shield > 0 &&
                    (dome.Pos - target.Pos).sqrMagnitude < dome.Def.Bubble * dome.Def.Bubble &&
                    Seen(shooter.Owner, dome) == Visibility.Visible)
                    hull += dome.Shield;
            return inbound >= hull;
        }

        static bool BombardMount(Unit u, Gun gun, int slot, Targets surface)
        {
            if (gun.OffHand) return false; // Keep covering the flank during ground fire.
            if (slot == 0 || gun.Battery || u.Def.Guns.Length == 0) return true;
            Gun main = u.Def.Guns[0];
            return !main.Battery || (main.Hits & surface) == 0;
        }

        // A deterministic spiral keeps each solution still while its turret traverses.
        // Try another bearing at a shoreline, at map edges or on a range boundary.
        Vector2 BombardPoint(Unit u, Gun gun, Mount mount, Order order, int slot)
        {
            int index = mount.Sequence + 3 * slot;
            if (index % 11 == 0) return order.Pos;
            float radius = Mathf.Clamp(order.Value, 1, 250) * Mathf.Sqrt((index * 7 % 11) / 10f);
            for (int i = 0; i < 8; i++)
            {
                float angle = (index + i) * 2.399963f + u.Id;
                Vector2 p = order.Pos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                if (CombatGroundPoint(u, gun, p, out _)) return p;
            }
            return order.Pos;
        }

        float HullDamage(Unit unit, Gun gun, float damage)
        {
            if (unit.Def.Building || damage <= 0) return damage;
            if (unit.Layer != Layer.Air && gun.Kind == ShotKind.Bolt && gun.ProfileRange <= 45 && gun.Splash <= 1)
            {
                if (unit.Def.Tier == 4) return damage * .25f;
                if (unit.Role is Role.Heavy or Role.Battleship) return damage * .45f;
            }
            if (unit.Def.Tier != 4 || damage < unit.MaxHP * .018f || damage >= unit.HP) return damage;
            // Heavy penetrations cycle through the exposed systems. Hits fully
            // absorbed by shields never reach this point.
            int system = unit.Strikes++ % (unit.Mounts.Length + 1);
            if (system == unit.Mounts.Length) unit.DriveOfflineUntil = Tick + 45;
            else unit.Mounts[system].DisabledUntil = Tick + 65;
            return damage;
        }

        void ObserveShell(Shot shot)
        {
            Vector2 p = new Vector2(shot.Pos.x, shot.Pos.z);
            int x = IntelCell(p.x), z = IntelCell(p.y);
            uint seen = 0;
            if (intelCoverage.TryGetValue(IntelChunk(x, z), out var chunk))
            {
                int offset = IntelOffset(x, z);
                seen = IntelLight(p);
                if ((IntelRead(chunk, offset, IntelBand.Jam) & IntelPlayerBit(shot.Owner)) == 0)
                    seen |= IntelRead(chunk, offset, IntelBand.Radar);
            }
            // Require consecutive observations. Report a coarse origin sector
            // without revealing the gun, granting a lock, or predicting impact.
            uint fresh = seen & shot.Observers & ~shot.Reported & ~IntelPlayerBit(shot.Owner);
            shot.Observers = seen;
            if (fresh == 0) return;
            Vector2 estimate = p - new Vector2(shot.Velocity.x, shot.Velocity.z) * shot.Age;
            const float cell = 32;
            Vector2 sector = Map.Clamp(new Vector2(Mathf.Floor(estimate.x / cell) + .5f,
                Mathf.Floor(estimate.y / cell) + .5f) * cell);
            foreach (Player player in Players)
            {
                uint bit = IntelPlayerBit(player.Id);
                if ((fresh & bit) == 0 || (shot.Reported & bit) != 0) continue;
                shot.Reported |= bit;
                Notify(player.Id, "Incoming shells · estimated battery sector", sector, ping: true);
            }
        }
    }
}
