using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace Tide
{
    public partial class World
    {
        const int IntelChunkWidth = 16;
        const int IntelChunkArea = IntelChunkWidth * IntelChunkWidth;
        const float IntelCellWidth = 3;
        const float IntelRevealRange = 9;
        const int IntelMobileAge = 300;
        const int IntelStructureAge = 1800;

        enum IntelBand { Visual, Close, Underwater, Radar, Sonar, Omni, Veil, Jam, Count }

        sealed class IntelSide
        {
            public readonly Dictionary<int, Contact> Identities = new Dictionary<int, Contact>();
            public readonly List<Contact> Contacts = new List<Contact>();
        }

        struct IntelObservation
        {
            public uint Visual, Tracked, Unknown;
        }

        readonly Dictionary<int, uint[]> intelExplored = new Dictionary<int, uint[]>();
        Dictionary<int, uint[]> intelCoverage = new Dictionary<int, uint[]>();
        readonly Stack<uint[]> intelCoveragePool = new Stack<uint[]>();
        readonly HashSet<(int cell, uint side, float radius, int lift)> intelVision = new HashSet<(int, uint, float, int)>();
        readonly List<IntelSource> intelVisionSources = new List<IntelSource>();
        Dictionary<int, IntelObservation> intelObservations = new Dictionary<int, IntelObservation>();
        readonly List<int> intelForgotten = new List<int>();
        readonly List<Unit> intelJammers = new List<Unit>();
        IntelSide[] intelSides;
        int[] intelPlayerSide;
        int intelCells, intelChunkStride;
        readonly int intelTileThreshold;
        NativeSightSamples intelSightTerrain;

        public void UpdateIntel()
        {
            if (!Config.Fog) return;
            IntelCollect();
            IntelPaintVision();
            IntelObserveAll();
        }

        void IntelCollect()
        {
            if (intelSides == null) IntelInitialize();

            foreach (uint[] chunk in intelCoverage.Values) intelCoveragePool.Push(chunk);
            intelCoverage.Clear();
            intelObservations.Clear();
            intelVision.Clear();
            intelVisionSources.Clear();
            intelJammers.Clear();
            for (int i = 0; i < intelSides.Length; i++) intelSides[i].Contacts.Clear();

            foreach (Unit u in Units)
                if (!u.Dead && u.Carrier == 0 && u.Owner >= 0) IntelEmit(u);
        }

        void IntelObserveAll()
        {
            foreach (Unit u in Units)
                if (!u.Dead && u.Carrier == 0) IntelObserve(u);

            IntelUpdateMemory();
            foreach (Unit jammer in intelJammers) IntelDecoys(jammer);
            foreach (IntelSide side in intelSides) side.Contacts.Sort(IntelContactOrder);
        }

        public Visibility Seen(int viewer, Unit u)
        {
            if (u == null || u.Dead || u.Carrier != 0) return Visibility.Hidden;
            if (u.Ruin is Ruin ruin)
            {
                if (Winner != -1 && (Tick - 1 - ruin.Tick) * Dt < ruin.Settle)
                    return Allies(viewer, ruin.Owner) || Lit(viewer, u.Pos) ? Visibility.Visible : Visibility.Hidden;
                if (ruin.ImpactTick > Tick) return Visibility.Hidden;
            }
            if (viewer < 0 || !Config.Fog || (u.Owner >= 0 && Allies(viewer, u.Owner))) return Visibility.Visible;
            if (intelSides == null || viewer >= intelPlayerSide.Length) return Visibility.Hidden;

            int side = intelPlayerSide[viewer];
            uint bit = 1u << side;
            if (intelObservations.TryGetValue(u.Id, out IntelObservation observation))
            {
                if ((observation.Visual & bit) != 0) return Visibility.Visible;
                if ((observation.Tracked & bit) != 0)
                    return intelSides[side].Identities.TryGetValue(u.Id, out Contact known) && IntelSameIdentity(known, u)
                        ? Visibility.Tracked : Visibility.Unknown;
                if ((observation.Unknown & bit) != 0) return Visibility.Unknown;
            }

            if (intelSides[side].Identities.TryGetValue(u.Id, out Contact identity) && identity.Def.Building)
                return Visibility.Memory;
            return Visibility.Hidden;
        }

        public bool Explored(int viewer, Vector2 pos)
        {
            if (viewer < 0 || !Config.Fog) return true;
            if (intelSides == null || viewer >= intelPlayerSide.Length) return false;
            int x = IntelCell(pos.x), z = IntelCell(pos.y);
            return intelExplored.TryGetValue(IntelChunk(x, z), out uint[] explored)
                && (explored[IntelOffset(x, z)] & IntelPlayerBit(viewer)) != 0;
        }

        public bool Lit(int viewer, Vector2 pos)
        {
            if (viewer < 0 || !Config.Fog) return true;
            return intelSides != null && viewer < intelPlayerSide.Length
                && (IntelLight(pos) & IntelPlayerBit(viewer)) != 0;
        }

        public IEnumerable<Contact> Contacts(int viewer)
        {
            if (!Config.Fog || intelSides == null || viewer < 0 || viewer >= intelPlayerSide.Length)
                return Array.Empty<Contact>();
            return intelSides[intelPlayerSide[viewer]].Contacts;
        }

        void IntelInitialize()
        {
            intelCells = Mathf.Max(1, Mathf.CeilToInt(Size / IntelCellWidth));
            intelChunkStride = (intelCells + IntelChunkWidth - 1) / IntelChunkWidth;
            intelPlayerSide = new int[Players.Length];
            var representatives = new List<int>();
            for (int player = 0; player < Players.Length; player++)
            {
                int side = 0;
                while (side < representatives.Count && !Allies(player, representatives[side])) side++;
                if (side == representatives.Count) representatives.Add(player);
                intelPlayerSide[player] = side;
            }

            intelSides = new IntelSide[representatives.Count];
            for (int side = 0; side < intelSides.Length; side++) intelSides[side] = new IntelSide();
        }

        uint IntelPlayerBit(int owner) => 1u << intelPlayerSide[owner];
        int IntelCell(float coordinate) => Mathf.Clamp(Mathf.FloorToInt(coordinate / IntelCellWidth), 0, intelCells - 1);
        int IntelChunk(int x, int z) => z / IntelChunkWidth * intelChunkStride + x / IntelChunkWidth;
        static int IntelOffset(int x, int z) => z % IntelChunkWidth * IntelChunkWidth + x % IntelChunkWidth;
        static float IntelCenter(int cell) => (cell + .5f) * IntelCellWidth;
        static uint IntelRead(uint[] chunk, int offset, IntelBand band) => chunk[(int)band * IntelChunkArea + offset];
        bool IntelSubmerged(Unit u) => u.Layer == Layer.Sub ||
            (u.Layer == Layer.Amphibious && u.Y < -.65f && !FloatingDeck(u, u.Y) && Map.Height(u.Pos) < -.65f);

        uint IntelLight(Vector2 pos)
        {
            int x = IntelCell(pos.x), z = IntelCell(pos.y);
            if (!intelCoverage.TryGetValue(IntelChunk(x, z), out uint[] chunk)) return 0;
            int offset = IntelOffset(x, z);
            return IntelRead(chunk, offset, IntelBand.Visual) | IntelRead(chunk, offset, IntelBand.Omni);
        }

        internal float SonarRange(Unit u) => TieredRanges && u.Role == Role.Commander && u.Has(Enhancement.Torpedo)
            ? Mathf.Max(u.Def.Sonar, combatCommanderTorpedo.Range) : u.Def.Sonar;

        internal float VisualRange(Unit u) => VisualRange(u, IntelSubmerged(u));

        float VisualRange(Unit u, bool submerged)
        {
            Spec d = u.Def;
            float range = Doctrines && u.Burrowed ? Mathf.Max(d.Vision, 70f) : d.Vision;
            if (Doctrines && !UnitClasses && d.Id == "1.scout1" && u.BrigadeAnchored && BrigadeStopped(u))
                range = Mathf.Min(range, 20f);
            if (submerged && d.WaterVision > 0) return d.WaterVision * (u.Ready ? 1 : .25f);
            if (!u.Ready) range *= .25f;
            return submerged ? Mathf.Min(range, IntelRevealRange) : range;
        }

        void IntelEmit(Unit u)
        {
            uint bit = IntelPlayerBit(u.Owner);
            Spec d = u.Def;
            bool submerged = IntelSubmerged(u);
            float vision = VisualRange(u, submerged);
            if (vision > 0)
            {
                if (submerged) IntelPaint(u.Pos, vision, bit, IntelBand.Underwater);
                else
                {
                    int x = IntelCell(u.Pos.x), z = IntelCell(u.Pos.y);
                    Vector2 pose = new Vector2(IntelCenter(x), IntelCenter(z));
                    int lift = u.Layer == Layer.Air ? Mathf.Max(2, Mathf.RoundToInt(u.Y - Mathf.Max(0, Map.Height(pose)))) : 2;
                    if (intelVision.Add((z * intelCells + x, bit, vision, lift)))
                        intelVisionSources.Add(new IntelSource(pose, bit, Mathf.Min(vision, Size * 2), lift));
                }
            }

            // Water vision identifies submerged targets even when a ship is
            // surfaced. Sonar beyond it still gives an unidentified contact.
            if (!submerged && d.WaterVision > 0)
                IntelPaint(u.Pos, d.WaterVision * (u.Ready ? 1 : .25f), bit, IntelBand.Underwater);

            if (!u.Powered) return;
            IntelPaint(u.Pos, d.Radar, bit, IntelBand.Radar);
            IntelPaint(u.Pos, SonarRange(u), bit, IntelBand.Sonar);
            IntelPaint(u.Pos, d.Omni, bit, IntelBand.Omni);
            IntelPaint(u.Pos, d.Veil, bit, IntelBand.Veil);
            if (d.Jamming > 0)
            {
                if (Doctrines && d.Id == "1.mobilejammer2")
                {
                    if (BrigadeReady(u) && (UnitClasses || BrigadeStopped(u))) intelJammers.Add(u);
                    return;
                }
                IntelPaint(u.Pos, d.Jamming, bit, IntelBand.Jam);
                intelJammers.Add(u);
            }
        }

        void IntelPaintVision()
        {
#if UNITY_6000_0_OR_NEWER
            if (intelVisionSources.Count >= intelTileThreshold)
            {
                IntelPaintTiles();
                return;
            }
#endif
            foreach (var source in intelVisionSources)
                IntelPaint(source.Position, source.Radius, source.Side, IntelBand.Visual, source.Lift);
        }

        void IntelPaint(Vector2 source, float radius, uint side, IntelBand band, int lift = 2)
        {
            if (radius <= 0 || float.IsNaN(radius)) return;
            radius = Mathf.Min(radius, Size * 2);
            bool visual = band == IntelBand.Visual;
            bool light = visual || band == IntelBand.Omni;
            float radiusSquared = radius * radius;
            float innerSquared = IntelRevealRange * IntelRevealRange;
            int firstZ = Mathf.Max(0, Mathf.CeilToInt((source.y - radius) / IntelCellWidth - .5f));
            int lastZ = Mathf.Min(intelCells - 1, Mathf.FloorToInt((source.y + radius) / IntelCellWidth - .5f));

            for (int z = firstZ; z <= lastZ; z++)
            {
                float centerZ = IntelCenter(z), dz = centerZ - source.y;
                float width = Mathf.Sqrt(Mathf.Max(0, radiusSquared - dz * dz));
                int x = Mathf.Max(0, Mathf.CeilToInt((source.x - width) / IntelCellWidth - .5f));
                int lastX = Mathf.Min(intelCells - 1, Mathf.FloorToInt((source.x + width) / IntelCellWidth - .5f));
                while (x <= lastX)
                {
                    int end = Mathf.Min(lastX + 1, (x / IntelChunkWidth + 1) * IntelChunkWidth);
                    int key = IntelChunk(x, z);
                    int offset = IntelOffset(x, z);
                    uint[] chunk = IntelGetCoverage(key);
                    uint[] explored = light ? IntelGetExplored(key) : null;
                    int bandStart = (int)band * IntelChunkArea;
                    for (; x < end; x++, offset++)
                    {
                        int index = bandStart + offset;
                        if (visual)
                        {
                            float centerX = IntelCenter(x), dx = centerX - source.x;
                            bool close = dx * dx + dz * dz <= innerSquared;
                            int closeIndex = (int)IntelBand.Close * IntelChunkArea + offset;
                            if ((chunk[index] & side) != 0 && (!close || (chunk[closeIndex] & side) != 0)) continue;
                            Vector2 target = new Vector2(centerX, centerZ);
                            if (!Map.Sight(source, target, lift)) continue;
                            if (close) chunk[closeIndex] |= side;
                        }

                        chunk[index] |= side;
                        if (light) explored[offset] |= side;
                    }
                }
            }
        }

        uint[] IntelGetCoverage(int key)
        {
            if (intelCoverage.TryGetValue(key, out uint[] chunk)) return chunk;
            if (intelCoveragePool.Count == 0) chunk = new uint[(int)IntelBand.Count * IntelChunkArea];
            else
            {
                chunk = intelCoveragePool.Pop();
                Array.Clear(chunk, 0, chunk.Length);
            }
            intelCoverage.Add(key, chunk);
            return chunk;
        }

        uint[] IntelGetExplored(int key)
        {
            // A discarded preview must never reveal a cell on a later tick.
            exploredThisTick?.Add(key);
            if (intelExplored.TryGetValue(key, out uint[] chunk)) return chunk;
            chunk = new uint[IntelChunkArea];
            intelExplored.Add(key, chunk);
            return chunk;
        }

        void IntelObserve(Unit u)
        {
            int x = IntelCell(u.Pos.x), z = IntelCell(u.Pos.y);
            if (!intelCoverage.TryGetValue(IntelChunk(x, z), out uint[] chunk)) return;
            int offset = IntelOffset(x, z);
            bool submerged = IntelSubmerged(u);
            uint visual = IntelRead(chunk, offset, submerged ? IntelBand.Underwater : IntelBand.Visual);
            uint omni = IntelRead(chunk, offset, IntelBand.Omni);
            if (u.Owner < 0)
            {
                visual |= omni;
                if (visual != 0) intelObservations[u.Id] = new IntelObservation { Visual = visual };
                return;
            }

            uint ownSide = IntelPlayerBit(u.Owner);
            if (!submerged && u.Powered && u.Cloaked && Tick - u.LastHit >= 15)
                visual &= IntelRead(chunk, offset, IntelBand.Close);

            visual |= omni;
            visual &= ~ownSide;
            uint sensors = 0;
            bool concealed = (IntelRead(chunk, offset, IntelBand.Veil) & ownSide) != 0 || IntelPersonalStealth(u);
            if (!concealed)
            {
                if (!submerged && (IntelRead(chunk, offset, IntelBand.Jam) & ownSide) == 0)
                    sensors = IntelRead(chunk, offset, IntelBand.Radar);
                if (submerged || u.Layer == Layer.Naval || (u.Layer == Layer.Amphibious && Map.Height(u.Pos) < -.65f))
                    sensors |= IntelRead(chunk, offset, IntelBand.Sonar);
                sensors &= ~(ownSide | visual);
            }

            if ((visual | sensors) == 0) return;
            var observation = new IntelObservation { Visual = visual, Unknown = sensors };
            var identity = new Contact { Id = u.Id, Owner = u.Owner, Def = u.Def, Tick = Tick, Pos = u.Pos };
            for (int side = 0; side < intelSides.Length; side++)
            {
                uint bit = 1u << side;
                if ((visual & bit) != 0) intelSides[side].Identities[u.Id] = identity;
                else if ((sensors & bit) != 0 && intelSides[side].Identities.TryGetValue(u.Id, out Contact past)
                    && IntelSameIdentity(past, u) && Tick - past.Tick <= IntelIdentityAge(past))
                {
                    observation.Tracked |= bit;
                    observation.Unknown &= ~bit;
                }
            }
            intelObservations[u.Id] = observation;
        }

        static bool IntelPersonalStealth(Unit u) => u.Powered && (u.Def.Stealth || u.Has(Enhancement.Stealth)
            || (u.Role == Role.Commander && u.Def.Faction == 1 && u.Has(Enhancement.Special)));

        static bool IntelSameIdentity(Contact known, Unit u) => known.Def == u.Def && known.Owner == u.Owner;

        static int IntelIdentityAge(Contact c) => c.Def.Building ? IntelStructureAge : IntelMobileAge;

        void IntelUpdateMemory()
        {
            for (int side = 0; side < intelSides.Length; side++)
            {
                uint bit = 1u << side;
                IntelSide intel = intelSides[side];
                intelForgotten.Clear();
                foreach (Contact past in intel.Identities.Values)
                {
                    intelObservations.TryGetValue(past.Id, out IntelObservation observation);
                    if ((observation.Visual & bit) != 0) continue;
                    if (Tick - past.Tick > IntelIdentityAge(past))
                    {
                        intelForgotten.Add(past.Id);
                        continue;
                    }

                    Unit live = Get(past.Id);
                    if (live != null && live.Owner >= 0 && IntelPlayerBit(live.Owner) == bit)
                    {
                        intelForgotten.Add(past.Id);
                        continue;
                    }

                    if (!past.Def.Building)
                    {
                        if (live == null) intelForgotten.Add(past.Id);
                        continue;
                    }

                    if ((observation.Tracked & bit) != 0) continue;

                    if ((IntelLight(past.Pos) & bit) != 0) intelForgotten.Add(past.Id);
                    else intel.Contacts.Add(past);
                }

                foreach (int id in intelForgotten) intel.Identities.Remove(id);
            }
        }

        void IntelDecoys(Unit jammer)
        {
            uint friendly = IntelPlayerBit(jammer.Owner);
            if (Doctrines && jammer.Def.Id == "1.mobilejammer2")
            {
                // Translate one formation intact. Seeing the transmitter exposes all its copies.
                uint excluded = friendly | IntelLight(jammer.Pos);
                Vector2 shift = new Vector2(jammer.Pos.x < Size * .5f ? 36 : -36, 0);
                int copies = 0;
                foreach (Unit other in Nearby(jammer.Pos, BrigadePackRange))
                    if (BrigadeEchoSource(jammer, other))
                    {
                        IntelEcho(excluded, jammer, jammer.Id * 4 + copies, Map.Clamp(other.Pos + shift));
                        if (++copies == 4) break;
                    }
                return;
            }
            int number = jammer.Def.Tier >= 3 ? 3 : 2;
            int phase = Tick / 60;
            float blend = (Tick % 60) / 60f;
            float radius = Mathf.Min(45, jammer.Def.Jamming * .85f);
            for (int slot = 0; slot < number; slot++)
            {
                int id = jammer.Id * 4 + slot;
                Vector2 a = IntelNoise(id, phase), b = IntelNoise(id, phase + 1);
                Vector2 pos = Map.Clamp(jammer.Pos + Vector2.Lerp(a, b, blend) * radius);
                IntelEcho(friendly, jammer, id, pos);
            }
        }

        void IntelEcho(uint excluded, Unit jammer, int id, Vector2 pos)
        {
            int x = IntelCell(pos.x), z = IntelCell(pos.y);
            if (!intelCoverage.TryGetValue(IntelChunk(x, z), out uint[] chunk)) return;
            int offset = IntelOffset(x, z);
            uint exposed = IntelRead(chunk, offset, IntelBand.Visual) | IntelRead(chunk, offset, IntelBand.Omni);
            uint targets = IntelRead(chunk, offset, IntelBand.Radar) & ~(exposed | excluded);
            if (targets == 0) return;
            var contact = new Contact { Pos = pos, Id = -id, Owner = jammer.Owner, Tick = Tick };
            for (int side = 0; side < intelSides.Length; side++)
                if ((targets & (1u << side)) != 0) intelSides[side].Contacts.Add(contact);
        }

        static Vector2 IntelNoise(int id, int phase)
        {
            uint bits = unchecked((uint)id * 0x9e3779b9u + (uint)phase * 0x85ebca6bu);
            bits = unchecked((bits ^ (bits >> 16)) * 0x7feb352du);
            bits ^= bits >> 15;
            const float scale = 1.4f / 65535f;
            return new Vector2((bits & 65535) * scale - .7f, (bits >> 16) * scale - .7f);
        }

        static int IntelContactOrder(Contact a, Contact b) => a.Id.CompareTo(b.Id);
    }
}
