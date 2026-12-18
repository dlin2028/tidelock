using UnityEngine;

namespace Tide
{
    public partial class World
    {
        float TravelSpeed(Unit u) => Tick < u.DriveOfflineUntil ? (u.Layer == Layer.Air ? u.Def.Speed * .5f : 0) :
            Tick < u.SlowedUntil ? u.Def.Speed * .78f : u.Def.Speed;

        // Apply only to hostile hull damage. Repeated hits refresh a timer, never stack a multiplier.
        void DamageAndDebuff(Unit unit, float damage, int source, int owner, Gun gun)
        {
            if (SiegeRules && gun != null && unit.Owner >= 0 && owner >= 0 && !Allies(owner, unit.Owner))
                damage = HullDamage(unit, gun, damage);
            CombatDamage(unit, damage, source, owner);
            if (!UnitClasses || gun == null || gun.Debuff == Debuff.None || damage <= 0 || unit.Dead ||
                unit.Def.Debris || owner < 0 || unit.Owner < 0 || Allies(owner, unit.Owner)) return;

            int end = Tick + Mathf.Max(1, Mathf.RoundToInt(gun.Duration / Dt));
            switch (gun.Debuff)
            {
                case Debuff.Slow:
                    if (!unit.Def.Building) unit.SlowedUntil = Mathf.Max(unit.SlowedUntil, end);
                    break;
                case Debuff.Suppress:
                    unit.SuppressedUntil = Mathf.Max(unit.SuppressedUntil, end);
                    break;
                case Debuff.Expose:
                    unit.ExposedUntil = Mathf.Max(unit.ExposedUntil, end);
                    break;
                case Debuff.Corrode:
                    // One pulse per half second. Smaller hits cannot inherit a stronger source's damage.
                    float pulse = Mathf.Min(unit.MaxHP * .006f, damage * .06f);
                    if (unit.NextCorrosion == 0 || unit.CorrodedUntil < Tick) unit.NextCorrosion = Tick + 5;
                    else if (unit.CorrosionDamage > pulse) return;
                    unit.CorrosionDamage = pulse;
                    unit.CorrodedUntil = end;
                    unit.CorrodedBy = source;
                    unit.CorrosionOwner = owner;
                    break;
            }
        }

        void CorrosionStep(Unit u)
        {
            // Combat can add new wrecks. This runs in the indexed pass over the original unit count.
            if (Tick <= u.CorrodedUntil && u.Owner >= 0 && !Allies(u.CorrosionOwner, u.Owner))
            {
                CombatDamage(u, u.CorrosionDamage, u.CorrodedBy, u.CorrosionOwner);
                u.NextCorrosion = Tick + 5;
                if (u.NextCorrosion <= u.CorrodedUntil) return;
            }
            u.NextCorrosion = 0;
            u.CorrosionDamage = 0;
        }
    }
}
