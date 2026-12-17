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
            if (!PreviewingConstruction(camera)) return;

            // Draw occupied squares first so the active plan owns any shared edge.
            foreach (Unit unit in W.Units)
            {
                if (!unit.Def.Building || unit.Def.Debris || W.Seen(Viewer, unit) != Visibility.Visible) continue;
                float radius = unit.Def.Radius;
                Vector3 surface = ConstructionSurface(unit.Pos);
                if (!canvas.InView(surface, 2 * radius)) continue;
                float pixels = radius / Mathf.Max(.0001f, canvas.UnitsPerPixel(surface));
                if (pixels < 3) continue;
                ProjectConstructionGrid(canvas, unit.Pos, radius);
                DrawSiteBorder(canvas, Ink.Muted, pixels, occupied: true);
            }

            foreach (ConstructionSite site in constructionSites)
            {
                float radius = site.Spec.Radius;
                Vector3 surface = ConstructionSurface(site.Position);
                if (!canvas.InView(surface, 2 * radius)) continue;
                Vector2 center = canvas.Project(surface);
                bool adjacent = site.Valid && constructionSites.Count <= 6 && DrawPreviewAdjacency(canvas, site, center);
                Color color = !site.Valid ? Ink.Red : adjacent ? Ink.Gold : Ink.Cyan;
                float pixels = radius / Mathf.Max(.0001f, canvas.UnitsPerPixel(surface));
                if (pixels < 7)
                {
                    SignalGlyph.Unit(canvas, center, site.Spec, 10, color, Ink.Navy);
                    if (!site.Valid) DrawBlockedMark(canvas, center + new Vector2(9, 9));
                    continue;
                }

                ProjectConstructionGrid(canvas, site.Position, radius);
                Color fill = Ink.Fade(color, site.Valid ? .12f : .08f);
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

                DrawSiteBorder(canvas, color, pixels);
                if (!site.Valid)
                    DrawBlockedMark(canvas, (constructionGrid[1] + constructionGrid[2]) * .5f);
                else if (!ShowConstructionModel(camera, site.Spec) && pixels >= 16)
                    SignalGlyph.Unit(canvas, center, site.Spec, 9, color, Ink.Navy);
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
                        if (pass == 0 || occupied || j == 1 || pixels < 15) continue;
                        Vector2 corner = j == 0 ? a : b;
                        Vector2 arm = (j == 0 ? b : a) - corner;
                        canvas.Line(corner, corner + Vector2.ClampMagnitude(arm * .65f, 18), Ink.White, width + 1);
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
