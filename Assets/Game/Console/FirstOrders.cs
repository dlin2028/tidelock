using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        int lessonStep;
        bool InLesson => W.Coaching && !Replay && !Connected && Local == 0;
        Rect LessonRect => new Rect(Width - 366, 80, 346, 183);

        void LearnOrder(Command c)
        {
            if (c.Player != Local || c.Ids.Length == 0) return;
            var u = W.Get(c.Ids[0]);
            if (u == null) return;
            if (lessonStep == 0 && c.Kind == ActionKind.Build && W.Specs.TryGetValue(c.Text, out var build) &&
                build.Role == Role.Extractor && W.Units.Exists(v => v.Owner == Local &&
                    (v.Role == Role.Extractor && (v.Pos - c.Pos).sqrMagnitude < 1 ||
                    v.Orders.Exists(o => o.Kind == ActionKind.Build && o.Text == c.Text)))) lessonStep = 1;
            if (lessonStep == 2 && c.Kind == ActionKind.Train && W.Specs.TryGetValue(c.Text, out var train) &&
                train.Role == Role.Tank && u.Queue.Contains(c.Text)) lessonStep = 3;
            if (lessonStep == 3 && (c.Kind == ActionKind.Move || c.Kind == ActionKind.Formation || c.Kind == ActionKind.Advance)
                && System.Array.Exists(c.Ids, id => W.Get(id)?.Role == Role.Tank)) lessonStep = 4;
        }

        void StartBattle()
        {
            CancelTool();
            ChangeSpeed(1);
            Send(new Command { Kind = ActionKind.EndLesson });
            if (!inCheck) PlayerPrefs.SetInt("introComplete", 1);
            Toast("Keep your commander alive. Defeat the enemy commander.");
        }

        Deposit LessonDeposit(Unit commander)
        {
            if (commander == null) return null;
            var extractor = W.Find(commander.Def.Faction, Role.Extractor);
            if (extractor == null) return null;
            float best = float.PositiveInfinity;
            Deposit choice = null;
            foreach (var spot in W.Map.Deposits)
            {
                if (spot.Kind != DepositKind.Mass) continue;
                float distance = (spot.Pos - commander.Pos).sqrMagnitude;
                if (distance >= best || !W.CanPlace(extractor, spot.Pos)) continue;
                best = distance;
                choice = spot;
            }
            return choice;
        }

        void LessonMarker(Vector2 pos, float y, string label, float direction, Color color, bool pulse)
        {
            if (Event.current.type != EventType.Repaint || Views.Count != 1 || Views[0].orthographicSize > 85) return;
            Vector2 point = ScreenPoint(Views[0], pos, y);
            Vector2 end = point + new Vector2(direction * (label == "Land factory" ? 94 : 46), direction < 0 ? 34 : -35);
            float width = label.Length * 8.3f + 21;
            var box = new Rect(end.x - (direction < 0 ? width : 0), end.y - 14, width, 28);
            if (box.y < 64 || box.yMax > HudBottom - 6 || box.x < 5 || box.xMax > Width - 5 || LessonRect.Overlaps(box)) return;
            Ink.LineTo(point, end, color, 1.5f);
            Ink.Box(new Rect(point.x - 3, point.y - 3, 6, 6), color);
            if (pulse) Ink.Ring(point, 17 + 3 * Mathf.Sin(Time.unscaledTime * 4), color, 2.5f);
            Ink.Box(box, Ink.Fade(Ink.Navy, .94f));
            Ink.Label(box, label, 14, color, TextAnchor.MiddleCenter, true);
        }

        void Lesson(Unit lead)
        {
            var commander = W.Get(W.Players[Local].Commander);
            var factory = W.Units.Find(u => u.Owner == Local && u.Def.Factory == Branch.Land && u.Ready);
            var tank = W.Units.Find(u => u.Owner == Local && u.Role == Role.Tank && u.Ready);
            if (lessonStep == 1 && lead?.Def.Factory == Branch.Land) lessonStep = 2;
            int faction = factory?.Def.Faction ?? W.Players[Local].Seat.Faction;
            string firstClass = W.Specs.TryGetValue(faction + ".tank1", out var first) ? RoleTitle(first) : "first unit";
            bool selectedTank = hudSelected.Exists(u => u.Role == Role.Tank);
            bool placing = Blueprint?.Role == Role.Extractor;
            var r = LessonRect;
            string title, body, action;
            if (lessonStep == 0)
            {
                title = "Collect more mass";
                int slot = hudSpecs.FindIndex(d => d?.Role == Role.Extractor) - hudPage * DeckSize;
                body = placing ? "Click the marked green deposit to start construction. Mass pays for your units and buildings." :
                    lead?.Def.Builder == true && hudTab == HudTab.Equipment && slot >= 0 && slot < DeckSize ?
                    "Click Mass extractor or press " + (Hot ? HotLabel("Extraction") : SlotLabel(slot)) + ". Then click a green deposit to build there." :
                    lead?.Def.Builder == true ? "In Build, choose T1 and Eco. Click Mass extractor, then click a green deposit." :
                    "Select your commander and open Build. A mass extractor supplies material for new units.";
                action = "Find commander";
                var spot = LessonDeposit(commander);
                if (spot != null) LessonMarker(spot.Pos, W.Map.Height(spot.Pos), "Mass deposit", 1, Ink.MassDeposit, true);
            }
            else if (lessonStep <= 2)
            {
                int slot = hudSpecs.IndexOf(first) - hudPage * DeckSize;
                title = lessonStep == 1 ? "Choose your factory" : "Build your first unit";
                body = lead?.Def.Factory != Branch.Land ?
                    (DirectKeys ? "Press " + QuickKey(QuickPick.Factory) + " to cycle factories or click the marked land factory." :
                        "Click the marked land factory to see which units it can produce.") :
                    hudTab == HudTab.Equipment && slot >= 0 && slot < DeckSize ?
                    "Click " + firstClass + " or press " + (Hot ? FamilyLabel(first,true) : SlotLabel(slot)) + " to train one. Hold Shift to queue five." :
                    "Press " + DeckTabKey(HudTab.Equipment) + " to show all units in Build, then click " + firstClass + ".";
                action = "Find factory";
            }
            else if (lessonStep == 3)
            {
                title = "Move your units";
                body = selectedTank ? "Right-click open ground to move. Hold Shift and right-click again to add a second stop." :
                    DirectKeys ? "Press " + QuickKey(QuickPick.Army) + " to select your army or drag a box around the units. Right-click to move." :
                    "Drag a box around the units or use Select group. Right-click open ground to move them.";
                action = "Select group";
            }
            else
            {
                title = "Ready for battle";
                body = "Protect your commander and defeat the enemy commander. Scroll out to see the whole map.";
                action = "Unit guide";
            }
            if (factory != null && lessonStep <= 1)
                LessonMarker(factory.Pos, factory.Y + 1, "Land factory", 1, hudTeal, lessonStep == 1);
            if (tank != null && (lessonStep == 0 || lessonStep == 3))
                LessonMarker(tank.Pos, tank.Y + .7f, RoleTitle(tank.Def), -1, hudTeal, lessonStep == 3);
            Ink.Box(r, Ink.Fade(Ink.Panel, .97f));
            Ink.Border(r, hudRule);
            Ink.Box(new Rect(r.x, r.y, 3, r.height), hudGold);
            float x = r.x + 17, y = r.y;
            Ink.Label(new Rect(x, y + 10, 315, 22), "FIRST ORDERS    " + Mathf.Min(4, lessonStep + 1) + " / 4", 13, hudGold, TextAnchor.MiddleLeft, true);
            Ink.Label(new Rect(x + 146, y + 10, 165, 22), "Enemy waiting", 14, hudMute, TextAnchor.MiddleRight);
            Ink.Label(new Rect(x, y + 34, 316, 31), title, 22, hudText, TextAnchor.MiddleLeft, true);
            Ink.Wrap(new Rect(x, y + 70, 311, 62), body, 16, hudText);
            if (Ink.Button(new Rect(x, y + 136, 154, 33), action, false, "", 15))
            {
                if (lessonStep == 4) OpenGuide(lead?.Def);
                else
                {
                    if (lessonStep == 0) HudSelectCommander();
                    else if (lessonStep == 3) SelectGroup(Role.Tank);
                    else if (factory != null)
                    {
                        Selected.Clear();
                        Selected.Add(factory.Id);
                        CancelTool();
                        Sounds?.Play("select", factory.Def);
                    }
                    if (Lead != null) Focus(Lead.Pos);
                    OpenDeckTab(HudTab.Basics);
                }
            }
            if (Ink.Button(new Rect(x + 162, y + 136, 149, 33), "Start battle", lessonStep == 4, "End the lesson and let the opposing commander play.", 15))
                StartBattle();
        }
    }
}
