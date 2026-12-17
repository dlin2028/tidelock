using System;
using UnityEngine;

namespace Tide
{
    // Dimensions are in ship radii, measured from the waterline. Both the gun
    // director and the model use the same trunnion, barrel spacing and reach.
    internal readonly struct DeckMount
    {
        internal readonly float Z, Height, Size, Length, Hinge, Width, Depression;
        internal readonly bool Main;
        internal bool Active => Size > 0;

        internal DeckMount(Gun gun, float z, float height, float size, float length, float depression, bool main)
        {
            bool rack = gun.Kind is ShotKind.Rocket or ShotKind.AntiMissile;
            Z = z;
            Height = height;
            Size = size;
            Length = rack ? length * .58f : length;
            Hinge = size * (rack ? -.08f : .36f);
            Width = size * (rack ? 1.28f * 1.72f : .91f * 1.21f);
            Depression = depression;
            Main = main;
        }

        internal float Lane(int barrel, int count)
        {
            // The rack alternates the outer tubes first, then works inwards.
            int lane = barrel % 2 == 0 ? count - 1 - barrel / 2 : barrel / 2;
            return (lane - (count - 1) * .5f) * Width / count;
        }

        // At close range a broadside target can still be behind both ends'
        // traverse stops, or too low for the upper turret to reach.
        internal float Standoff(float radius, float drop, float arc, bool broadside)
        {
            float offset = Mathf.Abs(Z) * radius;
            float reach = Mathf.Max((Hinge + Length) * radius, drop / Mathf.Tan(Depression * Mathf.Deg2Rad));
            if (!broadside) return offset + reach;
            float traverse = offset / Mathf.Tan((arc * .5f - 90) * Mathf.Deg2Rad);
            return Mathf.Max(traverse, Mathf.Sqrt(Mathf.Max(0, reach * reach - offset * offset)));
        }
    }

    public static partial class Catalog
    {
        static void ArrangeDeckGuns(Spec ship, int replayVersion)
        {
            if (ship.Role is not (Role.Frigate or Role.Destroyer or Role.Cruiser or
                Role.Battlecruiser or Role.Battleship) || ship.MadeAt != Branch.Naval) return;

            // Cruisers keep their air and missile defenses in slots 0–2.
            // Append new turrets so secondary weapons retain their slot IDs.
            Gun bow = ship.MainBattery = ship.Guns[ship.Role == Role.Cruiser ? 3 : 0];
            bool capital = ship.Tier == 3;
            // The Brigade's amphibious battleship uses the destroyer movement role.
            bool battleship = replayVersion >= 39 && (ship.Role == Role.Battleship || ship.Id == "1.battleship3");
            bool battlecruiser = replayVersion >= 40 && ship.Role == Role.Battlecruiser;
            bool barge = ship.Role == Role.Battleship && ship.Faction == 0;
            Gun stern = barge && ship.Guns.Length > 3 ? ship.Guns[3] : null;
            int extra = (ship.Tier >= 2 && stern == null ? 1 : 0) + (capital ? 1 : 0);
            int next = ship.Guns.Length;
            Array.Resize(ref ship.Guns, next + extra);
            bow.Damage /= 1 + extra;

            // The inner bow turret fires over the outer one. The stern turret
            // has its own outboard arc, overlapping both bow arcs on each beam.
            float size = barge ? .162f : ship.Role == Role.Battlecruiser ? .125f : .142f;
            if (capital)
            {
                Gun raised = ship.Guns[next++] = bow.Copy();
                Place(raised, .85f, .555f, size, .66f, 10, true);
            }
            if (ship.Tier >= 2)
            {
                stern ??= ship.Guns[next] = bow.Copy();
                Place(stern, -1.415f, barge ? .535f : .35f, size, .655f, barge ? 8 : 13, true);
            }
            Place(bow, capital ? 1.39f : 1.195f, ship.Tier == 1 ? .42f : .35f, size, .655f, 11, true);

            foreach (Gun gun in ship.Guns)
            {
                if (gun.Kind == ShotKind.Torpedo && (battleship || battlecruiser ||
                    replayVersion >= 37 && ship.Role == Role.Destroyer && ship.Tier == 2))
                    ship.BowTorpedo = gun;
                if (gun.Deck.Main || gun.Kind is ShotKind.Torpedo or ShotKind.AntiTorpedo) continue;
                // Step the secondary directors above the guns on their own end.
                if (ship.Role == Role.Frigate)
                {
                    Place(gun, -1.34f, .39f, .083f, .31f, 10, false);
                    if (replayVersion >= 36 && gun.Hits == Targets.Air) ship.DeckAirDefense = gun;
                }
                else if (gun.Hits == Targets.Air)
                {
                    Place(gun, capital ? .465f : .69f, capital ? .75f : .57f, .101f, .43f, 5, false);
                    if (battleship || battlecruiser || replayVersion >= 38 && ship.Role == Role.Cruiser)
                        ship.DeckAirDefense = gun;
                }
                else
                {
                    Place(gun, -1.025f, barge ? .72f : .56f, .084f, .311f, 7, false);
                    if (battleship && (gun.Hits & Targets.Surface) != 0) ship.SternSecondary = gun;
                }
            }

            if (barge) ship.Description = "Two forward turrets and one aft fire directly. Turn broadside to use all three.";
            if (battleship && bow.Hits == Targets.Sea)
                ship.Description = "Turn broadside to slow ships with all three main turrets. The stern acid jets can also attack shore targets. Intercepts torpedoes.";
            if (ship.Id == "0.destroyer2") ship.Description = "Twin guns fore and aft shell the shore. Forward torpedo tubes cover submerged threats.";
            if (ship.Id == "2.cruiser2") ship.Description = "Independent air, missile and torpedo defenses. Paired pulses cover the bow and stern.";

            static void Place(Gun gun, float z, float height, float size, float length, float depression, bool main)
            {
                gun.Deck = new DeckMount(gun, z, height, size, length, depression, main);
                gun.Bearing = z < 0 ? 180 : 0;
                gun.Arc = main ? 2 * BowClearance : 224;
            }
        }
    }
}
