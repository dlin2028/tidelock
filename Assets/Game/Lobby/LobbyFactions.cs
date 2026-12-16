using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        void LobbyRefreshFactions()
        {
            if (lobbyFactions != null && lobbyModRevision == Mods.Revision) return;
            var previous = lobbyFactions;
            lobbyFactions = Mods.FactionNames();
            lobbyModRevision = Mods.Revision;
            LobbyRemapFactions(Options, previous);
            if (lobbyBeforeCampaign != null)
                LobbyRemapFactions(lobbyBeforeCampaign, previous);
        }

        void LobbyRemapFactions(Setup setup, List<string> previous)
        {
            int fallback = LobbyNextFaction(setup, -1);
            if (fallback < 0)
            {
                var bans = new List<string>(setup.BannedFactions);
                bans.Remove(Catalog.FactionKey(lobbyFactions, 0));
                bans.Remove(lobbyFactions[0]);
                setup.BannedFactions = bans.ToArray();
                fallback = 0;
            }

            foreach (Seat seat in setup.Seats)
            {
                int index = seat.Faction;
                if (previous != null && (uint)index < (uint)previous.Count)
                    index = lobbyFactions.IndexOf(previous[index]);
                seat.Faction = LobbyFactionAllowed(setup, index) ? index : fallback;
            }
        }

        bool LobbyFactionAllowed(Setup setup, int index) =>
            (uint)index < (uint)lobbyFactions.Count &&
            !Catalog.FactionBanned(setup, lobbyFactions, index);

        int LobbyNextFaction(Setup setup, int current)
        {
            int count = lobbyFactions.Count;
            for (int step = 1; step <= count; step++)
            {
                int next = (Mathf.Max(-1, current) + step) % count;
                if (LobbyFactionAllowed(setup, next)) return next;
            }

            return -1;
        }

        void LobbyApplyFactionRestrictions(HashSet<string> banned)
        {
            var selected = new List<string>();
            foreach (string name in banned)
            {
                int index = lobbyFactions.IndexOf(name);
                selected.Add(index < 0 ? name : Catalog.FactionKey(lobbyFactions, index));
            }
            selected.Sort(StringComparer.Ordinal);
            Options.BannedFactions = selected.ToArray();
            LobbyRemapFactions(Options, null);
        }

        void LobbyOpenFactionRestrictions()
        {
            lobbyBans = new HashSet<string>(Options.BannedFactions ?? Array.Empty<string>(), StringComparer.Ordinal);
            for (int i = 0; i < lobbyFactions.Count; i++)
                if (lobbyBans.Remove(Catalog.FactionKey(lobbyFactions, i))) lobbyBans.Add(lobbyFactions[i]);
            lobbyRestrictionStart = 0;
            lobbyEditor = LobbyEditor.Factions;
            GUI.FocusControl(null);
        }

        void LobbyDrawFactionRestrictions(Rect body)
        {
            LobbyWrap(new Rect(body.x, body.y, body.width, 50),
                "Restrict factions for this match. Seats assigned to a restricted faction move to an available faction.",
                15, Ink.Muted);

            const float rowHeight = 34;
            int visible = Mathf.FloorToInt((body.height - 132) / rowHeight);
            var list = new Rect(body.x, body.y + 50, body.width, visible * rowHeight);
            if (list.Contains(Event.current.mousePosition) && Event.current.type == EventType.ScrollWheel)
            {
                lobbyRestrictionStart += Mathf.RoundToInt(Event.current.delta.y);
                Event.current.Use();
            }

            int allowed = 0;
            foreach (string faction in lobbyFactions)
                if (!lobbyBans.Contains(faction)) allowed++;
            int maxStart = Mathf.Max(0, lobbyFactions.Count - visible);
            lobbyRestrictionStart = Mathf.Clamp(lobbyRestrictionStart, 0, maxStart);
            Ink.Box(list, LobbyWell);
            for (int i = lobbyRestrictionStart; i < lobbyRestrictionStart + visible && i < lobbyFactions.Count; i++)
            {
                var row = new Rect(list.x, list.y + (i - lobbyRestrictionStart) * rowHeight, list.width, rowHeight);
                Ink.Box(new Rect(row.x, row.yMax - 1, row.width, 1), LobbyEdge);
                string faction = lobbyFactions[i];
                Ink.Label(new Rect(row.x + 10, row.y, row.width - 136, row.height), faction, 15, Ink.White,
                    TextAnchor.MiddleLeft, true);
                bool banned = lobbyBans.Contains(faction);
                if (LobbyEnabledPress(new Rect(row.xMax - 104, row.y + 4, 96, 25),
                    banned ? "Restricted" : "Allowed", banned || allowed > 1, false, banned))
                {
                    if (banned) lobbyBans.Remove(faction);
                    else lobbyBans.Add(faction);
                }
            }

            float y = list.yMax + 7;
            Ink.Label(new Rect(body.x, y, body.width - 84, 26),
                allowed + " of " + lobbyFactions.Count + " factions available", 12, LobbyCopper);
            if (maxStart > 0 && LobbyPress(new Rect(body.xMax - 71, y, 31, 24), "▲", false, false, false, 11))
                lobbyRestrictionStart = Mathf.Max(0, lobbyRestrictionStart - visible);
            if (maxStart > 0 && LobbyPress(new Rect(body.xMax - 31, y, 31, 24), "▼", false, false, false, 11))
                lobbyRestrictionStart = Mathf.Min(maxStart, lobbyRestrictionStart + visible);

            if (LobbyPress(new Rect(body.x, body.yMax - 36, 124, 35), "Clear all")) lobbyBans.Clear();
            if (LobbyPress(new Rect(body.xMax - 160, body.yMax - 40, 160, 40), "APPLY", false, true))
            {
                LobbyApplyFactionRestrictions(lobbyBans);
                DismissLobbyEditor();
            }
        }
    }
}
