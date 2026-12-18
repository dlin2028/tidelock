using System;
using System.Collections.Generic;

namespace Tide
{
    public static partial class Catalog
    {
        // V25. Keep the procurement slot and price, but equip the expeditionary force
        // after tier scaling so a point weapon can actually have a point impact.
        internal static void GeuClasses(Dictionary<string, Spec> specs)
        {
            Spec Class(string id, string name, string description)
            {
                Spec spec = specs["0." + id];
                spec.ClassName = name;
                spec.Description = description;
                return spec;
            }

            var grant = Class("commander", "Forward command post",
                "Builds, dives and holds the line. Its short bursts suppress return fire.");
            GeuFire(grant.Guns[0], 32, 0, 1, 2, 1.1f, .2f, effect: Debuff.Suppress, duration: .7f, share: .95f);

            for (int i = 1; i <= 3; i++)
            {
                string land = i == 1 ? "Field workshop" : i == 2 ? "Armored dozer" : "Bridge erector";
                string air = i == 1 ? "Airfield tug" : i == 2 ? "Flight line crane" : "Gantry tractor";
                string sea = i == 1 ? "Shore tractor" : i == 2 ? "Salvage pontoon" : "Dockside crane";
                Class("engineer" + i, land, "Builds on land. Repairs nearby armor between jobs, even on the move. Park to receive tows.");
                Class("airengineer" + i, air, "Land builder from air factories. Repairs nearby armor between jobs. Park to receive tows.");
                Class("navalengineer" + i, sea, "Crosses the seabed to build coastal bases. Repairs nearby ships between jobs.");
            }
            var waymark = Class("scout1", "4×4 recon buggy", "Fast, unarmed observer. Tracks exposed approaches ahead of the mortar teams.");
            waymark.Turn = 185;
            waymark.Accel *= 1.28f;
            var hearth = Class("tank1", "8×8 patrol gun", "Alternates two autocannons on the move. A Stone Regiment nearby speeds up reloading.");
            GeuFire(hearth.Guns[0], 28, 0, 2, 1, .8f);
            hearth.Turn = 155;
            hearth.Accel *= 1.18f;
            var barrow = Class("arty1", "Mortar half-track", "Drops two bombs in quick succession over cover. Keep a screen inside the minimum range.");
            GeuFire(barrow.Guns[0], 51, 2.45f, 2, 2, 3.1f, .4f);
            barrow.Guns[0].Spread = 1.85f;
            var clearspan = Class("aa1", "Flak buggy", "Three alternating barrels cover passing aircraft. Travels with the first patrols.");
            GeuFire(clearspan.Guns[0], 27, .75f, 3, 3, .95f, .1f);

            var marshline = Class("tank2", "Diving troop carrier", "Ferries two light T1 units along the seabed. Suppresses defenders on landing.");
            GeuFire(marshline.Guns[0], 32, 1.3f, 1, 3, 1.6f, .2f, effect: Debuff.Suppress, duration: 1, share: .94f);
            var lockplate = Class("heavy2", "Breach plow", "Fires both main barrels together. An independent close defense gun covers the plow.");
            Gun plow = lockplate.Guns[0];
            lockplate.Guns = new[] { plow, new Gun { Kind = ShotKind.Bolt, Speed = 83, Damage = plow.Damage, Reload = plow.Reload, Salvo = plow.Salvo } };
            GeuFire(plow, 36, 2.25f, 2, 1, 1.7f, linked: true, share: .8f);
            GeuFire(lockplate.Guns[1], 24, 0, 1, 3, .85f, .1f, share: .2f);
            lockplate.Turn = 101;
            var rails = Class("arty2", "Rocket train", "Stops to ripple six rockets across a position. Keep friendly troops clear of the impact area.");
            Gun rack = rails.Guns[0];
            rack.Kind = ShotKind.Rocket;
            rack.Turn = 0;
            rack.Spread = 3.1f;
            GeuFire(rack, 71, 3.7f, 6, 6, 3.4f, .2f);
            var airgap = Class("aa2", "Missile half-track", "Four launch rails fire in succession to catch fast aircraft. Shields the supply route.");
            GeuFire(airgap.Guns[0], 41, 1.25f, 4, 4, 1.5f, .2f);
            Class("mobileshield2", "Recovery truck", "Repairs nearby armor while empty. Load a damaged vehicle for automatic delivery to a parked Rivet or local recovery.");
            Class("mobileradar2", "Survey mast", "Tracks distant contacts for long-range rocket teams. Escort the exposed radar mast.");
            var crosswire = Class("mobilejammer2", "Missile defense truck",
                "Intercepts incoming rockets and tactical missiles within 200 m. Travels with the convoy.");
            crosswire.Jamming = 0;
            crosswire.Guns = new[] { new Gun { Kind = ShotKind.AntiMissile, Hits = Targets.None,
                Speed = 128, Range = 20, Reload = 1.4f, Damage = 1, Barrels = 2 } };

            var stone = Class("heavy3", "Fire control crawler",
                "Marks targets for extra damage. Hearth and Lockplate reload 25% faster within 240 m. Extra leaders give no further bonus.");
            GeuFire(stone.Guns[0], 45, 3.4f, 2, 2, 1.45f, .3f, effect: Debuff.Expose, duration: 1.3f, share: .9f);
            GeuFire(stone.Guns[1], 27, 1.65f, 2, 1, 1.2f, linked: true);
            var sky = Class("aa3", "Air defense battery", "Long-range missiles alternate across six rails. Twin rapid-fire guns engage aircraft at close range.");
            GeuFire(sky.Guns[0], 59, 3.4f, 6, 6, 1.8f, .1f);
            sky.Guns[1].Kind = ShotKind.Bolt;
            GeuFire(sky.Guns[1], 32, 1.9f, 2, 1, .4f, linked: true);

            Class("airscout1", "Observation drone", "Twin-boom visual scout. Turns tightly above a patrol route.");
            specs["0.airscout1"].Turn = 111;
            Class("airradar2", "Early warning plane", "Rotating radar covers an advancing air group. Keep an escort close by.");
            var glacier = Class("airscout3", "Aerial tanker",
                "Shares fuel with the lowest-fuel aircraft within 240 m in flight. Keeps a quarter tank for the return trip.");
            glacier.Fuel = 450;
            glacier.Vision = 51;
            glacier.Speed = 24;
            glacier.Accel = 13;
            glacier.Turn = 67;
            var spar = Class("fighter1", "Picket interceptor", "Patrols the near airspace. Fires one guided missile at a time from alternating rails.");
            GeuFire(spar.Guns[0], 28, 0, 2, 1, .8f);
            var wingrail = Class("fighter2", "Electronic escort", "Projects false contacts around a strike group. Paired light missiles slow pursuing aircraft.");
            wingrail.Jamming = 42;
            wingrail.Drain = 24;
            GeuFire(wingrail.Guns[0], 35, 1.05f, 2, 1, 1.25f, linked: true, effect: Debuff.Slow, duration: .95f, share: .62f);
            var vigil = Class("fighter3", "Fleet interceptor", "Four staggered long-range missiles and an independent close-range cannon cover separate contacts.");
            Gun intercept = vigil.Guns[0];
            vigil.Guns = new[] { intercept, new Gun { Kind = ShotKind.Bolt, Speed = 141, Hits = Targets.Air, Arc = 115,
                Damage = intercept.Damage, Reload = intercept.Reload, Salvo = intercept.Salvo } };
            GeuFire(intercept, 48, 2.45f, 4, 4, 1.25f, .1f, share: .83f);
            GeuFire(vigil.Guns[1], 23, 0, 1, 2, .52f, .1f, share: .17f);
            var iron = Class("bomber1", "Close support plane", "Drops two bombs in a line across light positions. Keep friendly patrols outside its path.");
            GeuFire(iron.Guns[0], 24, 3.4f, 2, 2, 4.6f, .2f);
            var harbor = Class("navalbomber2", "Maritime strike plane", "Paired charges hit surface ships and floating yards. Cannot strike submerged targets.");
            GeuFire(harbor.Guns[0], 28, 3.35f, 2, 1, 4.9f, linked: true);
            var depth = Class("torpedobomber2", "Submarine patrol plane", "Finds submerged targets with its own sonar. A single homing torpedo slows the target.");
            GeuFire(depth.Guns[0], 34, 2.2f, 1, 1, 2.8f, effect: Debuff.Slow, duration: 1.45f, share: .96f);
            var trestle = Class("bomber3", "Penetration wing", "A broad flying wing releases three heavy charges along a single strike path. Clear friendly units first.");
            GeuFire(trestle.Guns[0], 35, 8.8f, 3, 3, 5.1f, .1f);
            var brace = Class("gunship2", "Attack helicopter", "Loiters over the column. A swiveling chin gun suppresses surface targets in short bursts.");
            GeuFire(brace.Guns[0], 30, 1.2f, 3, 3, .65f, .1f, effect: Debuff.Suppress, duration: .55f, share: .93f);
            Class("transport1", "Sling helicopter", "Carries two light units over water and cliffs. A ferry order repeats the crossing.");
            Class("transport2", "Tandem heavy lift", "Five cargo slots let it carry a commander. A ferry order keeps reinforcements moving.");
            Class("bomber4", "Heavy air bridge", "Six lift fans and ten cargo slots move a mechanized reserve. Escort it over contested ground.");

            var guard = Class("frigate1", "Landing cutter", "Takes one T1 engineer ashore. A bow gun and a separate missile rack protect the crossing.");
            GeuFire(guard.Guns[0], 45, 1.6f, 1, 2, 2.4f, .3f);
            GeuFire(guard.Guns[1], 25, .65f, 2, 1, 1.4f);
            var sounder = Class("submarine1", "Coastal picket sub", "Scouts underwater approaches and fires single homing torpedoes at ships or submarines.");
            GeuFire(sounder.Guns[0], 37, 0, 1, 1, 2.4f);
            var jaw = Class("submarine2", "Twin-hull hunter", "Tracks ships beyond visual range. Linked torpedoes slow the target for the next attack.");
            GeuFire(jaw.Guns[0], 49, 2, 2, 1, 2.8f, linked: true, effect: Debuff.Slow, duration: 1.25f, share: .96f);
            var wake = Class("destroyer2", "Shore monitor", "A heavy twin mount shells shore positions. Two forward torpedo tubes alternate against submerged threats.");
            GeuFire(wake.Guns[0], 66, 2.8f, 2, 1, 2.5f, linked: true);
            GeuFire(wake.Guns[1], 38, 1.4f, 2, 1, 1.4f);
            var bastion = Class("cruiser2", "Radar picket ship", "Intercepts missiles and torpedoes automatically. Four launch rails screen the fleet from aircraft.");
            GeuFire(bastion.Guns[0], 60, 2, 4, 4, 1.65f, .2f);
            GeuFire(bastion.Guns[3], 34, .9f, 2, 1, 1.1f);
            Class("mobilesonar2", "Towed array vessel", "Reveals submarines ahead of the fleet. Keep it behind an armed escort.");
            var inland = Class("battleship3", "Offshore siege barge", "Two independent triple batteries split their fire across the coast. Escort against submarines.");
            Gun siege = inland.Guns[0];
            var second = new Gun { Kind = ShotKind.Shell, Speed = siege.Speed, Damage = siege.Damage, Reload = siege.Reload,
                Salvo = siege.Salvo, Min = siege.Min, Spread = siege.Spread, Arc = siege.Arc, FriendlyFire = true };
            inland.Guns = new[] { siege, inland.Guns[1], inland.Guns[2], second };
            GeuFire(siege, 110, 7.9f, 3, 1, 4.2f, linked: true, share: .52f);
            GeuFire(second, 103, 6.7f, 3, 3, 3.6f, .3f, share: .48f);
            GeuFire(inland.Guns[1], 36, 2.9f, 2, 1, .8f);
            GeuFire(inland.Guns[2], 35, 2.25f, 2, 2, 1.4f);
            var forty = Class("battlecruiser3", "Pursuit hydrofoil", "Marks targets with rapid bow fire. Separate torpedo and air defense mounts cover the flanks.");
            GeuFire(forty.Guns[0], 65, 3.3f, 3, 3, 1.7f, .2f, effect: Debuff.Expose, duration: 1, share: .91f);
            GeuFire(forty.Guns[1], 42, 3.9f, 2, 1, 1.9f, linked: true);
            GeuFire(forty.Guns[2], 43, 2.1f, 2, 1, 1.8f, linked: true);
            forty.Accel *= 1.25f;
            forty.Turn = 73;
            var tender = Class("carrier3", "Floating dry dock", "Repairs one nearby ship at a time, even underway. Ships must be out of fire for three seconds.");
            GeuFire(tender.Guns[0], 45, 2.35f, 3, 3, 1.55f, .3f);
            var signal = Class("missilesub3", "Strategic patrol sub", "Stockpiles two strategic missiles for manual launch. Alternating torpedoes defend the patrol route.");
            GeuFire(signal.Guns[1], 35, 3.4f, 2, 1, 1.7f);

            var foundry = Class("bastion4", "Siege assembly line", "Builds ground forces under a shield. Linked siege guns and two defense mounts protect the line.");
            GeuFire(foundry.Guns[0], 126, 10, 2, 1, 3.5f, linked: true);
            GeuFire(foundry.Guns[1], 46, 7.4f, 1, 3, .8f, .1f);
            GeuFire(foundry.Guns[2], 43, 4.9f, 2, 2, 1.3f);
            var forge = Class("breakwater4", "Submersible factory", "Builds amphibious units on the seabed and regular armor ashore. A bow gun covers the landing.");
            GeuFire(forge.Guns[0], 66, 8, 1, 3, 1, .1f);
            GeuFire(forge.Guns[1], 78, 9, 1, 2, .95f, .35f);
        }

        // Fire control and cooldown use whole simulation steps. Budget the complete
        // cycle, including pauses between rounds, before splitting a mount or salvo.
        private static void GeuFire(Gun gun, float range, float radius, int barrels, int salvo,
            float reload, float delay = .2f, bool linked = false, Debuff effect = Debuff.None,
            float duration = 2.5f, float share = 1)
        {
            int Steps(float seconds) => (int)MathF.Ceiling((seconds - .001f) / World.Dt);
            int before = Steps(gun.Reload) + (gun.Salvo - 1) * Steps(gun.SalvoDelay);
            int after = Steps(reload) + (salvo - 1) * Steps(delay);
            gun.Damage *= share * gun.Salvo * after / (salvo * before);
            gun.Range = range;
            gun.Splash = radius;
            gun.Barrels = barrels;
            gun.Linked = linked;
            gun.Salvo = salvo;
            gun.Reload = reload;
            gun.SalvoDelay = delay;
            gun.Debuff = effect;
            gun.Duration = duration;
        }
    }
}
