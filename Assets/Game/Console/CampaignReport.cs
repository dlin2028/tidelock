using UnityEngine;
using static Tide.Ink;

namespace Tide
{
    public partial class Game
    {
        const string CampaignCleared = "NinthFerry.cleared";
        Rect CampaignStatusRect => new Rect(16, 73, Mathf.Min(712, Width - 556), 97);

        void SaveCampaignOutcome()
        {
            if (W.Winner != W.Players[0].Seat.Team) return;
            int mission = W.Config.Mission;
            PlayerPrefs.SetInt(CampaignCleared, PlayerPrefs.GetInt(CampaignCleared) | (1 << mission));
            int outcome = (int)Campaign.Outcome(mission);
            int before = PlayerPrefs.GetInt("NinthFerry.choices");
            PlayerPrefs.SetInt("NinthFerry.choices", W.Operation.Bonus ? before | outcome : before & ~outcome);
            PlayerPrefs.SetInt("NinthFerry.next", Mathf.Min(mission + 1, Campaign.Names.Length - 1));
            PlayerPrefs.Save();
        }

        void DrawCampaignChapters(Rect r)
        {
            int cleared = PlayerPrefs.GetInt(CampaignCleared);
            Label(new Rect(r.x, r.y, r.width, 27), Campaign.Title, 21, White, TextAnchor.MiddleLeft, true);
            float top = r.y + 34;
            for (int i = 0; i < Campaign.Names.Length; i++)
            {
                var row = new Rect(r.x, top, r.width, 29);
                if (LobbyPress(row, $"{i+1:00}    {Campaign.Names[i]}", Options.Mission == i, false, true, 14))
                    LobbyApplyMission(i);
                if ((cleared & (1 << i)) != 0)
                    Label(new Rect(row.xMax - 56, row.y, 47, row.height), "CLEAR", 10, Gold, TextAnchor.MiddleRight, true);
                top += 33;
            }

            int mission = Options.Mission;
            Label(new Rect(r.x, top + 5, r.width, 21), $"CHAPTER {mission+1}    /    BRIEFING", 12, Cyan, TextAnchor.MiddleLeft, true);
            Wrap(new Rect(r.x, top + 31, r.width, 113), Campaign.Briefs[mission], 15, White);
            Wrap(new Rect(r.x, top + 148, r.width, 76), Campaign.Orders[mission], 14, Gold, true);
            string support = mission switch
            {
                1 when (Options.History & CampaignHistory.Manifest) != 0 => "Recording recovered   •   Rook sends an escort.",
                3 when (Options.History & CampaignHistory.Pilots) != 0 => "Pilots rescued   •   Rook can scramble cover.",
                4 when (Options.History & CampaignHistory.Signals) != 0 => "Frequencies copied   •   Two extra warships.",
                6 when (Options.History & CampaignHistory.Witnesses) != 0 => "Witnesses rescued   •   Extra air support.",
                _ => "Choose any chapter. Victories save your decisions."
            };
            Wrap(new Rect(r.x, top + 225, r.width, 38), support, 13, Cyan);
            Wrap(new Rect(r.x, top + 266, r.width, 38), "For co-op, add up to three allies under Seats.", 13, Muted);
        }

        void DrawCampaignStatus()
        {
            var op = W.Operation;
            Rect r = CampaignStatusRect;
            Box(r, Fade(Navy, .90f));
            Box(new Rect(r.x, r.y, 3, r.height), Gold);
            Label(new Rect(r.x + 13, r.y + 6, 325, 24), $"{W.Config.Mission+1:00}    {Campaign.Names[W.Config.Mission]}",
                15, White, TextAnchor.MiddleLeft, true);
            if (Button(new Rect(r.xMax - 99, r.y + 5, 93, 25), "Radio log", false, "Open mission traffic and battle report", 13))
                ServicePanel(5);
            float x = r.xMax - 203;
            void MarkerButton(CampaignMarker marker, bool primary)
            {
                if (marker.Name == null) return;
                if (Button(new Rect(x, r.y + 5, 98, 25), marker.Name, false, "Center the camera on " + marker.Name, 13))
                    Focus(marker.Position);
                Box(new Rect(x, r.y + 29, 98, 2), primary ? Gold : Cyan);
                x -= 104;
            }
            MarkerButton(op.Secondary, false);
            MarkerButton(op.Primary, true);
            string clock = W.ObjectiveSeconds > 0 ? "     " + Clock(W.ObjectiveSeconds) : "";
            string order = W.Winner == -1 ? W.ObjectiveText + clock :
                W.Winner == W.Players[0].Seat.Team ? "Mission complete" : "Mission failed";
            Label(new Rect(r.x + 13, r.y + 31, r.width - 22, 24), order, 14, Gold, TextAnchor.MiddleLeft, true);
            if (op.Radio.Count > 0)
                Wrap(new Rect(r.x + 13, r.y + 56, r.width - 22, 38), op.Radio[op.Radio.Count - 1], 14, Cyan);
        }

        void DrawCampaignReport(Rect r)
        {
            int mission = W.Config.Mission;
            bool won = W.Winner == W.Players[0].Seat.Team;
            bool complete = W.Winner != -1;
            bool next = won && mission + 1 < Campaign.Names.Length;
            float y = r.y + 414;
            Box(new Rect(r.x, y, r.width, 1), Line);
            string result = !complete ? "Radio log" : !won ? "Mission failed" : next ? "Mission complete" : "Finale complete";
            Label(new Rect(r.x, y + 8, 770, 32), $"{Campaign.Title}   /   {mission+1:00}   {Campaign.Names[mission]}   /   {result}",
                19, complete && !won ? Red : Gold, TextAnchor.MiddleLeft, true);
            var log = W.Operation.Radio;
            for (int i = 0; i < log.Count; i++)
                Label(new Rect(r.x, y + 49 + 28 * i, r.width, 27), log[i], 15,
                    i == log.Count - 1 ? White : Muted, TextAnchor.MiddleLeft, i == log.Count - 1);
            if (!complete || Replay || Observing) return;
            string action = next ? "Next chapter" : won ? "Chapter select" : "Retry chapter";
            string hint = Connected ? "Leave this session and open the chapter in Match Setup" : "Open this chapter in Match Setup";
            if (Button(new Rect(r.xMax - 200, y + 8, 200, 35), action, true, hint, 15))
            {
                Home();
                if (Options.Mode != Rule.Campaign) LobbyChooseMode(Rule.Campaign);
                LobbyApplyMission(next ? mission + 1 : mission);
            }
        }
    }
}
