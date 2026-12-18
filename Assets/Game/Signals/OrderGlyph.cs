using UnityEngine;

namespace Tide
{
    // The small buttons and their enlarged previews share a 24-unit drawing.
    internal static class OrderGlyph
    {
        internal static void Draw(SignalCanvas g, ActionKind kind)
        {
            Color ink = Color.white;
            Vector2 center = new(12, 12);
            void Dot(float x, float y, float radius) =>
                g.Polygon(new Vector2(x, y), radius, radius, 20, 0, ink, Color.clear);
            void Line(float x, float y, float x2, float y2, float width = 2) =>
                g.Line(new Vector2(x, y), new Vector2(x2, y2), ink, width);
            void Arrow(Vector2 from, Vector2 tip, float size)
            {
                Vector2 direction = (tip - from).normalized;
                Vector2 wing = Vector2.Perpendicular(direction) * (size * .72f);
                Vector2 neck = tip - direction * size;
                g.Line(from, neck + direction, ink, size * .48f);
                g.SolidTriangle(tip, neck + wing, neck - wing, ink);
            }
            void Target(float radius)
            {
                g.Ring(center, radius, radius, ink, width: 2);
                for (int i = 0; i < 4; i++)
                {
                    var axis = i < 2 ? Vector2.right : Vector2.up;
                    if (i % 2 == 0) axis = -axis;
                    g.Line(center + axis * (radius - 2), center + axis * 11, ink, 2.4f);
                }
            }
            switch (kind)
            {
                case ActionKind.Move:
                    Arrow(new(4, 20), new(21, 3), 10);
                    break;
                case ActionKind.Patrol:
                    Arrow(new(3, 7), new(22, 7), 7);
                    Arrow(new(21, 17), new(2, 17), 7);
                    Line(4, 7, 4, 12, 2.6f);
                    Line(20, 17, 20, 12, 2.6f);
                    break;
                case ActionKind.Guard:
                    g.Quad(new(3, 5), new(12, 2), new(21, 5), new(19, 16), ink);
                    g.SolidTriangle(new(3, 5), new(19, 16), new(5, 16), ink);
                    g.SolidTriangle(new(5, 16), new(19, 16), new(12, 22), ink);
                    g.Quad(new(12, 5), new(18, 7), new(16, 15), new(12, 19), Color.black);
                    break;
                case ActionKind.Ground:
                    g.Ring(new(12, 18), 9, 3, ink, width: 1.8f);
                    Arrow(new(12, 2), new(12, 17), 8);
                    Line(3, 7, 6, 11);
                    Line(21, 7, 18, 11);
                    break;
                case ActionKind.Coordinate:
                    Dot(12, 12, 3);
                    foreach (var p in new[] { new Vector2(2, 2), new(22, 2), new(2, 22), new(22, 22) })
                        Arrow(p, Vector2.Lerp(p, center, .7f), 5);
                    break;
                case ActionKind.Advance:
                    for (int x = 3; x <= 12; x += 9)
                    {
                        Line(x, 4, x + 8, 13.5f, 4);
                        Line(x, 20, x + 8, 10.5f, 4);
                    }
                    break;
                case ActionKind.Stop:
                    g.Fill(new(4, 4), 16, 16, ink);
                    break;
                case ActionKind.Attack:
                    Target(7.5f);
                    Dot(12, 12, 2.6f);
                    break;
                case ActionKind.Formation:
                    foreach (var p in new[] { new Vector2(12, 6), new(5, 16), new(19, 16) })
                        g.Polygon(p, 4.5f, 4.5f, 4, 0, ink, Color.clear);
                    break;
                case ActionKind.Ping:
                    Dot(12, 9, 7.5f);
                    g.SolidTriangle(new(5.5f, 13), new(18.5f, 13), new(12, 22), ink);
                    g.Polygon(new(12, 9), 3, 3, 18, 0, Color.black, Color.clear);
                    break;
                case ActionKind.Assist:
                    Line(2, 12, 22, 12, 6);
                    Line(12, 2, 12, 22, 6);
                    break;
                case ActionKind.Repair:
                    Line(4, 20, 15, 9, 5);
                    Dot(16, 8, 6.5f);
                    g.Quad(new(13, 7), new(20, 0), new(24, 4), new(17, 11), Color.black);
                    break;
                case ActionKind.Reclaim:
                case ActionKind.AreaReclaim:
                    if (kind == ActionKind.AreaReclaim) g.Ring(center, 10, 10, ink, width: 1.8f);
                    float size = kind == ActionKind.Reclaim ? 10 : 6;
                    g.Polygon(center, size, size, 6, Mathf.PI / 6, ink, Color.clear);
                    g.Line(center, center + new Vector2(0, size), Color.black, 1.6f);
                    g.Line(center, center + new Vector2(.86f, -.5f) * size, Color.black, 1.6f);
                    g.Line(center, center + new Vector2(-.86f, -.5f) * size, Color.black, 1.6f);
                    break;
                case ActionKind.Capture:
                    Line(5, 2, 5, 22, 2.6f);
                    g.SolidTriangle(new(5, 2), new(22, 8), new(5, 14), ink);
                    break;
                case ActionKind.Load:
                case ActionKind.Unload:
                    Line(3, 14, 3, 21, 2.6f);
                    Line(21, 14, 21, 21, 2.6f);
                    Line(2, 20, 22, 20, 2.6f);
                    if (kind == ActionKind.Load) Arrow(new(12, 2), new(12, 16), 8);
                    else Arrow(new(12, 16), new(12, 2), 8);
                    break;
                case ActionKind.Ferry:
                    Arrow(new(2, 10), new(22, 10), 8);
                    Dot(5, 18, 2.5f);
                    Dot(19, 18, 2.5f);
                    Line(5, 18, 19, 18);
                    break;
            }
        }
    }
}
