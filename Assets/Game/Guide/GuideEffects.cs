using UnityEngine;
using static Tide.Ink;

namespace Tide
{
    public partial class Game
    {
        enum WeaponPhase { All, Muzzle, Flight, Impact }
        static readonly string[] PhaseNames = { "Whole shot", "Muzzle", "Flight", "Impact" };
        WeaponPhase effectPhase;
        bool slowPreview;

        void BrowseWeapons(GuideEntry entry, int step)
        {
            var list = !guideDirty && guideResults.Contains(entry) ? guideResults : guideEntries;
            int index = list.IndexOf(entry);
            int mount = entry.MountIndex + step;
            if ((uint)mount >= (uint)entry.Mounts.Length)
            {
                do
                {
                    index = (index + step + list.Count) % list.Count;
                    entry = list[index];
                } while (entry.Mounts.Length == 0);
                mount = step > 0 ? 0 : entry.Mounts.Length - 1;
            }
            guideSelected = entry;
            revealGuideSelection = true;
            SelectGuideTab(GuideMode.Weapon, mount);
        }

        float PhaseStart(DemoCycle cycle) => effectPhase switch
        {
            WeaponPhase.Muzzle => cycle.Release - WeaponTiming.ChargeTime(guideSelected.Spec, guideSelected.Weapon.Gun),
            WeaponPhase.Flight => cycle.Release - .06f,
            WeaponPhase.Impact => cycle.Impact - .16f,
            _ => 0
        };

        void AdvancePreview(float step)
        {
            if (guideMode == GuideMode.Weapon && effectPhase != WeaponPhase.All)
            {
                var gun = guideSelected.Weapon.Gun;
                var cycle = new DemoCycle(guideSelected.Spec, gun);
                // Let the final round of a salvo finish before the loop repeats.
                float end = (cycle.Shots - 1) * cycle.Interval + (effectPhase switch
                {
                    WeaponPhase.Muzzle => cycle.Release + WeaponTiming.MuzzleTime(gun.Kind),
                    WeaponPhase.Flight => cycle.Release + cycle.Flight + WeaponTiming.TrailTime,
                    _ => cycle.Impact + (gun.Kind == ShotKind.Nuke ? DemoCycle.NukePreview : WeaponTiming.ImpactTime(gun.Kind, guideTarget?.Layer is Layer.Naval or Layer.Sub))
                });
                float local = Mathf.Repeat(demoTime, cycle.Duration);
                if (local + step >= end)
                    demoTime += cycle.Duration - Mathf.Max(local, end) + PhaseStart(cycle);
            }
            demoTime += step;
        }

        void PreviewPhase(DemoCycle cycle)
        {
            demoTime = !demoPaused ? PhaseStart(cycle) : effectPhase switch
            {
                WeaponPhase.Flight => cycle.Release + cycle.Flight * .54f,
                WeaponPhase.Impact => cycle.Impact + .064f,
                _ => cycle.Release + .034f
            };
        }

        void WeaponLoopControls(Rect r, GuideEntry entry)
        {
            Box(r, GuideCard);
            Border(r, Line);
            Label(new Rect(r.x + 14, r.y + 9, 56, 32), "LOOP", 13, Cyan, bold: true);
            float column = (r.width - 78) / PhaseNames.Length;
            for (int i = 0; i < PhaseNames.Length; i++)
            {
                var phase = (WeaponPhase)i;
                if (Button(new Rect(r.x + 68 + i * column, r.y + 9, column - 4, 32),
                    PhaseNames[i], effectPhase == phase, size: 13))
                {
                    effectPhase = phase;
                    PreviewPhase(new DemoCycle(entry.Spec, entry.Weapon.Gun));
                }
            }
        }

        void WeaponPlayback(Rect stage, GuideEntry entry)
        {
            float y = stage.yMax - 42;
            if (Button(new Rect(stage.x + 200, y, 78, 31), slowPreview ? "¼ speed" : "1× speed", slowPreview,
                "Switch between normal and quarter speed."))
                slowPreview = !slowPreview;

            var cycle = new DemoCycle(entry.Spec, entry.Weapon.Gun);
            var track = new Rect(stage.x + 296, y, stage.width - 417, 31);
            int id = GUIUtility.GetControlID(FocusType.Passive, track);
            var ev = Event.current;
            if (ev.type == EventType.MouseDown && ev.button == 0 && track.Contains(ev.mousePosition))
                GUIUtility.hotControl = id;
            if (GUIUtility.hotControl == id && ev.type is EventType.MouseDown or EventType.MouseDrag or EventType.MouseUp)
            {
                demoPaused = true;
                demoTime = Mathf.InverseLerp(track.x, track.xMax, ev.mousePosition.x) * (cycle.Duration - .001f);
                if (ev.type == EventType.MouseUp) GUIUtility.hotControl = 0;
                ev.Use();
            }
            float position = Mathf.Repeat(demoTime, cycle.Duration) / cycle.Duration;
            float mid = track.center.y;
            Box(new Rect(track.x, mid - 2, track.width, 4), Line);
            Box(new Rect(track.x, mid - 2, track.width * position, 4), Cyan);
            var mount = entry.Weapon;
            void Window(float from, float to, float yOffset, Color color)
            {
                if (from >= to) return;
                float unit = track.width / cycle.Duration;
                Box(new Rect(track.x + unit * from, mid + yOffset, unit * (to - from), 2), Fade(color, .76f));
            }
            if (effectPhase is WeaponPhase.All or WeaponPhase.Muzzle)
                Window(cycle.Release - WeaponTiming.ChargeTime(entry.Spec, mount.Gun), cycle.Release + WeaponTiming.MuzzleTime(mount.Gun.Kind), -10, Cyan);
            if (effectPhase is WeaponPhase.All or WeaponPhase.Flight)
                Window(cycle.Release, cycle.Release + cycle.Flight + WeaponTiming.TrailTime, -6, White);
            if (effectPhase is WeaponPhase.All or WeaponPhase.Impact)
                Window(cycle.Impact, cycle.Impact + (mount.Gun.Kind == ShotKind.Nuke
                    ? DemoCycle.NukePreview : WeaponTiming.ImpactTime(mount.Gun.Kind, guideTarget?.Layer is Layer.Naval or Layer.Sub)), 7, Gold);
            Box(new Rect(track.x + cycle.Release / cycle.Duration * track.width - 1, mid - 6, 2, 12), Gold);
            Box(new Rect(track.x + cycle.Impact / cycle.Duration * track.width - 1, mid - 6, 2, 12), Gold);
            Box(new Rect(track.x + track.width * position - 3, mid - 8, 6, 16), White);
            Label(new Rect(stage.xMax - 112, y, 98, 31), $"{position * cycle.Duration:0.00} s", 14, White, TextAnchor.MiddleRight);
            if (track.Contains(ev.mousePosition))
                Tip(track, "Drag to pause and scrub. The bars show muzzle (cyan), trail (white) and impact (gold) effects for the first shot. Preview timing is illustrative.");
        }
    }
}
