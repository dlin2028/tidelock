using UnityEngine;

namespace Tide
{
    internal static class SignalGlyph
    {
        internal static Role Symbol(Spec d) => d.Role switch
        {
            // The colony screen and optical observatory share the radar role but have no radar.
            Role.Radar when d.Radar <= 0 && d.Jamming > 0 => Role.Jammer,
            Role.Radar when d.Radar <= 0 && d.Omni > 0 => Role.Omni,
            Role.Shield when d.Shield <= 0 => d.Capacity > 0 ? Role.Transport : Role.Engineer,
            Role.Jammer when d.Jamming <= 0 && d.Guns.Length > 0 && d.Guns[0].Kind == ShotKind.AntiMissile => Role.Interceptor,
            Role.Jammer when d.Jamming <= 0 => Role.Engineer,
            Role.Tank or Role.Heavy when d.Capacity > 0 => Role.Transport,
            Role.Carrier when d.Factory == Branch.None && d.Staging == 0 => Role.Engineer,
            _ => d.Role
        };

        internal enum Form { Building, Land, Sea, Air, Experimental }

        // Experimentals keep their own outline on every layer.
        internal static Form Silhouette(Spec d)
        {
            if (d.Tier == 4) return Form.Experimental;
            if (d.Building) return Form.Building;
            if (d.Layer == Layer.Air) return Form.Air;
            return d.Layer is Layer.Naval or Layer.Sub || d.MadeAt == Branch.Naval ? Form.Sea : Form.Land;
        }

        public static void Unit(SignalCanvas canvas, Vector2 p, Spec spec, float radius, Color face, Color ink,
            bool selected = false, bool compact = false)
        {
            Form form = Silhouette(spec);
            if (compact) radius = 3;
            Color outline = selected ? Ink.Fade(Color.white, face.a) : ink;
            // Center the inset and role mark on the broad part of the triangle.
            Vector2 center = p;
            if (form == Form.Air) center.y += .2f * radius;
            Badge(canvas, center, radius, form, outline);
            float inset = compact ? .64f : form == Form.Air ? .76f : .8f;
            Badge(canvas, center, radius * inset, form, face);
            if (compact) return;

            float size = form switch { Form.Air => .4f, Form.Building => .56f, Form.Experimental => .6f, _ => .48f };
            Mark(canvas, center, radius * size, Symbol(spec), spec.Factory, spec.HQ, ink);

            // The circle already identifies the experimental tier.
            int tier = spec.Tier;
            if (tier is not (2 or 3)) return;
            const float step = 3.5f;
            float baseline = form == Form.Sea ? .86f : 1;
            for (int i = 0; i < tier; i++)
            {
                Vector2 pip = p + new Vector2((i - tier * .5f) * step, radius * baseline + .15f);
                canvas.Fill(pip, step, step, ink);
                canvas.Fill(pip + new Vector2(.75f, .75f), 2, 2, face);
            }
        }

        static void Badge(SignalCanvas g, Vector2 p, float r, Form form, Color c)
        {
            Vector2 P(float x, float y) => p + new Vector2(x, y) * r;
            switch (form)
            {
                case Form.Experimental:
                    g.Polygon(p, r, r, 24, 0, c, Color.clear);
                    break;
                case Form.Building:
                    g.Fill(P(-.94f, -.94f), 1.88f * r, 1.88f * r, c);
                    break;
                case Form.Land:
                    g.Polygon(p, 1.26f * r, r, 4, 0, c, Color.clear);
                    break;
                case Form.Sea:
                    Vector2 keel = P(0, .82f);
                    Vector2 last = P(-1.2f, .82f);
                    for (int i = 1; i <= 8; i++)
                    {
                        float angle = i * Mathf.PI / 8;
                        Vector2 next = P(-1.2f * Mathf.Cos(angle), .82f - 1.82f * Mathf.Sin(angle));
                        g.SolidTriangle(keel, last, next, c);
                        last = next;
                    }
                    break;
                case Form.Air:
                    g.SolidTriangle(P(0, -1.32f), P(-1.28f, .72f), P(1.28f, .72f), c);
                    break;
            }
        }

        // Join each segment to the next even on thick, small rings.
        static void Ring(SignalCanvas g, Vector2 p, float radius, Color c, int sides, float angle = 0)
        {
            Vector2 Offset(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
            Vector2 a = Offset(angle);
            for (int i = 1; i <= sides; i++)
            {
                Vector2 b = Offset(angle + i * 2 * Mathf.PI / sides);
                g.Quad(p + a, p + b, p + b * .48f, p + a * .48f, c);
                a = b;
            }
        }

        // Reuse the same mark for a job across silhouettes.
        static void Mark(SignalCanvas g, Vector2 p, float s, Role role, Branch factory, bool hq, Color c)
        {
            Vector2 P(float x, float y) => p + new Vector2(x, y) * s;
            void Bar(float x, float y, float w, float h) => g.Fill(P(x, y), w * s, h * s, c);
            void Arc(float direction)
            {
                Vector2 Outer(float x, float y) => P(x, y * direction);
                g.Quad(Outer(-1, .53f), Outer(-.44f, -.65f), Outer(-.14f, -.1f), Outer(-.38f, .53f), c);
                g.Quad(Outer(-.44f, -.65f), Outer(.44f, -.65f), Outer(.14f, -.1f), Outer(-.14f, -.1f), c);
                g.Quad(Outer(1, .53f), Outer(.44f, -.65f), Outer(.14f, -.1f), Outer(.38f, .53f), c);
            }
            switch (role)
            {
                case Role.Commander:
                    g.Quad(P(-1, 0), P(1, 0), P(.69f, .76f), P(-.69f, .76f), c);
                    g.SolidTriangle(P(-1, 0), P(-1.1f, -.54f), P(-.5f, 0), c);
                    g.SolidTriangle(P(-.5f, 0), P(0, -1.18f), P(.5f, 0), c);
                    g.SolidTriangle(P(.5f, 0), P(1.1f, -.54f), P(1, 0), c);
                    break;
                case Role.Engineer:
                case Role.Station:
                    Ring(g, p, 1.22f * s, c, 4);
                    break;
                case Role.Ark when factory == Branch.Land:
                    // The submersible factory carries the land diamond over a waterline.
                    g.Polygon(P(0, -.34f), 1.04f * s, .68f * s, 4, 0, c, Color.clear);
                    Bar(-.8f, .56f, 1.6f, .4f);
                    break;
                case Role.Factory:
                case Role.Ark when factory != Branch.None:
                case Role.Behemoth when factory != Branch.None:
                    if (hq)
                    {
                        Bar(-1, -1.05f, 2, .4f);
                        p.y += .33f * s;
                        s *= .82f;
                    }
                    Badge(g, p, .85f * s, factory switch
                    {
                        Branch.Air => Form.Air,
                        Branch.Naval => Form.Sea,
                        _ => Form.Land
                    }, c);
                    break;
                case Role.Scout:
                    g.SolidTriangle(P(0, -1.05f), P(-.96f, .55f), P(.96f, .55f), c);
                    break;
                case Role.Walker:
                    // Splayed legs and a central chassis.
                    g.Quad(P(-1.09f, .58f), P(-.59f, -.7f), P(-.12f, -.7f), P(-.6f, .58f), c);
                    g.Quad(P(1.09f, .58f), P(.59f, -.7f), P(.12f, -.7f), P(.6f, .58f), c);
                    Bar(-.52f, -.7f, 1.04f, .53f);
                    Bar(-.23f, -.17f, .46f, 1.05f);
                    break;
                case Role.Heavy:
                case Role.Battleship:
                case Role.Ark:
                case Role.Behemoth:
                    g.Line(P(-.69f, -.69f), P(.69f, .69f), c, .59f * s);
                    g.Line(P(-.69f, .69f), P(.69f, -.69f), c, .59f * s);
                    break;
                case Role.Artillery:
                case Role.Supergun:
                    g.Polygon(p, .76f * s, .76f * s, 12, 0, c, Color.clear);
                    break;
                case Role.AA:
                case Role.Fighter:
                case Role.Cruiser:
                    Arc(1);
                    break;
                case Role.Submarine:
                case Role.Torpedo:
                case Role.TorpedoBomber:
                    Arc(-1);
                    break;
                case Role.Shield:
                    Ring(g, p, s, c, 12);
                    break;
                case Role.Omni:
                    // Pointed lids with a clear gap around the pupil.
                    for (int x = -1; x <= 1; x += 2)
                    for (int y = -1; y <= 1; y += 2)
                    {
                        g.Quad(P(1.23f * x, 0), P(.62f * x, .72f * y), P(.46f * x, .4f * y), P(.77f * x, 0), c);
                        g.Quad(P(.62f * x, .72f * y), P(0, .91f * y), P(0, .55f * y), P(.46f * x, .4f * y), c);
                    }
                    g.Polygon(p, .29f * s, .29f * s, 12, 0, c, Color.clear);
                    break;
                case Role.Radar:
                    // A forked antenna stays recognizable inside the narrow air silhouette.
                    g.Quad(P(-.96f, -.48f), P(-.53f, -.92f), P(0, -.36f), P(0, .48f), c);
                    g.Quad(P(.96f, -.48f), P(.53f, -.92f), P(0, -.36f), P(0, .48f), c);
                    Bar(-.31f, .16f, .62f, .93f);
                    break;
                case Role.Sonar:
                    // One broad wave, with joined segments so the stroke has no gaps.
                    Vector2 previous = P(-1.12f, 0);
                    Vector2 width = Vector2.up * (.36f * s);
                    for (int i = 1; i <= 12; i++)
                    {
                        float t = i / 12f;
                        Vector2 next = P(2.24f * t - 1.12f, -.46f * Mathf.Sin(2 * Mathf.PI * t));
                        g.Quad(previous - width, next - width, next + width, previous + width, c);
                        previous = next;
                    }
                    break;
                case Role.Jammer:
                case Role.Stealth:
                    Bar(-.89f, -.67f, 1.78f, .46f);
                    Bar(-.89f, .21f, 1.78f, .46f);
                    break;
                case Role.Bomber:
                    g.SolidTriangle(P(-.88f, -.42f), P(.88f, -.42f), P(0, .98f), c);
                    break;
                case Role.Transport:
                case Role.Wall:
                    Bar(-1, -.36f, 2, .72f);
                    break;
                case Role.Carrier:
                case Role.FlyingCarrier:
                case Role.Staging:
                    Bar(-.84f, -.75f, .5f, 1.5f);
                    Bar(.34f, -.75f, .5f, 1.5f);
                    Bar(-.34f, -.25f, .68f, .5f);
                    break;
                case Role.Extractor:
                    Bar(-.88f, -.88f, 1.76f, 1.76f);
                    break;
                case Role.Fabricator:
                    Bar(-.86f, -.88f, .56f, 1.76f);
                    Bar(.3f, -.88f, .56f, 1.76f);
                    break;
                case Role.Generator:
                case Role.Hydro:
                case Role.Reactor:
                    g.SolidTriangle(P(.48f, -1.08f), P(-.93f, .19f), P(.18f, .19f), c);
                    g.SolidTriangle(P(-.48f, 1.08f), P(.93f, -.19f), P(-.18f, -.19f), c);
                    break;
                case Role.MassStorage:
                    Ring(g, p, 1.13f * s, c, 4, Mathf.PI * .25f);
                    break;
                case Role.EnergyStorage:
                    Bar(-.74f, -.64f, 1.48f, 1.68f);
                    Bar(-.38f, -1.06f, .76f, .42f);
                    break;
                case Role.MissileSub:
                case Role.Silo:
                case Role.Missile:
                    Bar(-.34f, -1, .68f, 2);
                    break;
                case Role.Interceptor:
                case Role.AntiNuke:
                    Bar(-.82f, -.79f, 1.64f, .57f);
                    Bar(-.32f, -.22f, .64f, 1.23f);
                    break;
                default: // Direct fire on land, at sea, in the air and from fixed defenses.
                    Bar(-1.05f, -.3f, 2.1f, .6f);
                    Bar(-.3f, -1.05f, .6f, 2.1f);
                    break;
            }
        }
    }
}
