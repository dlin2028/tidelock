namespace Tide
{
    public partial class Game
    {
        (string Role, string Order) DoctrineCard(Spec d)
        {
            if (!string.IsNullOrEmpty(d.ClassName)) return (ClassRole(d), ClassOrder(d));
            return d.Id is "1.cell" or "1.missile4" or "2.silo4"
                ? (d.Id == "1.cell" ? "Brood Cell" : d.Name, d.Description) : default;
        }

        string DoctrineStatus(Unit unit)
        {
            if (!unit.Ready || unit.Off || unit.Paused || unit.PowerStarved ||
                Viewer >= 0 && !W.Allies(Viewer, unit.Owner)) return "";
            string condition = Conditions(unit);
            if (condition.Length > 0) return condition;
            if (unit.Def.Guns.Length > 0 && unit.Def.Guns[0].Battery)
            {
                Gun gun = unit.Def.Guns[0];
                Mount mount = unit.Mounts[0];
                float distance = gun.Range;
                Unit target = W.Get(mount.Target);
                if (target != null && W.Seen(unit.Owner, target) >= Visibility.Unknown)
                    distance = (target.Pos - unit.Pos).magnitude;
                else if (unit.First?.Kind == ActionKind.Ground) distance = (unit.First.Pos - unit.Pos).magnitude;
                string state = mount.BraceStart >= 0 ? "Bracing" : mount.Cooldown > .01f ? $"Reload {mount.Cooldown:0.0}s" : "Ready";
                return $"{state} · {System.Math.Max(1.2f, distance / (gun.Speed * .6f)):0.0}s flight";
            }
            return W.ServiceStatus(unit);
        }
    }
}
