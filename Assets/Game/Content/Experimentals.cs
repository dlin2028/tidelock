namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void Experimentals()
            {
                switch (faction)
                {
                    case 0: MuricanExperimentals(); break;
                    case 1: CybraigExperimentals(); break;
                    case 2: IskurExperimentals(); break;
                    default: XebyllExperimentals(); break;
                }
            }

            private void MuricanExperimentals()
            {
                Spec bastion = Mobile("bastion4", "Marching Foundry", Role.Behemoth, 4, Branch.None, Layer.Land,
                    6.8f, 10500, 2.85f, 4950, 42000, 5100,
                    "A shielded land factory and siege battery. It can establish a production line on captured ground.",
                    Arm(ShotKind.Shell, Surface, 126, 522, 5.4f, 66, min: 20, splash: 6.7f, spread: 1.45f,
                        salvo: 2, friendlyFire: true),
                    Arm(ShotKind.Bolt, Surface, 45, 187, 1.2f, 93, salvo: 2),
                    Arm(ShotKind.Rocket, Targets.Air, 43, 72, 1.9f, 102, turn: 150, salvo: 3));
                bastion.Factory = Branch.Land;
                bastion.Power = 49;
                bastion.Shield = 3920;
                bastion.Bubble = 23;
                bastion.Recharge = 164;
                bastion.Drain = 148;
                bastion.Radar = 124;

                Spec breakwater = Mobile("breakwater4", "Breakwater Forge", Role.Ark, 4, Branch.None, Layer.Amphibious,
                    6.4f, 8700, 4.15f, 4510, 39700, 4670,
                    "Cross the shallows and establish a foothold. This mobile land factory can launch amphibious raiders from the water and deploy regular armor ashore.",
                    Arm(ShotKind.Bolt, Surface, 56, 208, 1.55f, 98, salvo: 2),
                    Arm(ShotKind.Torpedo, Water, 42, 195, 2.6f, 39, turn: 125, salvo: 2));
                breakwater.Factory = Branch.Land;
                breakwater.Power = 41;
                breakwater.Sonar = 54;

                Airframe("bomber4", "Kingspan", Role.Bomber, 4,
                    5.4f, 3940, 14.8f, 2700, 29400, 2890, 390, 26,
                    "High-altitude heavy bomber built to damage dense factory districts in one pass.",
                    Arm(ShotKind.Bomb, Surface, 51, 1340, 10, 29, splash: 12, spread: 1.6f,
                        salvo: 2, arc: 150, friendlyFire: true));

                Spec gun = Structure("supergun4", "Copper Rain", Role.Supergun, 4, 5, 4300, 6100, 58500,
                    7000, "A rapid siege battery. Sustained shelling saturates a defender's shields and repair crews.");
                gun.Guns = new[] { Arm(ShotKind.Shell, Surface, 315, 780, 2.55f, 106, min: 37,
                    splash: 7, spread: 1.55f, salvo: 2, friendlyFire: true) };
            }

            private void CybraigExperimentals()
            {
                Spec walker = Mobile("walker4", "Night Estuary", Role.Walker, 4, Branch.None, Layer.Amphibious,
                    5.7f, 7950, 5.4f, 3730, 37900, 4390,
                    "Stealthy amphibious walker for bypassing defended bridges. It can submerge to break contact.",
                    Arm(ShotKind.Rocket, Surface, 59, 244, 1.95f, 92, splash: 2.5f, turn: 132, salvo: 3),
                    Arm(ShotKind.Disruptor, Surface, 43, 305, 1.8f, 121),
                    Arm(ShotKind.Torpedo, Water, 42, 279, 2.15f, 38, turn: 142));
                walker.CanDive = true;
                walker.Cloak = true;
                walker.Stealth = true;
                walker.Veil = 17;
                walker.Sonar = 54;
                walker.Drain = 78;
                walker.Turn = 95;

                Spec carrier = Ship("carrier4", "Below the Wake", Role.Carrier, 4, 7.25f, 9100, 4.35f,
                    4830, 45500, 5090, "A submersible carrier and air factory. Surface near the front to support a strike.",
                    Arm(ShotKind.Rocket, Targets.Air, 61, 104, 2, 118, turn: 170, salvo: 3),
                    Arm(ShotKind.Torpedo, Water, 59, 320, 2.7f, 41, turn: 138, salvo: 2),
                    Arm(ShotKind.AntiTorpedo, Targets.None, 26, 1, 1.2f, 110));
                carrier.Factory = Branch.Air;
                carrier.Power = 45;
                carrier.Staging = 14;
                carrier.Sonar = 95;
                carrier.CanDive = true;
                carrier.Stealth = true;

                Spec missile = Structure("missile4", "Cross Current", Role.Missile, 4, 4, 2950, 3860, 35700,
                    4050, "A high-capacity tactical magazine. Launch in quick succession to overwhelm interceptors.");
                missile.AmmoMax = 9;
                missile.Guns = new[] { Arm(ShotKind.Tactical, Surface, 390, 1110, 1.55f, 102, min: 22, splash: 9,
                    turn: 155, friendlyFire: true) };

                Spec omni = Structure("omni4", "Unmasking", Role.Omni, 4, 4, 2870, 2870, 29500, 3290,
                    "An experimental intelligence array with strong counter-stealth and decoy generation.");
                omni.Omni = 150;
                omni.Jamming = 180;
                omni.Sonar = 245;
                omni.Radar = 390;
                omni.Drain = 410;
            }

            private void IskurExperimentals()
            {
                Spec ark = Mobile("ark4", "Floating Meridian", Role.Ark, 4, Branch.None, Layer.Hover, 6.2f, 6850,
                    4.1f, 4780, 46100, 5170,
                    "Shielded hover platform with a forward beam that sweeps between surface targets. Its naval factory builds ships on open water.",
                    Arm(ShotKind.Beam, Surface, 74, 535, 2, 145),
                    Arm(ShotKind.Disruptor, Surface, 60, 290, 2, 120),
                    Arm(ShotKind.Rocket, Targets.Air, 59, 95, 1.75f, 115, turn: 170, salvo: 3));
                ark.Guns[0].Sweeping = true;
                ark.Factory = Branch.Naval;
                ark.Power = 46;
                ark.Shield = 3650;
                ark.Bubble = 24;
                ark.Recharge = 163;
                ark.Drain = 175;
                ark.Sonar = 78;
                ark.Omni = 23;

                Spec flyer = Airframe("flyingcarrier4", "Sunline", Role.FlyingCarrier, 4, 6.3f, 7100, 8.8f,
                    5300, 57800, 5750, 670, 20,
                    "Flying air factory and refueling base that can ferry troops or a heavy experimental. Its downward beam sweeps the landing zone.",
                    Arm(ShotKind.Beam, Surface, 34, 238, .54f, 150),
                    Arm(ShotKind.Rocket, Targets.Air, 50, 86, 1.8f, 110, turn: 173, salvo: 4));
                flyer.Guns[0].Sweeping = true;
                flyer.Factory = Branch.Air;
                flyer.Power = 49;
                flyer.Staging = 12;
                flyer.Capacity = 12;
                flyer.Radar = 133;
                flyer.Omni = 28;

                Spec gun = Structure("supergun4", "Meridian Driver", Role.Supergun, 4, 5, 3400, 6450, 63300, 7370,
                    "Extreme-range artillery. Accurate shots reach the far corners of a standard battlefield.");
                gun.Guns = new[] { Arm(ShotKind.Shell, Surface, 665, 2900, 11, 182, min: 63, splash: 9.5f,
                    spread: .28f, friendlyFire: true) };

                Spec silo = Structure("silo4", "Skyline Relay", Role.Silo, 4, 5, 3770, 5190, 48500, 5100,
                    "Strategic arsenal with faster launches and more room to stockpile warheads.");
                silo.AmmoMax = 5;
                silo.Guns = new[] { Strategic(4850, 26, 4.4f) };
            }

            private void XebyllExperimentals()
            {
                Spec walker = Mobile("walker4", "Walking Caldera", Role.Walker, 4, Branch.None, Layer.Amphibious,
                    6.2f, 13200, 3.4f, 4350, 43700, 4870,
                    "Heavy regenerative assault walker. Its volatile core destroys units close to the wreck.",
                    Arm(ShotKind.Shell, Surface, 50, 625, 2.4f, 75, splash: 6.5f, salvo: 2),
                    Arm(ShotKind.Torpedo, Water, 34, 380, 2.5f, 39, turn: 130));
                walker.Regen = 75;
                walker.CanDive = true;
                walker.Sonar = 44;
                walker.Explosive = true;
                walker.DeathBlast = 32;

                Spec behemoth = Mobile("behemoth4", "Furnace Coil", Role.Behemoth, 4, Branch.None, Layer.Land,
                    7.4f, 16900, 2.5f, 5600, 49500, 5850,
                    "A massive siege organism with a tractor beam that pulls light enemies into its guns.",
                    Arm(ShotKind.Tractor, Surface, 48, 128, .78f, 99),
                    Arm(ShotKind.Shell, Surface, 42, 592, 1.8f, 90, splash: 6.2f),
                    Arm(ShotKind.Rocket, Targets.Air, 38, 106, 2.2f, 96, splash: 1.8f, turn: 165, salvo: 2));
                behemoth.Regen = 84;
                behemoth.Turn = 65;

                Spec gunship = Airframe("gunship4", "Scoriac Crown", Role.Gunship, 4, 5.7f, 8300, 9.7f,
                    4200, 41300, 4540, 480, 16, "Heavy gunship that sustains long attacks with regenerating armor.",
                    Arm(ShotKind.Rocket, Surface, 48, 146, 1.25f, 82, splash: 4.7f, turn: 145, salvo: 4),
                    Arm(ShotKind.Beam, Targets.Air, 34, 108, .85f, 120));
                gunship.Regen = 27;

                Spec reactor = Structure("reactor4", "Living Hearth", Role.Reactor, 4, 5, 4900, 6200, 53200, 7100,
                    "An experimental resource engine. It generates mass and energy but detonates if destroyed.");
                reactor.MassIn = 142;
                reactor.EnergyIn = 4860;
                reactor.MassStore = 2000;
                reactor.EnergyStore = 12600;
                reactor.Explosive = true;
                reactor.DeathBlast = 37;
            }
        }
    }
}
