using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public static partial class Catalog
    {
        // Production keys stay stable for saved queues and bans. Preserve AI roles
        // except for the Carrion Moth, which now hovers over the battlefield.
        internal static void XebyllClasses(Dictionary<string, Spec> specs)
        {
            Spec Caste(string id, string name, string description)
            {
                var d = specs["3." + id];
                d.ClassName = name;
                d.Description = description;
                return d;
            }

            var regent = Caste("commander", "Hive regent",
                "Amphibious builder. Marks targets for the brood and regrows damaged armor in combat.");
            Gland(regent.Guns[0], 32, 1.6f, 1.8f, 1, Debuff.Expose, duration: 1.2f);

            for (int i = 1; i <= 3; i++)
            {
                var kiln = Caste("engineer" + i, "Field fabricator",
                    "Amphibious builder with self-healing armor. Repairs, reclaims and assists construction.");
                kiln.Regen = i;
                var air = Caste("airengineer" + i, "Airfield rover",
                    "Light amphibious builder from the air hatch. Covers ground quickly after a ferry drop.");
                air.Speed *= 1.19f;
                air.Accel *= 1.24f;
                air.HP *= .89f;
                var shore = Caste("navalengineer" + i, "Dockside fabricator",
                    "Long-reach amphibious builder. Detects submerged contacts while working on shore.");
                shore.Sonar = 16 + 5 * i;
            }

            Caste("scout1", "Burrowing sentry",
                "Settles into the soil when idle to see farther. Emerges as soon as it moves.").Turn = 215;
            var maw = Caste("tank1", "Salvage crawler",
                "Fires in pairs and uses nearby wrecks to regrow armor on the move.");
            maw.Speed = 5.35f;
            maw.Accel = 11;
            Gland(maw.Guns[0], 23, 1.1f, .8f, 2, salvo: 2, gap: .1f, power: 1.05f);

            var fen = Caste("tank2", "Carrion diver",
                "Scavenges visible wrecks for the whole brood as it advances. Twin jets slow prey on either shore.");
            Gland(fen.Guns[0], 26, 1.4f, 1.55f, 2, Debuff.Slow, linked: true, duration: 1.3f);
            var ox = Caste("heavy2", "Herd bulwark",
                "Takes 35% of the damage dealt to nearby light kin. The main battery suppresses targets while a second mount fires independently.");
            var left = ox.Guns[0];
            var right = new Gun { Kind = ShotKind.Bolt, Hits = Targets.Surface, Speed = 87,
                Damage = left.Damage, Reload = left.Reload, Salvo = left.Salvo };
            ox.Guns = new[] { left, right };
            Gland(left, 32, 1.8f, 2.3f, 1, Debuff.Suppress, power: .44f, duration: 1.6f);
            Gland(right, 30, .6f, .6f, 2, power: .52f);

            var caldera = Caste("heavy3", "Brood bastion",
                "Fires a linked acid volley and hunts aircraft with dorsal spines. Sheds two temporary guards once below half health.");
            Gland(caldera.Guns[0], 38, 2.2f, 4.4f, 3, Debuff.Corrode, linked: true);
            Gland(caldera.Guns[1], 27, .8f, 1.4f, 2);

            var spores = Caste("arty1", "Spore sower",
                "Seeds five seconds of spores under enemy ground units. Overlapping patches do not stack. Buildings and allies are safe.");
            spores.Guns[0].Range = 46;
            spores.Guns[0].Spread = 1.45f;
            var kilnback = Caste("arty2", "Cyst thrower",
                "Launches staggered pods on the move. The clouds suppress clustered defenders and spare friendly units.");
            var cyst = kilnback.Guns[0];
            Gland(cyst, 61, 3.7f, 4.8f, 3, Debuff.Suppress, salvo: 3, gap: .3f, power: .81f);
            cyst.Stationary = cyst.FriendlyFire = false;
            cyst.Spread = 2.8f;
            var wind = Caste("aa1", "Sky snare",
                "Hooks nearby aircraft with a short burst of slowing barbs.");
            Gland(wind.Guns[0], 25, 1.3f, .7f, 2, Debuff.Slow, salvo: 2, duration: 1);
            var pod = Caste("aa2", "Thistle fan",
                "Opens four cones together to catch tight flights. Its pollen exposes aircraft to follow-up attacks.");
            Gland(pod.Guns[0], 36, 2.3f, 2.3f, 4, Debuff.Expose, linked: true, power: .83f);
            var wasp = Caste("aa3", "Wasp nest",
                "Launches a rolling volley of five guided spines. A separate eye burns through close aircraft.");
            Gland(wasp.Guns[0], 52, 1.7f, 2.9f, 5, salvo: 5, gap: .1f);
            Gland(wasp.Guns[1], 28, .7f, 0, 1, Debuff.Suppress, duration: .7f);

            Caste("mobileshield2", "Herd nurse",
                "Spends shared salvage to mend the most injured nearby ground unit after three seconds out of combat.");
            Caste("mobilejammer2", "Brood incubator",
                "Hatches a permanent Cindermaw guard every 14 seconds for 63 shared salvage. Nurses feed first.");
            var crest = Caste("mobileradar2", "Echo fan",
                "Sensor arrays reveal radar contacts ahead of the herd and pierce stealth at close range.");
            crest.Omni = 17;

            var kite = Caste("airscout1", "Thermal spotter",
                "Tight-turning lookout with wide visual coverage. Its wing panels regenerate during patrols.");
            kite.Turn = 106;
            kite.Regen = .75f;
            var seer = Caste("airradar2", "Tide watcher",
                "Surveys the coast with airborne radar and listens for submerged contacts below its flight path.");
            seer.Sonar = 45;
            var moth = Caste("airscout3", "Veil seeker",
                "Long-range visual scout. Its close sensor sweep exposes hidden units on each pass.");
            moth.Omni = 27;
            var swift = Caste("fighter1", "Swarm escort",
                "Close escort with alternating dart launchers. Turns tightly to stay with the brood.");
            swift.Turn = 114;
            Gland(swift.Guns[0], 23, .6f, .55f, 2, power: 1);
            var wren = Caste("fighter2", "Carrion moth",
                "Hovers over wrecks on either side of a crossing and harvests them for the brood. Its sting suppresses surface targets.");
            wren.Role = Role.Gunship;
            wren.Speed = 12;
            wren.Turn = 185;
            wren.Accel = 9;
            wren.Altitude = 8;
            wren.Guns[0].Hits = Targets.Surface;
            wren.Guns[0].Arc = 360;
            Gland(wren.Guns[0], 22, 1.1f, 1.6f, 2, Debuff.Suppress, power: .64f, duration: 1.2f);
            var sun = Caste("fighter3", "Sun hunter",
                "Exposes aircraft with a close-range electrical discharge. Paired homing spines pursue fleeing aircraft.");
            Gun arc = new Gun { Kind = ShotKind.Disruptor, Hits = Targets.Air, Range = 29, Speed = 120,
                Arc = 115, Damage = 210, Reload = 1.4f, Splash = 1.3f, Debuff = Debuff.Expose };
            Gland(sun.Guns[0], 44, 1.35f, 1.9f, 2, linked: true, salvo: 2, gap: .1f, power: .62f);
            sun.Guns = new[] { sun.Guns[0], arc };
            var whelk = Caste("bomber1", "Pollen drifter",
                "Scatters a trail of three small pods. Their clouds suppress enemy fire without harming allied troops.");
            Gland(whelk.Guns[0], 24, 4.4f, 3.4f, 3, Debuff.Suppress, salvo: 3, gap: .1f, power: .86f);
            whelk.Guns[0].FriendlyFire = false;
            var pitch = Caste("bomber3", "Pitch dropper",
                "Sheds twin corrosive sacs over fortified positions. The broad initial blast also harms allies.");
            Gland(pitch.Guns[0], 33, 5.5f, 9, 2, Debuff.Corrode, linked: true, duration: 4);
            var brine = Caste("navalbomber2", "Salt skimmer",
                "Drops a heavy cyst that slows surface ships in a wide patch. Avoid friendly hulls.");
            Gland(brine.Guns[0], 29, 5, 4.5f, 1, Debuff.Slow, duration: 3);
            var nacre = Caste("torpedobomber2", "Deep fisher",
                "Tracks submerged prey with sonar and drops two linked swimmers that expose the target.");
            Gland(nacre.Guns[0], 34, 2.9f, 2, 2, Debuff.Expose, linked: true);
            var finch = Caste("gunship2", "Hover wasp",
                "Hovers over the fight and cycles through three downward quills. Repeated stings corrode armor.");
            Gland(finch.Guns[0], 25, .5f, 1.3f, 3, Debuff.Corrode, duration: 1.4f);
            Caste("transport1", "Sling moth",
                "Ferries two light passengers across cliffs and open water. Damaged panels regrow between trips.").Regen = 2;
            Caste("transport2", "Brood lifter",
                "Carries five slots including command rigs. A sonar fringe checks the landing area during ferry runs.").Sonar = 29;

            var fin = Caste("frigate1", "Shoal marker",
                "Marks surface targets with bursts of three spines. Paired air hooks protect the shoal.");
            Gland(fin.Guns[0], 41, 2.1f, 1.2f, 3, Debuff.Expose, salvo: 3, gap: .2f);
            Gland(fin.Guns[1], 26, 1.6f, .8f, 2, linked: true);
            var eel = Caste("submarine1", "Ambush eel",
                "Fast submerged hunter. Bites at short range and slows escaping ships.");
            eel.Speed *= 1.17f;
            Gland(eel.Guns[0], 31, 2.1f, .6f, 1, Debuff.Slow, duration: 1.6f);
            var glass = Caste("submarine2", "Ribbon hunter",
                "Alternates between three torpedo vents and tracks submerged prey beyond its attack range.");
            Gland(glass.Guns[0], 46, 1.9f, 1.4f, 3, salvo: 3, gap: .3f);
            var reef = Caste("destroyer2", "Mobile reef",
                "Harvests wrecks for the brood and heals nearby ships after combat. Paired cysts suppress shore defenses.");
            Gland(reef.Guns[0], 55, 2.7f, 3.7f, 2, Debuff.Suppress, linked: true);
            Gland(reef.Guns[1], 38, 1.9f, 1.3f, 2, salvo: 2);
            var coil = Caste("cruiser2", "Spine screen",
                "Tracks aircraft with a fan of spines. Separate systems intercept missiles and torpedoes.");
            Gland(coil.Guns[0], 52, 1.4f, 1.6f, 4, salvo: 4, gap: .1f);
            Gland(coil.Guns[3], 32, .9f, .9f, 2, Debuff.Slow, duration: .9f);
            var black = Caste("battleship3", "Brood anemone",
                "Spawns two temporary Gutter Eels on contact, then spends 38 shared salvage per clutch. The main volley slows ships while acid jets corrode armor.");
            black.Sonar = 59;
            black.Guns[0].Hits = Targets.Sea;
            black.Guns[0].FriendlyFire = false;
            black.Guns[0].Min = 0;
            Gland(black.Guns[0], 71, 3.2f, 5.7f, 4, Debuff.Slow, linked: true, duration: 2.8f);
            Gland(black.Guns[1], 49, .7f, 2, 2, Debuff.Corrode);
            Gland(black.Guns[2], 32, 1.4f, 2.8f, 3, salvo: 3);
            var smelt = Caste("battlecruiser3", "Pursuit ray",
                "Overtakes stragglers with a slowing bow volley. Twin torpedoes and a dorsal air fan cover the pursuit.");
            smelt.Turn = 78;
            Gland(smelt.Guns[0], 59, 1.7f, 3.3f, 2, Debuff.Slow, salvo: 2, duration: 1.6f);
            Gland(smelt.Guns[1], 44, 2, 2.8f, 2, linked: true);
            Gland(smelt.Guns[2], 39, 1.4f, 2.2f, 3, salvo: 3);
            var brood = Caste("carrier3", "Floating hatchery",
                "Grows aircraft and refuels returning flights. Linked air hooks slow attackers over the deck.");
            Gland(brood.Guns[0], 42, 1.9f, 2.6f, 3, Debuff.Slow, linked: true);
            var borough = Caste("missilesub3", "Deep vault",
                "Submerged strategic launch nest. Queue up to two warheads and choose their targets. Defensive torpedoes fire automatically.");
            Gland(borough.Guns[1], 33, 1.8f, 2.2f, 2, salvo: 2);
            Caste("mobilesonar2", "Listening polyp",
                "A distributed sonar array detects submerged contacts and reveals hidden enemies at close range.").Omni = 19;

            var walker = Caste("walker4", "Caldera titan",
                "Regenerates through heavy fire. Twin linked guns crush the front line. Dives to hunt ships and ruptures violently on death.");
            Gland(walker.Guns[0], 51, 1.7f, 8.2f, 2, linked: true);
            Gland(walker.Guns[1], 35, 1.7f, 5, 1, Debuff.Slow);
            var furnace = Caste("behemoth4", "Furnace crawler",
                "Pulls targets into a rolling barrage from four ports. A separate spine fan fends off aircraft.");
            Gland(furnace.Guns[1], 58, .9f, 7.4f, 4, salvo: 4, gap: .1f);
            Gland(furnace.Guns[2], 41, 1.3f, 4.5f, 3, salvo: 3);
            var crown = Caste("gunship4", "Sky nursery",
                "Hatches three short-lived Kiln Swifts on contact. Regrows the flight automatically for 30 shared salvage.");
            Gland(crown.Guns[0], 45, .9f, 8, 3, Debuff.Suppress, linked: true, salvo: 2, gap: .3f, duration: 1.3f);
            Gland(crown.Guns[1], 36, .6f, 0, 1);
        }

        static void CalderaAutocannon(Spec walker)
        {
            // Preserve the linked battery and submerged launcher in slots 0 and 1.
            var cannon = new Gun
            {
                Kind = ShotKind.Bolt, Hits = Targets.Surface, OffHand = true,
                Min = 12, Range = 40, Damage = 105, Speed = 62, Reload = 1,
                Salvo = 3, SalvoDelay = .1f, Traverse = 130, Bearing = -28, Arc = 64
            };
            walker.Guns = new[] { walker.Guns[0], walker.Guns[1], cannon };
            walker.Description = "Twin cannons and a left-hand autocannon that fires three-round bursts. Dives to hunt ships, regenerates out of combat and explodes on death.";
        }

        // Compare complete volleys at simulation cadence. Linked outlets divide the
        // event payload in CombatFire. Reserve some damage for control effects.
        static void Gland(Gun gun, float range, float reload, float radius, int barrels,
            Debuff effect = Debuff.None, bool linked = false, int salvo = 1, float gap = .2f,
            float power = .94f, float duration = 2.5f)
        {
            static int Ticks(float time) => Mathf.CeilToInt((time - .001f) / World.Dt);
            var oldCycle = Ticks(gun.Reload) + (gun.Salvo - 1) * Ticks(gun.SalvoDelay);
            var newCycle = Ticks(reload) + (salvo - 1) * Ticks(gap);
            gun.Damage *= power * gun.Salvo * newCycle / (oldCycle * salvo);
            gun.Range = range;
            gun.Reload = reload;
            gun.Splash = radius;
            gun.Barrels = barrels;
            gun.Linked = linked;
            gun.Salvo = salvo;
            gun.SalvoDelay = gap;
            gun.Debuff = effect;
            gun.Duration = duration;
        }
    }
}
