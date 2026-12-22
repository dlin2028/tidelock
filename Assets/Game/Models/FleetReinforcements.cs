namespace Tide
{
    public sealed partial class Fleet
    {
        private bool ReinforcementModel(Design design, Spec d, Finish f)
        {
            switch (d.Id)
            {
                case "0.assault3": GeuSiegeTank(design, d, f); break;
                case "0.arty3": GeuHowitzer(design, d, f); break;
                case "0.raider1": GeuBuggy(design, d, f); break;
                case "0.strike2": GeuStrike(design, d, f); break;
                case "0.specialist2": GeuPioneer(design, d, f); break;
                case "0.gunship3": GeuGunship(design, d, f); break;
                case "0.escort3": GeuShieldboat(design, d, f); break;
                case "0.deputy3": GeuDeputy(design, d, f); break;
                case "1.assault3": BrigadeStriker(design, d, f); break;
                case "1.arty3": BrigadeSaturation(design, d, f); break;
                case "1.raider1": BrigadeSwarm(design, d, f); break;
                case "1.strike2": BrigadeStrike(design, d, f); break;
                case "1.specialist2": BrigadeDrone(design, d, f); break;
                case "1.gunship3": BrigadeGunship(design, d, f); break;
                case "1.escort3": BrigadeMissileShip(design, d, f); break;
                case "1.deputy3": BrigadeDeputy(design, d, f); break;
                case "2.assault3": IskurSniper(design, d, f); break;
                case "2.arty3": IskurLance(design, d, f); break;
                case "2.raider1": IskurRaider(design, d, f); break;
                case "2.strike2": IskurStrike(design, d, f); break;
                case "2.specialist2": IskurDisruptor(design, d, f); break;
                case "2.gunship3": IskurGunship(design, d, f); break;
                case "2.escort3": IskurAttackSub(design, d, f); break;
                case "2.deputy3": IskurDeputy(design, d, f); break;
                case "3.assault3": XebyllBruiser(design, d, f); break;
                case "3.arty3": XebyllLauncher(design, d, f); break;
                case "3.raider1": XebyllHunter(design, d, f); break;
                case "3.strike2": XebyllStrike(design, d, f); break;
                case "3.specialist2": XebyllAmbusher(design, d, f); break;
                case "3.gunship3": XebyllGunship(design, d, f); break;
                case "3.escort3": XebyllLeviathan(design, d, f); break;
                case "3.deputy3": XebyllDeputy(design, d, f); break;
                default: return false;
            }
            return true;
        }
    }
}
