using System.Collections.Generic;

namespace Tide
{
    internal readonly struct GuideMount
    {
        public readonly Gun Gun;
        public readonly int Slot;
        public readonly string Name;

        public GuideMount(Gun gun, int slot, string name = null)
        {
            Gun = gun;
            Slot = slot;
            Name = name;
        }
    }

    public partial class World
    {
        internal Gun OverchargeGun => combatOvercharge;

        // The guide lists optional weapons without installing upgrades on a live commander.
        internal GuideMount[] GuideMounts(Spec spec)
        {
            var mounts = new List<GuideMount>(spec.Guns.Length);
            for (int i = 0; i < spec.Guns.Length; i++) mounts.Add(new GuideMount(spec.Guns[i], i));
            if (spec.Role == Role.Commander)
            {
                int first = spec.Guns.Length;
                mounts.Add(new GuideMount(combatOvercharge, 0, "Overcharge"));
                if (spec.Faction != 2 && Mods.Enhance(this, spec.Faction, Enhancement.Torpedo)?.Disabled != true)
                    mounts.Add(new GuideMount(combatCommanderTorpedo, first, "Torpedo"));
                if (spec.Faction != 3 && Mods.Enhance(this, spec.Faction, Enhancement.Missile)?.Disabled != true)
                    mounts.Add(new GuideMount(combatCommanderMissile, first + 1, "Missile"));
                if (spec.Faction == 3 && Mods.Enhance(this, spec.Faction, Enhancement.Special)?.Disabled != true)
                    mounts.Add(new GuideMount(combatCommanderPulse, first + 2, "Pulse"));
            }
            return mounts.ToArray();
        }
    }
}
