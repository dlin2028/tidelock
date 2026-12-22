using UnityEngine;
using static Tide.Ink;

namespace Tide
{
    public partial class Game
    {
        enum GuideMode { Movement, Weapon, CloseUp, Lift }
        GuideMode guideMode;
        bool spinning, demoPaused;
        float viewTilt, viewYaw, viewScale, demoTime;
        Spec inspected, guideTarget, guidePassenger;
        Texture inspection;

        void ResetModelView()
        {
            viewTilt = guideMode == GuideMode.CloseUp ? 26 : guideMode == GuideMode.Lift ? 14 : 19;
            viewYaw = guideMode == GuideMode.CloseUp ? 143 : guideMode == GuideMode.Lift ? -105 : -112;
            viewScale = 1;
            spinning = false;
        }

        void SelectGuideTab(GuideMode mode, int slot = 0)
        {
            guideMode = mode;
            guideTarget = null;
            guidePassenger = mode == GuideMode.Lift ? W.Find(guideSelected.Spec.Faction, Role.Tank) : null;
            if (mode == GuideMode.Weapon)
            {
                guideSelected.MountIndex = slot;
                var d = guideSelected.Spec;
                guideTarget = GuideOpponent(d, guideSelected.Weapon.Gun);
            }
            demoTime = 0;
            demoPaused = false;
            if (mode == GuideMode.Weapon && effectPhase != WeaponPhase.All)
                PreviewPhase(new DemoCycle(guideSelected.Spec, guideSelected.Weapon.Gun));
            ResetModelView();
        }

        Spec GuideOpponent(Spec unit, Gun gun)
        {
            // Point defenses face a launcher and intercept its incoming round.
            string id = gun.Kind switch
            {
                ShotKind.AntiMissile => "missile2",
                ShotKind.AntiNuke => "silo3",
                ShotKind.AntiTorpedo => "submarine1",
                _ when gun.Hits == Targets.Air => "fighter1",
                _ when gun.Hits == Targets.Sub => "submarine1",
                _ when (gun.Hits & Targets.Sea) != 0 &&
                    (unit.MadeAt == Branch.Naval || gun.Kind == ShotKind.Torpedo || (gun.Hits & Targets.Ground) == 0) => "frigate1",
                _ when (gun.Hits & Targets.Ground) == 0 && (gun.Hits & Targets.Air) != 0 => "fighter1",
                _ => "tank1"
            };
            return W.Specs[(unit.Faction == 0 ? "1." : "0.") + id];
        }

        void UpdateInspection(Color livery)
        {
            inspected = InspectedUnit;
            if (inspected == null) return;
            if (!demoPaused) AdvancePreview(Time.unscaledDeltaTime * (guideMode == GuideMode.Weapon && slowPreview ? .25f : 1));
            if (spinning) viewYaw += 24 * Time.unscaledDeltaTime;
            inspection = guideMode == GuideMode.CloseUp
                ? fleet.Inspect(inspected, livery, viewYaw, viewTilt, viewScale, demoTime)
                : fleet.Demonstrate(inspected, guideTarget == null ? default : guideSelected.Weapon, guideTarget, signals,
                    GuideColor(inspected.Faction), GuideColor(guideTarget?.Faction ?? -1), viewYaw, viewTilt, viewScale, demoTime,
                    guidePassenger);
        }

        static string GuideWeaponName(Gun gun) => gun.Kind switch
        {
            ShotKind.AntiMissile => "Anti-missile",
            ShotKind.AntiTorpedo => "Anti-torpedo",
            ShotKind.AntiNuke => "Anti-nuke",
            _ => HudName(gun.Kind.ToString())
        };

        float GuideTabs(Rect area, Spec unit)
        {
            bool airlift = unit.Layer == Layer.Air && unit.Capacity > 0;
            var mounts = guideSelected.Mounts;
            int count = mounts.Length + (airlift ? 3 : 2);
            int rows = Mathf.CeilToInt(count / Mathf.Floor((area.width - 16) / 111));
            int columns = Mathf.CeilToInt((float)count / rows);
            float width = Mathf.Min(184, (area.width - 16) / columns);
            for (int i = 0; i < count; i++)
            {
                int slot = i - (airlift ? 2 : 1);
                GuideMode mode = i == 0 ? GuideMode.Movement : i == count - 1 ? GuideMode.CloseUp
                    : airlift && i == 1 ? GuideMode.Lift : GuideMode.Weapon;
                bool active = guideMode == mode && (mode != GuideMode.Weapon || guideSelected.MountIndex == slot);
                string label = mode switch
                {
                    GuideMode.Movement => unit.Building ? "Idle" : "Movement",
                    GuideMode.CloseUp => "Close-up",
                    GuideMode.Lift => "Load & unload",
                    _ => $"{slot + 1}  ·  {mounts[slot].Name ?? GuideWeaponName(mounts[slot].Gun)}"
                };
                var tab = new Rect(area.x + 10 + i % columns * width, area.y + 10 + i / columns * 36, width - 4, 31);
                int font = ButtonTextWidth(label, 14) > tab.width - 12 ? 12 : 14;
                string title = ButtonTextWidth(label, font) > tab.width - 8 ? HudFit(label, tab.width - 12, font) : label;
                if (Button(tab, title, active, label, font) && !active)
                    SelectGuideTab(mode, slot);
            }
            return area.y + 15 + rows * 36;
        }

        void GuideModel(Rect area, GuideEntry entry)
        {
            Spec d = entry.Spec;
            Box(area, GuideCard);
            Border(area, Line);
            float top = GuideTabs(area, d);
            var stage = new Rect(area.x + 1, top, area.width - 2, area.yMax - top - 53);
            Box(stage, Navy);
            var ev = Event.current;
            if (stage.Contains(ev.mousePosition) && GUIUtility.hotControl == 0)
            {
                if (ev.type == EventType.MouseDrag && ev.button == 0)
                {
                    spinning = false;
                    viewYaw -= ev.delta.x * .47f;
                    viewTilt = Mathf.Clamp(viewTilt + ev.delta.y * .31f, guideMode == GuideMode.CloseUp ? -18 : 5, 87);
                    ev.Use();
                }
                else if (ev.type == EventType.ScrollWheel)
                {
                    viewScale = Mathf.Clamp(viewScale * Mathf.Exp(-ev.delta.y * .07f), .7f, 2.3f);
                    ev.Use();
                }
            }
            if (ev.type == EventType.Repaint && inspected == d && inspection)
                GUI.DrawTexture(stage, inspection, ScaleMode.ScaleToFit);
            if (guideTarget != null)
            {
                Label(new Rect(stage.x + 14, stage.y + 8, stage.width - 270, 22), d.Name, 14, GuideColor(d.Faction), bold: true);
                Label(new Rect(stage.xMax - 260, stage.y + 8, 246, 22), "Opponent  ·  " + guideTarget.Name,
                    14, GuideColor(guideTarget.Faction), TextAnchor.MiddleRight, true);
                WeaponPlayback(stage, entry);
            }
            if (Button(new Rect(stage.x + 12, stage.yMax - 42, 89, 31), demoPaused ? "Play" : "Pause", demoPaused))
                demoPaused = !demoPaused;
            if (Button(new Rect(stage.x + 106, stage.yMax - 42, 89, 31), "Restart"))
            {
                demoPaused = false;
                demoTime = guideTarget == null ? 0 : PhaseStart(new DemoCycle(entry.Spec, entry.Weapon.Gun));
            }
            Label(new Rect(area.x + 14, stage.yMax + 11, area.width - 348, 32), "Drag to rotate  ·  Scroll to zoom", 14, Muted);
            if (Button(new Rect(area.xMax - 338, stage.yMax + 11, 122, 32),
                spinning ? "Stop rotation" : "Auto-rotate", spinning)) spinning = !spinning;
            if (Button(new Rect(area.xMax - 208, stage.yMax + 11, 43, 32), "−"))
                viewScale = Mathf.Max(.70f, viewScale / 1.2f);
            if (Button(new Rect(area.xMax - 157, stage.yMax + 11, 43, 32), "+"))
                viewScale = Mathf.Min(2.3f, viewScale * 1.2f);
            if (Button(new Rect(area.xMax - 106, stage.yMax + 11, 94, 32), "Reset view"))
                ResetModelView();
        }
    }
}
