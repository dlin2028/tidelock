using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        void DrawTactical(Game game, Camera camera, float detail, CameraFrame frame)
        {
            DrawSelectedCues(game, frame);
            if (game.Sensors) DrawSensorNetwork(game, frame);
            game.DrawConstructionGround(camera, frame.Canvas, fleet, frame.PlannedDeposits);
            DrawDeposits(game, camera, detail, frame);
            if (game.Economy) DrawAdjacency(game, detail, frame);
            DrawContacts(game, detail, frame);
            DrawUnits(game, detail, frame);
            DrawPings(game, frame);
        }

        void DrawSelectedCues(Game game, CameraFrame frame)
        {
            const int detailedPaths = 24;
            bool showAll = game.ShowAllOrders;
            if (showAll)
            {
                foreach (Unit unit in world.Units)
                {
                    if ((unit.Orders.Count == 0 && unit.Rally.Count == 0) || !game.ViewerOwns(unit) ||
                        selectedIds.Contains(unit.Id) || world.Seen(game.Viewer, unit) != Visibility.Visible) continue;
                    DrawUnitPaths(game, frame.Canvas, unit, lead: false, compact: true);
                }
            }

            int paths = 0;
            for (int i = 0; i < game.Selected.Count; i++)
            {
                Unit unit = world.Get(game.Selected[i]);
                if (unit == null || unit.Carrier != 0 || world.Seen(game.Viewer, unit) != Visibility.Visible) continue;
                bool friendly = Friendly(game.Viewer, unit.Owner);

                bool building = friendly && unit.Def.Builder && (game.Tool == ActionKind.Build || game.Blueprint != null);
                if (building || game.Ranges)
                {
                    Vector2 origin = Vector2.LerpUnclamped(unit.Prev, unit.Pos, game.Alpha);
                    if (building)
                    {
                        float footprint = game.Blueprint != null ? game.Blueprint.Radius : 0;
                        AddRange(origin, unit.Def.Reach + footprint + .1f, RangeInk.Construction, .85f, 1.45f, true);
                    }
                    if (game.Ranges)
                    {
                        AddWeaponRanges(unit, origin, Mathf.LerpAngle(unit.PrevFacing, unit.Facing, game.Alpha));
                        if (unit.Shield > 0)
                            AddRange(origin, unit.Def.Bubble, RangeInk.Shield, .75f, 1.35f, true);
                    }
                }

                if (friendly && (showAll || (game.Paths && paths < detailedPaths)) && (unit.Orders.Count > 0 || unit.Rally.Count > 0))
                {
                    DrawUnitPaths(game, frame.Canvas, unit, i == 0, paths >= detailedPaths);
                    paths++;
                }
            }
            DrawCombinedRanges(frame);
        }

        void AddWeaponRanges(Unit unit, Vector2 origin, float facing)
        {
            for (int i = 0; i < unit.Mounts.Length; i++)
            {
                Gun gun = world.CombatGunAt(unit, i);
                if (gun == null) continue;
                Color color = RangeInk.Weapon(gun);
                bool sector = gun.Arc < 360 && (gun.Battery || unit.Def.Tier == 4 || gun.Bearing != 0);
                bool dashed = false;
                for (int j = 0; j < i; j++)
                {
                    Gun earlier = world.CombatGunAt(unit, j);
                    if (earlier != null && Mathf.Abs(earlier.Range - gun.Range) < .7f && RangeInk.Weapon(earlier) != color)
                    {
                        dashed = true;
                        break;
                    }
                }
                AddRange(origin, World.CombatRange(unit, gun), color, .82f, 1.55f, dashed,
                    gun.Min > 1 ? gun.Min : 0, sector ? facing + gun.Bearing : 0, sector ? gun.Arc : 360, unit.Def.Radius);
            }
        }

        void DrawSensorNetwork(Game game, CameraFrame frame)
        {
            foreach (Unit unit in world.Units)
            {
                if (!unit.Powered || !Friendly(game.Viewer, unit.Owner) || unit.Def.Debris) continue;
                bool selected = selectedIds.Contains(unit.Id);
                if (!selected && unit.Def.Radar <= 0 && world.SonarRange(unit) <= 0 && unit.Def.Omni <= 0 &&
                    unit.Def.Jamming <= 0 && unit.Def.Veil <= 0) continue;
                if (world.Seen(game.Viewer, unit) != Visibility.Visible) continue;
                Vector2 origin = Vector2.LerpUnclamped(unit.Prev, unit.Pos, game.Alpha);
                float alpha = selected ? .82f : .37f;
                if (selected) AddRange(origin, world.VisualRange(unit), RangeInk.Vision, .48f, 1.1f, true);
                AddRange(origin, unit.Def.Radar, RangeInk.Radar, alpha, 1.35f, false);
                AddRange(origin, world.SonarRange(unit), RangeInk.Sonar, alpha, 1.35f, true);
                AddRange(origin, unit.Def.Omni, RangeInk.Omni, alpha, 1.65f, false);
                AddRange(origin, unit.Def.Jamming, RangeInk.Jamming, alpha, 1.35f, true);
                AddRange(origin, unit.Def.Veil, RangeInk.Stealth, alpha, 1.35f, true);
            }
            DrawCombinedRanges(frame);
        }

        void DrawUnitPaths(Game game, SignalCanvas canvas, Unit unit, bool lead, bool compact)
        {
            Vector2 origin = Xz(Pose(unit, game.Alpha));
            if (unit.Orders.Count > 0) DrawPath(game, canvas, origin, unit, false, lead ? 1 : .60f, compact);
            if (unit.Rally.Count > 0) DrawPath(game, canvas, origin, unit, true, lead ? .9f : .48f, compact);
        }

        void DrawPath(Game game, SignalCanvas canvas, Vector2 at, Unit unit, bool rally, float alpha, bool compact)
        {
            var orders = rally ? unit.Rally : unit.Orders;
            int count = Mathf.Min(orders.Count, 32);
            Vector2 previous = canvas.Project(Surface(at, .55f));
            void Segment(Vector2 end, Color tint, float width)
            {
                if (compact) canvas.Line(previous, end, tint);
                else canvas.Stipple(previous, end, tint, width);
                previous = end;
            }

            for (int i = 0; i < count; i++)
            {
                Order order = orders[i];
                Unit target = order.Target > 0 && order.Kind != ActionKind.AreaReclaim ? world.Get(order.Target) : null;
                Vector2 ground = target != null && world.Seen(game.Viewer, target) == Visibility.Visible ? target.Pos : order.Pos;
                if (target == null && order.Kind == ActionKind.SelfDestruct) continue;
                Vector2 p = canvas.Project(Surface(ground, .55f));
                Color color = WaypointColor(order.Kind);
                if (!rally && i == 0 && (order.Kind == ActionKind.Move || order.Kind == ActionKind.Advance ||
                    order.Kind == ActionKind.Patrol || order.Kind == ActionKind.Build))
                {
                    int routeEnd = Mathf.Min(40, unit.Route.Count);
                    for (int node = 0; node < routeEnd; node++)
                    {
                        Vector2 pass = canvas.Project(Surface(unit.Route[node], .45f));
                        Segment(pass, Opacity(color, .40f * alpha), 1.12f);
                    }
                }
                Segment(p, Opacity(color, .68f * alpha), 1.2f);
                if (compact)
                {
                    if (canvas.Contains(p, 2)) canvas.Fill(p - Vector2.one * 1.5f, 3, 3, Opacity(color, alpha));
                    continue;
                }
                if (canvas.Contains(p, 9))
                {
                    canvas.Polygon(p, i == 0 ? 5 : 3.7f, i == 0 ? 5 : 3.7f, rally ? 3 : 4, rally ? -Mathf.PI * .5f : 0,
                        Opacity(NearBlack, .84f * alpha), Opacity(color, .95f * alpha), 1.35f);
                    if (i == 0 && !rally) canvas.Fill(p - Vector2.one, 2, 2, Opacity(color, alpha));
                }
                if (order.Kind == ActionKind.Ground && order.Value > 0)
                    DrawCoverage(canvas, ground, Mathf.Min(250, order.Value), Opacity(Coral, .7f * alpha), 1.25f, true);
                if (order.Kind == ActionKind.AreaReclaim)
                    DrawCoverage(canvas, ground, order.Value > 0 ? order.Value : 25, Opacity(Gold, .58f * alpha), 1.1f, true);
            }
        }

        static Color WaypointColor(ActionKind kind)
        {
            switch (kind)
            {
                case ActionKind.Attack:
                case ActionKind.Coordinate:
                case ActionKind.Ground:
                case ActionKind.Missile:
                case ActionKind.Advance:
                    return Coral;
                case ActionKind.Build:
                case ActionKind.Reclaim:
                case ActionKind.AreaReclaim:
                case ActionKind.Capture:
                    return Gold;
                case ActionKind.Assist:
                case ActionKind.Repair:
                case ActionKind.Guard:
                    return Green;
                case ActionKind.Ferry:
                case ActionKind.Load:
                case ActionKind.Unload:
                    return Violet;
                default:
                    return Teal;
            }
        }

        void DrawDeposits(Game game, Camera camera, float detail, CameraFrame frame)
        {
            SignalCanvas canvas = frame.Canvas;
            foreach (Deposit deposit in world.Map.Deposits)
            {
                float radius = BuildingGrid.DepositRadius(deposit.Kind);
                float height = game.SurfaceHeight(deposit.Pos);
                Vector3 anchor = new Vector3(deposit.Pos.x, Mathf.Max(0, height) + .08f, deposit.Pos.y);
                float pixel = canvas.UnitsPerPixel(anchor);
                if (!canvas.InView(anchor, 2 * radius + 18 * pixel) ||
                    frame.PlannedDeposits.Contains(deposit.Pos)) continue;
                Vector2 p = canvas.Project(anchor);
                bool hydro = deposit.Kind == DepositKind.Hydro;
                Role role = hydro ? Role.Hydro : Role.Extractor;
                bool planning = game.Blueprint?.Role == role;
                Color color = hydro ? Ink.HydroDeposit : Ink.MassDeposit;
                bool occupied = false;
                foreach (Unit unit in world.Near(deposit.Pos, 2.2f))
                {
                    if (unit.Role != role || world.Seen(game.Viewer, unit) != Visibility.Visible) continue;
                    occupied = true;
                    break;
                }

                if (occupied && !game.Economy && !planning) continue;
                float pixels = radius / pixel;
                float ground = occupied ? 0 : Mathf.InverseLerp(11, 14, pixels);
                float icon = Mathf.Lerp(6, 8, detail) * (hydro ? 1.2f : 1);
                float bottom = p.y + icon;
                float alpha = occupied ? .46f : planning || game.Economy ? 1 : .9f;
                if (!occupied && game.ShowingBuildFootprints)
                    bottom = game.DrawSiteBox(canvas, anchor, radius, color, .07f, icon + 3);
                if (ground > 0)
                {
                    if (height > 0) fleet?.QueueDepositModel(camera, deposit, height, ground);
                    bottom = Mathf.Max(bottom, DrawDepositGround(game, camera, frame, deposit.Pos, radius, pixels,
                        Opacity(color, alpha * ground), height <= 0));
                }
                if (ground < 1)
                {
                    float ink = (1 - ground) * alpha;
                    int sides = hydro ? 6 : 4;
                    canvas.Polygon(p, icon * 1.1f, icon * .93f, sides, 0, Opacity(NearBlack, ink),
                        Opacity(color, ink), 1.8f);
                    canvas.Polygon(p, icon * .47f, icon * .43f, sides, 0, Opacity(color, ink), Color.clear);
                }
                if (game.Labels && ((game.Economy && !occupied) || planning))
                    frame.Labels.Add(new ScreenLabel(new Vector2(p.x, bottom + 4), hydro ? "HYDRO" : "MASS", Opacity(color, alpha), 10));
            }
        }

        static float DrawDepositGround(Game game, Camera camera, CameraFrame frame, Vector2 site, float radius,
            float pixels, Color color, bool submerged)
        {
            SignalMesh mesh = frame.Effects;
            int steps = Mathf.Clamp(Mathf.CeilToInt(pixels * .2f), 5, 24);
            float pixel = radius / pixels;
            float rim = 5 / pixels;
            Color shadow = Opacity(NearBlack, .62f * color.a);
            Color edge = Opacity(color, .78f);
            float bottom = 0;

            Vector3 Point(Vector2 offset)
            {
                Vector2 p = site + offset * radius;
                return new Vector3(p.x, Mathf.Max(0, game.SurfaceHeight(p)) + .08f, p.y);
            }

            void Edge(Vector3 a, Vector3 b)
            {
                Ribbon(mesh, camera, a, b, 3 * pixel, shadow, shadow);
                Ribbon(mesh, camera, a, b, 1.4f * pixel, edge, edge);
                bottom = Mathf.Max(bottom, frame.Canvas.Project(a).y);
            }

            // Keep the center mark at the waterline so it stays inside the ring at shallow viewing angles.
            if (submerged)
            {
                void Diamond(float size, Color tint) => mesh.Quad(Point(Vector2.right * size), Point(Vector2.up * size),
                    Point(Vector2.left * size), Point(Vector2.down * size), tint);
                Diamond(.41f, shadow);
                Diamond(.31f, color);
            }

            Vector2 axis = Vector2.right;
            for (int quadrant = 0; quadrant < 4; quadrant++)
            {
                Vector2 next = new Vector2(-axis.y, axis.x);
                if (!game.ShowingBuildFootprints)
                {
                    Vector3 a = Point(axis - .88f * next), b = Point(axis), c = Point(axis + .88f * next);
                    Edge(a, b);
                    Edge(b, c);
                    Edge(c, Point(.88f * axis + next));
                }
                Vector3 inner = default, outer = default;
                for (int i = 0; i <= steps; i++)
                {
                    float angle = (8 + 74f * i / steps) * Mathf.Deg2Rad;
                    Vector2 ray = axis * Mathf.Cos(angle) + next * Mathf.Sin(angle);
                    Vector3 a = Point(.64f * ray), b = Point(.84f * ray);
                    if (i > 0)
                    {
                        Vector3 start = (outer - inner) * rim, end = (b - a) * rim;
                        mesh.Quad(inner - start, outer + start, b + end, a - end, shadow);
                        mesh.Quad(inner, outer, b, a, edge, color, color, edge);
                    }
                    inner = a;
                    outer = b;
                }
                axis = next;
            }
            return bottom;
        }

        void DrawContacts(Game game, float detail, CameraFrame frame)
        {
            foreach (Contact contact in world.Contacts(game.Viewer))
            {
                Vector2 p = frame.Canvas.Project(Surface(contact.Pos, .75f));
                if (!frame.Canvas.Contains(p, 18)) continue;
                if (contact.Def == null)
                {
                    DrawUnidentified(frame.Canvas, p, detail);
                    continue;
                }
                float age = Age(game, contact.Tick);
                Color tint = Opacity(Gold, Mathf.Lerp(.56f, .37f, age / 70));
                SignalGlyph.Unit(frame.Canvas, p, contact.Def, 8.5f, tint, Opacity(NearBlack, .55f));
                frame.Canvas.Line(p + new Vector2(-8, 15), p + new Vector2(-4, 15), tint);
                frame.Canvas.Line(p + new Vector2(-1, 15), p + new Vector2(1, 15), tint);
                frame.Canvas.Line(p + new Vector2(4, 15), p + new Vector2(8, 15), tint);
            }
        }

        static void DrawUnidentified(SignalCanvas canvas, Vector2 p, float detail)
        {
            float radius = Mathf.Lerp(6.5f, 8.7f, detail);
            Color color = Opacity(Gold, .83f);
            canvas.Polygon(p, radius, radius * .72f, 4, 0, Opacity(NearBlack, .68f), color, 1.15f);
            canvas.Fill(p - Vector2.one * .9f, 1.8f, 1.8f, color);
        }

        static float IconOpacity(float detail) => Mathf.Clamp01((1 - detail) * 1.45f);

        // Finish the selection handoff when icons and models reach equal opacity.
        static float SelectedIconOpacity(float transition) => Mathf.Clamp01(2 * transition);

        void DrawUnits(Game game, float detail, CameraFrame frame)
        {
            float transition = IconOpacity(detail);
            if (frame.GlyphInk != null) frame.SetGlyphStyle(detail, transition);
            bool salvage = game.Salvage || game.Tool == ActionKind.Reclaim || game.Tool == ActionKind.AreaReclaim;
            bool wrecks = !salvage && !game.Tool.HasValue && detail >= .5f && game.HasSelectedBuilder();
            int markers = 0;
            foreach (Unit unit in world.Units)
            {
                if (unit.Dead || unit.Carrier != 0) continue;
                bool selected = selectedIds.Contains(unit.Id);
                Visibility seen = world.Seen(game.Viewer, unit);
                if (seen <= Visibility.Memory) continue;

                if (seen == Visibility.Unknown)
                {
                    Vector2 track = frame.Canvas.Project(Surface(unit.Pos, .75f));
                    if (frame.Canvas.Contains(track, 18)) DrawUnidentified(frame.Canvas, track, detail);
                    continue;
                }
                if (seen == Visibility.Tracked)
                {
                    Vector2 track = frame.Canvas.Project(Surface(unit.Pos, .75f));
                    if (!frame.Canvas.Contains(track, 18)) continue;
                    SignalGlyph.Unit(frame.Canvas, track, unit.Def, 8.8f, Opacity(Gold, .88f), Opacity(NearBlack, .82f));
                    frame.Canvas.Line(track + new Vector2(-5, 15), track + new Vector2(5, 15), Opacity(Gold, .69f), 1.15f);
                    continue;
                }

                if (unit.Def.Debris)
                {
                    if (!salvage && (!wrecks || unit.Role != Role.Wreck || markers >= 100 ||
                        (unit.Ruin != null && Age(game, unit.Ruin.Tick) < unit.Ruin.Settle))) continue;
                    if (unit.Salvage + unit.SalvageEnergy <= .25f) continue;
                    Vector3 origin = unit.Ruin == null ? Pose(unit, game.Alpha) : unit.Ruin.Marker;
                    Vector2 marker = frame.Canvas.Project(origin);
                    if (!frame.Canvas.Contains(marker, 12)) continue;
                    DrawSalvage(game.Salvage && game.Labels, detail, frame, unit, marker);
                    markers++;
                    continue;
                }

                if (unit.Def.Building && game.ShowingBuildFootprints)
                    game.DrawBuildingFootprint(frame.Canvas, unit);

                Vector3 position = Pose(unit, game.Alpha);
                Vector2 p = frame.Canvas.Project(position);
                if (!frame.Canvas.Contains(p, 28)) continue;
                if (!selected) DrawVisibleUnit(game, detail, transition, frame, unit, position, p, false);
            }

            for (int i = 0; i < game.Selected.Count; i++)
            {
                Unit unit = world.Get(game.Selected[i]);
                if (unit == null || unit.Carrier != 0 || unit.Def.Debris ||
                    world.Seen(game.Viewer, unit) != Visibility.Visible) continue;
                Vector3 position = Pose(unit, game.Alpha);
                Vector2 p = frame.Canvas.Project(position);
                if (!frame.Canvas.Contains(p, 38)) continue;
                DrawVisibleUnit(game, detail, transition, frame, unit, position, p, true);
            }
        }

        void DrawVisibleUnit(Game game, float detail, float transition, CameraFrame frame, Unit unit,
            Vector3 position, Vector2 p, bool selected)
        {
            SignalCanvas canvas = frame.Canvas;
            Color team = game.Team(unit.Owner);
            bool commander = unit.Role == Role.Commander;
            float baseRadius = commander ? 12 : unit.Def.Tier >= 4 ? 11 : 9.4f;
            float radius = baseRadius * Mathf.Lerp(.76f, 1, detail);
            float iconOpacity = selected ? SelectedIconOpacity(transition) : transition;

            if (iconOpacity > .03f)
            {
                bool full = frame.SpaceFor(p) || (selected && selectedIds.Count == 1) || commander || unit.Def.Tier >= 4;
                if (frame.GlyphInk != null)
                {
                    var key = (unit.Def, team, selected, full);
                    if (!frame.Glyphs.TryGetValue(key, out var marks))
                    {
                        DrawIcon(glyph, Vector2.zero, unit.Def, baseRadius * .76f, team, 1, full, selected);
                        Vector2[] overview = glyph.OverviewPositions();
                        DrawIcon(glyph, Vector2.zero, unit.Def, baseRadius, team, 1, full, selected);
                        marks = new GlyphBatch(glyph.Bake(overview), selected ? frame.SelectedInk : frame.GlyphInk);
                        frame.Glyphs.Add(key, marks);
                    }
                    canvas.Stamp(marks, p);
                }
                else DrawIcon(canvas, p, unit.Def, radius, team, iconOpacity, full, selected);
            }
            bool construction = unit.Def.Building && (unit.Progress < 1 || unit.Project > .001f) &&
                game.ViewerOwns(unit) && game.ShowAllOrders;
            bool powerWarning = game.ShowPowerWarning(unit);
            if (detail <= .35f && !commander && !selected && !construction && !powerWarning) return;

            float capacity = Mathf.Max(1, unit.MaxHP);
            float remaining = unit.HP / capacity;
            float fill = game.HealthBarHP(unit) / capacity;
            bool friendly = Friendly(game.Viewer, unit.Owner);
            bool work = unit.Progress < 1 || (friendly && unit.Project > .001f);
            bool shield = unit.Shield > .01f && (selected || remaining < .99f);
            bool canShowStatus = (selected && selectedIds.Count == 1) || commander || detail > .35f;
            bool showHealth = canShowStatus && game.Health && (selected || Mathf.Min(remaining, fill) < .995f || shield);
            bool showWork = construction || (canShowStatus && work);
            bool showEconomy = game.Economy && game.Labels && detail >= .44f &&
                unit.Ready && unit.Def.Building && friendly && unit.Powered;
            if (!selected && !showWork && !showHealth && !powerWarning && !showEconomy) return;

            float bottom = DrawFootprint(frame, unit, game.Alpha, position, p, radius + 6.5f, transition, team,
                selected ? 1 - iconOpacity : 0);
            Vector2 status = new Vector2(p.x, bottom + 2);
            float size = commander ? 52f : (selected || construction) ? 42f : 32f;
            if (showHealth)
            {
                Color health = remaining > .60f ? Green : remaining > .30f ? Gold : Coral;
                DrawBar(canvas, ref status, size, fill, health, 4f);
                if (shield)
                {
                    float maximum = unit.Def.Shield + (unit.Has(Enhancement.Shield) ? 650 : 0);
                    DrawBar(canvas, ref status, size, unit.Shield / Mathf.Max(maximum, 1), Blue, 3f);
                }
            }
            if (showWork)
                DrawBar(canvas, ref status, size, unit.Progress < 1 ? unit.Progress : unit.Project, Gold, construction ? 4 : 3);
            if (selected && friendly && game.Health && unit.Def.Fuel > 0 && unit.Fuel < unit.Def.Fuel * .995f)
                DrawBar(canvas, ref status, size, unit.Fuel / unit.Def.Fuel, Teal, 3f);
            if (selected && friendly && game.Health && unit.Level > 0 && (showHealth || showWork || powerWarning))
                DrawVeterancy(canvas, ref status, unit.Level);
            if (powerWarning) DrawPowerWarning(canvas, ref status, detail);

            if (selected && game.Labels && (commander || unit == game.Lead && (detail > .2f || selectedIds.Count == 1)))
            {
                string label = selectedIds.Count == 1 && friendly && unit.Def.AmmoMax > 0
                    ? game.RoleTitle(unit.Def) + "  " + unit.Ammo + "/" + unit.Def.AmmoMax
                    : game.RoleTitle(unit.Def);
                int fontSize = commander ? 12 : 11;
                frame.Labels.Add(new ScreenLabel(status, label, Opacity(Ivory, .92f), fontSize));
                status.y += fontSize + 6;
            }
            if (showEconomy) DrawEconomyLabel(frame, unit, status);
        }

        static void DrawIcon(SignalCanvas canvas, Vector2 p, Spec def, float radius, Color team, float opacity,
            bool full, bool selected)
        {
            Color face = selected ? Color.Lerp(team, Color.white, .48f) : team;
            SignalGlyph.Unit(canvas, p, def, radius, Opacity(face, opacity), Opacity(NearBlack, opacity),
                selected, compact: !full);
        }

        static void DrawPowerWarning(SignalCanvas canvas, ref Vector2 status, float detail)
        {
            float scale = Mathf.Lerp(.75f, 1.1f, detail);
            Vector2 bottom = status + new Vector2(0, 18 * scale + 1);
            Vector2 Point(float x, float y) => bottom + new Vector2(x, -y) * scale;
            canvas.SolidTriangle(Point(0, 18), Point(-10, 0), Point(10, 0), NearBlack);
            canvas.SolidTriangle(Point(0, 15.5f), Point(-8, 1.25f), Point(8, 1.25f), Gold);
            canvas.SolidTriangle(Point(1, 12), Point(-3, 6), Point(1, 6), NearBlack);
            canvas.SolidTriangle(Point(-1, 2), Point(3, 8), Point(-1, 8), NearBlack);
            status.y = bottom.y + 1;
        }

        static void DrawVeterancy(SignalCanvas canvas, ref Vector2 status, int level)
        {
            int count = Mathf.Min(5, level);
            for (int i = 0; i < count; i++)
            {
                Vector2 medal = status + new Vector2((i - (count - 1) * .5f) * 5, 3);
                canvas.Polygon(medal, 1.8f, 1.8f, 4, 0, Gold, Color.clear);
            }
            status.y += 6;
        }

        static readonly Quaternion CornerPlane = Quaternion.Euler(90, 0, 0);
        const float MaxCornerPixel = .1f;

        float DrawFootprint(CameraFrame frame, Unit unit, float alpha, Vector3 position, Vector2 point, float iconExtent,
            float transition, Color team, float cornerOpacity)
        {
            SignalCanvas canvas = frame.Canvas;
            float iconBottom = point.y + iconExtent;
            if (transition >= 1 || canvas.UnitsPerPixel(position) <= 0) return iconBottom;

            float radius = unit.Def.Radius;
            Bounds bounds = fleet?.SelectionBounds(unit.Def) ?? new Bounds(Vector3.zero, Vector3.one * (2 * radius));
            Vector2 half = new Vector2(bounds.extents.x, bounds.extents.z) + Vector2.one * (.25f * radius);
            Vector3 offset = new Vector3(bounds.center.x, 0, bounds.center.z);

            // Status bars clear the footprint at any heading, then follow the strategic icon.
            float reach = (half + new Vector2(Mathf.Abs(offset.x), Mathf.Abs(offset.z))).magnitude;
            float edge = canvas.Project(position - frame.GroundForward * reach).y;
            float bottom = Mathf.Lerp(Mathf.Max(iconBottom, edge), iconBottom, transition);
            if (cornerOpacity <= 0) return bottom;

            var model = fleet?.SelectionPose(unit.Id) ?? new UnityEngine.Pose(position,
                Quaternion.Euler(0, Mathf.LerpAngle(unit.PrevFacing, unit.Facing, alpha), 0));
            Vector3 center = model.position + model.rotation * offset;
            Matrix4x4 plane = Matrix4x4.TRS(center, model.rotation * CornerPlane, new Vector3(half.x, half.y, 1));
            if (frame.GlyphInk != null)
            {
                if (!frame.Corners.TryGetValue(team, out var corners))
                {
                    DrawCorners(glyph, 0, Vector2.one, team);
                    Vector2[] offsets = glyph.OverviewPositions();
                    DrawCorners(glyph, 1, Vector2.zero, team);
                    corners = new GlyphBatch(glyph.Bake(offsets), frame.CornerInk);
                    frame.Corners.Add(team, corners);
                }
                canvas.Stamp(corners, plane);
            }
            else
            {
                float pixel = Mathf.Min(canvas.UnitsPerPixel(center), MaxCornerPixel * Mathf.Min(half.x, half.y));
                DrawCorners(canvas, 1, new Vector2(pixel / half.x, pixel / half.y), team, plane, cornerOpacity);
            }
            return bottom;
        }

        static void DrawCorners(SignalCanvas canvas, float extent, Vector2 pixel, Color team, Matrix4x4? plane = null,
            float opacity = 1)
        {
            void Stroke(Vector2 p, float width, float height, Color color)
            {
                if (!plane.HasValue)
                {
                    canvas.Fill(p, width, height, color);
                    return;
                }
                Matrix4x4 world = plane.Value;
                Vector2 Vertex(float x, float y) => canvas.Project(world.MultiplyPoint3x4(new Vector3(p.x + x, p.y + y, 0)));
                canvas.Quad(Vertex(0, 0), Vertex(width, 0), Vertex(width, height), Vertex(0, height), color);
            }

            Color accent = Color.Lerp(team, Ivory, .46f);
            for (int layer = 0; layer < 2; layer++)
            {
                Vector2 inset = layer * pixel;
                Vector2 width = (3.8f - 2 * layer) * pixel;
                Vector2 length = Vector2.one * (.5f * extent) - 2 * inset;
                Color color = Opacity(layer == 0 ? NearBlack : accent, opacity);
                for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                {
                    Vector2 tip = new Vector2(x * (extent - inset.x), y * (extent - inset.y));
                    Stroke(tip, -x * length.x, -y * width.y, color);
                    Stroke(tip - new Vector2(0, y * width.y), -x * width.x, -y * (length.y - width.y), color);
                }
            }
        }

        static void DrawBar(SignalCanvas canvas, ref Vector2 status, float width, float progress, Color color, float height)
        {
            Vector2 p = status + new Vector2(-width * .5f, 1);
            canvas.Fill(p - Vector2.one, width + 2, height + 2, Opacity(NearBlack, .92f));
            canvas.Fill(p, width, height, Opacity(color, .20f));
            canvas.Fill(p, width * Mathf.Clamp01(progress), height, Opacity(color, .92f));
            status.y += height + 2;
        }

        void DrawSalvage(bool labels, float detail, CameraFrame frame, Unit unit, Vector2 p)
        {
            float value = Mathf.Max(unit.Salvage, unit.SalvageEnergy / 6);
            if (value < 2f && detail < .28f) return;
            bool wreck = unit.Role == Role.Wreck;
            float alpha = wreck ? .96f : .67f;
            Color color = Opacity(Gold, alpha);
            frame.Canvas.Polygon(p, 4, 3.2f, 4, 0, Opacity(NearBlack, .82f), color, 1.05f);
            Vector2 status = p + new Vector2(0, 5);
            if (wreck && detail >= .5f)
            {
                Vector2 tip = p + new Vector2(0, 6);
                frame.Canvas.Line(p + new Vector2(-4, 9), tip, color, 1.5f);
                frame.Canvas.Line(p + new Vector2(4, 9), tip, color, 1.5f);
                status.y += 7;
                if (unit.HP < unit.MaxHP)
                    DrawBar(frame.Canvas, ref status, 30, unit.HP / unit.MaxHP, Gold, 3);
            }
            if (!labels || (detail < .47f && value < 35) || !frame.SpaceFor(p)) return;
            int mass = Mathf.CeilToInt(unit.Salvage);
            int energy = Mathf.CeilToInt(unit.SalvageEnergy);
            string label = mass > 0 && energy > 0 ? $"{mass} M · {energy} E" : mass > 0 ? $"{mass} M" : $"{energy} E";
            frame.Labels.Add(new ScreenLabel(status, label, color, 10));
        }

        void DrawAdjacency(Game game, float detail, CameraFrame frame)
        {
            if (detail < .18f) return;
            foreach (Unit unit in world.Units)
            {
                if (!unit.Ready || !unit.Def.Building || !Friendly(game.Viewer, unit.Owner) ||
                    world.Seen(game.Viewer, unit) != Visibility.Visible) continue;
                Vector2 p = frame.Canvas.Project(Surface(unit.Pos, .55f));
                if (!frame.Canvas.Contains(p, 50)) continue;

                foreach (Unit other in world.Near(unit.Pos, (world.SiteRadius(unit.Def) + largestBuilding) * 1.42f + .25f))
                {
                    if (other.Id <= unit.Id || !other.Def.Building || world.AdjacencyEdge(unit, other) <= 0) continue;
                    bool donor = world.IndustryAdjacency(other, unit);
                    bool recipient = world.IndustryAdjacency(unit, other);
                    if (!donor && !recipient) continue;

                    Unit source = donor ? unit : other;
                    Color color = source.Def.MassIn != 0 || source.Role == Role.MassStorage ? Gold : Teal;
                    Vector2 q = frame.Canvas.Project(Surface(other.Pos, .55f));
                    Vector2 direction = (q - p).normalized;
                    Vector2 start = Vector2.Lerp(p, q, .24f);
                    Vector2 end = Vector2.Lerp(p, q, .76f);
                    frame.Canvas.Line(start, end, Opacity(NearBlack, .82f), 3.25f);
                    frame.Canvas.Line(start, end, Opacity(color, .83f), 1.45f);
                    Vector2 marker = (start + end) * .5f;
                    Vector2 arrow = donor ? direction : -direction;
                    Vector2 perpendicular = new Vector2(-arrow.y, arrow.x);
                    frame.Canvas.SolidTriangle(marker + arrow * 3.5f,
                        marker - arrow * 3.5f + perpendicular * 2.6f, marker - arrow * 3.5f - perpendicular * 2.6f, color);
                }
            }
        }

        void DrawEconomyLabel(CameraFrame frame, Unit unit, Vector2 status)
        {
            if (unit.DiscountMass > .01f || unit.DiscountEnergy > .01f)
            {
                string massCredit = unit.DiscountMass > .01f ? "-" + (100 * unit.DiscountMass).ToString("0") + "% M" : "";
                string energyCredit = unit.DiscountEnergy > .01f ? "-" + (100 * unit.DiscountEnergy).ToString("0") + "% E" : "";
                string credit = (massCredit + "  " + energyCredit).Trim();
                frame.Labels.Add(new ScreenLabel(status, credit, Ivory, 10));
            }
            else
            {
                float mass = (unit.Def.MassIn + unit.MassBonus) * world.Config.Income;
                float energy = (unit.Def.EnergyIn + unit.EnergyBonus) * world.Config.Income;
                string value = mass > .05f ? "+" + mass.ToString("0.#") + " M" :
                    energy > .05f ? "+" + energy.ToString("0.#") + " E" : "";
                if (value.Length > 0)
                    frame.Labels.Add(new ScreenLabel(status, value, mass > .05f ? Gold : Teal, 11));
            }
        }

        void DrawPings(Game game, CameraFrame frame)
        {
            foreach (Notice notice in world.Notices)
            {
                if (!notice.Ping || !world.CanReadNotice(notice, game.Viewer)) continue;
                float age = Age(game, notice.Tick);
                float duration = notice.Annotation ? 60 : 6.5f;
                if (age > duration) continue;
                float alpha = Mathf.Clamp01((duration - age) * .7f);
                float wave = Mathf.Repeat(age * .83f, 1);
                Vector2 p = frame.Canvas.Project(Surface(notice.Pos, .8f));
                if (!frame.Canvas.Contains(p, 32)) continue;

                Color team = notice.Owner >= 0 ? game.Team(notice.Owner) : Teal;
                float outer = 15 + wave * 30;
                if (age < 6.5f) frame.Canvas.Ring(p, outer, outer * .75f, Opacity(team, .69f * alpha * (1 - wave)), 28, 1.45f);
                frame.Canvas.Polygon(p, 9, 7, 4, 0, Opacity(NearBlack, .85f * alpha), Opacity(team, alpha), 1.55f);
                frame.Canvas.Fill(p - Vector2.one * 1.4f, 2.8f, 2.8f, Opacity(Ivory, alpha));
                if (game.Labels)
                {
                    string name = string.IsNullOrWhiteSpace(notice.Text) ? "PING" : notice.Text;
                    frame.Labels.Add(new ScreenLabel(p + new Vector2(0, 12), name, Opacity(Ivory, alpha), 12));
                }
            }
        }
    }
}
