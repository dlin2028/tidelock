using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        static readonly Color PlacementGreen = new Color32(137, 255, 93, 255);

        internal void DrawConstructionGround(Camera camera, SignalCanvas canvas, Fleet renderer)
        {
            if (Menu) return;
            bool showAll = ShowAllOrders;
            if (Paths || showAll)
            {
                int count = 0;
                foreach (ConstructionSite site in QueuedConstruction(showAll))
                {
                    if (!DrawPlannedSite(site, queued: true)) continue;
                    if (++count >= ConstructionLimit) break;
                }
            }
            if (!PreviewingConstruction(camera)) return;

            foreach (ConstructionSite site in constructionSites)
                DrawPlannedSite(site, queued: false);

            bool DrawPlannedSite(ConstructionSite site, bool queued)
            {
                float radius = W.SiteRadius(site.Spec);
                Vector2 p = site.Position;
                Vector3 surface = new Vector3(p.x, Mathf.Max(0, W.Map.Height(p)) + .08f, p.y);
                if (!canvas.InView(surface, 2 * radius)) return false;

                bool adjacent = !queued && site.Valid && constructionSites.Count <= 6 && HasPreviewAdjacency(site);
                Color color = queued ? Ink.Fade(Ink.Cyan, showAll ? .9f : .7f) : site.Valid ? PlacementGreen : Ink.Red;
                if (renderer != null && camera.orthographicSize <= 100 && site.Spec.Radius >= 7 * canvas.UnitsPerPixel(surface))
                    renderer.QueueConstructionModel(camera, site.Spec, p, color);
                else if (queued)
                {
                    SignalGlyph.Unit(canvas, canvas.Project(surface), site.Spec, 7, color, Ink.Fade(Ink.Navy, .8f));
                    return true;
                }
                DrawSiteBox(canvas, surface, radius, adjacent ? Ink.Gold : color, queued ? .035f : .12f, queued: queued);
                return true;
            }
        }

        internal static float DrawSiteBox(SignalCanvas canvas, Vector3 surface, float radius, Color color,
            float fillAlpha, float iconClearance = 0, bool queued = false)
        {
            float pixels = radius / Mathf.Max(.0001f, canvas.UnitsPerPixel(surface));
            if (pixels < Mathf.Max(4, iconClearance))
            {
                Vector2 center = canvas.Project(surface);
                bool outline = iconClearance > 0;
                float extent = outline ? iconClearance * Mathf.Sqrt(2) : 5.6f;
                canvas.Polygon(center, extent, extent, 4, Mathf.PI * .25f,
                    outline ? Color.clear : Ink.Navy, color, outline ? 1.5f : 1);
                return center.y + extent / Mathf.Sqrt(2);
            }

            Vector2 a = canvas.Project(surface + new Vector3(-radius, 0, -radius));
            Vector2 b = canvas.Project(surface + new Vector3(radius, 0, -radius));
            Vector2 c = canvas.Project(surface + new Vector3(radius, 0, radius));
            Vector2 d = canvas.Project(surface + new Vector3(-radius, 0, radius));
            canvas.Quad(a, b, c, d, Ink.Fade(color, fillAlpha));
            float width = queued ? 1.25f : Mathf.Clamp(.09f * pixels, 1.5f, 3);
            Border(queued ? Ink.Fade(Ink.Navy, .55f) : Ink.Navy, width + 2);
            Border(color, width);
            return Mathf.Max(Mathf.Max(a.y, b.y), Mathf.Max(c.y, d.y));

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
