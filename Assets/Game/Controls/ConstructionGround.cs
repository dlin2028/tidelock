using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        static readonly Color PlacementGreen = new Color32(137, 255, 93, 255);

        Vector3 SiteSurface(Vector2 p) => new Vector3(p.x, Mathf.Max(0, W.Map.Height(p)) + .08f, p.y);

        internal void DrawBuildingFootprint(SignalCanvas canvas, Unit unit)
        {
            float radius = W.SiteRadius(unit.Def);
            Vector3 surface = SiteSurface(unit.Pos);
            if (canvas.InView(surface, 2 * radius))
                DrawSiteBox(canvas, surface, radius, Ink.Fade(Ink.White, .78f), .035f, thin: true, grid: true);
        }

        internal void DrawConstructionGround(Camera camera, SignalCanvas canvas, Fleet renderer, HashSet<Vector2> plannedDeposits)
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
                Vector3 surface = SiteSurface(p);
                if (!canvas.InView(surface, 2 * radius)) return false;
                if (site.Spec.Role is Role.Extractor or Role.Hydro) plannedDeposits.Add(p);

                bool adjacent = !queued && site.Valid && constructionSites.Count <= 6 && HasPreviewAdjacency(site);
                Color color = queued ? Ink.Fade(Ink.Cyan, showAll ? .9f : .7f) : site.Valid ? PlacementGreen : Ink.Red;
                bool model = renderer != null && camera.orthographicSize <= 100 && radius >= 7 * canvas.UnitsPerPixel(surface);
                bool grid = ShowingBuildFootprints && site.Spec.Building;
                if (model)
                    renderer.QueueConstructionModel(camera, site.Spec, p, color);
                if (!queued || model || grid)
                    DrawSiteBox(canvas, surface, radius, adjacent ? Ink.Gold : color, queued ? .035f : .12f,
                        thin: queued, grid: grid);
                if (queued && !model)
                    SignalGlyph.Unit(canvas, canvas.Project(surface), site.Spec, 7, color, Ink.Fade(Ink.Navy, .8f));
                return true;
            }
        }

        internal float DrawSiteBox(SignalCanvas canvas, Vector3 surface, float radius, Color color,
            float fillAlpha, float iconClearance = 0, bool thin = false, bool grid = false)
        {
            float pixels = radius / Mathf.Max(.0001f, canvas.UnitsPerPixel(surface));
            if (!thin && pixels < Mathf.Max(4, iconClearance))
            {
                Vector2 center = canvas.Project(surface);
                bool outline = iconClearance > 0;
                float extent = outline ? iconClearance * Mathf.Sqrt(2) : 5.6f;
                canvas.Polygon(center, extent, extent, 4, Mathf.PI * .25f,
                    outline ? Color.clear : Ink.Navy, color, outline ? 1.5f : 1);
                return center.y + extent / Mathf.Sqrt(2);
            }

            Vector3 sw = Corner(-radius, -radius), se = Corner(radius, -radius);
            Vector3 nw = Corner(-radius, radius), ne = Corner(radius, radius);
            Vector2 a = canvas.Project(sw), b = canvas.Project(se);
            Vector2 c = canvas.Project(ne), d = canvas.Project(nw);
            canvas.Quad(a, b, c, d, Ink.Fade(color, fillAlpha));
            int cells = grid ? BuildingGrid.Cells(radius) : 1;
            if (cells > 1 && 2 * pixels / cells >= 10)
            {
                Color rule = Ink.Fade(color, .42f * color.a);
                for (int i = 1; i < cells; i++)
                {
                    float t = (float)i / cells;
                    canvas.Line(canvas.Project(Vector3.Lerp(sw, se, t)), canvas.Project(Vector3.Lerp(nw, ne, t)), rule);
                    canvas.Line(canvas.Project(Vector3.Lerp(sw, nw, t)), canvas.Project(Vector3.Lerp(se, ne, t)), rule);
                }
            }
            float width = thin ? 1.25f : Mathf.Clamp(.09f * pixels, 1.5f, 3);
            if (thin)
            {
                float strength = Mathf.InverseLerp(4, 12, pixels);
                if (strength > 0) Border(Ink.Fade(Ink.Navy, .55f * strength), width + 2);
                color.a *= Mathf.Lerp(.26f, 1, strength);
            }
            else Border(Ink.Navy, width + 2);
            Border(color, width);
            return Mathf.Max(Mathf.Max(a.y, b.y), Mathf.Max(c.y, d.y));

            Vector3 Corner(float dx, float dz) => SiteSurface(new Vector2(surface.x + dx, surface.z + dz));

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
