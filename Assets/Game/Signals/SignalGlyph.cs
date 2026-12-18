using UnityEngine;

namespace Tide
{
    internal static class SignalGlyph
    {
        // Some legacy production slots now carry a different support system.
        internal static Role Symbol(Spec d) => d.Role switch
        {
            Role.Shield when d.Shield <= 0 => d.Capacity > 0 ? Role.Transport : Role.Engineer,
            Role.Jammer when d.Jamming <= 0 && d.Guns.Length > 0 && d.Guns[0].Kind == ShotKind.AntiMissile => Role.Interceptor,
            Role.Jammer when d.Jamming <= 0 => Role.Engineer,
            Role.Tank or Role.Heavy when d.Capacity > 0 => Role.Transport,
            Role.Carrier when d.Factory == Branch.None && d.Staging == 0 => Role.Engineer,
            _ => d.Role
        };

        public static void Unit(SignalCanvas canvas, Vector2 p, Spec spec, float radius, Color signal, Color shell)
        {
            int sides = spec.Building ? 4 : 6;
            float rotation = spec.Building ? Mathf.PI * .25f : 0;
            float outerX = spec.Building ? radius * 1.28f : radius;
            float outerY = spec.Building ? radius * 1.28f : radius * .91f;

            canvas.Polygon(p, outerX, outerY, sides, rotation, shell, signal, 1);
            Icon(canvas, p, radius * .56f, spec, signal);
            if (spec.Tier < 2) return;

            float step = 3.5f;
            float left = p.x - step * (spec.Tier - 1) * .5f;
            float y = p.y + radius + 1.4f;
            for (int i = 0; i < Mathf.Min(4, spec.Tier); i++)
            {
                Vector2 pip = new Vector2(left + step * i, y);
                canvas.Fill(pip + new Vector2(-1.4f, -.65f), 2.8f, 3.4f, shell);
                canvas.Fill(pip + new Vector2(-.75f, 0), 1.5f, 2.25f, signal);
            }
        }

        static void Icon(SignalCanvas g, Vector2 p, float s, Spec spec, Color c)
        {
            Vector2 left = p + Vector2.left * s;
            Vector2 right = p + Vector2.right * s;
            Vector2 top = p + Vector2.down * s;
            Vector2 bottom = p + Vector2.up * s;
            Vector2 nw = p + new Vector2(-.75f, -.65f) * s;
            Vector2 ne = p + new Vector2(.75f, -.65f) * s;
            Vector2 sw = p + new Vector2(-.75f, .65f) * s;
            Vector2 se = p + new Vector2(.75f, .65f) * s;
            switch (Symbol(spec))
            {
                case Role.Commander:
                    g.SolidTriangle(top, nw, bottom, c);
                    g.SolidTriangle(top, ne, bottom, c);
                    g.Line(left, right, c, 1.2f);
                    break;
                case Role.Engineer:
                case Role.Station:
                    g.Line(left, right, c, 1.65f);
                    g.Line(top, bottom, c, 1.65f);
                    break;
                case Role.Factory:
                    g.Line(sw, nw, c, 1.4f);
                    g.Line(nw, ne, c, 1.4f);
                    g.Line(ne, se, c, 1.4f);
                    g.Line(p, bottom, c, 1.15f);
                    if (spec.HQ) g.Line(left, right, c, 1.1f);
                    break;
                case Role.Scout:
                    g.Line(sw, top, c, 1.25f);
                    g.Line(top, se, c, 1.25f);
                    g.Line(sw, se, c);
                    break;
                case Role.Artillery:
                case Role.Supergun:
                    g.Line(sw, ne, c, 1.7f);
                    g.Line(sw, se, c, 1.4f);
                    g.Line(ne, p + new Vector2(.1f, -.65f) * s, c);
                    break;
                case Role.AA:
                case Role.Interceptor:
                case Role.AntiNuke:
                    g.Line(left, top, c, 1.35f);
                    g.Line(top, right, c, 1.35f);
                    g.Line(sw, p, c);
                    g.Line(p, se, c);
                    break;
                case Role.Shield:
                    g.Line(nw, ne, c, 1.2f);
                    g.Line(nw, sw, c, 1.2f);
                    g.Line(ne, se, c, 1.2f);
                    g.Line(sw, bottom, c, 1.2f);
                    g.Line(se, bottom, c, 1.2f);
                    break;
                case Role.Radar:
                case Role.Sonar:
                case Role.Omni:
                case Role.Jammer:
                case Role.Stealth:
                    g.Ring(p, s * .83f, s * .83f, c, 9);
                    g.Line(p, ne, c, 1.45f);
                    if (spec.Role == Role.Omni || spec.Role == Role.Sonar) g.Line(sw, p, c);
                    break;
                case Role.Fighter:
                case Role.Bomber:
                case Role.Gunship:
                case Role.TorpedoBomber:
                case Role.FlyingCarrier:
                    g.SolidTriangle(top, sw, p + Vector2.up * s * .25f, c);
                    g.SolidTriangle(top, se, p + Vector2.up * s * .25f, c);
                    if (spec.Role != Role.Fighter) g.Line(p, bottom, c, 1.5f);
                    break;
                case Role.Transport:
                case Role.Carrier:
                case Role.Staging:
                    g.Line(nw, sw, c, 1.3f);
                    g.Line(ne, se, c, 1.3f);
                    g.Line(left, right, c, 1.3f);
                    break;
                case Role.Submarine:
                case Role.MissileSub:
                    g.Line(nw, bottom, c, 1.35f);
                    g.Line(ne, bottom, c, 1.35f);
                    g.Line(left, right, c);
                    break;
                case Role.Frigate:
                case Role.Destroyer:
                case Role.Cruiser:
                case Role.Battleship:
                case Role.Battlecruiser:
                    g.SolidTriangle(top, sw, se, c);
                    g.Line(sw + Vector2.up * s * .18f, se + Vector2.up * s * .18f, c, 1.15f);
                    break;
                case Role.Extractor:
                case Role.Fabricator:
                case Role.MassStorage:
                    g.Polygon(p, s * .8f, s * .96f, 4, 0,
                        spec.Role == Role.Extractor ? c : Color.clear, c, 1.2f);
                    break;
                case Role.Generator:
                case Role.Hydro:
                case Role.EnergyStorage:
                case Role.Reactor:
                    Vector2 pivot = p + new Vector2(-.45f, .05f) * s;
                    Vector2 elbow = p + new Vector2(.45f, -.05f) * s;
                    g.Line(p + Vector2.right * s * .42f + Vector2.down * s, pivot, c, 1.35f);
                    g.Line(pivot, elbow, c, 1.35f);
                    g.Line(elbow, p + Vector2.left * s * .42f + Vector2.up * s, c, 1.35f);
                    break;
                case Role.Silo:
                case Role.Missile:
                    g.Line(top, bottom, c, 1.7f);
                    g.Line(top, nw, c);
                    g.Line(top, ne, c);
                    g.Line(sw, se, c, 1.35f);
                    break;
                case Role.Walker:
                case Role.Ark:
                case Role.Behemoth:
                    g.Line(top, nw, c, 1.3f);
                    g.Line(top, ne, c, 1.3f);
                    g.Line(nw, sw, c, 1.3f);
                    g.Line(ne, se, c, 1.3f);
                    g.Line(p, bottom, c, 1.45f);
                    break;
                case Role.Wall:
                    g.Line(left, right, c, 1.65f);
                    g.Line(nw, sw, c, 1.1f);
                    g.Line(ne, se, c, 1.1f);
                    break;
                case Role.Turret:
                case Role.Torpedo:
                    g.Ring(p + Vector2.up * s * .18f, s * .63f, s * .50f, c, 8);
                    g.Line(p, top, c, 1.5f);
                    break;
                default:
                    g.Line(sw, nw, c, 1.4f);
                    g.Line(ne, se, c, 1.4f);
                    g.Line(left, right, c, 1.65f);
                    if (spec.Role == Role.Heavy) g.Line(nw, ne, c, 1.15f);
                    break;
            }
        }
    }
}
