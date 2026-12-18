using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        // Shared corners for the three by three terrain overlay, in camera pixels.
        readonly Vector2[] constructionGrid = new Vector2[16];

        Vector3 ConstructionSurface(Vector2 p) => new Vector3(p.x, Mathf.Max(0, W.Map.Height(p)) + .08f, p.y);

        internal void DrawConstructionGround(Camera camera, SignalCanvas canvas)
        {
            if (Menu) return;
            bool showAll = ShowAllOrders;
            if (Paths || showAll)
            {
                int count = 0;
                foreach (ConstructionSite site in QueuedConstruction(showAll))
                {
                    if (!DrawPlannedSite(camera, canvas, site, queued: true, showAll: showAll)) continue;
                    if (++count >= ConstructionLimit) break;
                }
            }
            if (!PreviewingConstruction(camera)) return;

            if (W.Map.GridPlacement && constructionSites.Count > 0 && constructionSites[0].Spec.Building)
                DrawPlacementGrid(canvas);

            // Draw occupied squares first so the active plan owns any shared edge.
            foreach (Unit unit in W.Units)
            {
                if (!unit.Def.Building || unit.Def.Debris || W.Seen(Viewer, unit) != Visibility.Visible) continue;
                float radius = W.SiteRadius(unit.Def);
                Vector3 surface = ConstructionSurface(unit.Pos);
                if (!canvas.InView(surface, 2 * radius)) continue;
                float pixels = radius / Mathf.Max(.0001f, canvas.UnitsPerPixel(surface));
                if (pixels < 3) continue;
                ProjectConstructionGrid(canvas, unit.Pos, radius);
                DrawSiteBorder(canvas, Ink.Muted, pixels, occupied: true);
            }

            foreach (ConstructionSite site in constructionSites)
                DrawPlannedSite(camera, canvas, site, queued: false);
        }

        bool DrawPlannedSite(Camera camera, SignalCanvas canvas, ConstructionSite site, bool queued, bool showAll = false)
        {
            float radius = W.SiteRadius(site.Spec);
            Vector3 surface = ConstructionSurface(site.Position);
            if (!canvas.InView(surface, 2 * radius)) return false;
            Vector2 center = canvas.Project(surface);
            bool adjacent = !queued && site.Valid && constructionSites.Count <= 6 && DrawPreviewAdjacency(canvas, site, center);
            Color color = queued ? Ink.Fade(Ink.Cyan, showAll ? .9f : .7f) :
                !site.Valid ? Ink.Red : adjacent ? Ink.Gold : PlacementGreen;
            float pixels = radius / Mathf.Max(.0001f, canvas.UnitsPerPixel(surface));
            if (pixels < 7)
            {
                if (queued && !showAll)
                    canvas.Polygon(center, 5.6f, 5.6f, 4, Mathf.PI * .25f, Ink.Navy, color);
                else
                    SignalGlyph.Unit(canvas, center, site.Spec, 10, color, Ink.Navy);
                if (!site.Valid) DrawBlockedMark(canvas, center + new Vector2(9, 9));
                return true;
            }

            // Terrain hatching marks the physical foundation inside the reserved lane.
            ProjectConstructionGrid(canvas, site.Position, site.Spec.Radius);
            Color fill = Ink.Fade(color, queued ? .07f : site.Valid ? .12f : .08f);
            for (int y = 0; y < 3; y++)
            for (int x = 0; x < 3; x++)
            {
                int i = x + 4 * y;
                Vector2 a = constructionGrid[i], b = constructionGrid[i + 1];
                Vector2 c = constructionGrid[i + 5], d = constructionGrid[i + 4];
                if ((site.BlockedCells & (1 << (x + 3 * y))) != 0)
                    DrawTerrainHatching(canvas, a, b, c, d);
                else
                    canvas.Quad(a, b, c, d, fill);
            }

            if (radius != site.Spec.Radius) ProjectConstructionGrid(canvas, site.Position, radius);
            if (site.Spec.Building && W.Map.GridPlacement)
                DrawBorderCells(canvas, radius, pixels, color);
            DrawSiteBorder(canvas, color, pixels);
            if (!site.Valid)
                DrawBlockedMark(canvas, (constructionGrid[1] + constructionGrid[2]) * .5f);
            else if (pixels >= 16 && (queued ? showAll : !ShowConstructionModel(camera, site.Spec)))
                SignalGlyph.Unit(canvas, center, site.Spec, 9, color, Ink.Navy);
            return true;
        }

        static readonly Color PlacementGreen = new Color32(137, 255, 93, 255);

        void DrawBorderCells(SignalCanvas canvas, float radius, float pixels, Color color)
        {
            // One light per grid cell, plus dimmer corners. Inset the strip so
            // neighboring plans meet at their shared edge without overlapping.
            int count = BuildingGrid.Cells(radius) + 2;
            float pitch = 2 * pixels / count;
            if (pitch < 8) return;
            float dot = Mathf.Min(5, pitch * .2f);
            Color line = Ink.Fade(color, color.a * .8f);
            Color shade = Ink.Fade(Ink.Navy, .42f);
            Edge(0, 1, 4);
            Edge(3, 4, -1);
            Edge(15, -1, -4);
            Edge(12, -4, 1);

            void Edge(int start, int along, int inward)
            {
                // Interpolate the same projected grid as the outside stroke.
                Vector2 Point(int cell, bool inner)
                {
                    float u = 3f * cell / count;
                    int segment = Mathf.Min(2, (int)u);
                    int i = start + along * segment;
                    Vector2 edge = Vector2.Lerp(constructionGrid[i], constructionGrid[i + along], u - segment);
                    if (!inner) return edge;
                    Vector2 row = Vector2.Lerp(constructionGrid[i + inward], constructionGrid[i + along + inward], u - segment);
                    return Vector2.Lerp(edge, row, 3f / count);
                }

                Vector2 a = Point(0, false), b = Point(0, true);
                for (int i = 1; i < count; i++)
                {
                    Vector2 c = Point(i, true), d = Point(i, false);
                    canvas.Quad(a, b, c, d, shade);
                    canvas.Line(b, c, line, 1.4f);
                    canvas.Line(c, d, line, 1.4f);
                    Vector2 center = (a + b + c + d) * .25f;
                    Color light = i == 1 ? Ink.Fade(color, color.a * .48f) : color;
                    canvas.Polygon(center, dot, dot, 8, 0, light, Color.clear);
                    a = d;
                    b = c;
                }
            }
        }

        // A small terrain-following patch around the cursor. Fade out at map zoom.
        void DrawPlacementGrid(SignalCanvas canvas)
        {
            const float cell = BuildingGrid.Cell;
            Vector2 center = BuildingGrid.Center(Cursor, 0);
            float pixels = cell / Mathf.Max(.0001f, canvas.UnitsPerPixel(ConstructionSurface(center)));
            float opacity = .24f * Mathf.InverseLerp(7, 20, pixels);
            if (opacity <= 0) return;
            for (int y = -6; y <= 6; y++)
            for (int x = -6; x <= 6; x++)
            {
                Vector2 p = center + new Vector2(x, y) * cell;
                if (p.x < 0 || p.y < 0 || p.x > W.Size || p.y > W.Size) continue;
                Vector2 from = canvas.Project(ConstructionSurface(p));
                if (x < 6 && p.x + cell <= W.Size) Segment(Vector2.right);
                if (y < 6 && p.y + cell <= W.Size) Segment(Vector2.up);

                void Segment(Vector2 axis)
                {
                    float distance = (new Vector2(x, y) + axis * .5f).magnitude;
                    float alpha = opacity * Mathf.InverseLerp(6.5f, 3.5f, distance);
                    if (alpha <= 0) return;
                    canvas.Line(from, canvas.Project(ConstructionSurface(p + axis * cell)), Ink.Fade(Ink.White, alpha));
                }
            }
        }

        // Both occupied and planned squares follow ground or water along each edge.
        void ProjectConstructionGrid(SignalCanvas canvas, Vector2 position, float radius)
        {
            for (int y = 0; y <= 3; y++)
            for (int x = 0; x <= 3; x++)
            {
                Vector2 offset = new Vector2(2 * x - 3, 2 * y - 3) * (radius / 3);
                constructionGrid[x + 4 * y] = canvas.Project(ConstructionSurface(position + offset));
            }
        }

        void DrawSiteBorder(SignalCanvas canvas, Color color, float pixels, bool occupied = false)
        {
            // Run the dark backing around the whole perimeter before the bright stroke.
            float width = occupied ? 1.25f : Mathf.Clamp(.09f * pixels, 1.5f, 3);
            float backing = occupied ? 2.75f : width + 3;
            for (int pass = 0; pass < 2; pass++)
            {
                Edge(0, 1);
                Edge(3, 4);
                Edge(15, -1);
                Edge(12, -4);

                void Edge(int start, int step)
                {
                    for (int j = 0; j < 3; j++)
                    {
                        int index = start + j * step;
                        Vector2 a = constructionGrid[index], b = constructionGrid[index + step];
                        canvas.Line(a, b, pass == 0 ? Ink.Navy : color, pass == 0 ? backing : width);
                    }
                }
            }
        }

        static void DrawTerrainHatching(SignalCanvas canvas, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            canvas.Quad(a, b, c, d, new Color(.83f, .035f, .02f, .46f));
            int count = Mathf.Clamp(Mathf.RoundToInt((b - a).magnitude / 10), 1, 20);
            for (int i = 1 - count; i < count; i++)
            {
                float t = Mathf.Abs(i) / (float)count;
                Vector2 from = Vector2.Lerp(a, i < 0 ? d : b, t);
                Vector2 to = Vector2.Lerp(c, i < 0 ? d : b, t);
                canvas.Line(from, to, Ink.Red, 1.5f);
            }
        }

        static void DrawBlockedMark(SignalCanvas canvas, Vector2 center)
        {
            canvas.Fill(center - new Vector2(7, 7), 14, 14, Ink.Navy);
            canvas.Line(center - new Vector2(4, 4), center + new Vector2(4, 4), Ink.Red, 2);
            canvas.Line(center - new Vector2(4, -4), center + new Vector2(4, -4), Ink.Red, 2);
        }
    }
}
