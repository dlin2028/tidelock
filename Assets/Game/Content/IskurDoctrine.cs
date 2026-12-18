using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public static partial class Catalog
    {
        // Preserve production slots, costs and build prerequisites from the base roster.
        internal static void IskurDoctrine(Dictionary<string, Spec> specs)
        {
            var vane = specs["2.tank1"];
            vane.Layer = Layer.Hover;
            vane.HP = 160;
            vane.Guns[0].Damage = 26;
            vane.Guns[0].Range = 35;

            // The single hunter in a reconnaissance flotilla must cover both observers.
            var hunter = specs["2.submarine1"];
            hunter.Sonar = 57;
            hunter.HP *= 1.12f;
            hunter.Guns[0].Range = 44;
            hunter.Guns[0].Salvo = 2;
            hunter.Guns[0].Damage *= 1.06f;
            specs["2.submarine2"].Guns[0].Damage *= 1.20f;
            specs["2.destroyer2"].Guns[1].Range = 46;
            vane.Description = "A light hover skirmisher. Cross water with Pinlight and keep the more fragile hull at a distance.";

            var prism = specs["2.arty1"];
            prism.Name = "Prism";
            prism.Role = Role.Radar;
            prism.Guns = Array.Empty<Gun>();
            prism.Vision = 68;
            prism.Drain = 6;
            prism.Description = "Unarmed land observer. Maintain a clear view from behind the screen. Stay within 420 m of the receiving unit unless Skyline Relay is online.";

            var truss = specs["2.heavy2"];
            truss.Guns[0].Range = 51;
            truss.Guns[0].Damage *= .93f;
            specs["2.tank2"].Guns[0].Damage *= .9f;
            truss.Description = "A stationary Truss Lancer reaches 510 m with an observer. Moving or losing the link cuts reach to 340 m.";

            var rule = specs["2.arty2"];
            rule.Guns[0].Spread = .18f;
            rule.Description = "Precision artillery. A live scout, Prism or Hydroline must see the target or ground point. Radar alone cannot direct a shot.";

            var hydro = specs["2.mobilesonar2"];
            hydro.Vision = 76;
            hydro.Sonar = 64;
            hydro.Description = "Marine observer. Keep a hunter nearby to cover its shorter sonar range. Direct sight links to Prize Angle within 650 m.";

            var clock = specs["2.heavy3"];
            clock.Speed = 3.9f;
            clock.Accel = clock.Speed * 1.65f;
            clock.Shield = 1560;
            clock.Recharge = 54;
            clock.Drain = 38;
            clock.Guns[0].Range = 59;
            clock.Description = "A slower anchor with a personal shield. An independent observer extends its reach from 430 m to 590 m.";

            var prize = specs["2.battleship3"];
            prize.HP = Mathf.Round(prize.HP * .92f);
            prize.Guns[0].Range = 134;
            prize.Description = "A lighter fleet director. Hydroline sight extends reach from 910 m to 1,340 m and cuts surface escorts’ reload time by 12% within 380 m.";

            var skyline = specs["2.silo4"];
            skyline.Role = Role.Radar;
            skyline.Guns = Array.Empty<Gun>();
            skyline.AmmoMax = 0;
            skyline.Drain = 260;
            skyline.Description = "Ships and land anchors can receive distant observation links. Linked land units reload 12% sooner. Every target still needs a live observer.";
        }
    }

    public partial class World
    {
        // Index only the cells each observer could see. Rebuild before movement and
        // combat so the preview world uses the same inputs. All entries are derived.
        readonly Dictionary<(int x, int y), List<Unit>> iskurEyes = new();
        readonly Stack<List<Unit>> iskurBins = new();
        readonly List<Unit>[] iskurRelays = new List<Unit>[16];

        const int OpticCell = 96;
        const float LandLink = 42, MarineLink = 65, FleetRadius = 38;
        static int OpticalBin(float coordinate) => Mathf.FloorToInt(coordinate / OpticCell);
        static bool IskurObserver(Spec d) => d.Id is "2.arty1" or "2.scout1" or "2.airscout1" or "2.airscout3" or "2.mobilesonar2";
        static bool IskurOnline(Unit u) => u.Powered && !u.Paused && u.Launch == null && u.Owner >= 0;

        void IskurStep()
        {
            foreach (var bin in iskurEyes.Values)
            {
                bin.Clear();
                iskurBins.Push(bin);
            }
            iskurEyes.Clear();
            foreach (var team in iskurRelays) team?.Clear();
            foreach (Unit u in Units)
            {
                if (u.Def.Faction != 2 || !IskurOnline(u)) continue;
                if (u.Def.Id == "2.silo4")
                {
                    int team = Players[u.Owner].Seat.Team;
                    (iskurRelays[team] ??= new List<Unit>()).Add(u);
                }
                // The current optical network consumes the team's existing sight map.
                // Only v24 needs the separate spatial index and observer ray tests.
                if (UnitClasses || !IskurObserver(u.Def)) continue;
                float radius = Mathf.Clamp(u.Def.Vision, 0, Size);
                int xmax = OpticalBin(u.Pos.x + radius), ymax = OpticalBin(u.Pos.y + radius);
                for (int y = OpticalBin(u.Pos.y - radius); y <= ymax; y++)
                for (int x = OpticalBin(u.Pos.x - radius); x <= xmax; x++)
                {
                    if (!iskurEyes.TryGetValue((x, y), out var bin))
                        iskurEyes[(x, y)] = bin = iskurBins.Count == 0 ? new List<Unit>() : iskurBins.Pop();
                    bin.Add(u);
                }
            }
        }

        bool SkylineOnline(int owner)
        {
            if (owner < 0 || owner >= Players.Length) return false;
            var team = iskurRelays[Players[owner].Seat.Team];
            if (team == null) return false;
            foreach (var relay in team)
                if (IskurOnline(relay) && Allies(owner, relay.Owner)) return true;
            return false;
        }

        // A fog contact or an allied building's vision cannot replace the observer.
        // Test the observer's own terrain ray, including in games with fog disabled.
        bool IskurLink(Unit receiver, Vector2 origin, Unit target, Vector2 point, bool marine)
        {
            if (target != null && (Seen(receiver.Owner, target) != Visibility.Visible || IntelSubmerged(target))) return false;
            if (!iskurEyes.TryGetValue((OpticalBin(point.x), OpticalBin(point.y)), out var observers)) return false;
            bool cloaked = target != null && target.Powered && target.Cloaked && Tick - target.LastHit >= 15;
            float local = marine ? MarineLink : LandLink;
            bool network = SkylineOnline(receiver.Owner);
            foreach (var eye in observers)
            {
                if (!IskurOnline(eye) || !Allies(receiver.Owner, eye.Owner) || eye == receiver ||
                    (marine && eye.Def.Id != "2.mobilesonar2") ||
                    (!network && (eye.Pos - origin).sqrMagnitude > local * local)) continue;
                float distance = (eye.Pos - point).sqrMagnitude;
                if (distance > eye.Def.Vision * eye.Def.Vision ||
                    (cloaked && distance > IntelRevealRange * IntelRevealRange)) continue;
                float lift = 2;
                if (eye.Layer == Layer.Air)
                {
                    if (eye.Fuel <= 0 || AircraftGrounded(eye)) continue;
                    lift = Mathf.Max(2, eye.Y - Mathf.Max(0, Map.Height(eye.Pos)));
                }
                if (Map.Sight(eye.Pos, point, lift)) return true;
            }
            return false;
        }

        static bool TrussSet(Unit u) => u.Velocity.sqrMagnitude < .04f && u.PrevVelocity.sqrMagnitude < .04f;

        // Plan for the reach available once stopped. A Rule of Three order waits at
        // its normal standoff distance while the observer gets into position.
        float IskurRange(Unit u, Gun gun, Unit target, Vector2 point, bool planning = true, Vector2? at = null)
        {
            float max = CombatRange(u, gun);
            // Radar fixes suffice at short range. The outer envelope needs optical identification.
            if (FieldSupport && PrecisionBattery(u.Def) && (gun == u.Def.Guns[0] || gun.Deck.Main) &&
                (target == null || Seen(u.Owner, target) != Visibility.Visible)) return max / 1.12f;
            if (UnitClasses || !Doctrines || u.Def.Faction != 2 || u.Def.Guns.Length == 0 || u.Def.Guns[0] != gun) return max;
            float fallback;
            switch (u.Def.Id)
            {
                case "2.heavy2":
                    fallback = Mathf.Min(34, max);
                    if (!planning && !TrussSet(u)) return fallback;
                    break;
                case "2.heavy3": fallback = Mathf.Min(43, max); break;
                case "2.battleship3": fallback = Mathf.Min(91, max); break;
                case "2.arty2" when !planning: fallback = 0; break;
                default: return max;
            }
            Vector2 origin = at ?? u.Pos;
            if (fallback > 0 && (point - origin).sqrMagnitude <= fallback * fallback) return fallback;
            return IskurLink(u, origin, target, point, u.Role == Role.Battleship) ? max : fallback;
        }

        internal static bool PrecisionBattery(Spec d) => d.Id is "2.heavy2" or "2.heavy3" or "2.arty2" or
            "2.frigate1" or "2.destroyer2" or "2.battlecruiser3" or "2.battleship3";

        float IskurReload(Unit u, Gun gun, Unit target, Vector2 point, float reload)
        {
            if (u.Def.Faction != 2 || u.Def.Guns.Length == 0 || gun != u.Def.Guns[0]) return reload;
            if (UnitClasses)
            {
                if (target == null || !PrecisionBattery(u.Def) || Seen(u.Owner, target) != Visibility.Visible)
                    return reload;
                return Mathf.Max(Dt, reload * (SkylineOnline(u.Owner) ? .82f : .92f));
            }
            bool linked = false;
            if (u.Def.Id is "2.arty2" or "2.heavy2" or "2.heavy3")
                linked = SkylineOnline(u.Owner) && (u.Def.Id != "2.heavy2" || TrussSet(u)) &&
                    IskurLink(u, u.Pos, target, point, false);
            else if (u.Role is Role.Frigate or Role.Destroyer or Role.Battlecruiser)
            {
                foreach (Unit director in Nearby(u.Pos, FleetRadius))
                {
                    if (director.Def.Id != "2.battleship3" || !IskurOnline(director) || !Allies(u.Owner, director.Owner)) continue;
                    if (!IskurLink(director, director.Pos, target, point, true)) continue;
                    linked = true;
                    break;
                }
            }
            return linked ? Mathf.Max(Dt, reload * .88f) : reload;
        }

        internal string IskurStatus(Unit u)
        {
            if (!Doctrines || u == null || u.Def.Faction != 2) return "";
            if (UnitClasses)
            {
                if (u.Def.Id == "2.silo4") return IskurOnline(u) ? "Skyline online · 18% shorter reload" : "Skyline offline";
                if (!PrecisionBattery(u.Def)) return "";
                var contact = Get(u.Mounts is { Length: > 0 } ? u.Mounts[0]?.Target ?? 0 : 0);
                bool visual = contact != null && Seen(u.Owner, contact) == Visibility.Visible;
                return (visual ? "Direct sight" : "On direct sight") +
                    (SkylineOnline(u.Owner) ? " · 18% shorter reload" : " · 8% shorter reload");
            }
            if (u.Def.Id == "2.silo4") return IskurOnline(u) ? "Optical network online" : "Optical network offline";
            if (IskurObserver(u.Def))
            {
                if (!IskurOnline(u) || u.Layer == Layer.Air && (AircraftGrounded(u) || u.Fuel <= 0)) return "Observer offline";
                return SkylineOnline(u.Owner) ? "Observer · network" : "Observer · local";
            }
            if (u.Def.Id is not ("2.heavy2" or "2.heavy3" or "2.arty2" or "2.battleship3")) return "";
            if (u.Def.Id == "2.heavy2" && !TrussSet(u)) return "Moving · 340 m";
            bool marine = u.Role == Role.Battleship;
            Unit target = Get(u.Target);
            bool ground = u.First?.Kind is ActionKind.Ground or ActionKind.Coordinate && u.First.Target == 0;
            if ((target != null || ground) && IskurLink(u, u.Pos, target, target?.Pos ?? u.First.Pos, marine))
                return SkylineOnline(u.Owner) ? "Linked · network" : "Linked · local";
            return marine ? "Needs Hydroline sight" : u.Def.Id == "2.heavy2" ? "Set · awaiting sight" : "Awaiting observer";
        }
    }
}
