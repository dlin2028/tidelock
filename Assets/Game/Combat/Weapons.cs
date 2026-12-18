using UnityEngine;

namespace Tide
{
    public partial class World
    {
        internal Gun CombatGunAt(Unit u, int slot)
        {
            if (slot < u.Def.Guns.Length) return u.Def.Guns[slot];
            switch (slot - u.Def.Guns.Length)
            {
                case 0: return u.Has(Enhancement.Torpedo) ? combatCommanderTorpedo : null;
                case 1: return u.Has(Enhancement.Missile) ? combatCommanderMissile : null;
                case 2: return u.Def.Faction == 3 && u.Has(Enhancement.Special) ? combatCommanderDisruptor : null;
                default: return null;
            }
        }

        private Mount NewMount(Unit u, int slot)
        {
            float pitch = recenterIdleMounts ? Mount.RestPitch(u.Role, slot) : 0f;
            float yaw = u.Facing + (CombatGunAt(u, slot)?.Bearing ?? 0);
            return new Mount { Yaw = yaw, PrevYaw = yaw, Pitch = pitch, PrevPitch = pitch };
        }

        private void CombatMounts(Unit u)
        {
            int count = u.Def.Guns.Length + (u.Role == Role.Commander ? 3 : 0);
            if (u.Mounts != null && u.Mounts.Length == count) return;
            Mount[] mounts = new Mount[count];
            for (int i = 0; i < count; i++)
                mounts[i] = u.Mounts != null && i < u.Mounts.Length && u.Mounts[i] != null
                    ? u.Mounts[i] : NewMount(u, i);
            u.Mounts = mounts;
        }

        private static bool CombatManual(Gun gun) => gun.Kind == ShotKind.Tactical || gun.Kind == ShotKind.Nuke;

        private static bool CombatIntercepts(Gun gun) => gun.Kind == ShotKind.AntiMissile ||
            gun.Kind == ShotKind.AntiTorpedo || gun.Kind == ShotKind.AntiNuke;

        // One world unit is ten metres. Apply the shared speed after all blueprint and mod overrides.
        private const float DirectFireSpeed = 60f;
        private bool useCombatProfiles;

        private void ConfigureTrajectories(int replayVersion)
        {
            useCombatProfiles = replayVersion >= 41;
            if (useCombatProfiles)
            {
                Catalog.MatchCycle(combatCommanderTorpedo, 900, 4);
                Catalog.MatchCycle(combatCommanderMissile, 6000, 5.1f);
                Catalog.MatchCycle(combatCommanderDisruptor, 100, 1);
                // Use the minimum overcharge yield for our fixed energy cost.
                Catalog.MatchCycle(combatOvercharge, 1250, 3.3f);
            }
            if (replayVersion >= 33) ConfigureDirectFire(combatOvercharge);
            if (replayVersion >= 35) ConfigureBeam(combatCommanderDisruptor);
            foreach (Spec spec in Specs.Values)
            {
                if (spec.Role is Role.Artillery or Role.Supergun)
                {
                    foreach (Gun gun in spec.Guns)
                        gun.HighArc = (gun.Kind is ShotKind.Shell or ShotKind.Rocket) && (gun.Hits & Targets.Surface) != 0;
                }
                // The Marching Foundry carries a siege battery alongside its direct-fire mounts.
                else if (spec.Role == Role.Behemoth && spec.Factory == Branch.Land &&
                    spec.Guns.Length > 0 && spec.Guns[0].Kind == ShotKind.Shell)
                    spec.Guns[0].HighArc = true;

                if (replayVersion < 33) continue;
                foreach (Gun gun in spec.Guns)
                {
                    // Battleship batteries inherit their old siege profiles before this pass.
                    if (spec.Role == Role.Battleship && gun.Kind == ShotKind.Shell) gun.HighArc = false;
                    ConfigureDirectFire(gun);
                    if (replayVersion >= 35) ConfigureBeam(gun);
                }
            }
        }

        private static void ConfigureBeam(Gun gun)
        {
            if (gun.ContinuousBeam || gun.Kind is not (ShotKind.Beam or ShotKind.Disruptor)) return;
            // A heavy burst stays live through the interval after its final pulse.
            // Short optics track for the same time as their original flash.
            float seconds = gun.Sweeping ? gun.Salvo * gun.SalvoDelay : FiringPose.Sustain(gun);
            gun.BeamTicks = Mathf.Max(1, Mathf.RoundToInt(seconds / Dt));
        }

        private static void ConfigureDirectFire(Gun gun)
        {
            if (gun.HighArc || gun.Kind is not (ShotKind.Bolt or ShotKind.Shell)) return;
            gun.DirectProjectile = true;
            gun.Speed = DirectFireSpeed;
        }

        private static bool CombatBallistic(Gun gun) => gun.Trajectory is ShotKind.Shell or ShotKind.Bomb || CombatManual(gun);

        private static bool CombatRay(Gun gun) => gun.Kind == ShotKind.Beam || gun.Kind == ShotKind.Disruptor ||
            gun.Kind == ShotKind.Tractor;

        private static bool CombatKnownContact(Gun gun) => CombatBallistic(gun) || gun.Kind == ShotKind.Torpedo ||
            gun.Kind == ShotKind.Rocket && gun.Turn > 0f;

        private static bool CombatCanUseGun(Unit u, Gun gun) => CombatCanUseGun(CombatCategory(u), gun);

        private static bool CombatCanUseGun(Targets category, Gun gun) => category != Targets.Sub ||
            gun.Kind == ShotKind.Torpedo || gun.Kind == ShotKind.AntiTorpedo || CombatManual(gun) ||
            (gun.Hits & Targets.Sub) != 0;

        private void CombatArmament(Unit u, int index)
        {
            if (!u.Ready || u.Launch != null || u.Owner < 0 || u.Def.Debris) return;
            if (u.Def.Guns.Length == 0 && u.Role != Role.Commander) return;

            if (TrackDuringReload(u, index)) return;
            CombatMounts(u);
            Unit batteryTarget = u.Def.MainBattery == null ? null : Get(u.Target);
            u.Target = 0;
            FlightState flight = null;
            if (UsesFlightState(u) && motionStates.TryGetValue(u.Id, out var state)) flight = state.Flight;
            bool bomber = UsesBomberRuns(u);
            BomberRun run = bomber && motionStates.TryGetValue(u.Id, out var aircraft) ? aircraft.Run : null;
            Order order = u.First;
            bool coordinate = order != null && order.Kind == ActionKind.Coordinate;
            bool directed = order != null && (order.Kind == ActionKind.Attack || order.Kind == ActionKind.Ground || coordinate);
            bool synchronized = !coordinate || Tick >= order.Started;

            for (int slot = 0; slot < u.Mounts.Length; slot++)
            {
                Gun gun = CombatGunAt(u, slot);
                Mount mount = u.Mounts[slot];
                // Carry the turret with its deck, even while reloading or disabled.
                if (gun != null && gun.Deck.Active)
                    mount.Yaw = Mathf.Repeat(mount.Yaw + Mathf.DeltaAngle(u.PrevFacing, u.Facing), 360);
                mount.Cooldown = Mathf.Max(0f, mount.Cooldown - Dt);
                mount.Returning = false;
                bool live = gun?.BeamTicks > 0 && mount.LastGun == gun && mount.Sweep?.Previous != null &&
                    Tick - mount.Sweep.Started < gun.BeamTicks;
                // A disabled or unpowered mount forfeits the rest of the burst.
                if (gun?.BeamTicks > 0 && gun.Sweeping && mount.Burst > 0 &&
                    (!live || !u.Powered || !CombatCanUseGun(u, gun) || mount.DisabledUntil > Tick))
                {
                    mount.Burst = 0;
                    mount.Cooldown = CombatReload(u, gun);
                    continue;
                }
                if (mount.DisabledUntil > Tick)
                {
                    mount.Target = mount.Burst = 0;
                    mount.BraceStart = -1;
                    continue;
                }
                if (flight != null && (flight.Mode == FlightMode.Parked || flight.Mode == FlightMode.Launch ||
                    flight.Mode == FlightMode.Approach))
                {
                    mount.Target = mount.Burst = 0;
                    // Fighters scan in FighterStep. Other aircraft still need a contact to
                    // launch automatically, but cannot fire before clearing the ground.
                    if (u.Role != Role.Fighter && u.Target == 0 && u.First == null && u.Powered && !u.Paused &&
                        u.Stance != 2 && gun != null && !CombatManual(gun) && !CombatIntercepts(gun))
                        u.Target = CombatAcquire(u, gun, ignoreArc: bomber)?.Id ?? 0;
                    continue;
                }
                if (gun == null || !u.Powered || CombatManual(gun) || !CombatCanUseGun(u, gun)) continue;
                if (CombatIntercepts(gun))
                {
                    if (u.Stance != 2 && mount.Cooldown <= 0f) CombatIntercept(u, mount, gun, slot);
                    continue;
                }

                bool runWeapon = bomber && (gun.Kind == ShotKind.Bomb || gun.Kind == ShotKind.Torpedo);
                bool cutting = live && gun.ContinuousBeam;
                Unit target = null;
                bool ground = directed && order.Target == 0 && (order.Kind == ActionKind.Ground || coordinate);
                if (SiegeRules && ground && slot > 0 &&
                    !BombardMount(u, gun, slot, Map.Height(order.Pos) < 0 ? Targets.Sea : Targets.Ground)) ground = false;
                if (directed && order.Target > 0)
                {
                    Unit commanded = Get(order.Target);
                    if (CombatCanAttack(u, gun, commanded, ignoreArc: gun.Deck.Main || cutting)) target = commanded;
                }

                bool covering = SiegeRules && coordinate && order.Target == 0 && !ground;
                if (target == null && !ground && (synchronized || covering) && u.Stance != 2)
                {
                    int priorSlots = splitGunTargets && !runWeapon && !gun.Deck.Main && u.Target != 0 ? slot : 0;
                    Unit previous = Get(priorSlots > 0 ? mount.Target :
                        flight != null && flight.Enemy != 0 ? flight.Enemy : run?.Enemy ?? mount.Target);
                    // Check for new arrivals while reloading and before firing, never midway through a salvo.
                    bool reconsider = priorSlots > 0 && previous != null && mount.Burst == 0 &&
                        (mount.Cooldown <= .001f || Tick % 6 == u.Id % 6) && CombatAssignedGuns(u, priorSlots, previous.Id) > 0;
                    if (SiegeRules && gun.Battery && mount.Burst == 0)
                    {
                        // Throttle empty searches across kilometre-scale batteries.
                        // Recheck reservations at release, including a simultaneous friendly launch.
                        if (previous == null && Tick > u.Birth && Tick % 5 != u.Id % 5 &&
                            mount.BraceStart < 0) continue;
                        if (previous != null && (CoveredBySalvo(u, previous) || Tick % 10 == u.Id % 10))
                            reconsider = true;
                    }
                    // The main battery shares one director. Independent secondary
                    // mounts can still distribute fire across other contacts.
                    if (gun.Deck.Main) previous = batteryTarget ?? previous;
                    target = !reconsider && CombatCanAttack(u, gun, previous, ignoreArc: gun.Deck.Main) && CombatAllowsAuto(u, previous)
                        ? previous : CombatAcquire(u, gun, priorSlots, ignoreArc: gun.Deck.Main);
                    // Prefer a clear shot, then keep sweeping while the hull turns to the next contact.
                    if (cutting && target == null && (order == null || order.Kind is ActionKind.Attack or
                        ActionKind.Advance or ActionKind.Patrol or ActionKind.Guard))
                        target = CombatAcquire(u, gun, ignoreArc: true);
                }
                bool tracking = target != null || ground;
                if (!tracking && (!live || gun.ContinuousBeam || u.Stance == 2))
                {
                    if (live && gun.Sweeping && mount.Burst > 0) mount.Cooldown = CombatReload(u, gun);
                    mount.Target = 0;
                    mount.BraceStart = -1;
                    mount.Burst = 0;
                    if (recenterIdleMounts && mount.Cooldown == 0f && gun.Kind is not (ShotKind.Bomb or ShotKind.Torpedo))
                    {
                        // Hold the last aim through reload, then stow at the same rate used to acquire targets.
                        float rest = Mount.RestPitch(u.Role, slot);
                        mount.Returning = mount.Pitch != rest || Mathf.Abs(Mathf.DeltaAngle(mount.Yaw, u.PrevFacing + gun.Bearing)) > .001f;
                        if (mount.Returning) CombatTraverse(mount, gun, u.Facing + gun.Bearing, rest);
                        else mount.Yaw = u.Facing + gun.Bearing;
                    }
                    continue;
                }

                Vector3 origin = CombatMuzzle(u, gun);
                Vector3 point;
                if (!tracking) point = default;
                else if (target == null)
                {
                    Vector2 mark = SiegeRules && order.Kind == ActionKind.Ground && order.Value > 0
                        ? BombardPoint(u, gun, mount, order, slot) : order.Pos;
                    if (!CombatGroundPoint(u, gun, mark, out point, ignoreArc: cutting))
                    {
                        mount.BraceStart = -1;
                        continue;
                    }
                }
                else
                {
                    point = CombatTargetPoint(gun, target);
                    if (gun.Deck.Main) batteryTarget = target;
                    if (u.Target == 0 || gun.Deck.Main) u.Target = target.Id;
                }

                if (mount.Target != (target?.Id ?? 0)) mount.BraceStart = -1;
                mount.Target = target == null ? 0 : target.Id;
                if (tracking && !(live && gun.Sweeping) && (!gun.Stationary || u.Velocity.sqrMagnitude <= .25f))
                    FiringPose.Prime(mount, gun, Tick, synchronized ? 0 : (order.Started - Tick) * Dt);
                bool aligned = true;
                if (bomber && gun.Kind == ShotKind.Bomb)
                {
                    mount.Yaw = u.Facing;
                    mount.Pitch = 0;
                }
                else aligned = tracking && AimAt(u, mount, gun, target, origin, point, slot == 0 ? index : -1);
                if (SiegeRules && gun.Battery && mount.Burst == 0)
                {
                    if (!aligned || (gun.Stationary && u.Velocity.sqrMagnitude > .25f) || mount.Cooldown > .61f)
                        mount.BraceStart = -1;
                    else if (mount.BraceStart < 0) mount.BraceStart = Tick;
                    if (mount.BraceStart < 0 || Tick - mount.BraceStart < 6) continue;
                }
                if (!synchronized && !covering) continue;
                if (gun.Stationary && u.Velocity.sqrMagnitude > .25f) continue;

                // Ignite once. The live ray deals damage along its actual bearing
                // every step, including the entire turn between two targets.
                if (gun.ContinuousBeam)
                {
                    if (!cutting && !aligned) continue;
                    if (!cutting) CombatFire(u, gun, target, origin, point, gun.Damage, slot);
                    else FiringPose.HeatBeam(mount, gun, Tick);
                    CombatSweep(u, slot, gun, target, origin, point, aligned, gun.Damage);
                    continue;
                }

                // Only an aligned gun can ignite. Once lit, the burst spends its
                // remaining pulses along the bore even as the director retargets.
                float sweepDamage = 0;
                if ((aligned || live && gun.Sweeping && mount.Burst > 0) && mount.Cooldown <= .001f)
                {
                    if (u.Def.Id == "0.bastion4" && slot == 3 && mount.Burst == 0 &&
                        u.Mounts[1].Fired >= 0 && Tick - u.Mounts[1].Fired < 3) continue;
                    if (runWeapon && !BomberRelease(u, run, mount, gun, origin.y - point.y)) continue;
                    int volley = Mathf.Max(1, gun.Salvo);
                    if (mount.Burst <= 0) mount.Burst = volley;
                    mount.Burst--;
                    mount.Cooldown = mount.Burst > 0 ? Mathf.Max(Dt, gun.SalvoDelay) : CombatReload(u, gun);
                    if (Doctrines && !FieldSupport && mount.Burst == 0 && u.Def.Faction == 2)
                        mount.Cooldown = IskurReload(u, gun, target, target?.Pos ?? order.Pos, mount.Cooldown);
                    if (mount.Burst == 0 && Tick < u.SuppressedUntil) mount.Cooldown *= 1.2f;
                    float damage = gun.Damage * (u.Has(Enhancement.Damage) ? 1.35f : 1f);
                    if (Doctrines && u.BrigadePack) damage *= 1.2f;
                    mount.BraceStart = -1;
                    if (aligned) CombatFire(u, gun, target, origin, point, damage, slot);
                    else sweepDamage = damage;
                }
                if (gun.TracksBeam && (live || gun.BeamTicks == 0 || mount.Fired == Tick))
                    CombatSweep(u, slot, gun, target, origin, point, aligned, sweepDamage);
            }

            if (coordinate && synchronized && CombatLaunchMissile(u, order.Target, order.Pos))
                u.Orders.RemoveAt(0);

            if (synchronized && u.AutoCharge && u.Role == Role.Commander && u.Stance != 2)
            {
                Unit target = Get(u.Target);
                if (target == null && u.Powered && u.Cooldown <= 0f) target = CombatAcquire(u, combatOvercharge);
                if (target != null && target.HP >= 100f) CombatCharge(u, target, target.Pos, automatic: true);
            }
        }

        private bool BomberRelease(Unit u, BomberRun run, Mount mount, Gun gun, float height)
        {
            if (run == null || run.Course == Vector2.zero || mount.Target != run.Enemy) return false;
            float ahead = Vector2.Dot(run.Crossing - u.Pos, run.Course);
            if (ahead <= 0) return false;

            // Center the whole salvo on the crossing, rounding to the closest simulation step.
            float fall = gun.Kind == ShotKind.Bomb ? BombFallTime(gun, height) : 1f;
            float interval = Mathf.Max(1, Mathf.CeilToInt(gun.SalvoDelay / Dt)) * Dt;
            float lead = fall + .5f * (gun.Salvo - 1) * interval;
            float speed = u.Velocity.magnitude;
            return ahead <= speed * (lead + Dt * .5f) && (mount.Burst > 0 || ahead >= speed * (fall - 2f * Dt));
        }

        private float CombatReload(Unit u, Gun gun)
        {
            if (u.Layer == Layer.Air && u.Def.Fuel > 0f && u.Fuel <= 0f) return Mathf.Max(Dt, gun.Reload * 1.7f);
            if (u.Def.Building && (u.Role == Role.Artillery || u.Role == Role.Supergun))
                return Mathf.Max(Dt, gun.Reload * (1f - .45f * u.DiscountEnergy));
            return Mathf.Max(Dt, gun.Reload);
        }

        private static float CombatPitch(Vector3 direction, out float flat)
        {
            flat = Mathf.Sqrt(direction.x * direction.x + direction.z * direction.z);
            return Mathf.Atan2(direction.y, Mathf.Max(.001f, flat)) * Mathf.Rad2Deg;
        }

        private static void CombatTraverse(Mount mount, Gun gun, float yaw, float pitch)
        {
            float step = gun.Traverse > 0f ? gun.Traverse * Dt : 360f;
            mount.Yaw = Mathf.Repeat(Mathf.MoveTowardsAngle(mount.Yaw, yaw, step), 360f);
            mount.Pitch = Mathf.MoveTowards(mount.Pitch, pitch, step);
        }

        private bool CombatAim(Unit u, Mount mount, Gun gun, Vector3 direction)
        {
            SolveAngles(direction, mount.Yaw, out float yaw, out float pitch);
            return AimAngles(u, mount, gun, yaw, pitch);
        }

        static void SolveAngles(Vector3 direction, float initialYaw, out float yaw, out float pitch)
        {
            pitch = CombatPitch(direction, out float flat);
            yaw = flat > .001f ? Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg : initialYaw;
        }

        static bool AimAngles(Unit u, Mount mount, Gun gun, float yaw, float pitch)
        {
            if (gun.Deck.Active || gun.ContinuousBeam)
            {
                // Traverse in deck coordinates so a short turn across the
                // excluded sector can never sweep the barrels through the bridge.
                float center = u.Facing + gun.Bearing, limit = gun.Arc * .5f;
                float local = Mathf.Clamp(Mathf.DeltaAngle(center, mount.Yaw), -limit, limit);
                float goal = Mathf.Clamp(Mathf.DeltaAngle(center, yaw), -limit, limit);
                float step = gun.Traverse > 0 ? gun.Traverse * Dt : 360;
                mount.Yaw = Mathf.Repeat(center + Mathf.MoveTowards(local, goal, step), 360);
                float depression = gun.Deck.Active ? gun.Deck.Depression : gun.Elevation;
                mount.Pitch = Mathf.MoveTowards(mount.Pitch, Mathf.Max(pitch, -depression), step);
                if (pitch < -depression) return false;
            }
            else CombatTraverse(mount, gun, yaw, pitch);
            return Mathf.Abs(Mathf.DeltaAngle(mount.Yaw, yaw)) <= 4f &&
                Mathf.Abs(mount.Pitch - pitch) <= 4f && Mathf.Abs(pitch) <= gun.Elevation + .01f &&
                CombatInArc(u, gun, yaw);
        }

        private static bool CombatInArc(Unit u, Gun gun, float yaw)
        {
            if (gun.Arc >= 360f) return true;
            // The off hand rides the turning torso. Keep its fire on the free
            // side of the primary barrels, even when the legs face elsewhere.
            float heading = gun.OffHand && u.Mounts?[0] is { Tracking: true } primary
                ? primary.Yaw : u.Facing;
            return Mathf.Abs(Mathf.DeltaAngle(heading + gun.Bearing, yaw)) <= gun.Arc * .5f;
        }

        private bool CombatInRange(Unit u, Gun gun, Vector2 point, bool ignoreArc = false, Unit target = null)
        {
            Vector2 diff = point - u.Pos;
            float distanceSquared = diff.sqrMagnitude;
            float range = CombatRange(u, gun);
            if (Doctrines && u.Def.Faction == 2 && distanceSquared <= range * range)
                range = IskurRange(u, gun, target, point, planning: false);
            return distanceSquared <= range * range && distanceSquared >= gun.Min * gun.Min &&
                (ignoreArc || gun.Arc >= 360f || distanceSquared < .001f || CombatInArc(u, gun, Mathf.Atan2(diff.x, diff.y) * Mathf.Rad2Deg));
        }

        // Shared live sensor contacts can direct guns, but direct fire still
        // needs an unobstructed trajectory and precision weapons still need sight.
        private bool CombatHasContact(Gun gun, Visibility visible) =>
            visible == Visibility.Visible || (TieredRanges || CombatKnownContact(gun)) && visible >= Visibility.Unknown;

        private bool CombatCanAttack(Unit u, Gun gun, Unit target, bool ignoreArc = false, bool ignoreTerrain = false)
        {
            if (target == null || target == u || target.Dead || target.Carrier != 0 ||
                target.Owner < 0 || Allies(u.Owner, target.Owner) || (gun.Hits & CombatCategory(target)) == 0 ||
                !CombatInRange(u, gun, target.Pos, ignoreArc, target)) return false;

            if (!CombatHasContact(gun, Seen(u.Owner, target))) return false;
            if (ignoreTerrain) return true;
            if (MotionCanSeekShot(u)) return CombatShotPath(CombatMuzzle(u, gun), gun, target) == ShotPath.Clear;
            if (CombatKnownContact(gun)) return true;
            return CombatTerrainFraction(CombatMuzzle(u, gun), CombatTargetPoint(gun, target), gun, 3f) >= 1f;
        }

        private const float GroundAimOffset = .08f;

        private bool CombatGroundPoint(Unit u, Gun gun, Vector2 pos, out Vector3 point, bool ignoreArc = false)
        {
            point = default;
            if (!CombatOnMap(pos) || !CombatInRange(u, gun, pos, ignoreArc)) return false;
            float height = Map.Height(pos);
            Targets category = height < 0f ? Targets.Sea : Targets.Ground;
            if ((gun.Hits & category) == 0 && !(height < -.65f && (gun.Hits & Targets.Sub) != 0)) return false;
            if (gun.Kind == ShotKind.Torpedo && height >= -.35f) return false;
            float y = gun.Kind == ShotKind.Torpedo ? Mathf.Max(height + .25f, -.8f) : Mathf.Max(0f, height) + GroundAimOffset;
            point = new Vector3(pos.x, y, pos.y);
            return true;
        }

        private bool CombatAllowsAuto(Unit u, Unit target)
        {
            if (Doctrines && !FieldSupport && target.Def.Building && u.Def.Id == "3.arty1") return false;
            return u.Stance == 0 || u.Stance == 1 && u.DamageBy.ContainsKey(target.Id);
        }

        private int CombatAssignedGuns(Unit u, int priorSlots, int target)
        {
            int count = 0;
            for (int i = 0; i < priorSlots; i++)
            {
                if (u.Mounts[i].Target != target) continue;
                Gun gun = CombatGunAt(u, i);
                if (gun != null && CombatCanUseGun(u, gun)) count++;
            }
            return count;
        }

        private Unit CombatAcquire(Unit u, Gun gun, int priorSlots = 0, bool ignoreArc = false, bool ignoreTerrain = false)
        {
            Unit best = null;
            float bestScore = float.PositiveInfinity;
            int bestAssigned = int.MaxValue;
            float bestRangeSquared = float.PositiveInfinity;
            foreach (Unit candidate in Nearby(u.Pos, CombatRange(u, gun) + 2f))
            {
                if (candidate == u || !CombatAllowsAuto(u, candidate)) continue;
                if (candidate.Owner < 0) continue;
                float score = CombatPriority(u, candidate);
                if (SiegeRules && gun.Battery)
                {
                    if (assigningSalvos && CoveredBySalvo(u, candidate)) continue;
                    if (u.Priority == 0)
                        score = Seen(u.Owner, candidate) != Visibility.Visible ? 2 :
                            candidate.Def.Building ? 0 : candidate.Velocity.sqrMagnitude < .25f ? 1 : 2;
                }
                if (score > bestScore) continue;
                // Within the chosen priority, spread fire before breaking ties by distance and ID.
                int assigned = priorSlots == 0 ? 0 : CombatAssignedGuns(u, priorSlots, candidate.Id);
                if (score == bestScore && assigned > bestAssigned) continue;
                float range = (candidate.Pos - u.Pos).sqrMagnitude;
                if (score == bestScore && assigned == bestAssigned && (range > bestRangeSquared ||
                    range == bestRangeSquared && best != null && candidate.Id > best.Id)) continue;
                if (!CombatCanAttack(u, gun, candidate, ignoreArc, ignoreTerrain)) continue;
                best = candidate;
                bestScore = score;
                bestAssigned = assigned;
                bestRangeSquared = range;
            }
            return best;
        }

        private static float CombatPriority(Unit u, Unit candidate)
        {
            switch (u.Priority)
            {
                case 1: return candidate.HP;
                case 2: return -candidate.Def.Mass;
                case 3: return candidate.Layer == Layer.Air ? 0f : 1f;
                case 4: return candidate.Def.Building ? 0f : 1f;
                case 5: return candidate.Role == Role.Commander ? 0f : 1f;
                default: return 0f;
            }
        }

        private void CombatCharge(Unit u, Unit target, Vector2 pos, bool automatic = false)
        {
            bool enhanced = u.Def.Faction == 2 && u.Has(Enhancement.Special);
            float cost = enhanced ? 330f : 650f;
            if (!u.Powered || u.Cooldown > .001f || Players[u.Owner].Energy < cost || !CombatCanUseGun(u, combatOvercharge)) return;

            Vector3 point;
            if (target != null)
            {
                if (!CombatCanAttack(u, combatOvercharge, target)) return;
                point = CombatTargetPoint(combatOvercharge, target);
            }
            else if (!CombatGroundPoint(u, combatOvercharge, pos, out point)) return;

            Players[u.Owner].Energy -= cost;
            float delay = useCombatProfiles ? (automatic ? 5f : combatOvercharge.Reload) : 4.5f;
            u.Cooldown = enhanced ? 3.1f : delay;
            Vector3 origin = CombatMuzzle(u, combatOvercharge);
            CombatFire(u, combatOvercharge, target, origin, point, combatOvercharge.Damage * (enhanced ? 1.28f : 1f), 0);
        }

        private void CombatLaunchMissile(Unit u, Command command) => CombatLaunchMissile(u, command.Target, command.Pos);

        private bool CombatLaunchMissile(Unit u, int targetId, Vector2 position)
        {
            if (!u.Powered || u.Ammo <= 0) return false;

            CombatMounts(u);
            Unit target = Get(targetId);
            if (targetId > 0 && (target == null || target.Owner < 0 || Allies(u.Owner, target.Owner) ||
                Seen(u.Owner, target) < Visibility.Unknown)) return false;

            for (int i = 0; i < u.Mounts.Length; i++)
            {
                Gun gun = CombatGunAt(u, i);
                Mount mount = u.Mounts[i];
                if (gun == null || !CombatManual(gun) || mount.Cooldown > .001f) continue;
                Vector3 point;
                if (target != null)
                {
                    if ((gun.Hits & CombatCategory(target)) == 0 || !CombatInRange(u, gun, target.Pos)) continue;
                    point = CombatTargetPoint(gun, target);
                }
                else if (!CombatGroundPoint(u, gun, position, out point)) continue;

                Vector3 origin = CombatMuzzle(u, gun);
                Vector3 direction = CombatVelocity(gun, origin, point, target, false);
                mount.Yaw = Mathf.Repeat(Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg, 360f);
                mount.Pitch = Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg;
                mount.Cooldown = CombatReload(u, gun);
                u.Ammo--;
                CombatFire(u, gun, target, origin, point, gun.Damage, i);
                return true;
            }
            return false;
        }

        internal static Vector3 CombatMuzzle(Unit u, Gun gun) => CombatMuzzle(u, gun, u.Pos, u.Y);

        private static Vector3 CombatMuzzle(Unit u, Gun gun, Vector2 position, float height)
        {
            if (gun.Deck.Active)
            {
                Vector2 pivot = position + MotionDirection(u.Facing) * (gun.Deck.Z * u.Def.Radius);
                float water = u.Def.Layer == Layer.Amphibious ? Mathf.Max(0, height + .116f * u.Def.Radius) : 0;
                return new Vector3(pivot.x, water + gun.Deck.Height * u.Def.Radius, pivot.y);
            }
            Vector3 point = CombatCenter(u, position, height);
            if (u.Layer != Layer.Air && u.Layer != Layer.Sub && !(u.Def.Building && height < -.65f))
                point.y += Mathf.Clamp(u.Def.Radius * .24f, .25f, 2.5f);
            if (gun.Kind == ShotKind.Torpedo && CombatCategory(u, height) == Targets.Sea) point.y = -.3f;
            if (CombatManual(gun)) point.y = Mathf.Max(point.y, .25f);
            return point;
        }

        private static Vector3 CombatTargetPoint(Gun gun, Unit u)
        {
            Vector3 point = CombatCenter(u);
            if (gun.Kind == ShotKind.Torpedo && CombatCategory(u) == Targets.Sea) point.y = -.28f;
            return point;
        }
    }
}
