using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class World
    {
        private struct CombatExplosion
        {
            public Spec Emitter;
            public Vector3 Pos;
            public float Damage, Radius;
            public int Source, Owner, DueTick;
            public Ruin Ruin;
            public Unit Wreckage;
        }

        private readonly List<CombatExplosion> combatExplosions = new List<CombatExplosion>();
        private readonly List<Unit> combatBubbles = new List<Unit>();
        internal readonly List<(Unit source, int slot)> SweepingBeams = new List<(Unit, int)>();
        private float combatLargestRadius;
        private float combatLargestStep;

        private readonly Gun commanderCore = new Gun { Kind = ShotKind.Nuke, Damage = 0 };

        private readonly Gun combatCommanderTorpedo = new Gun
        {
            Kind = ShotKind.Torpedo, Hits = Targets.Sea | Targets.Sub, Range = 30f,
            Damage = 95f, Speed = 24f, Reload = 1.8f, Turn = 100f
        };

        private readonly Gun combatCommanderMissile = new Gun
        {
            Kind = ShotKind.Tactical, Hits = Targets.Surface, Range = 140f, Min = 10f,
            Damage = 410f, Speed = 38f, Reload = 2f, Splash = 6f
        };

        private readonly Gun combatCommanderPulse = new Gun
        {
            Kind = ShotKind.Beam, Hits = Targets.Surface, Range = 28f,
            Damage = 47.5f, Reload = 1.8f, Salvo = 2, SalvoDelay = .15f
        };

        private readonly Gun combatOvercharge = new Gun
        {
            Kind = ShotKind.Bolt, Hits = Targets.Surface, Range = 32f, Damage = 650f,
            Speed = 130f, Splash = 2.4f
        };

        internal static float CommanderBonus(Unit u, Enhancement slot) => slot switch
        {
            Enhancement.Industry => u.Def.Faction is 1 or 3 ? 3500 : 3000,
            Enhancement.Engineering => 2000,
            Enhancement.Regen => u.Def.Faction == 3 ? 2000 : 1500,
            Enhancement.Stealth when u.Def.Faction == 1 => 2000,
            _ => 0
        };

        void RecoverUnits()
        {
            foreach (Unit u in Units)
            {
                if (u.Dead || u.Def.Debris) continue;
                u.Cooldown = Mathf.Max(0, u.Cooldown - Dt);
                if (!u.Ready) continue;
                if (u.Def.Id == "3.specialist2")
                {
                    if (!Settled(u) || u.Carrier != 0) u.Cooldown = 3;
                    u.Cloaked = u.Cooldown <= 0 && Tick - u.Birth >= 30 && Tick - u.LastHit >= 30;
                }
                bool special = u.Role == Role.Commander && u.Has(Enhancement.Special);
                float regen = u.Def.Regen + u.Level * (CurrentBalance ? VeteranRegen(u.Def) : 1.25f);
                if (u.Has(Enhancement.Regen))
                    regen += !u.Def.StagedEngineering ? 13 : u.Def.Faction switch { 1 => 50, 3 => 60, _ => 40 };
                if (u.Def.StagedEngineering)
                    regen += u.Has(Enhancement.Industry) ? 20 : u.Has(Enhancement.Engineering) ? 10 : 0;
                if (u.Powered && special && u.Def.Faction == 1) regen += 24;
                if (regen > 0)
                {
                    if (!Simulation67 && (Tick - u.LastHit < 50 || u.Velocity.sqrMagnitude > .01f)) regen = 0;
                    else if (u.HP < u.MaxHP && Tick % 8 == u.Id % 8)
                        Fx("build", CombatCenter(u), u.Def.Radius * .45f, u.Owner);
                }
                u.HP = Mathf.Min(u.MaxHP, u.HP + Dt * regen);
                float cap = CombatShieldCapacity(u);
                u.Shield = Mathf.Min(cap, u.Shield);
                if (Simulation67)
                {
                    if (cap > 0) RechargeShield(u, cap);
                    continue;
                }
                if (cap > 0 && u.Powered && Tick >= u.SaturatedUntil && Tick - u.LastHit >= (u.Shield > 0 ? 24 : 55))
                {
                    float rate = u.Def.Recharge + (u.Has(Enhancement.Shield) ? 29 : 0) + (special && u.Def.Faction == 0 ? 24 : 0);
                    u.Shield = Mathf.Min(cap, u.Shield + Dt * Mathf.Max(5, rate));
                }
            }
        }

        void RechargeShield(Unit u, float capacity)
        {
            bool personal = u.Def.StagedEngineering && u.Has(Enhancement.Shield);
            if (!u.Powered)
            {
                u.ShieldOffline = true;
                u.ShieldReadyTick = Mathf.Max(u.ShieldReadyTick, Tick + 50);
                return;
            }
            if (u.ShieldOffline)
            {
                if (Tick < u.ShieldReadyTick) return;
                u.ShieldOffline = false;
            }
            if (u.Shield <= 0 && u.ShieldBreakTick >= 0)
            {
                float restart = personal ? (u.Def.Faction == 2 ? 75 : 140) : u.Def.ShieldRestart;
                if (Tick - u.ShieldBreakTick >= (restart > 0 ? restart : 23) / Dt)
                    u.Shield = capacity;
                return;
            }
            float delay = personal ? 1 : u.Def.ShieldDelay > 0 ? u.Def.ShieldDelay : 3;
            if (Tick - u.LastAbsorbed < delay / Dt) return;
            float rate = u.Def.Recharge + (personal ? 30 : u.Has(Enhancement.Shield) ? 29 : 0);
            if (u.Def.Faction == 0 && u.Has(Enhancement.Special)) rate += 24;
            u.Shield = Mathf.Min(capacity, u.Shield + Dt * Mathf.Max(1, rate));
        }

        public void Combat()
        {
            int count = Units.Count;
            combatBubbles.Clear();
            SweepingBeams.Clear();
            combatLargestRadius = 1f;
            combatLargestStep = 0f;
            RecoverUnits();
            for (int i = 0; i < count; i++)
            {
                Unit u = Units[i];
                if (u.Dead || u.Carrier != 0) continue;
                if (u.NextCorrosion > 0 && Tick >= u.NextCorrosion)
                {
                    CorrosionStep(u);
                    if (u.Dead) continue;
                }
                combatLargestRadius = Mathf.Max(combatLargestRadius, u.Def.Radius);
                combatLargestStep = Mathf.Max(combatLargestStep, (u.Pos - u.Prev).sqrMagnitude);
                if (u.Powered && !u.ShieldOffline && u.Shield > 0 && u.Def.Bubble > 0) combatBubbles.Add(u);
            }

            combatLargestStep = Mathf.Sqrt(combatLargestStep);
            CombatResolveExplosions();
            LaunchReadyNukes();
            foreach (var shot in Shots) ReserveSalvo(shot);
            assigningSalvos = true;
            for (int i = 0; i < count; i++) CombatArmament(Units[i], i);
            assigningSalvos = false;
            salvos.Clear();
            combatAim = null;
            CombatAdvanceShots();
            CombatResolveExplosions();
        }

        public void SpecialOrder(Unit u, Command c)
        {
            if (u == null || !u.Ready) return;
            switch (c.Kind)
            {
                case ActionKind.AutoCharge:
                    if (u.Role == Role.Commander) u.AutoCharge = !u.AutoCharge;
                    break;
                case ActionKind.Cloak:
                    if (u.Def.Cloak) u.Cloaked = !u.Cloaked;
                    break;
                case ActionKind.Dive:
                    if (u.Def.CanDive) CombatDive(u);
                    break;
                case ActionKind.SelfDestruct:
                    Kill(u);
                    break;
                case ActionKind.Overcharge:
                    if (u.Role == Role.Commander)
                    {
                        Unit target = Get(c.Target);
                        if (target == null && c.Target == 0 && c.Pos == Vector2.zero) target = Get(u.Target);
                        if (c.Target == 0 || target != null) CombatCharge(u, target, c.Pos);
                    }
                    break;
                case ActionKind.Missile:
                    CombatLaunchMissile(u, c);
                    break;
            }
        }

        private void CombatDive(Unit u)
        {
            Layer surface = u.Def.Layer == Layer.Sub ? Layer.Naval : u.Def.Layer;
            Layer destination = u.Diving ? surface : Layer.Sub;
            if (!Map.Pass(u.Pos, destination, u.Def.Radius)) return;
            u.Diving = !u.Diving;
            u.Route.Clear();
            u.NextPath = 0;
        }

        private bool CombatOnMap(Vector2 pos) => pos.x >= 0f && pos.y >= 0f && pos.x <= Size && pos.y <= Size;

        private float CombatAltitude(Unit u, Vector2 pos)
        {
            float terrain = Map.Height(pos);
            switch (u.Layer)
            {
                case Layer.Air: return Mathf.Max(0f, terrain) + u.Def.Altitude;
                case Layer.Naval: return .4f;
                case Layer.Hover: return Mathf.Max(0f, terrain) + u.Def.HoverClearance;
                case Layer.Sub: return Mathf.Max(terrain + .4f, -3f);
                default: return terrain;
            }
        }

        private static Targets CombatCategory(Unit u) => CombatCategory(u, u.Y);

        private static bool FloatingDeck(Unit u, float height) =>
            u.Layer == Layer.Amphibious && u.Def.MainBattery != null && height < 0;

        private static Targets CombatCategory(Unit u, float height)
        {
            switch (u.Layer)
            {
                case Layer.Air: return Targets.Air;
                case Layer.Naval: return Targets.Sea;
                case Layer.Sub: return Targets.Sub;
                case Layer.Amphibious when FloatingDeck(u, height): return Targets.Sea;
                case Layer.Amphibious: return height < -.65f ? Targets.Sub : Targets.Ground;
                case Layer.Hover: return height <= u.Def.HoverClearance + .01f ? Targets.Sea : Targets.Ground;
                default: return Targets.Ground;
            }
        }

        internal static float CombatRange(Unit u, Gun gun) => !u.CombinedGun && !u.Has(Enhancement.Range) ? gun.Range :
            gun.UpgradedRange > 0 ? gun.UpgradedRange : gun.Range * 1.25f;

        private static Vector3 CombatCenter(Unit u) => CombatCenter(u, u.Pos, u.Y);

        private static Vector3 CombatCenter(Unit u, Vector2 position, float height)
        {
            if (FloatingDeck(u, height)) return new Vector3(position.x, .4f, position.y);
            float offset = u.Layer == Layer.Air || u.Layer == Layer.Naval || u.Layer == Layer.Sub
                ? 0f : Mathf.Clamp(u.Def.Radius * .48f, .35f, 4f);
            return new Vector3(position.x, height + offset, position.y);
        }

        public float ShieldCapacity(Unit u) => CombatShieldCapacity(u);

        private float CombatShieldCapacity(Unit u)
        {
            float capacity = u.Def.Shield;
            if (u.Has(Enhancement.Shield)) capacity += PersonalShield(u).capacity;
            if (u.Role == Role.Commander && u.Def.Faction == 0 && u.Has(Enhancement.Special)) capacity += 450f;
            return capacity;
        }

        private float CombatAbsorb(Unit shield, float damage, float multiplier, Vector3 point)
        {
            if (!shield.Powered || shield.ShieldOffline || shield.Shield <= 0f) return damage;
            float absorbed = Mathf.Min(shield.Shield, damage * multiplier);
            shield.Shield -= absorbed;
            if (absorbed > 0)
            {
                if (!Simulation67 && Tick - shield.LastAbsorbed <= 10) shield.SaturatedUntil = Tick + 80;
                shield.LastAbsorbed = Tick;
            }
            if (shield.Shield <= 0) shield.ShieldBreakTick = Tick;
            shield.LastHit = Tick;
            Fx("shield", point, shield.Def.Bubble > 0f ? shield.Def.Bubble : shield.Def.Radius * 1.25f, shield.Owner);
            return Mathf.Max(0f, damage - absorbed / multiplier);
        }

        public void Hit(Unit u, float damage, int attacker = 0)
        {
            Unit source = Get(attacker);
            CombatDamage(u, damage, attacker, source == null ? -1 : source.Owner);
        }

        private void CombatDamage(Unit u, float damage, int attacker, int owner)
        {
            if (u == null || u.Dead || !(damage > 0f)) return;
            bool hostile = owner >= 0 && u.Owner >= 0 && !Allies(owner, u.Owner);
            if (hostile && Tick < u.ExposedUntil) damage *= 1.10f;
            float actual = Mathf.Min(u.HP, damage);
            u.HP -= damage;
            u.LastHit = Tick;
            if (hostile)
            {
                Players[owner].Damage += actual;
                if (attacker > 0)
                {
                    u.DamageBy.TryGetValue(attacker, out float previous);
                    u.DamageBy[attacker] = previous + actual;
                }
            }
            if (u.HP <= 0f) CombatKill(u, attacker, owner, actual);
        }

        public void Kill(Unit u, int attacker = 0)
        {
            Unit source = Get(attacker);
            CombatKill(u, attacker, source == null ? -1 : source.Owner);
        }

        private void CombatKill(Unit u, int attacker, int owner, float? previousHP = null)
        {
            if (u == null || u.Dead) return;

            Vector3 position = CombatCenter(u);
            bool debris = u.Def.Debris;
            bool aircraft = u.Layer == Layer.Air;
            bool wasCarried = u.Carrier != 0;
            if (u.Role == Role.Commander)
                Fx("nuke", position, u.Def.DeathBlast > 0 ? u.Def.DeathBlast : 25f, u.Owner,
                    gun: commanderCore, emitter: u.Def, terrainImpact: wasCarried ? null : position);
            if (!wasCarried && u.Role == Role.Wreck)
            {
                Ruin hull = u.Ruin;
                float age = hull == null ? 0 : (Tick - hull.Tick) * Dt;
                if (hull != null) hull.IntegrityAtBreak = Mathf.Clamp01((previousHP ?? u.HP) / u.MaxHP);
                Fx("shatter", hull?.Center(age) ?? position, hull?.Radius ?? u.Def.Radius,
                    hull != null && age < hull.Settle ? hull.Owner : -1, ruin: hull);
            }
            if (wasCarried) Get(u.Carrier)?.Cargo.Remove(u.Id);
            u.Carrier = 0;
            u.HP = 0f;
            Remove(u);

            if (!debris)
            {
                if (u.Owner >= 0) Players[u.Owner].Lost++;
                if (owner >= 0 && u.Owner >= 0 && !Allies(owner, u.Owner))
                {
                    Players[owner].Kills++;
                    Unit source = Get(attacker);
                    if (source != null && source.Owner == owner) source.Kills++;
                }
                CombatAwardExperience(u);
            }

            for (int i = u.Cargo.Count - 1; i >= 0; i--)
            {
                Unit cargo = Get(u.Cargo[i]);
                if (cargo != null) CombatKill(cargo, attacker, owner);
            }
            u.Cargo.Clear();
            if (debris || wasCarried) return;

            var ruin = new Ruin(u, Tick, Map, AircraftGrounded(u));
            Fx(aircraft ? "crash" : "blast", position, u.Def.Radius * 1.5f, u.Owner, ruin.Impact, ruin: ruin);

            Unit wreckage = null;
            Spec wreck = Find(-1, Role.Wreck);
            if (wreck != null && u.Def.Mass > 0f && u.Progress > .1f)
            {
                wreckage = Add(wreck, -1, new Vector2(ruin.Land.x, ruin.Land.z));
                wreckage.Ruin = ruin;
                float recovery = .55f;
                if (CurrentBalance)
                {
                    float tier = u.Def.Tier switch { 2 => .8f, 3 => .7f, 4 => .6f, _ => .9f };
                    recovery = u.Role == Role.Commander ? 0 : tier * (aircraft ? .45f : .9f);
                    if (u.Layer is Layer.Naval or Layer.Sub) recovery *= .6f;
                }
                wreckage.Salvage = u.Def.Mass * u.Progress * recovery;
                wreckage.SalvageEnergy = CurrentBalance ? 0 : u.Def.Energy * u.Progress * .06f;
            }
            else Fx("shatter", ruin.Start, ruin.Radius, u.Owner, ruin: ruin);

            float damage = u.Def.DeathBlast > 0f ? u.Def.HP * .22f : 0f;
            if (u.Role == Role.Commander) damage = Mathf.Max(850f, damage);
            if (aircraft) damage = Mathf.Max(damage, Mathf.Clamp(u.Def.Mass * .48f, 15f, 360f));
            if (u.Def.Explosive) damage = Mathf.Max(damage, u.Def.HP * .25f);
            if (damage > 0f)
            {
                float radius = u.Def.DeathBlast > 0f ? u.Def.DeathBlast
                    : Mathf.Clamp(u.Def.Radius * 2f + Mathf.Sqrt(damage) * .22f, 3f, 28f);
                combatExplosions.Add(new CombatExplosion
                {
                    Emitter = u.Def, Pos = aircraft ? ruin.Impact : position, Radius = radius, Damage = damage,
                    DueTick = ruin.ImpactTick, Ruin = aircraft ? ruin : null,
                    Source = attacker, Owner = owner, Wreckage = wreckage
                });
            }
        }

        private void CombatResolveExplosions()
        {
            int waiting = 0;
            for (int i = 0; i < combatExplosions.Count; i++)
            {
                CombatExplosion explosion = combatExplosions[i];
                if (explosion.DueTick > Tick)
                {
                    combatExplosions[waiting++] = explosion;
                    continue;
                }
                if (explosion.Emitter.Role != Role.Commander)
                    Fx("blast", explosion.Pos, explosion.Radius, explosion.Owner, emitter: explosion.Emitter, ruin: explosion.Ruin);
                CombatArea(explosion.Pos, explosion.Radius, explosion.Damage, explosion.Source,
                    explosion.Owner, Targets.All, true, explosion.Wreckage, 1f);
            }
            combatExplosions.RemoveRange(waiting, combatExplosions.Count - waiting);
        }

        static int VeteranRegen(Spec d)
        {
            if (d.Role == Role.Commander) return 6;
            if (d.Deputy) return 9;
            if (d.Tier >= 4) return 25;
            bool naval = d.Layer is Layer.Naval or Layer.Sub;
            return (d.Tier + (naval ? 1 : 0)) switch { 1 => 1, 2 => 3, 3 => 6, _ => 9 };
        }

        static float VeteranThreshold(Spec d, int rank)
        {
            if (rank == 0) return 0;
            if (d.Role == Role.Commander)
                return rank switch { 1 => 1000, 2 => 2250, 3 => 4000, 4 => 6500, _ => 10000 };

            float multiple = d.Role switch
            {
                Role.Silo or Role.Supergun => 1,
                Role.Artillery when d.Building && d.Tier == 3 => 1,
                Role.Ark or Role.Carrier when d.Tier == 4 => .75f,
                _ when d.Tier == 4 => .5f,
                Role.Bomber when d.Tier == 3 => 2,
                Role.Gunship when d.Faction == 3 && d.Tier == 2 => 1.375f,
                _ when d.Deputy => 2,
                _ => d.Tier switch { 3 => 1.25f, 2 => 1.5f, _ => 2 }
            };
            return rank * multiple * Mathf.Max(1, d.Mass);
        }

        void AwardVeterancy(Unit source, float credit)
        {
            if (source.Level >= 5)
            {
                source.Experience += credit;
                return;
            }
            // A single kill can contribute at most one rank's worth of mass.
            float next = VeteranThreshold(source.Def, source.Level + 1);
            source.Experience += Mathf.Min(credit, next - VeteranThreshold(source.Def, source.Level));
            if (source.Experience < next) return;
            source.Level++;
            if (source.Def.StagedEngineering)
            {
                float previousHP = source.HP;
                Mods.RecalculateHull(this, source);
                source.HP = previousHP;
            }
            else source.MaxHP = Mathf.Floor(source.Def.HP * (1 + .1f * source.Level) + .5f);
            source.HP = Mathf.Min(source.MaxHP, source.HP + .1f * source.Def.HP);
        }

        private void CombatAwardExperience(Unit defeated)
        {
            if (defeated.Owner < 0 || defeated.DamageBy.Count == 0) return;
            float total = 0f;
            foreach (float amount in defeated.DamageBy.Values) total += amount;
            if (total <= 0f) return;
            foreach (KeyValuePair<int, float> entry in defeated.DamageBy)
            {
                Unit source = Get(entry.Key);
                if (source == null || source.Owner < 0 || Allies(source.Owner, defeated.Owner)) continue;
                float credit = defeated.Def.Mass * Mathf.Clamp01(defeated.Progress) * (entry.Value / total);
                if (CurrentBalance)
                {
                    AwardVeterancy(source, credit);
                    continue;
                }
                source.Experience += credit;
                float threshold = source.Role == Role.Commander ? 110f
                    : Mathf.Max(25f, source.Def.Mass * (source.Def.Tier >= 4 ? .4f : .85f));
                int previous = source.Level;
                while (source.Level < 5 && source.Experience >= threshold * (source.Level + 1) * (source.Level + 2) * .5f)
                    source.Level++;
                if (source.Level == previous) continue;
                float oldMax = source.MaxHP;
                source.MaxHP *= (1f + .1f * source.Level) / (1f + .1f * previous);
                source.HP = Mathf.Min(source.MaxHP, source.HP + (source.MaxHP - oldMax) + .12f * source.MaxHP);
            }
        }
    }
}
