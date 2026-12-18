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

        // Visual profile only. CombatResolveExplosions applies the commander's existing death damage.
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

        private readonly Gun combatCommanderDisruptor = new Gun
        {
            Kind = ShotKind.Disruptor, Hits = Targets.Surface, Range = 28f,
            Damage = 95f, Reload = 1.8f
        };

        private readonly Gun combatOvercharge = new Gun
        {
            Kind = ShotKind.Bolt, Hits = Targets.Surface, Range = 32f, Damage = 650f,
            Speed = 130f, Splash = 2.4f
        };

        void RecoverUnits()
        {
            foreach (Unit u in Units)
            {
                if (u.Dead || u.Def.Debris) continue;
                u.Cooldown = Mathf.Max(0, u.Cooldown - Dt);
                if (!u.Ready) continue;
                bool special = u.Role == Role.Commander && u.Has(Enhancement.Special);
                float regen = u.Def.Regen + u.Level * 1.25f + (u.Has(Enhancement.Regen) ? 13 : 0);
                if (u.Powered && special && u.Def.Faction == 1) regen += 24;
                if (FieldSupport && regen > 0)
                {
                    if (Tick - u.LastHit < 50 || u.Velocity.sqrMagnitude > .01f) regen = 0;
                    else if (u.HP < u.MaxHP && Tick % 8 == u.Id % 8)
                        Fx("build", CombatCenter(u), u.Def.Radius * .45f, u.Owner);
                }
                u.HP = Mathf.Min(u.MaxHP, u.HP + Dt * regen);
                float cap = CombatShieldCapacity(u);
                u.Shield = Mathf.Min(cap, u.Shield);
                if (cap > 0 && u.Powered && Tick >= u.SaturatedUntil && Tick - u.LastHit >= (u.Shield > 0 ? 24 : 55))
                {
                    float rate = u.Def.Recharge + (u.Has(Enhancement.Shield) ? 29 : 0) + (special && u.Def.Faction == 0 ? 24 : 0);
                    u.Shield = Mathf.Min(cap, u.Shield + Dt * Mathf.Max(5, rate));
                }
            }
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
                if (freeProjectiles) combatLargestStep = Mathf.Max(combatLargestStep, (u.Pos - u.Prev).sqrMagnitude);
                if (u.Powered && u.Shield > 0 && u.Def.Bubble > 0) combatBubbles.Add(u);
            }

            combatLargestStep = Mathf.Sqrt(combatLargestStep);
            CombatResolveExplosions();
            if (SiegeRules)
            {
                foreach (var shot in Shots) ReserveSalvo(shot);
                assigningSalvos = true;
            }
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
                    if (u.Def.Cloak || u.Has(Enhancement.Cloak)) u.Cloaked = !u.Cloaked;
                    break;
                case ActionKind.Dive:
                    if (u.Def.CanDive) CombatDive(u);
                    break;
                case ActionKind.SelfDestruct:
                    Kill(u);
                    break;
                case ActionKind.Teleport:
                    if (u.Role == Role.Commander && u.Has(Enhancement.Teleport)) CombatTeleport(u, c.Pos);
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

        private void CombatTeleport(Unit u, Vector2 destination)
        {
            const float cost = 1500f;
            if (!u.Powered || u.Cooldown > 0f || Players[u.Owner].Energy < cost ||
                !CombatOnMap(destination) || !Map.Pass(destination, u.Layer, u.Def.Radius) ||
                (destination - u.Pos).sqrMagnitude < 4f) return;
            foreach (Unit other in Near(destination, u.Def.Radius + 16f))
            {
                if (other == u || other.Layer == Layer.Air || other.Dead) continue;
                float separation = u.Def.Radius + other.Def.Radius;
                if ((other.Pos - destination).sqrMagnitude < separation * separation) return;
            }

            Players[u.Owner].Energy -= cost;
            Vector3 old = CombatCenter(u);
            u.Pos = u.Prev = u.Goal = destination;
            u.Velocity = Vector2.zero;
            u.Y = u.PrevHeight = CombatAltitude(u, destination);
            u.PrevVelocity = Vector2.zero;
            u.Orders.Clear();
            u.Route.Clear();
            u.NextPath = 0;
            u.Cooldown = 18f;
            Fx("teleport", old, 5f, u.Owner, CombatCenter(u));
            Fx("teleport", CombatCenter(u), 5f, u.Owner, old);
        }

        private bool CombatOnMap(Vector2 pos) => pos.x >= 0f && pos.y >= 0f && pos.x <= Size && pos.y <= Size;

        private float CombatAltitude(Unit u, Vector2 pos)
        {
            float terrain = Map.Height(pos);
            switch (u.Layer)
            {
                case Layer.Air: return Mathf.Max(0f, terrain) + u.Def.Altitude;
                case Layer.Naval: return .4f;
                case Layer.Hover: return Mathf.Max(0f, terrain) + .35f;
                case Layer.Sub: return Mathf.Max(terrain + .4f, -3f);
                default: return terrain;
            }
        }

        private static Targets CombatCategory(Unit u) => CombatCategory(u, u.Y);

        // Amphibious movement follows the bed. Its ship model floats at the
        // waterline until a Dive order actually changes the layer to Sub.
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
                case Layer.Hover: return height <= .36f ? Targets.Sea : Targets.Ground;
                default: return Targets.Ground;
            }
        }

        internal static float CombatRange(Unit u, Gun gun) => !u.Has(Enhancement.Range) ? gun.Range :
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

        private static float CombatShieldCapacity(Unit u)
        {
            float capacity = u.Def.Shield;
            if (u.Has(Enhancement.Shield)) capacity += 650f;
            if (u.Role == Role.Commander && u.Def.Faction == 0 && u.Has(Enhancement.Special)) capacity += 450f;
            return capacity;
        }

        private float CombatAbsorb(Unit shield, float damage, float multiplier, Vector3 point)
        {
            if (!shield.Powered || shield.Shield <= 0f) return damage;
            float absorbed = Mathf.Min(shield.Shield, damage * multiplier);
            shield.Shield -= absorbed;
            if (SiegeRules && absorbed > 0)
            {
                if (Tick - shield.LastAbsorbed <= 10) shield.SaturatedUntil = Tick + 80;
                shield.LastAbsorbed = Tick;
            }
            if (FieldSupport && shield.Shield <= 0) shield.ShieldBreakTick = Tick;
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
            if (Doctrines && !FieldSupport && hostile)
            {
                damage = BrigadeProtection(u, damage, attacker, owner);
                damage = XebyllProtect(u, damage, attacker, owner);
            }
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
            // Show the core going critical even if the match ends here or the rig was aboard a transport.
            if (u.Role == Role.Commander)
                Fx("nuke", position, u.Def.DeathBlast > 0 ? u.Def.DeathBlast : 25f, u.Owner,
                    gun: commanderCore, emitter: u.Def, terrainImpact: wasCarried ? null : position);
            if (!wasCarried && u.Role == Role.Wreck)
            {
                // A second shell can destroy the wreck while the hull is still moving.
                // Emit the breakup at its current pose, not its eventual salvage marker.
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
                if (u.BroodExpiry == 0) CombatAwardExperience(u);
            }

            for (int i = u.Cargo.Count - 1; i >= 0; i--)
            {
                Unit cargo = Get(u.Cargo[i]);
                if (cargo != null) CombatKill(cargo, attacker, owner);
            }
            u.Cargo.Clear();
            if (debris || wasCarried) return;

            var ruin = new Ruin(u, Tick, Map, AircraftGrounded(u));
            if (u.BroodExpiry != 0)
            {
                Fx("shatter", ruin.Start, ruin.Radius, u.Owner, ruin: ruin);
                return;
            }
            Fx(aircraft ? "crash" : "blast", position, u.Def.Radius * 1.5f, u.Owner, ruin.Impact, ruin: ruin);

            Unit wreckage = null;
            Spec wreck = Find(-1, Role.Wreck);
            if (wreck != null && u.Def.Mass > 0f && u.Progress > .1f)
            {
                wreckage = Add(wreck, -1, new Vector2(ruin.Land.x, ruin.Land.z));
                wreckage.Ruin = ruin;
                wreckage.Salvage = u.Def.Mass * u.Progress * .55f;
                wreckage.SalvageEnergy = u.Def.Energy * u.Progress * .06f;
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
                source.Experience += defeated.Def.Mass * Mathf.Clamp01(defeated.Progress) * (entry.Value / total);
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
