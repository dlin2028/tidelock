namespace Tide
{
    public partial class Game
    {
        // Blueprint IDs stay stable for existing recordings, saved queues and mods.
        // Show the new jobs only in worlds that actually simulate them.
        (string Role, string Order, string Risk) DoctrineCard(Spec d)
        {
            if (!string.IsNullOrEmpty(d.ClassName)) return (ClassRole(d), ClassOrder(d), ClassRisk(d));
            if (W == null || !W.Doctrines) return default;
            if (W.UnitClasses)
            {
                if (d.Id is "1.cell" or "1.missile4" or "2.silo4")
                    return (d.Id == "1.cell" ? "Brood Cell" : d.Name, d.Description, null);
                return default;
            }
            return d.Id switch
            {
                "0.engineer1" => ("Engineer", "Stop near damaged armor to open a workshop.", "Building or moving closes the workshop. Pull vehicles out of combat before returning them."),
                "0.frigate1" => ("Landing escort", "Load one T1 engineer. Unload near a beach.", "A loaded escort needs submarine protection. Its engineer cannot work aboard."),
                "0.tank2" => ("Amphibious lift", "Load two light units for a crossing.", "Light cargo still needs cover after unloading. Lockplates must take the land route."),
                "0.mobileshield2" => ("Recovery vehicle", "Load damaged armor to return it to a Rivet.", "Keep a Rivet I parked or unload manually. This vehicle provides no shielding."),
                "0.heavy3" => ("Company leader", "Group with Hearths and Lockplates.", "Separate leaders between groups. Their reload benefits do not stack."),
                "0.carrier3" => ("Fleet tender", "Stop near ships to open a repair berth.", "Moving interrupts repairs. Provide aircraft and refueling from shore."),
                "0.bomber4" => ("Heavy airlift", "Ferry a reserve over a blocked route.", "Unarmed. Confirm the landing and escort the return flight."),

                "1.scout1" => ("Relay scout", "Stop beside a Brood Cell to link it.", "An anchored scout loses sight range. A second scout can patrol the approach."),
                "1.cell" => ("Brood Cell", "Link a Latch or patrol with Night Braid.", "A broken link suspends the queue. Cells have no upgrades and still cost resources to run."),
                "1.tank1" => ("Pack raider", "Keep three Needlebacks within 140 m.", "A separated raider loses the pack bonus. Retreat with a Ghost Ram."),
                "1.heavy2" => ("Guard caste", "Escort moving T1 units on their way out.", "Protection requires a move, formation or advance order. Rotate a damaged guard out of the group."),
                "1.mobilejammer2" => ("Decoy projector", "Park alongside the force you want to mimic.", "A visual patrol can expose false radar contacts. Moving interrupts projection."),
                "1.destroyer2" => ("Coastal tender", "Stay afloat near a new Cell during assembly.", "A Threader must start the nest. A submerged ship cannot help assemble it."),
                "1.heavy3" => ("Brood carrier", "Load three Needlebacks and move as one.", "Embarked units cost their normal price and are lost with the carrier."),
                "1.airscout3" => ("Relay plane", "Patrol over distant nests to keep them linked.", "Leave a Latch at the nest before the plane returns for fuel."),
                "1.missile4" => ("Colony command", "Keep a trio at each of two linked Cells.", "The two nests must be over 300 m apart. Maintain power, relays and both packs."),

                "2.tank1" => ("Hover skirmisher", "Cross water with Pinlight and keep moving.", "Your escort may need a dry route. Avoid prolonged close engagements."),
                "2.arty1" => ("Observer", "Keep a clear view from behind the front.", "Prism cannot attack. Leave a replacement scout close to the observing position."),
                "2.heavy2" => ("Precision anchor", "Stop and use a live observer to extend reach.", "A moving or unlinked Lancer has only 340 m of reach."),
                "2.arty2" => ("Linked artillery", "Stop and keep the target in a scout's view.", "A radar contact is insufficient. Keep a second observer ready while the first moves."),
                "2.mobilesonar2" => ("Fleet observer", "Keep Prize Angle linked by direct sight.", "Bring a Ghost Foil. Hydroline trades sonar coverage for surface vision."),
                "2.heavy3" => ("Shielded anchor", "Pair with an observer and protect its power.", "The personal shield does not cover other units. The anchor is slow to change lanes."),
                "2.battleship3" => ("Fleet director", "Keep a Hydroline on the forward edge.", "The fleet loses its link if the observer is forced back. Send hunters ahead."),
                "2.silo4" => ("Optical network", "Share live observer sight across the map.", "A relay needs steady power. It cannot reveal a target without an observer."),

                "3.scout1" => ("Burrowing scout", "Stop to burrow and watch a wider area.", "A moving scout gives up the wider view. Watch a second route with another lookout."),
                "3.arty1" => ("Spore Seeder", "Use ground fire to block a path temporarily.", "Units can leave the patch. Use another unit against structures."),
                "3.tank2" => ("Scavenger", "Collect wrecks. Return to a nurse or reef.", "Salvage removed from a wreck is unavailable to ordinary reclaim. Protect the return trip."),
                "3.heavy2" => ("Herd protector", "Stay near smaller units to share damage.", "Sharing damage can exhaust the lead protector. Keep a second one in reserve."),
                "3.mobileshield2" => ("Nurse organism", "Feed with Fenjaws and rest wounded units.", "Repairs require local salvage and time out of combat. No shield stops sudden damage."),
                "3.mobilejammer2" => ("Incubator", "Bring salvage to replenish the light screen.", "Nurses need the same local supply. Give the incubator room to deploy replacements."),
                "3.destroyer2" => ("Mobile reef", "Recover ships and feed returning Crowns.", "A reef needs wrecks and submarine escorts. Recover damaged ships away from combat."),
                "3.heavy3" => ("Relief organism", "Pull back behind the temporary screen.", "The screen appears only once. Its creatures expire and leave no salvage."),
                "3.gunship4" => ("Airborne nursery", "Return to a stocked reef or nurse to feed.", "Its escort is temporary. A depleted nursery needs local salvage to replenish it."),
                _ when d.Faction == 1 && d.Role == Role.Engineer => ("Engineer", "Build a Brood Cell and park a Latch by it.", "Place the nest on clear ground. Secure its relay before moving the builder away."),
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
