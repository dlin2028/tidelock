namespace Tide
{
    public partial class Game
    {
        (string Role, string Order) DoctrineCard(Spec d)
        {
            if (!string.IsNullOrEmpty(d.ClassName)) return (ClassRole(d), ClassOrder(d));
            if (W == null || !W.Doctrines) return default;
            if (W.UnitClasses)
            {
                if (d.Id is "1.cell" or "1.missile4" or "2.silo4")
                    return (d.Id == "1.cell" ? "Brood Cell" : d.Name, d.Description);
                return default;
            }
            return d.Id switch
            {
                "0.engineer1" => ("Engineer", "Stop near damaged armor to open a workshop."),
                "0.frigate1" => ("Landing escort", "Load one T1 engineer. Unload near a beach."),
                "0.tank2" => ("Amphibious lift", "Load two light units for a crossing."),
                "0.mobileshield2" => ("Recovery vehicle", "Load damaged armor to return it to a Rivet."),
                "0.heavy3" => ("Company leader", "Group with Hearths and Lockplates."),
                "0.carrier3" => ("Fleet tender", "Stop near ships to open a repair berth."),
                "0.bomber4" => ("Heavy airlift", "Ferry a reserve over a blocked route."),

                "1.scout1" => ("Relay scout", "Stop beside a Brood Cell to link it."),
                "1.cell" => ("Brood Cell", "Link a Latch or patrol with Night Braid."),
                "1.tank1" => ("Pack raider", "Keep three Needlebacks within 140 m."),
                "1.heavy2" => ("Guard caste", "Escort moving T1 units on their way out."),
                "1.mobilejammer2" => ("Decoy projector", "Park alongside the force you want to mimic."),
                "1.destroyer2" => ("Coastal tender", "Stay afloat near a new Cell during assembly."),
                "1.heavy3" => ("Brood carrier", "Load three Needlebacks and move as one."),
                "1.airscout3" => ("Relay plane", "Patrol over distant nests to keep them linked."),
                "1.missile4" => ("Colony command", "Keep a trio at each of two linked Cells."),

                "2.tank1" => ("Hover skirmisher", "Cross water with Pinlight and keep moving."),
                "2.arty1" => ("Observer", "Keep a clear view from behind the front."),
                "2.heavy2" => ("Precision anchor", "Stop and use a live observer to extend reach."),
                "2.arty2" => ("Linked artillery", "Stop and keep the target in a scout's view."),
                "2.mobilesonar2" => ("Fleet observer", "Keep Prize Angle linked by direct sight."),
                "2.heavy3" => ("Shielded anchor", "Pair with an observer and protect its power."),
                "2.battleship3" => ("Fleet director", "Keep a Hydroline on the forward edge."),
                "2.silo4" => ("Optical network", "Share live observer sight across the map."),

                "3.scout1" => ("Burrowing scout", "Stop to burrow and watch a wider area."),
                "3.arty1" => ("Spore Seeder", "Use ground fire to block a path temporarily."),
                "3.tank2" => ("Scavenger", "Collect wrecks. Return to a nurse or reef."),
                "3.heavy2" => ("Herd protector", "Stay near smaller units to share damage."),
                "3.mobileshield2" => ("Nurse organism", "Feed with Fenjaws and rest wounded units."),
                "3.mobilejammer2" => ("Incubator", "Bring salvage to replenish the light screen."),
                "3.destroyer2" => ("Mobile reef", "Recover ships and feed returning Crowns."),
                "3.heavy3" => ("Relief organism", "Pull back behind the temporary screen."),
                "3.gunship4" => ("Airborne nursery", "Return to a stocked reef or nurse to feed."),
                _ when d.Faction == 1 && d.Role == Role.Engineer => ("Engineer", "Build a Brood Cell and park a Latch by it."),
                _ => default
            };
        }

        string DoctrineStatus(Unit unit)
        {
            if (!W.Doctrines || !unit.Ready || unit.Off || unit.Paused || unit.PowerStarved ||
                Viewer >= 0 && !W.Allies(Viewer, unit.Owner)) return "";
            string condition = Conditions(unit);
            if (condition.Length > 0) return condition;
            if (W.SiegeRules && unit.Def.Guns.Length > 0 && unit.Def.Guns[0].Battery)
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
            if (W.FieldSupport) return W.ServiceStatus(unit);
            return unit.Def.Faction switch
            {
                0 => W.GeuStatus(unit),
                1 => W.BrigadeStatus(unit),
                2 => W.IskurStatus(unit),
                3 => W.XebyllStatus(unit),
                _ => ""
            };
        }
    }
}
