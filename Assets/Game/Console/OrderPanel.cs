using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        HudOrder? hoveredOrder;

        bool AltOrders(Unit lead) => DirectKeys && ChartAlt && !ChartControl &&
            !Input.GetKey(KeyCode.Space) && GridVisible(lead);

        bool OrdersFocused(Unit lead) => hudTab == HudTab.Orders || hudTab == HudTab.Basics &&
            lead.Ready && !HasCatalog(lead);

        static Color OrderColor(ActionKind kind) => kind switch
        {
            ActionKind.Attack or ActionKind.Advance or ActionKind.Coordinate or ActionKind.Ground or ActionKind.Missile => hudDanger,
            ActionKind.Stop or ActionKind.Ping or ActionKind.Capture => hudGold,
            ActionKind.Guard or ActionKind.Formation or ActionKind.Load or ActionKind.Unload or ActionKind.Ferry
                => new Color(.49f, .76f, 1f),
            ActionKind.Repair or ActionKind.Assist or ActionKind.Reclaim or ActionKind.AreaReclaim
                => new Color(.55f, .91f, .58f),
            _ => hudTeal
        };

        void OrderPicture(Rect r, HudOrder order, Color color)
        {
            Texture mask = order.Kind == ActionKind.Missile ? null : signals?.OrderIcon(order.Kind);
            if (!mask)
            {
                HudMark(r, order.Icon, color);
                return;
            }
            Color saved = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r, mask, ScaleMode.ScaleToFit);
            GUI.color = saved;
        }

        void ActivateOrder(ActionKind kind)
        {
            if (kind == ActionKind.Stop) { CancelTool(); HudSend(ActionKind.Stop); }
            else if (Tool == kind) CancelTool();
            else Arm(kind);
        }

        void OrderTile(Rect r, HudOrder order, bool ready, bool alt)
        {
            bool active = Tool == order.Kind;
            if (HudPress(r, active, ready, null)) ActivateOrder(order.Kind);
            if (Event.current.type != EventType.Repaint) return;
            bool hover = Previewing(r);
            if (hover) hoveredOrder = order;
            Color color = ready ? OrderColor(order.Kind) : Ink.Fade(hudMute, .35f);
            if (hover || active) Ink.Border(r, color, 2);
            string key = showKeyLabels && ready ? ActionKey(order.Kind) : "";
            float size = Mathf.Min(32, r.width - 5);
            float y = r.center.y - size / 2 - (key.Length > 0 ? 6 : 0);
            OrderPicture(new Rect(r.center.x - size / 2, y, size, size), order, color);
            float badge = Mathf.Min(r.width - 2, key.Length > 1 ? 39 : 17);
            KeyBadge(new Rect(r.xMax - badge - 1, r.yMax - 17, badge, 16), key, active || alt);
        }

        void OrderPreview(HudOrder order, OrderOptions options)
        {
            bool ready = options.Allows(order.Kind);
            Rect r = PreviewBounds(118);
            Color accent = ready ? OrderColor(order.Kind) : hudMute;
            Ink.Box(r, Ink.Navy);
            Ink.Border(r, hudRule);
            Ink.Box(new Rect(r.x, r.y, 3, r.height), accent);
            OrderPicture(new Rect(r.x + 14, r.y + 10, 36, 36), order, accent);
            UnitTitle(new Rect(r.x + 60, r.y + 9, r.width - 145, 38), order.Label, 19);
            if (ready) KeyBadge(new Rect(r.xMax - 76, r.y + 18, 60, 20), ActionKey(order.Kind));
            Ink.FitParagraph(new Rect(r.x + 16, r.y + 53, r.width - 32, 55),
                options.Hint(order), 15, ready ? hudText : hudMute);
        }

        static HudOrder? FindOrder(ActionKind? kind)
        {
            if (kind == ActionKind.Missile) return launchMissile;
            foreach (HudOrder order in primaryOrders)
                if (order.Kind == kind) return order;
            foreach (HudOrder order in supportOrders)
                if (order.Kind == kind) return order;
            return null;
        }

        void HudOrderSummary(Rect r, Unit lead, OrderOptions options)
        {
            bool rally = lead.Def.Factory != Branch.None && lead.Def.Building;
            var route = rally ? lead.Rally : lead.Orders;
            var info = new Rect(r.x, r.y, r.width, r.height - 70);
            HudPanel(info);
            if (Event.current.type == EventType.Repaint)
            {
                HudOrder? armed = FindOrder(Tool == ActionKind.Rally ? fieldRally : Tool);
                HudOrder? shown = hoveredOrder ?? armed ?? (route.Count > 0 ? FindOrder(route[0].Kind) : null);
                bool ready = !shown.HasValue || options.Allows(shown.Value.Kind);
                Color accent = shown.HasValue && ready ? OrderColor(shown.Value.Kind) : hudTeal;
                string title = shown?.Label ?? "Ready for orders";
                string hint = shown.HasValue ? options.Hint(shown.Value) :
                    rally ? "Right-click a rally point for new units. Shift-click to extend the route." :
                    lead.Def.Building ? "Hover over an action on the left for details." :
                    "Right-click to move, attack an enemy or help an ally. Shift-click to queue orders.";
                string state = hoveredOrder.HasValue ? ready ? "ORDER" : "UNAVAILABLE" : armed.HasValue ? "SELECTED ORDER" :
                    route.Count == 0 ? "STANDING BY" : rally ? "RALLY ROUTE" : "CURRENT ORDER";
                if (!shown.HasValue && route.Count > 0)
                {
                    title = HudName(route[0].Kind.ToString());
                    hint = "Open Queue to inspect or edit planned orders.";
                }
                var picture = new Rect(r.x + 14, r.y + 11, 60, 60);
                if (shown.HasValue) OrderPicture(picture, shown.Value, ready ? accent : hudMute);
                else StrategicIcon(picture, lead.Def, accent);
                float x = r.x + 90;
                float width = r.width - 104;
                string key = showKeyLabels && ready && shown.HasValue ? ActionKey(shown.Value.Kind) : "";
                Ink.Label(new Rect(x, r.y + 4, width, 15), state, 11, ready ? accent : hudMute, TextAnchor.MiddleLeft, true);
                UnitTitle(new Rect(x, r.y + 17, width - 75, 26), title, 20);
                if (key != "") KeyBadge(new Rect(info.xMax - 82, r.y + 11, 62, 23), key);
                Ink.FitParagraph(new Rect(x, r.y + 43, width, 35), hint, 15, hudText);
            }
            UnitActions(r, lead, options.Factory);
        }
    }
}
