using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        static readonly Color PlacementGreen = new Color32(137, 255, 93, 255);

        internal void DrawConstructionGround(Camera camera, SignalCanvas canvas)
        {
            if (Menu) return;
            bool showAll = ShowAllOrders;
            if (Paths || showAll)
            {
                int count = 0;
                foreach (ConstructionSite site in QueuedConstruction(showAll))
                {
                    if (!DrawPlannedSite(canvas, site, queued: true, showAll: showAll)) continue;
                    if (++count >= ConstructionLimit) break;
                }
            }
            if (!PreviewingConstruction(camera)) return;

            foreach (ConstructionSite site in constructionSites)
                DrawPlannedSite(canvas, site, queued: false);
        }

        bool DrawPlannedSite(SignalCanvas canvas, ConstructionSite site, bool queued, bool showAll = false)
        {
            float radius = W.SiteRadius(site.Spec);
            Vector2 p = site.Position;
            Vector3 surface = new Vector3(p.x, Mathf.Max(0, W.Map.Height(p)) + .08f, p.y);
            if (!canvas.InView(surface, 2 * radius)) return false;

            bool adjacent = !queued && site.Valid && constructionSites.Count <= 6 && HasPreviewAdjacency(site);
            Color color = queued ? Ink.Fade(Ink.Cyan, showAll ? .9f : .7f) :
                !site.Valid ? Ink.Red : adjacent ? Ink.Gold : PlacementGreen;
            float pixels = radius / Mathf.Max(.0001f, canvas.UnitsPerPixel(surface));
            if (pixels < 4)
            {
                canvas.Polygon(canvas.Project(surface), 5.6f, 5.6f, 4, Mathf.PI * .25f, Ink.Navy, color);
                return true;
            }

            Vector2 a = canvas.Project(surface + new Vector3(-radius, 0, -radius));
            Vector2 b = canvas.Project(surface + new Vector3(radius, 0, -radius));
            Vector2 c = canvas.Project(surface + new Vector3(radius, 0, radius));
            Vector2 d = canvas.Project(surface + new Vector3(-radius, 0, radius));
            canvas.Quad(a, b, c, d, Ink.Fade(color, queued ? .07f : .12f));
            float width = Mathf.Clamp(.09f * pixels, 1.5f, 3);
            Border(Ink.Navy, width + 2);
            Border(color, width);
            return true;

            void Border(Color tint, float thickness)
            {
                canvas.Line(a, b, tint, thickness);
                canvas.Line(b, c, tint, thickness);
                canvas.Line(c, d, tint, thickness);
                canvas.Line(d, a, tint, thickness);
            }
        }
    }
}
