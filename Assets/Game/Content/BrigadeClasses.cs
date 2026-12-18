using System;
using System.Collections.Generic;

namespace Tide
{
    public static partial class Catalog
    {
        // Internal roles still select factories, targeting and order handling. Classes describe
        // the field jobs of these machines, including how they help the rest of the swarm.
        internal static void BrigadeClasses(Dictionary<string, Spec> specs)
        {
            Spec Caste(string id, string name, string use)
            {
                Spec unit = specs["1." + id];
                unit.ClassName = name;
                unit.Description = use;
                return unit;
            }

            // Price a new firing cycle against the inherited tier budget. Reload starts on
            // the last round of a burst. Linked outlets share that round's damage.
            float Cycle(Gun gun) => MathF.Ceiling(gun.Reload / World.Dt) +
                (gun.Salvo - 1) * MathF.Ceiling(gun.SalvoDelay / World.Dt);

            Gun Rack(Spec unit, int slot, int tubes, bool linked, float range, float radius, float reload,
                int burst = 1, float delay = .2f, Debuff effect = Debuff.None, float duration = 2.5f, float budget = 1)
            {
                Gun gun = unit.Guns[slot];
                float rate = gun.Damage * gun.Salvo / Cycle(gun);
                gun.Barrels = tubes;
                gun.Linked = linked;
                gun.Range = range;
                gun.Splash = radius;
                gun.Reload = reload;
                gun.Salvo = burst;
                gun.SalvoDelay = delay;
                gun.Debuff = effect;
                gun.Duration = duration;
                gun.Damage = rate * Cycle(gun) / burst * budget;
                return gun;
            }

            void Split(Spec unit, int slot, float fraction)
            {
                Gun source = unit.Guns[slot];
                int next = unit.Guns.Length;
                Array.Resize(ref unit.Guns, next + 1);
                unit.Guns[next] = new Gun
                {
                    Kind = source.Kind, Range = source.Range, Hits = source.Hits,
                    Speed = source.Speed, Turn = source.Turn, Salvo = source.Salvo,
                    Reload = source.Reload, SalvoDelay = source.SalvoDelay,
                    Damage = source.Damage * fraction
                };
                source.Damage *= 1 - fraction;
            }

            Spec marshal = Caste("commander", "Hive marshal",
                "Amphibious builder and radar picket. Paired marker rockets expose targets for the swarm. Can dive.");
            Rack(marshal, 0, 2, true, 33, .7f, 1.7f, effect: Debuff.Expose, duration: 1.3f, budget: .9f);

            for (int i = 1; i <= 3; i++)
            {
                string work = " Builds, repairs and reclaims. A surfaced Cutwater speeds coastal Brood Cell construction.";
                Caste("engineer" + i, "Field builder", "Amphibious field crew with articulated tools." + work);
                Spec rig = Caste("airengineer" + i, "Airfield crew",
                    "Amphibious ground crew from the Aerie. Quick to reach forward sites. Use a transport for flight." + work);
                rig.Speed *= 1.1f;
                rig.Accel = rig.Speed * 2;
                Caste("navalengineer" + i, "Pier weaver", "Long-reach amphibious dock crew with sonar." + work).Sonar = 14 + 4 * i;
            }
            specs["1.cell"].Description =
                "Produces Latches and Needlebacks at normal cost. A nearby Latch, Night Braid or active Cross Current boosts production by 50%.";
            specs["1.missile4"].Description =
                "Connects all your Brood Cells while powered. Each works 50% faster at normal unit cost. Local relays give no further bonus.";
            Spec latch = Caste("scout1", "Relay rover",
                "Fast amphibious spotter. Automatically speeds production at Brood Cells within 300 m by 50%, even in motion.");
            latch.Accel *= 1.45f;
            latch.Turn = 210;

            Spec needle = Caste("tank1", "Pack runner",
                "Fast four-wheel escort with alternating darts. Two more Needlebacks within 140 m increase damage by 20%.");
            Rack(needle, 0, 2, false, 28, .45f, 1.3f, 2, .1f).Turn = 145;
            needle.Accel *= 1.35f;
            needle.Turn = 205;
            Spec kite = Caste("arty1", "Snare mortar",
                "Lobs a slowing charge over the pack. Can fire on the move. Keep escorts inside its blind spot.");
            Rack(kite, 0, 1, false, 50, 2.9f, 3.3f, effect: Debuff.Slow, duration: 1.6f, budget: .88f).Spread = 2.3f;
            Spec wisp = Caste("aa1", "Sky chaser",
                "Keeps pace with pack runners. Alternates fast homing shots against lone aircraft.");
            Rack(wisp, 0, 2, false, 28, 0, .5f).Turn = 154;
            wisp.Accel *= 1.35f;

            Spec skim = Caste("tank2", "Reed ambusher",
                "Stealthy amphibious scout on tracks. Paired rockets fire together to corrode surface targets. Its sonar finds submerged threats.");
            Rack(skim, 0, 2, true, 32, 1.6f, 1.5f, effect: Debuff.Corrode, duration: 1.9f, budget: .91f);
            skim.Turn = 190;
            Spec guard = Caste("heavy2", "Armored escort",
                "Absorbs 40% of hostile damage to nearby T1 ground units within 120 m. Twin independent mounts cover the pack at rest and in motion.");
            Split(guard, 0, .4f);
            Rack(guard, 0, 2, true, 39, 1.8f, 1.8f);
            Rack(guard, 1, 1, false, 31, .9f, .9f, effect: Debuff.Suppress, duration: .8f, budget: .85f);
            Spec dogleg = Caste("arty2", "Tracked siege battery",
                "Fires a ripple of four high-arc rockets while stopped. Suppresses clustered enemies. Blasts can hit allies.");
            Rack(dogleg, 0, 4, false, 75, 3.1f, 3.4f, 4, .3f, Debuff.Suppress, 1.5f, .92f).Min = 16;
            Spec stitch = Caste("aa2", "Tether wasp",
                "Linked tracking pods slow aircraft on approach so the rest of the screen can catch them.");
            Rack(stitch, 0, 2, true, 39, 1.2f, 1.2f, effect: Debuff.Slow, duration: 1.1f, budget: .92f);
            Spec trip = Caste("aa3", "Tracked air screen",
                "Six sequential skyburst tubes cover a wide area. A separate beam hunts aircraft that slip through.");
            Rack(trip, 0, 6, false, 56, 4, 1.6f, 6, .1f, budget: .96f);
            Rack(trip, 1, 1, false, 27, .9f, .4f);
            Spec raker = Caste("heavy3", "Pack carrier",
                "Stealth pack carrier. Holds three Needlebacks. A staggered barrage and an independent air screen cover the drop.");
            Rack(raker, 0, 3, false, 46, 4.3f, 1.2f, 3, .3f);
            Rack(raker, 1, 2, true, 28, 2.3f, 1.1f);
            Spec silk = Caste("mobileshield2", "Canopy weaver",
                "Amphibious escort. Trades shield depth for a wider canopy over the pack. Needs continuous power.");
            silk.Bubble = 9.5f;
            silk.Shield *= .9f;
            silk.Speed = 5.4f;
            Caste("mobileradar2", "Rotating radar array",
                "Tall mobile receiver. Maps contacts for indirect fire and keeps pace with the pack. Needs power.").Speed = 6.1f;
            Caste("mobilejammer2", "Mobile decoy array",
                "Mirrors up to four nearby ground units on hostile radar while moving or idle. Visual scouting or loss of power ends the deception.").Speed = 6.1f;

            Caste("airscout1", "Mayfly spotter",
                "Unarmed, fast-turning visual scout for a first pass over hostile territory.").Turn = 115;
            Caste("airradar2", "Listening wing",
                "Forward-swept radar array. Maps distant contacts from above the pack. Unarmed and power dependent.").Fuel *= 1.12f;
            Caste("airscout3", "Relay moth",
                "Stealth radar scout. While cruising within 900 m, automatically speeds Brood Cell production by 50%.").Turn = 96;
            Spec knife = Caste("fighter1", "Gnat pursuer",
                "Fast-turning pursuit craft. Alternating trackers catch individual aircraft at close range.");
            Rack(knife, 0, 2, false, 24, 0, .7f).Arc = 138;
            knife.Turn = 128;
            // The Aerie trades high-tier pursuit for mobile fleet protection.
            Spec black = Caste("fighter2", "Sky trap",
                "Hovers over the column. A rotating pair of tracking pods slows aircraft. A separate interceptor swats incoming missiles.");
            black.Role = Role.Gunship;
            black.Speed = 14.6f;
            black.Accel = 9;
            black.Turn = 172;
            black.Altitude = 10;
            Rack(black, 0, 2, true, 36, 1.1f, 1.4f, effect: Debuff.Slow, duration: 1.1f, budget: .9f).Arc = 360;
            Array.Resize(ref black.Guns, 2);
            black.Guns[1] = new Gun { Kind = ShotKind.AntiMissile, Hits = Targets.None,
                Range = 19, Speed = 119, Reload = 1.55f, Damage = 1 };
            Spec splinter = Caste("fighter3", "Veil escort",
                "Conceals the flotilla from radar. A dorsal disruptor suppresses aircraft while sonar and linked torpedoes hunt ships and divers below.");
            splinter.Role = Role.Gunship;
            splinter.Speed = 13.2f;
            splinter.Accel = 8;
            splinter.Turn = 144;
            splinter.Altitude = 11;
            splinter.Veil = 16;
            splinter.Drain = 29;
            splinter.Sonar = 39;
            Split(splinter, 0, .35f);
            Gun pulseHead = Rack(splinter, 0, 1, false, 38, 1.7f, .9f, effect: Debuff.Suppress, duration: 1.2f, budget: .86f);
            pulseHead.Kind = ShotKind.Disruptor;
            pulseHead.Arc = 360;
            Gun keel = Rack(splinter, 1, 2, true, 32, 3.9f, 2.4f);
            keel.Kind = ShotKind.Torpedo;
            keel.Hits = Targets.Sea | Targets.Sub;
            keel.Speed = 32;
            keel.Turn = 136;
            Spec cricket = Caste("bomber1", "Dust dropper",
                "Drops a wide suppressive charge over the front line. Keep allies clear of the blast.");
            Rack(cricket, 0, 1, false, 25, 3.9f, 4.8f, effect: Debuff.Suppress, duration: 2, budget: .86f);
            Spec skimmer = Caste("navalbomber2", "Wake breaker",
                "Lays three charges in a line across surface ships and floating yards. Blasts can hit allies.");
            Rack(skimmer, 0, 3, false, 30, 3.3f, 4.3f, 3, .2f).Spread = .6f;
            Spec seam = Caste("bomber3", "Breach moth",
                "Stealth craft. Drops a linked pair of corrosive charges over a wide area. Keep allies clear.");
            Rack(seam, 0, 2, true, 33, 8, 5.2f, effect: Debuff.Corrode, duration: 3, budget: .93f);
            Spec rain = Caste("gunship2", "Hunting hornet",
                "Hovers over the pack and sweeps separate surface targets with independent chin pods.");
            Split(rain, 0, .45f);
            Rack(rain, 0, 2, false, 31, 1.7f, .7f, 2, .1f);
            Rack(rain, 1, 1, false, 28, 1.5f, .5f);
            Spec hook = Caste("torpedobomber2", "Diving hook",
                "Sonar-guided strike craft. Paired charges slow ships and submerged targets. Cannot attack inland.");
            Rack(hook, 0, 2, true, 35, 2.1f, 3, effect: Debuff.Slow, duration: 2, budget: .93f);
            Caste("transport1", "Sling fly", "Four lift fans carry two light slots. Ferry workers over cliffs or water.").Turn = 118;
            Caste("transport2", "Cradle fly", "Six lift fans carry five slots, including a commander. Use ferry orders for repeated crossings.").Accel *= 1.24f;

            Spec wake = Caste("frigate1", "Pond skater",
                "Fast surface picket. Two burst tubes mark threats for the flotilla. A rear pod covers aircraft.");
            Rack(wake, 0, 2, false, 40, .7f, 2, 2, .2f, Debuff.Expose, 1.4f, .91f);
            Rack(wake, 1, 1, false, 26, .45f, 1.1f);
            wake.Turn = 91;
            Spec drowse = Caste("submarine1", "Diving louse",
                "Stealth sonar picket. Alternates light tracking charges against ships and submerged contacts.");
            Rack(drowse, 0, 2, false, 37, .65f, 2);
            Spec knifeSub = Caste("submarine2", "Scissor diver",
                "Stealth hunter. Linked torpedoes corrode ships and submerged contacts picked up by its long-range sonar.");
            Rack(knifeSub, 0, 2, true, 50, 1.9f, 2.6f, effect: Debuff.Corrode, duration: 2.1f, budget: .92f);
            knifeSub.Turn = 82;
            Caste("mobilesonar2", "Hydrophone raft",
                "Unarmed listening raft with widely spaced receivers. Maps submerged contacts ahead of the flotilla.").Sonar = 118;
            Spec cut = Caste("destroyer2", "Tracked landing craft",
                "Amphibious assault platform. Can dive. While afloat within 260 m, speeds Brood Cell construction by 50%.");
            Rack(cut, 0, 3, false, 57, 2.2f, 2, 3, .2f);
            Rack(cut, 1, 2, false, 42, 1.6f, 1.3f);
            Spec flicker = Caste("cruiser2", "Screen raft",
                "Linked skyburst racks cover the formation. Separate interceptors defend against missiles and torpedoes.");
            Rack(flicker, 0, 3, true, 56, 2, 1.8f);
            Rack(flicker, 3, 2, false, 35, 1.7f, 1);
            Spec thunder = Caste("battleship3", "Tidal cordon",
                "Heavy amphibious blockade platform on tracks. Ripple rockets suppress landings. Heavy torpedoes control the channel. Air and surface pods cover the crossing.");
            thunder.Role = Role.Destroyer;
            thunder.Layer = Layer.Amphibious;
            thunder.Sonar = 67;
            thunder.Turn = 71;
            Split(thunder, 0, .42f);
            Gun denial = Rack(thunder, 0, 6, false, 78, 5.9f, 2.9f, 6, .2f, Debuff.Suppress, 1.4f, .94f);
            denial.Kind = ShotKind.Rocket;
            denial.Min = 7;
            denial.Speed = 74;
            denial.Turn = 98;
            denial.FriendlyFire = false;
            denial.Spread = 1.2f;
            Rack(thunder, 1, 2, true, 39, 3.2f, 1.1f);
            Rack(thunder, 2, 2, false, 36, 2.4f, 1.1f, 2, .1f);
            Gun salvo = Rack(thunder, 3, 3, true, 59, 4.8f, 2.4f);
            salvo.Kind = ShotKind.Torpedo;
            salvo.Hits = Targets.Sea | Targets.Sub;
            salvo.Arc = 180;
            salvo.Speed = 38;
            salvo.Turn = 147;
            Spec pulse = Caste("battlecruiser3", "Pincer foil",
                "Fast foil. Linked rockets slow surface targets while torpedoes and an air screen cover the pursuit.");
            Rack(pulse, 0, 3, true, 64, 4.1f, 2.2f, effect: Debuff.Slow, duration: 1.6f, budget: .91f);
            Rack(pulse, 1, 2, false, 45, 3.9f, 1.4f);
            Rack(pulse, 2, 2, false, 42, 2.2f, 1.6f, 2, .1f);
            pulse.Turn = 76;
            Spec tender = Caste("carrier3", "Roost tender",
                "Forward air factory and seven-place staging deck. Alternating air defenses cover returning aircraft.");
            Rack(tender, 0, 3, false, 45, 2.4f, 1.4f, 3, .3f);
            Spec telegram = Caste("missilesub3", "Abyss courier",
                "Stealth strategic platform with two magazine slots. Build ammunition and choose launch targets. Twin torpedoes defend it automatically.");
            Rack(telegram, 1, 2, true, 37, 4, 2);
            Spec estuary = Caste("walker4", "Estuary queen",
                "Cloaked four-legged ambusher. Six staggered rockets, a shield disruptor and linked torpedoes. Can dive.");
            Rack(estuary, 0, 6, false, 62, 8.9f, 1.4f, 6, .1f);
            Rack(estuary, 1, 1, false, 44, 7, 1.3f, effect: Debuff.Expose, duration: 1.2f, budget: .89f);
            Rack(estuary, 2, 2, true, 46, 8, 1.4f);
            Spec below = Caste("carrier4", "Diving hive",
                "Submersible air factory with fourteen staging slots. Surface to produce aircraft. A wide torpedo screen protects the hive underwater.");
            Rack(below, 0, 4, false, 63, 12, 1, 4, .1f);
            Rack(below, 1, 3, true, 57, 21, 1.5f, effect: Debuff.Slow, duration: 1, budget: .92f);
        }
    }
}
