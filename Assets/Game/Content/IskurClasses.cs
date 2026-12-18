using System.Collections.Generic;

namespace Tide
{
    public static partial class Catalog
    {
        // v25 armaments are specified in final combat units, after the shared tier pass.
        // One linked discharge shares Damage. Each round of a ripple spends Damage again.
        internal static void IskurClasses(Dictionary<string, Spec> specs)
        {
            const Targets surface = Targets.Surface, air = Targets.Air, water = Targets.Sea | Targets.Sub;
            Spec Frame(string key, string type, string purpose, params Gun[] mounts)
            {
                var d = specs["2." + key];
                d.ClassName = type;
                d.Description = purpose;
                d.Guns = mounts;
                return d;
            }

            Gun Pulse(ShotKind kind, Targets hits, float reach, float power, float reload,
                float radius = 0, int ports = 1, bool linked = false, int shots = 1, float interval = .2f,
                Debuff effect = Debuff.None, float duration = 2.5f, float speed = 110, float turn = 0,
                float arc = 360, float min = 0, float spread = 0, bool blast = false, bool sweep = false)
                => new Gun
                {
                    Kind = kind, Hits = hits, Range = reach, Damage = power, Reload = reload,
                    Splash = radius, Barrels = ports, Linked = linked, Salvo = shots, SalvoDelay = interval,
                    Debuff = effect, Duration = duration, Speed = speed, Turn = turn, Arc = arc,
                    Min = min, Spread = spread, FriendlyFire = blast, Sweeping = sweep
                };

            Gun Intercept(ShotKind kind, float range, float delay) =>
                Pulse(kind, Targets.None, range, 1, delay, speed: kind == ShotKind.AntiTorpedo ? 94 : 137);

            Frame("commander", "Amphibious command station",
                "Builds on shore and underwater. Its designator makes the first target more vulnerable to follow-up fire.",
                Pulse(ShotKind.Beam, surface, 36, 52, 1.1f, effect: Debuff.Expose, duration: 1.5f));
            for (int tier = 1; tier <= 3; tier++)
            {
                Frame("engineer" + tier, "Hover fabricator",
                    "Crosses water to build, salvage and repair. A wide tool reach keeps the work area clear.");
                Frame("airengineer" + tier, "Airfield service rig",
                    "A surface builder supplied by air factories. Glides over water and reaches damaged aircraft from farther away.")
                    .Reach += 2;
                Frame("navalengineer" + tier, "Diving dock tender",
                    "Works on both sides of the shoreline. A sonar array watches for threats to new docks.")
                    .Sonar = 13 + tier * 5;
            }

            Frame("scout1", "Optical picket",
                "A fast, unarmed skim drone. Sight from either side of the water speeds up friendly precision fire.").Vision = 55;
            Frame("tank1", "Laser skater",
                "A small water-crossing frame that pulses twice a second. Keep its thin hull behind a screen.",
                Pulse(ShotKind.Beam, surface, 35, 13, .5f));
            var prism = Frame("arty1", "Target designator",
                "A wide optical baseline gives 680 m of sight. Tracking darts expose surface targets to the rest of the formation.",
                Pulse(ShotKind.Rocket, surface, 47, 6, 3.2f, effect: Debuff.Expose, duration: 3.6f, turn: 152));
            prism.Layer = Layer.Hover;
            Frame("aa1", "Air patrol skimmer",
                "Keeps up with skaters over water. Its paired airburst launchers fire in quick succession.",
                Pulse(ShotKind.Rocket, air, 30, 16, .8f, 1.1f, ports: 2, shots: 2, turn: 194)).Layer = Layer.Hover;
            Frame("tank2", "Shield raider",
                "Independent mounts pick separate targets. One fires from offshore while the short disruptor breaks shields.",
                Pulse(ShotKind.Beam, surface, 39, 38, .8f),
                Pulse(ShotKind.Disruptor, surface, 26, 29, 1, 1.6f, effect: Debuff.Suppress, duration: .9f));
            Frame("heavy2", "Laser outrider",
                "A long pulse slows a fleeing target. Maintains 490 m reach on the move and reloads faster with direct sight.",
                Pulse(ShotKind.Beam, surface, 49, 232, 1.8f, 1.4f, effect: Debuff.Slow, duration: 1.2f));
            Frame("heavy3", "Shielded pulse battery",
                "A personal shield protects two independent surface batteries. Staggered bursts cover the long-range emitter. A third mount watches the sky.",
                Pulse(ShotKind.Beam, surface, 57, 344, 1.4f, 2.9f),
                Pulse(ShotKind.Bolt, surface, 33, 43, .8f, 2.1f, ports: 3, shots: 3, interval: .1f, speed: 127),
                Pulse(ShotKind.Rocket, air, 28, 165, 1, 2, ports: 2, linked: true, turn: 161));
            Frame("arty2", "Ripple mortar",
                "Three high arcs land in sequence and suppress a small area. Fires on radar contacts or ground orders, even while moving.",
                Pulse(ShotKind.Shell, surface, 76, 76, 3.2f, 3.2f, ports: 3, shots: 3, interval: .3f,
                    effect: Debuff.Suppress, duration: 1.8f, speed: 63, min: 12, spread: .24f, blast: true));
            Frame("aa2", "Beam screen",
                "An instant flash checks a fast aircraft. A separate interceptor covers the column against incoming missiles.",
                Pulse(ShotKind.Beam, air, 41, 97, 1, 1.3f, effect: Debuff.Slow, duration: .8f),
                Intercept(ShotKind.AntiMissile, 16, 2.4f));
            Frame("aa3", "Area denial array",
                "Four launch cells ripple across distant aircraft. A separate pair fires together into nearby groups.",
                Pulse(ShotKind.Rocket, air, 63, 151, 1.7f, 4.7f, ports: 4, shots: 4, turn: 197),
                Pulse(ShotKind.Rocket, air, 32, 129, .6f, 1.7f, ports: 2, linked: true, turn: 225));
            var canopy = Frame("mobileshield2", "Shield canopy",
                "A hovering screen absorbs fire over land or water. It can keep pace with a group of skaters.");
            canopy.Speed = 5.4f;
            canopy.Accel = canopy.Speed * 1.65f;
            Frame("mobileradar2", "Radar picket",
                "Finds contacts at 910 m for the ripple mortars. Close optical sight also speeds up precision fire.").Vision = 46;
            Frame("mobilejammer2", "Decoy projector",
                "Projects false returns around the column. Its low radar signature makes the source hard to find.").Stealth = true;

            Frame("airscout1", "Survey kite",
                "Fast, unarmed overflight. Shares sight with land and naval batteries on each pass.").Vision = 63;
            Frame("airradar2", "Airborne relay",
                "Searches for distant contacts. An enlarged optical array gives the formation direct sight inside 610 m.").Vision = 61;
            Frame("airscout3", "Stealth mapping wing",
                "A long-endurance observer with a small radar signature and 860 m of direct sight.").Vision = 86;
            Frame("fighter1", "Interceptor drone",
                "The paired launch rails fire together from beyond most patrol ranges.",
                Pulse(ShotKind.Rocket, air, 32, 35, 1.2f, ports: 2, linked: true, speed: 97, turn: 188, arc: 126));
            var umbrella = Frame("fighter2", "Radar deception drone",
                "Masks nearby allies on enemy radar and projects two moving false contacts. It also intercepts missiles and suppresses aircraft.",
                Pulse(ShotKind.Rocket, air, 41, 61, 1.2f, 1.2f, ports: 2, shots: 2, effect: Debuff.Suppress,
                    duration: 1.2f, speed: 106, turn: 214),
                Intercept(ShotKind.AntiMissile, 21, 1.9f));
            umbrella.Role = Role.AA;
            umbrella.Speed = 12.2f;
            umbrella.Accel = 8.5f;
            umbrella.Turn = 135;
            umbrella.Altitude = 10;
            umbrella.Jamming = 23;
            Frame("fighter3", "High-altitude laser",
                "Fires one focused shot at long range. A narrow splash limits collateral damage in a dogfight.",
                Pulse(ShotKind.Beam, air, 52, 485, 1.3f, 1.7f, arc: 151)).Altitude = 19;
            Frame("bomber1", "Marking wing",
                "One light strike exposes a cluster of ground targets for the next wave.",
                Pulse(ShotKind.Bomb, surface, 24, 98, 4.5f, 3.3f, effect: Debuff.Expose, duration: 4,
                    speed: 22, arc: 160, spread: .61f, blast: true));
            Frame("navalbomber2", "Harbor interdiction wing",
                "Paired release bays drop a single synchronized spread on surface ships and floating factories.",
                Pulse(ShotKind.Bomb, Targets.Sea, 30, 544, 4.5f, 3.5f, ports: 2, linked: true,
                    speed: 31, arc: 160, spread: .59f, blast: true));
            Frame("bomber3", "Precision strike wing",
                "One concentrated strike against industry. The blast suppresses nearby defenders and can hit allies.",
                Pulse(ShotKind.Bomb, surface, 38, 1340, 5.3f, 5.7f, effect: Debuff.Suppress, duration: 3.7f,
                    speed: 26, arc: 160, spread: .23f, blast: true));
            Frame("torpedobomber2", "Submarine picket wing",
                "Finds submerged targets with onboard sonar. Paired releases slow ships trying to escape.",
                Pulse(ShotKind.Torpedo, water, 36, 369, 3, 2.4f, ports: 2, linked: true, effect: Debuff.Slow,
                    duration: 2, speed: 30, turn: 131, arc: 170)).Sonar = 39;
            Frame("gunship2", "Disruption platform",
                "Hovers over a landing zone. A ventral disruptor tears into shields and a dorsal interceptor protects the landing.",
                Pulse(ShotKind.Disruptor, surface, 35, 86, .7f, 2.1f),
                Intercept(ShotKind.AntiMissile, 19, 2.2f));
            Frame("transport1", "Twin sling",
                "A three-fan carrier with two light cargo slots. Its optical sensors scout the landing site.").Vision = 43;
            Frame("transport2", "Shielded air crane",
                "A five-slot ferry for heavier cargo and commanders. A personal shield protects the approach.").Shield = 118;
            specs["2.transport2"].Recharge = 8;

            Frame("frigate1", "Littoral illuminator",
                "Surface pulses mark the next target for the flotilla. Twin launch rails alternate against aircraft.",
                Pulse(ShotKind.Beam, surface, 48, 39, 1.5f, effect: Debuff.Expose, duration: 1.3f),
                Pulse(ShotKind.Rocket, air, 25, 14, .8f, ports: 2, turn: 153));
            Frame("submarine1", "Sonar ambusher",
                "A wide passive screen covers the pickets. Both bow tubes fire together in a single ambush.",
                Pulse(ShotKind.Torpedo, water, 44, 240, 2.8f, ports: 2, linked: true, speed: 28, turn: 118));
            Frame("submarine2", "Torpedo pursuit sled",
                "Three rapid launches slow distant quarry. A separate interceptor hunts returning torpedoes.",
                Pulse(ShotKind.Torpedo, water, 55, 204, 2.4f, 2.1f, ports: 3, shots: 3, interval: .3f,
                    effect: Debuff.Slow, duration: 1.5f, speed: 35, turn: 143),
                Intercept(ShotKind.AntiTorpedo, 17, 2.6f));
            Frame("destroyer2", "Shoreline laser platform",
                "Fires a precise pulse inland. At sea two alternating waterline tubes keep submarines at bay.",
                Pulse(ShotKind.Beam, surface, 69, 297, 1.7f, 1.8f, arc: 2 * BowClearance),
                Pulse(ShotKind.Torpedo, water, 46, 116, 1, 1.7f, ports: 2, speed: 32, turn: 125, arc: 180));
            Frame("cruiser2", "Fleet interceptor",
                "Independent systems cover aircraft, missiles and torpedoes. A short-range disruptor protects the stern.",
                Pulse(ShotKind.Rocket, air, 61, 111, 1.5f, 2.4f, ports: 3, shots: 3, turn: 200),
                Intercept(ShotKind.AntiMissile, 26, 1), Intercept(ShotKind.AntiTorpedo, 19, 1.3f),
                Pulse(ShotKind.Disruptor, surface, 31, 86, 1.4f, 1.6f));
            Frame("battlecruiser3", "Fast shield breaker",
                "A disruptor weakens a group of shielded targets. Paired torpedoes and a separate laser cover sea and air.",
                Pulse(ShotKind.Disruptor, surface, 67, 593, 1.2f, 5.2f, arc: 2 * BowClearance),
                Pulse(ShotKind.Torpedo, water, 41, 493, 1.8f, 3.6f, ports: 2, linked: true, speed: 35, turn: 138, arc: 180),
                Pulse(ShotKind.Beam, air, 42, 167, .8f, 1.7f));
            var director = Frame("battleship3", "Fleet shield projector",
                "A floating shield covers the fleet. A broad disruptor pulse suppresses nearby groups while three independent mounts guard the perimeter.",
                Pulse(ShotKind.Disruptor, surface, 77, 728, 2.2f, 7.6f, effect: Debuff.Suppress, duration: 2f),
                Pulse(ShotKind.Bolt, surface, 39, 101, .4f, 2.5f, ports: 2, speed: 116, arc: 2 * BowClearance),
                Pulse(ShotKind.Rocket, air, 37, 128, 1.2f, 2.9f, ports: 2, shots: 2, turn: 163),
                Intercept(ShotKind.AntiTorpedo, 22, 1.6f));
            director.Shield = 2700;
            director.Recharge = 103;
            director.Drain = 75;
            director.Bubble = 19;
            director.HP -= 1450;
            director.Vision = 64;
            Frame("carrier3", "Hydrofoil airfield",
                "A suspended flight deck builds aircraft and refuels nine at once. Paired launchers on the port float defend the runway.",
                Pulse(ShotKind.Rocket, air, 46, 198, 1.3f, 2.5f, ports: 2, linked: true, shots: 2, turn: 159));
            var strategic = specs["2.missilesub3"].Guns[0];
            Frame("missilesub3", "Submerged launch station",
                "Carries two strategic rounds for manual launch. A defensive torpedo slows pursuing ships.",
                strategic, Pulse(ShotKind.Torpedo, water, 36, 312, 2, 3.8f, effect: Debuff.Slow, speed: 32, turn: 119));
            Frame("mobilesonar2", "Hydrophone screen",
                "Wide optics and sonar share contacts automatically. An interceptor protects nearby hulls from torpedoes.",
                Intercept(ShotKind.AntiTorpedo, 18, 2.6f));

            Frame("ark4", "Hover shipyard",
                "Builds ships on open water. A sweeping laser, separate disruptor and three air defense cells cover the shielded yard.",
                Pulse(ShotKind.Beam, surface, 75, 2210, 1.2f, 8.8f, arc: 2 * CrawlerClearance, sweep: true),
                Pulse(ShotKind.Disruptor, surface, 58, 1145, 1.1f, 8.1f, effect: Debuff.Suppress, duration: 1.3f),
                Pulse(ShotKind.Rocket, air, 61, 402, 1.1f, 5.1f, ports: 3, shots: 3, turn: 178));
            Frame("flyingcarrier4", "Airborne expedition base",
                "An airborne factory, ferry and refueling deck. A sweeping laser clears the landing site under a four-cell air screen.",
                Pulse(ShotKind.Beam, surface, 36, 1110, .4f, 10.4f, speed: 150, sweep: true),
                Pulse(ShotKind.Rocket, air, 52, 391, 1.1f, 5.8f, ports: 4, shots: 4, turn: 181));
            specs["2.silo4"].Description = "Improves the automatic reload bonus on visible targets from 8% to 18% for allied Iskur precision batteries.";
        }
    }
}
