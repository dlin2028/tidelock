using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public partial class World
    {
        int ReplayChecksum()
        {
            var hash = new ReplayHash(14695981039346656037UL);
            string settings = JsonUtility.ToJson(Config);
            if (ReplayVersion == 57)
                settings = settings.Replace("\"Generation\":" + JsonUtility.ToJson(Config.Generation) + ",", "");
            if (Config.Formation == StartFormation.Automatic) settings = settings.Replace("\"Formation\":0,", "");
            if (Config.BannedFactions.Length == 0) settings = settings.Replace("\"BannedFactions\":[],", "");
            settings = settings.Replace("\"Army\":", "\"Mission\":0,\"Army\":");
            hash.Add(settings);
            hash.Add(Tick);
            hash.Add(Winner);
            hash.Add(Coaching);
            hash.Add(nextId);
            hash.Add(randomState);

            foreach (Player player in Players) hash.Add(player);
            hash.Add(Units.Count);
            foreach (Unit unit in Units)
            {
                hash.Add(unit);
                if (unit.Hoist is CargoHoist hoist)
                {
                    hash.Add(hoist.Start); hash.Add(hoist.Site); hash.Add(hoist.Facing); hash.Add(hoist.Lowering);
                }
                if (unit.Def.HasGroundRamp)
                {
                    hash.Add(unit.DoorOpenUntil);
                    if (unit.Def.Factory == Branch.Air) hash.Add(unit.RampUnitId);
                }
                if (Simulation67)
                {
                    hash.Add(unit.ReclaimWork);
                    hash.Add(unit.ShieldOffline);
                    hash.Add(unit.ShieldReadyTick);
                    hash.Add(unit.ShieldBreakTick);
                    foreach (var mount in unit.Mounts) hash.Add(mount.Charged);
                }
                if (!unit.Def.Debris)
                {
                    if (ReplayVersion >= PowerRecoveryVersion) hash.Add(unit.PowerStarved);
                    hash.Add(unit.SlowedUntil); hash.Add(unit.SuppressedUntil); hash.Add(unit.ExposedUntil);
                    hash.Add(unit.CorrodedUntil); hash.Add(unit.CorrodedBy); hash.Add(unit.CorrosionOwner);
                    hash.Add(unit.NextCorrosion); hash.Add(unit.CorrosionDamage);
                    foreach (Mount mount in unit.Mounts) hash.Add(mount.Sequence);

                    hash.Add(unit.DriveOfflineUntil); hash.Add(unit.SaturatedUntil);
                    hash.Add(unit.LastAbsorbed); hash.Add(unit.Strikes);
                    foreach (Mount mount in unit.Mounts)
                    {
                        hash.Add(mount.DisabledUntil);
                        hash.Add(mount.BraceStart);
                    }

                    // Keep the version 55 digest layout for recordings made before the cleanup.
                    hash.Add(unit.CellOperational ? 1 : 0);
                    hash.Add(0); hash.Add(false); hash.Add(false);
                    hash.Add(unit.Biomass);
                    hash.Add(0); hash.Add(0); hash.Add(false);
                }
                if (UsesBomberRuns(unit) && motionStates.TryGetValue(unit.Id, out var bomber) && bomber.Run != null)
                {
                    hash.Add(bomber.Run.Enemy);
                    hash.Add(bomber.Run.Course);
                    hash.Add(bomber.Run.Crossing);
                }
                if (!UsesFlightState(unit) || !motionStates.TryGetValue(unit.Id, out var state) || state.Flight == null) continue;
                var flight = state.Flight;
                if (UsesBankedFlight(unit)) hash.Add(flight.Bank);
                hash.Add((int)flight.Mode); hash.Add(flight.Enemy); hash.Add(flight.Turning);
                hash.Add(flight.LastContact); hash.Add(flight.RememberUntil);
                hash.Add(flight.Exit); hash.Add(flight.Until); hash.Add(flight.NextSearch);
                hash.Add(flight.Site); hash.Add(flight.GroundY); hash.Add(flight.Berth);
                hash.Add(state.Dock); hash.Add(state.Docked); hash.Add(state.Origin); hash.Add(state.Orbit);
            }
            hash.Add(0); // Reserved version 55 count.
            foreach (var launch in pendingNukes)
            {
                hash.Add(launch.Tick); hash.Add(launch.Source); hash.Add(launch.Owner);
                hash.Add(launch.Slot); hash.Add(launch.Target); hash.Add(launch.Point);
            }
            hash.Add(Shots.Count);
            foreach (Shot shot in Shots)
            {
                hash.Add(shot);
                hash.Add(shot.Barrel); hash.Add(shot.Gun.Barrels); hash.Add(shot.Gun.Linked);
                hash.Add((int)shot.Gun.Debuff); hash.Add(shot.Gun.Duration);
            }

            foreach (var impact in combatExplosions)
            {
                hash.Add(impact.DueTick);
                hash.Add(impact.Pos);
                hash.Add(impact.Radius);
                hash.Add(impact.Damage);
                hash.Add(impact.Source);
                hash.Add(impact.Owner);
                hash.Add(impact.Emitter.Id);
            }

            hash.Add(strategyNextWave);
            hash.Add(strategyObjective);
            hash.Add(strategyHoldSeconds);
            hash.Add(strategySurvivalWave);
            hash.Add(strategyDestination);
            foreach (var brain in strategyBrains)
            {
                hash.Add(brain.NextThink);
                hash.Add(brain.NextCoast);
                hash.Add(brain.NextFerry);
                hash.Add(brain.NextStrike);
                hash.Add(brain.Coastal);
                hash.Add(brain.Coast);
                if (!brain.Legacy) brain.Operations.Hash(ref hash);
            }

            hash.Add(industryClaimants.Count);
            foreach (var item in industryClaimants.OrderBy(item => item.Key))
            {
                hash.Add(item.Key);
                hash.Add(item.Value);
            }
            hash.Add(industrySuspended.Count);
            foreach (var item in industrySuspended.OrderBy(item => item.Key))
            {
                hash.Add(item.Key);
                hash.Add(item.Value);
            }

            hash.Add(intelExplored);
            hash.Add(intelCoverage);
            hash.Add(intelObservations.Count);
            foreach (var item in intelObservations.OrderBy(item => item.Key))
            {
                hash.Add(item.Key);
                hash.Add(item.Value.Visual);
                hash.Add(item.Value.Tracked);
                hash.Add(item.Value.Unknown);
            }
            if (intelSides != null)
            {
                foreach (var side in intelSides)
                {
                    hash.Add(side.Identities.Count);
                    foreach (var item in side.Identities.OrderBy(item => item.Key))
                        hash.Add(item.Value);
                    hash.Add(side.Contacts.Count);
                    foreach (var contact in side.Contacts) hash.Add(contact);
                }
            }

            return hash.Value;
        }

        struct ReplayHash
        {
            ulong state;
            public ReplayHash(ulong seed) => state = seed;

            public int Value => unchecked((int)(state ^ (state >> 32)));

            public void Add(uint value) => state = unchecked((state ^ value) * 1099511628211UL);
            public void Add(int value) => Add(unchecked((uint)value));
            public void Add(bool value) => Add(value ? 1 : 0);
            public void Add(float value) => Add(BitConverter.SingleToInt32Bits(value));

            public void Add(string value)
            {
                Add(value?.Length ?? -1);
                if (value != null)
                    foreach (char character in value) Add((int)character);
            }

            public void Add(Vector2 point)
            {
                Add(point.x); Add(point.y);
            }

            public void Add(Vector3 point)
            {
                Add(point.x); Add(point.y); Add(point.z);
            }

            public void Add(Player p)
            {
                Add(p.Id); Add(p.Count); Add(p.Commander); Add(p.Lost); Add(p.Kills); Add(p.Out);
                Add(p.Mass); Add(p.Energy); Add(p.MassCap); Add(p.EnergyCap);
                Add(p.MassRate); Add(p.EnergyRate); Add(p.MassSpend); Add(p.EnergySpend);
                Add(p.MassDemand); Add(p.EnergyDemand); Add(p.Efficiency);
                Add(p.OverflowMass); Add(p.OverflowEnergy); Add(p.Reclaimed); Add(p.Built); Add(p.Damage);
            }

            public void Add(Unit u)
            {
                Add(u.Id); Add(u.Owner); Add(u.OriginalOwner); Add(u.Def.Id); Add(u.Carrier);
                Add(u.Level); Add(u.Kills); Add(u.Ammo); Add(u.Stance); Add(u.Priority); Add(u.Target);
                Add(u.LastHit); Add(u.NextPath); Add(u.Birth);
                Add(u.Pos); Add(u.Prev); Add(u.Velocity); Add(u.Goal); Add(u.Y); Add(u.Facing);
                if (u.Launch is FactoryLaunch launch)
                {
                    Add(launch.Start); Add(launch.Gate); Add(launch.Deck); Add(launch.Ticks);
                    if (launch.Ramp is FactoryRamp ramp)
                    {
                        Add(launch.FactoryId); Add(u.LaunchStep); Add(ramp.Foot); Add(ramp.Ground);
                    }
                }
                Add(u.HP); Add(u.MaxHP); Add(u.Shield); Add(u.Fuel); Add(u.Experience);
                Add(u.Progress); Add(u.Capture); Add(u.Project); Add(u.Power); Add(u.Cooldown);
                Add(u.MassBonus); Add(u.EnergyBonus); Add(u.DiscountMass); Add(u.DiscountEnergy);
                Add(u.Salvage); Add(u.SalvageEnergy);
                Add(u.Dead); Add(u.Paused); Add(u.Off); Add(u.Repeat); Add(u.Diving);
                Add(u.AutoCharge); Add(u.Cloaked); Add(u.Active); Add(u.Upgrade); Add((int)u.Enhancing);

                Add(u.Enhancements.Count);
                foreach (var enhancement in u.Enhancements) Add((int)enhancement);
                Add(u.Cargo.Count);
                foreach (int passenger in u.Cargo) Add(passenger);
                Add(u.Orders);
                Add(u.Rally);
                Add(u.Queue.Count);
                foreach (string item in u.Queue) Add(item);
                Add(u.Route.Count);
                foreach (Vector2 waypoint in u.Route) Add(waypoint);

                Add(u.Mounts.Length);
                foreach (var mount in u.Mounts)
                {
                    Add(mount.Target); Add(mount.Burst);
                    if (mount.LastGun?.BeamTicks > 0 && mount.BeamEnd.HasValue && mount.Sweep != null)
                        Add(mount.Sweep.Started);
                    Add(mount.Yaw); Add(mount.Pitch); Add(mount.Cooldown);
                }
                Add(u.DamageBy.Count);
                if (u.DamageBy.Count > 0)
                    foreach (var item in u.DamageBy.OrderBy(item => item.Key))
                    {
                        Add(item.Key); Add(item.Value);
                    }
            }

            void Add(List<Order> orders)
            {
                Add(orders.Count);
                foreach (Order order in orders)
                {
                    Add((int)order.Kind); Add(order.Pos); Add(order.Origin);
                    Add(order.Target); Add(order.Value); Add(order.Started); Add(order.Text);
                }
            }

            public void Add(Shot shot)
            {
                Add(shot.Source); Add(shot.Owner); Add(shot.Target);
                Add(shot.Pos); Add(shot.Prev); Add(shot.Velocity); Add(shot.Goal);
                if (shot.Launch is FreeFlight launch)
                {
                    Add(shot.Origin); Add(launch.Velocity); Add(launch.Gravity); Add(launch.AimTime);
                }
                if (shot.TargetLocalOffset.sqrMagnitude > 0f) Add(shot.TargetLocalOffset);
                Add(shot.Age); Add(shot.Life); Add(shot.Damage); Add(shot.Dead);
                Gun gun = shot.Gun;
                Add((int)gun.Kind); Add((int)gun.Hits); Add(gun.Range); Add(gun.Min);
                Add(gun.Damage); Add(gun.Speed); Add(gun.Reload); Add(gun.Splash); Add(gun.Turn);
                Add(gun.Spread); Add(gun.Arc); Add(gun.Traverse); Add(gun.Elevation); Add(gun.SalvoDelay);
                Add(gun.Salvo); Add(gun.Stationary); Add(gun.FriendlyFire); Add(gun.Effect);
            }

            public void Add(Contact contact)
            {
                Add(contact.Id); Add(contact.Pos); Add(contact.Def?.Id); Add(contact.Tick); Add(contact.Owner);
            }

            public void Add(Dictionary<int, uint[]> chunks)
            {
                Add(chunks.Count);
                foreach (var chunk in chunks.OrderBy(chunk => chunk.Key))
                {
                    Add(chunk.Key);
                    foreach (uint cell in chunk.Value) Add(cell);
                }
            }
        }
    }
}
