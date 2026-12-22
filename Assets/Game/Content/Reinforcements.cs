using System.Collections.Generic;

namespace Tide
{
    public static partial class Catalog
    {
        // These designs specify final combat stats and production costs in their own blueprints.
        // Only map distances, projectile motion and build times use the shared conversions.
        private static void Reinforcements(Dictionary<string, Spec> specs)
        {
            var units = new Dictionary<string, Spec>();
            for (int faction = 0; faction < CoalitionNames.Length; faction++)
                new Roster(faction, units).Reinforce();
            foreach (var d in units.Values)
            {
                d.Reinforcement = true;
                d.Vision *= MapScale;
                d.WaterVision *= MapScale;
                d.Radar *= MapScale;
                d.Sonar *= MapScale;
                d.Omni *= MapScale;
                d.Veil *= MapScale;
                d.Jamming *= MapScale;
                foreach (var gun in d.Guns)
                {
                    gun.SetRange(gun.Range * MapScale, gun.Min * MapScale);
                    ConfigureGunMotion(gun, d.Role);
                }
                specs.Add(d.Id, d);
            }
        }

        private sealed partial class Roster
        {
            internal void Reinforce()
            {
                switch (faction)
                {
                    case 0:
                        GeuSiegeTank();
                        GeuHowitzer();
                        GeuBuggy();
                        GeuStrike();
                        GeuPioneer();
                        GeuGunship();
                        GeuShieldboat();
                        GeuDeputy();
                        break;
                    case 1:
                        BrigadeStriker();
                        BrigadeSaturation();
                        BrigadeSwarm();
                        BrigadeStrike();
                        BrigadeDrone();
                        BrigadeGunship();
                        BrigadeMissileShip();
                        BrigadeDeputy();
                        break;
                    case 2:
                        IskurSniper();
                        IskurLance();
                        IskurRaider();
                        IskurStrike();
                        IskurDisruptor();
                        IskurGunship();
                        IskurAttackSub();
                        IskurDeputy();
                        break;
                    case 3:
                        XebyllBruiser();
                        XebyllLauncher();
                        XebyllHunter();
                        XebyllStrike();
                        XebyllAmbusher();
                        XebyllGunship();
                        XebyllLeviathan();
                        XebyllDeputy();
                        break;
                }
            }
        }
    }
}
