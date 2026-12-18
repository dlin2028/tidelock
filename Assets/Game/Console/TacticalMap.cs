using System;
using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        const int MapPixels = (int)DeckHeight - 16;
        Texture2D tacticalMap;
        Color32[] mapTerrain;
        readonly Color32[] mapPixels = new Color32[MapPixels * MapPixels];
        int mapTick, mapViewer;
        bool draggingMap;

        void ReleaseTacticalMap()
        {
            if (tacticalMap != null) Destroy(tacticalMap);
            tacticalMap = null;
            mapTerrain = null;
            draggingMap = false;
        }

        // Align the fixed map with the starting camera, which looks down the negative Z axis.
        Vector2 MapPoint(Vector2 world) => new Vector2(W.Size - world.x, world.y) * (MapPixels / W.Size);

        void MapDot(Color32[] pixels, Vector2 world, Color32 color, int size)
        {
            Vector2 point = MapPoint(world);
            int x = Mathf.Clamp((int)point.x - size / 2, 0, MapPixels - size);
            int y = Mathf.Clamp(MapPixels - 1 - (int)point.y - size / 2, 0, MapPixels - size);
            for (int j = 0; j < size; j++)
            for (int i = 0; i < size; i++)
                pixels[(y + j) * MapPixels + x + i] = color;
        }

        void RefreshTacticalMap()
        {
            if (tacticalMap == null)
            {
                tacticalMap = new Texture2D(MapPixels, MapPixels, TextureFormat.RGBA32, false)
                {
                    name = "Tactical map", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point
                };
                mapTerrain = LobbyChart.SampleRelief(W.Map, MapPixels, out _);
                Array.Reverse(mapTerrain);
                for (int i = 0; i < mapTerrain.Length; i++)
                    mapTerrain[i] = Color.Lerp(mapTerrain[i], hudDeep, .38f);
                foreach (var deposit in W.Map.Deposits)
                    MapDot(mapTerrain, deposit.Pos, deposit.Kind == DepositKind.Mass ? hudGold : Ink.Cyan, 1);
            }
            else if (mapTick == W.Tick && mapViewer == Viewer) return;

            // One texture upload per simulation tick, even for thousands of units.
            mapTick = W.Tick;
            mapViewer = Viewer;
            mapTerrain.CopyTo(mapPixels, 0);
            foreach (var contact in W.Contacts(Viewer))
                MapDot(mapPixels, contact.Pos, contact.Def == null ? hudGold : hudMute, 2);
            foreach (Unit unit in W.Units)
            {
                if (unit.Owner < 0 || unit.Def.Debris) continue;
                Visibility seen = W.Seen(Viewer, unit);
                if (seen <= Visibility.Memory) continue;
                if (seen == Visibility.Unknown) MapDot(mapPixels, unit.Pos, hudGold, 2);
                else MapDot(mapPixels, unit.Pos, Team(unit.Owner), unit.Role == Role.Commander ? 4 : unit.Def.Building ? 3 : 2);
            }
            tacticalMap.SetPixels32(mapPixels);
            tacticalMap.Apply(false);
        }

        void MapFootprint(ChartCamera chart)
        {
            if (chart == null) return;
            Camera camera = chart.Camera;
            float top = camera.targetDisplay == 0 ? 1 - FieldTop / Height : 1;
            float bottom = camera.targetDisplay == 0 ? 1 - FieldBottom / Height : 0;
            float level = Mathf.Max(0, W.Map.Height(chart.Center));
            Vector2 Corner(float x, float y)
            {
                Ray ray = camera.ViewportPointToRay(new Vector3(x, y, 0));
                Vector3 p = ray.GetPoint((level - ray.origin.y) / ray.direction.y);
                return MapPoint(new Vector2(p.x, p.z));
            }
            Vector2 a = Corner(0, top), b = Corner(1, top), c = Corner(1, bottom), d = Corner(0, bottom);
            Color ink = chart == chartPilot ? hudText : hudGold;
            Ink.LineTo(a, b, ink, 2);
            Ink.LineTo(b, c, ink);
            Ink.LineTo(c, d, ink);
            Ink.LineTo(d, a, ink);
        }

        void HudMapPanel(Rect r)
        {
            HudPopup(r, "TACTICAL MAP");
            HudTacticalMap(new Rect(r.x + 13, r.y + 43, MapPixels, MapPixels));
            Ink.Label(new Rect(r.x, r.yMax - 31, r.width, 28), "Drag to pan  ·  Right-click to send", 11,
                hudMute, TextAnchor.MiddleCenter);
        }

        void MapInput(Vector2 point, int button)
        {
            Vector2 target = new Vector2(MapPixels - point.x, point.y) * (W.Size / MapPixels);
            if (Hot && button == 0 && FieldHasAuthority && Tool is ActionKind.Move or ActionKind.Advance or ActionKind.Patrol or ActionKind.Ground or ActionKind.Formation)
            {
                draggingMap = false;
                SendFieldOrder(Tool.Value,target);
                if (!ChartShift) CancelTool();
            }
            else if (button == 0) Focus(target);
            else if (button == 1 && FieldHasAuthority)
            {
                if (Tool.HasValue) CancelTool();
                else if (Selected.Count > 0) SendFieldOrder(ActionKind.Move, target);
            }
        }

        void HudTacticalMap(Rect r)
        {
            var ev = Event.current;
            bool over = r.Contains(Pointer);
            if (hudDrawer != HudDrawer.Map) Ink.Tip(r, "Click or drag to move the camera. The thick edge shows its direction.");
            if (ev.rawType == EventType.MouseUp) draggingMap = false;
            if (ev.type == EventType.MouseDown && over && ev.button == 0) draggingMap = true;
            if (ev.type == EventType.MouseDown && over || ev.type == EventType.MouseDrag && draggingMap)
            {
                MapInput(Pointer - r.position, ev.button);
                ev.Use();
            }
            if (ev.type != EventType.Repaint) return;
            RefreshTacticalMap();
            GUI.DrawTexture(r, tacticalMap);
            using (new Ink.StrokeClip(r))
            {
                MapFootprint(chartPrimary);
                MapFootprint(chartSecondary);
            }
            Ink.Border(r, over ? hudTeal : hudRule);
        }
    }
}
