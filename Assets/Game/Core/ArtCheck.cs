using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        IEnumerator ArtReview(string directory)
        {
            Directory.CreateDirectory(directory);
            yield return null;
            Begin(new Setup { Mode = Rule.Sandbox, Fog = false, Km = 5 });
            Paused = true;
            Selected.Clear();
            Labels = Health = false;
            var home = W.Get(W.Players[0].Commander);
            yield return new WaitForSecondsRealtime(1.4f);
            if (!CheckRendering()) yield break;
            var chart = chartPrimary;
            void Frame(Vector2 center, float zoom, float pitch, float yaw)
            {
                chart.Center = chart.Destination = center;
                chart.Zoom = chart.DesiredZoom = zoom;
                chart.Pitch = chart.DesiredPitch = pitch;
                chart.Yaw = chart.DesiredYaw = yaw;
                ApplyChart(chart);
            }
            var plates = new RenderTexture(1600, 1100, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var still = new Texture2D(plates.width, plates.height, TextureFormat.RGBA32, false);
            foreach (string id in new[] { "0.bastion4", "0.tank1", "0.battleship3", "1.walker4",
                "1.battleship3", "2.ark4", "2.carrier3", "3.behemoth4", "3.walker4" })
            {
                RenderTexture previous = RenderTexture.active;
                fleet.ArtPose(W.Specs[id], plates, Team(0), .04f);
                RenderTexture.active = plates;
                still.ReadPixels(new Rect(0, 0, plates.width, plates.height), 0, 0);
                still.Apply();
                RenderTexture.active = previous;
                File.WriteAllBytes(Path.Combine(directory, "finish-" + id + ".png"), still.EncodeToPNG());
            }
            Destroy(still);
            plates.Release();
            Destroy(plates);
            if (!fleet.CheckFinishes(directory, Team(0)))
            {
                Application.Quit(2);
                yield break;
            }
            yield return Capture(directory, "estuary");
            Frame(home.Pos + new Vector2(1.8f, -2.6f), 11, 38, 145);
            yield return Capture(directory, "command");
            Frame(home.Pos, 9, 32, 145);
            yield return Capture(directory, "commander");
            Frame(home.Pos, 38, 40, 145);
            yield return Capture(directory, "shore");
            Vector2 patch = new Vector2(156, 87);
            int place = 0;
            foreach (var id in new[] { "0.tank1", "0.heavy2", "0.heavy3", "0.bastion4" })
            {
                var unit = W.Add(W.Specs[id], 0, patch + new Vector2(new[] { 18, 12, 4, -10 }[place++], 0));
                unit.Facing = unit.PrevFacing = -25;
                foreach (var mount in unit.Mounts) mount.Yaw = -25;
            }
            Frame(patch, 16, 35, 169);
            yield return Capture(directory, "line");
            Frame(patch, 16, 60, 169);
            yield return Capture(directory, "line-gameplay");
            Frame(patch + Vector2.left * 10, 11, 26, 84);
            yield return Capture(directory, "line-side");
            Frame(patch, 16, 35, 169);
            OpenGuide();
            for (int i = 0; i < 24; i++) yield return null;
            yield return Capture(directory, "directory");
            foreach (var (unit, slot, seconds) in new[] {
                ("0.tank1", 0, .78f), ("0.arty1", 0, 1.23f), ("1.tank1", 0, 1.05f),
                ("2.tank1", 0, .91f), ("3.bomber1", 0, 1.73f), ("0.turret1", 0, .96f),
                ("1.navalbomber2", 0, 1.77f), ("2.torpedobomber2", 0, 1.40f),
                ("3.torpedobomber2", 0, 1.73f), ("0.torpedobomber2", 0, 1.96f),
                ("0.destroyer2", 1, 1.63f), ("0.scout1", 0, 1.1f), ("0.commander", 0, 1.01f),
                ("0.bastion4", 0, 1.83f), ("2.carrier3", 0, 1.02f), ("1.walker4", 0, 1.05f),
                ("0.silo3", 0, 1.99f), ("0.interceptor2", 0, 1.02f), ("0.aa1", 0, 1.01f),
                ("0.cruiser2", 2, 1.13f), ("0.battleship3", 0, .82f)
            })
            {
                GuideFocus(W.Specs[unit]);
                if (guideSelected.Spec.Guns.Length > 0) SelectGuideTab(GuideMode.Weapon, slot);
                demoTime = seconds;
                demoPaused = true;
                yield return Capture(directory, "demo-" + unit);
            }
            GuideFocus(W.Specs["0.bomber3"]);
            SelectGuideTab(GuideMode.Weapon);
            demoPaused = true;
            var pass = new DemoCycle(guideSelected.Spec, guideSelected.Spec.Guns[0]);
            foreach (var (phase, seconds) in new[] {
                ("approach", pass.Release - .07f), ("drop", pass.Release + pass.Flight * .81f),
                ("impact", pass.Impact + .16f), ("exit", pass.Impact + 1.02f)
            })
            {
                demoTime = seconds;
                yield return Capture(directory, "bomber-" + phase);
            }
            int weapons = 0, passes = 0, drops = 0;
            int shots = W.Shots.Count, flashes = W.Flashes.Count;
            foreach (var entry in guideEntries)
            {
                Spec spec = entry.Spec;
                if (spec.Guns.Length == 0) continue;
                InspectEntry(entry);
                for (int i = 0; i < spec.Guns.Length; i++)
                {
                    SelectGuideTab(GuideMode.Weapon, i);
                    demoPaused = true;
                    var timing = new DemoCycle(spec, spec.Guns[i]);
                    demoTime = timing.Release + timing.Flight * .5f;
                    UpdateInspection(Team(0));
                    if (!timing.Ray && signals.GuideRounds.Count == 0)
                        throw new System.Exception($"Missing projectile in preview of {spec.Id} mount {i + 1}");
                    if (spec.Layer == Layer.Air && spec.Guns[i].Kind == ShotKind.Torpedo)
                    {
                        var middle = signals.GuideRounds[0].Point;
                        demoTime = timing.Release + .22f;
                        UpdateInspection(Team(0));
                        var falling = signals.GuideRounds[0].Point;
                        demoTime = timing.Release + timing.Flight * .85f;
                        UpdateInspection(Team(0));
                        var submerged = signals.GuideRounds[0].Point;
                        if (falling.y <= 0 || falling.y <= middle.y || submerged.y >= 0 || submerged.z <= falling.z)
                        {
                            Debug.LogError($"Invalid air-to-water transition for {spec.Id} mount {i + 1}");
                            Application.Quit(2);
                            yield break;
                        }
                        drops++;
                        demoTime = timing.Release + timing.Flight * .5f;
                        UpdateInspection(Team(0));
                    }
                    if (spec.Role is Role.Bomber or Role.TorpedoBomber)
                    {
                        float before = fleet.GuideOffset;
                        var first = signals.GuideRounds[0].Point;
                        demoTime = timing.Release + timing.Flight * .85f;
                        UpdateInspection(Team(0));
                        var later = signals.GuideRounds[0].Point;
                        bool falling = timing.Water ? later.y <= 0 : later.y < first.y &&
                            Mathf.Abs((later.z - first.z) - (fleet.GuideOffset - before)) < .001f;
                        demoTime = timing.Impact + .72f;
                        UpdateInspection(Team(0));
                        if (before >= 0 || fleet.GuideOffset <= 0 || later.z <= first.z || !falling)
                        {
                            Debug.LogError($"Invalid bombing pass for {spec.Id} mount {i + 1}");
                            Application.Quit(2);
                            yield break;
                        }
                        passes++;
                    }
                    demoTime = timing.Impact + .04f;
                    UpdateInspection(Team(0));
                    if (W.Shots.Count != shots || W.Flashes.Count != flashes)
                        throw new System.Exception("Guide affected the paused battle");
                    if (++weapons % 8 == 0) yield return null;
                }
                entry.MountIndex = 0;
            }
            Debug.Log($"TIDE PASS Guide flight and impact for {weapons} mounts");
            Debug.Log($"TIDE PASS Guide bombing runs for {passes} mounts");
            Debug.Log($"TIDE PASS Guide torpedo drops for {drops} mounts");
            GuideBack();
            for (int i = 0; i < 4; i++) ToggleGuidePin(guideEntries.Find(e => e.Spec == W.Specs[i + ".tank1"]));
            guideComparing = true;
            yield return Capture(directory, "guide-compare");
            guidePins.Clear();
            GuideFocus(home.Def);
            SelectGuideTab(GuideMode.CloseUp);
            yield return Capture(directory, "inspect");
            viewYaw = 218;
            viewTilt = 34;
            yield return Capture(directory, "rotate");
            GuideFocus(W.Specs["1.walker4"]);
            SelectGuideTab(GuideMode.CloseUp);
            yield return Capture(directory, "walker");
            GuideFocus(W.Specs["3.gunship4"]);
            SelectGuideTab(GuideMode.CloseUp);
            yield return Capture(directory, "flight");
            GuideFocus(W.Specs["2.carrier3"]);
            SelectGuideTab(GuideMode.CloseUp);
            yield return Capture(directory, "carrier");
            GuideFocus(W.Specs["2.heavy3"]);
            SelectGuideTab(GuideMode.CloseUp);
            yield return Capture(directory, "clockwork");
            inspecting = false;
            var roster = W.Specs.Values.Where(d => !d.Debris).OrderBy(d => d.Id).ToArray();
            if (!fleet.CheckArticulation(roster) || !fleet.CheckProjectileFit(roster))
            {
                Application.Quit(2);
                yield break;
            }
            string studioViews = System.Environment.GetEnvironmentVariable("TIDE_STUDIO");
            if (studioViews == "1" || studioViews == "full")
                yield return fleet.CaptureDetails(directory, roster, Team(0), studioViews == "full");
            var reader = new Texture2D(208, 208, TextureFormat.RGBA32, false);
            var plan = new RenderTexture(reader.width, reader.height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var planDirectory = Directory.CreateDirectory(Path.Combine(directory, "plan")).FullName;
            var rows = new System.Text.StringBuilder("Id\tName\tRole\tTier\tCategory\tParts\tMotionPixels\tClass\tDescription\tMass\tHP\tSpeed\tMounts\n");
            var reference = new Color32[reader.width * reader.height];
            int progress = 0;
            foreach (Spec d in roster)
            {
                var old = RenderTexture.active;
                var portrait = fleet.Portrait(d);
                fleet.RenderPortraits(Team(0));
                void SaveView(RenderTexture source, string folder)
                {
                    RenderTexture.active = source;
                    reader.ReadPixels(new Rect(0, 0, reader.width, reader.height), 0, 0);
                    reader.Apply();
                    RenderTexture.active = old;
                    File.WriteAllBytes(Path.Combine(folder, d.Id + ".png"), reader.EncodeToPNG());
                }
                SaveView(portrait, directory);
                fleet.ArtPlan(d, plan, Team(0));
                SaveView(plan, planDirectory);
                var target = RenderTexture.GetTemporary(208, 208, 24, RenderTextureFormat.ARGB32);
                void PoseAt(float time)
                {
                    fleet.ArtPose(d, target, Team(0), time);
                    RenderTexture.active = target;
                    reader.ReadPixels(new Rect(0, 0, reader.width, reader.height), 0, 0);
                    RenderTexture.active = old;
                }
                PoseAt(.04f);
                reader.GetRawTextureData<Color32>().CopyTo(reference);
                PoseAt(.89f);
                var next = reader.GetRawTextureData<Color32>();
                int changed = 0;
                for (int i = 0; i < next.Length; i++)
                {
                    var a = reference[i];
                    var b = next[i];
                    if (Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) > 40) changed++;
                }
                RenderTexture.ReleaseTemporary(target);
                var mounts = string.Join(" | ", d.Guns.Select(g => $"{g.Kind} · {WeaponFacts(g)}"));
                rows.AppendLine($"{d.Id}\t{d.Name}\t{d.Role}\t{d.Tier}\t{(d.Building ? "Building" : d.Layer.ToString())}\t{fleet.ArtParts(d)}\t{changed}\t{d.ClassName}\t{d.Description}\t{d.Mass}\t{d.HP}\t{d.Speed}\t{mounts}");
                if (++progress % 20 == 0) yield return null;
            }
            File.WriteAllText(Path.Combine(directory, "manifest.tsv"), rows.ToString());
            Destroy(plan);
            Destroy(reader);
            ResumeMatch();
            Begin(new Setup { Mode = Rule.Sandbox, Fog = false, Map = MapKind.Islands });
            Paused = true;
            chart = chartPrimary;
            var sea = Vector2.one * W.Size * .5f;
            for (float z = 20; z < W.Size - 20; z += 4)
            {
                var p = new Vector2(W.Size / 2, z);
                if (W.Map.Height(p) > -4 || W.Map.Height(p + Vector2.right * 15) > -2
                    || W.Map.Height(p - Vector2.right * 15) > -2) continue;
                sea = p;
                if (W.Map.Height(p + Vector2.up * 22) > 0) break;
            }
            void Sail(string id, Vector2 p)
            {
                var ship = W.Add(W.Specs[id], 0, p);
                ship.Velocity = Vector2.up * ship.Def.Speed;
            }
            Sail("0.battleship3", sea);
            Sail("0.frigate1", sea + new Vector2(11, -6));
            Sail("0.destroyer2", sea + new Vector2(-12, 3));
            Selected.Clear();
            Frame(sea, 17, 40, 141);
            yield return Capture(directory, "flotilla");
            W.Add(W.Specs["1.submarine2"], 0, sea + new Vector2(6, 4));
            Frame(sea + new Vector2(7, 4), 9, 57, 134);
            yield return Capture(directory, "diver");
            foreach (var map in new[] { MapKind.Desert, MapKind.Highlands })
            {
                Begin(new Setup { Mode = Rule.Sandbox, Fog = false, Map = map });
                Paused = true;
                Selected.Clear();
                chart = chartPrimary;
                Frame(W.Map.Starts[0], 47, 44, 40);
                yield return Capture(directory, map.ToString());
            }
            Begin(new Setup { Mode = Rule.Sandbox, Fog = false, Km = 5 });
            Paused = true;
            Selected.Clear();
            Labels = Health = false;
            chart = chartPrimary;
            for (int faction = 0; faction < W.Factions.Count; faction++)
            {
                var rig = W.Add(W.Specs[faction + ".commander"], 0, patch + Vector2.right * (1.5f - faction) * 7.45f);
                rig.Facing = rig.PrevFacing = 24;
                foreach (var mount in rig.Mounts) mount.PrevYaw = mount.Yaw = rig.Facing;
            }
            Frame(patch, 11, 24, 180);
            yield return null;
            yield return Capture(directory, "commanders");
            Begin(new Setup { Mode = Rule.Sandbox, Fog = false, Army = 0, Km = 10 });
            Paused = true;
            Selected.Clear();
            Labels = Health = false;
            chart = chartPrimary;
            Frame(Vector2.one * 355, 11, 29, 7);
            yield return Capture(directory, "crossing");
            Vector2 site = W.Map.Starts[0] + Vector2.left * 18;
            Unit foundry = W.Add(W.Specs["0.bastion4"], 0, site);
            Frame(site, 10, 26, 121);
            yield return Capture(directory, "foundry-alone");
            W.Issue(new Command { Kind = ActionKind.Train, Ids = new[] {foundry.Id}, Text = "0.tank1" });
            for (int i = 0; i < 60 && foundry.Project < .62f; ++i) W.Step(null);
            Frame(site - Vector2.up * 4, 7, 31, 28);
            yield return Capture(directory, "foundry-work");
            for (int i = 0; i < 50 && !W.Units.Any(u => u.Launch?.FactoryId == foundry.Id); ++i) W.Step(null);
            for (int i = 0; i < 8; ++i) W.Step(null);
            yield return Capture(directory, "foundry-launch");
            W.Issue(new Command { Kind = ActionKind.Ground, Ids = new[] {foundry.Id}, Pos = site + Vector2.up * 150 });
            Frame(site + Vector2.up * 4, 20, 31, 107);
            for (int i = 0; i < 65 && foundry.Mounts[0].Fired < 0; ++i) W.Step(null);
            Alpha = .48f;
            yield return Capture(directory, "foundry-salvo");
            Debug.Log($"TIDE foundry volley tick {foundry.Mounts[0].Fired}, simulation {W.Tick}, shells {W.Shots.Count}");
            for (int i = 0; i < 55 && W.Shots.Count > 0; ++i) W.Step(null);
            for (int i = 0; i < 4; ++i) W.Step(null);
            Frame(site + Vector2.up * 150, 22, 34, 47);
            yield return Capture(directory, "foundry-impact");
            for (int i = 0; i < 36; ++i) W.Step(null);
            yield return Capture(directory, "foundry-crater");
            Selected.Add(foundry.Id);
            Frame(site + Vector2.up * 30, 68, 75, 0);
            yield return Capture(directory, "foundry-arcs");
            Debug.Log("TIDE OK Art " + roster.Length);
            Application.Quit();
        }
    }

    public sealed partial class Fleet
    {
        internal float GuideOffset => rangeDemo.Root.z - rangeDemo.OpponentRoot.z;

        internal bool CheckFinishes(string directory, Color team)
        {
            const int side = 1024;
            var target = new RenderTexture(side, side, 24, RenderTextureFormat.ARGB32);
            var pixels = new Texture2D(side, side, TextureFormat.RGBA32, false);
            var values = new float[side * side];
            bool passed = true;
            for (int family = 0; family < 5; ++family)
            {
                var spec = new Spec { Id = "plate-proof", Faction = family % 4, Radius = 6.4f, Role = Role.Heavy };
                var design = new Design(spec);
                var metal = family == 4 ? Joint : new Finish(spec.Faction, true).Plate;
                design.Hull.Box(0, 0, 1, 1, 0, 0, metal);
                design.Body = Register(design.Hull, "Finish check", design.Surface);
                RenderModel(spec, design, target, team, Quaternion.Euler(90, 0, 0), 1.01f, -1, true);
                var old = RenderTexture.active;
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, side, side), 0, 0);
                pixels.Apply();
                RenderTexture.active = old;
                File.WriteAllBytes(Path.Combine(directory, "material-" + family + ".png"), pixels.EncodeToPNG());

                var texels = pixels.GetRawTextureData<Color32>();
                for (int i = side + 1; i < texels.Length; ++i)
                    values[i] = Brightness(texels[i]) - Brightness(texels[i - side - 1]);
                float peak = 0;
                foreach (int metres in new[] {8, 12, 24, 32})
                {
                    int gap = metres * (side / 128);
                    peak = Mathf.Max(peak, Correlation(gap, 0), Correlation(0, gap));
                }
                Debug.Log($"TIDE material {family} peak correlation {peak:0.000}");
                passed &= peak < .45f;
            }
            Object.Destroy(pixels);
            target.Release();
            Object.Destroy(target);
            return passed;

            static float Brightness(Color32 c) => c.r * .3f + c.g * .6f + c.b * .1f;
            float Correlation(int dx, int dy)
            {
                double a2 = 0, b2 = 0, ab = 0;
                for (int y = 2; y < side - dy - 2; y += 3)
                for (int x = 2; x < side - dx - 2; x += 3)
                {
                    int i = y * side + x;
                    float a = values[i], b = values[i + dy * side + dx];
                    a2 += a*a;
                    b2 += b*b;
                    ab += a*b;
                }
                return a2 * b2 > 0 ? (float)(ab / System.Math.Sqrt(a2 * b2)) : 1;
            }
        }

        internal IEnumerator CaptureDetails(string directory, Spec[] roster, Color team, bool full)
        {
            var counts = new System.Text.StringBuilder("Id\tHeight\tWidth\tLength\tTriangles\tDistant\n");
            var views = full ? new[] { "front", "stern", "low", "overhead" } : new[] { "front", "stern", "low" };
            foreach (string view in views)
            {
                var folder = Directory.CreateDirectory(Path.Combine(directory, view)).FullName;
                foreach (int width in new[] { 1728, 1152, 768 })
                {
                    int height = width * 3 / 4;
                    var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                    var pixels = new Texture2D(width, height, TextureFormat.RGBA32, false);
                    int i = 0;
                    foreach (var d in roster)
                    {
                        bool hero = d.Tier == 4 || d.Role == Role.Commander;
                        bool large = d.Tier == 3 && !d.Building || d.Radius >= 4;
                        if (width != (hero ? 1728 : large ? 1152 : 768)) continue;
                        if (!full && (view == "low" && !hero || view == "stern" && !(hero || large))) continue;
                        Design model = GetDesign(d, 0);
                        if (view == "front")
                        {
                            Vector3 extent = model.SelectionBounds.size * (ScaleOf(d) * 10);
                            long Tris(bool far)
                            {
                                long Count(Mesh m) => m.GetIndexCount(far ? m.subMeshCount - 1 : 0) / 3;
                                return Count(model.Body.Mesh) + model.Parts.Sum(p => Count(p.Batch.Mesh));
                            }
                            counts.AppendLine($"{d.Id}\t{extent.y:F1}\t{extent.x:F1}\t{extent.z:F1}\t{Tris(false)}\t{Tris(true)}");
                        }
                        var angle = view switch
                        {
                            "stern" => Quaternion.Euler(25, -39, 0),
                            "low" => Quaternion.Euler(10, -119, 0),
                            "overhead" => Quaternion.Euler(82, 180, 0),
                            _ => Quaternion.Euler(31, 145, 0)
                        };
                        RenderModel(d, model, target, team, angle, 1, view == "stern" ? .67f : .04f, true,
                            fitPose: true);
                        var old = RenderTexture.active;
                        RenderTexture.active = target;
                        pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                        RenderTexture.active = old;
                        File.WriteAllBytes(Path.Combine(folder, d.Id + ".png"), pixels.EncodeToPNG());
                        if (++i % 8 == 0) yield return null;
                    }
                    Object.Destroy(pixels);
                    target.Release();
                    Object.Destroy(target);
                }
            }
            File.WriteAllText(Path.Combine(directory, "details.tsv"), counts.ToString());
        }

        internal void ArtPlan(Spec spec, RenderTexture target, Color team)
        {
            RenderModel(spec, GetDesign(spec, 0), target, team, Quaternion.Euler(82, 180, 0), 1, -1, true);
        }

        internal void ArtPose(Spec spec, RenderTexture target, Color team, float time)
        {
            RenderModel(spec, GetDesign(spec, 0), target, team, Quaternion.Euler(31, 145, 0), 1, time, true);
        }

        internal bool CheckArticulation(Spec[] roster)
        {
            int poses = 0, connections = 0, rays = 0, errors = 0;
            int rotating = 0, openings = 0;
            foreach (Spec spec in roster)
            {
                var model = GetDesign(spec, 0);
                if (spec.Role == Role.Commander)
                {
                    foreach (Motion joint in new[] { Motion.Stride, Motion.Shin, Motion.Foot })
                    {
                        var pair = model.Parts.Where(p => p.Motion == joint).OrderBy(p => p.Index).ToArray();
                        if (pair.Length == 2 && pair[0].Index == 0 && pair[1].Index == 1 &&
                            pair[0].Pivot.x < 0 && pair[1].Pivot.x > 0) continue;
                        Debug.LogError($"TIDE {spec.Id} needs a left and right {joint}");
                        errors++;
                    }
                    if (model.Parts.Any(p => p.Motion == Motion.BrigadeLeg) ||
                        !model.Parts.Any(p => p.Motion == Motion.Tool))
                    {
                        Debug.LogError($"TIDE {spec.Id} invalid commander stance or missing construction arm");
                        errors++;
                    }
                }
                bool tracks = model.Parts.Any(p => p.Motion == Motion.Drive);
                bool wheels = model.Parts.Any(p => p.Motion == Motion.Wheel);
                if ((tracks || wheels) && (model.Contact.Kind != (tracks ? Plume.Tread : Plume.Tire) ||
                    model.Contact.Axle <= model.Contact.Belt || model.Contact.Belt <= 0))
                {
                    Debug.LogError($"TIDE {spec.Id} invalid running gear footprint");
                    errors++;
                }
                var actor = new Unit { Id = -1, Owner = 0, Def = spec, Pos = new Vector2(156, 87), Mounts = new Mount[spec.Guns.Length] };
                actor.Y = world.Map.Height(actor.Pos);
                for (int i = 0; i < actor.Mounts.Length; i++)
                {
                    actor.Mounts[i] = new Mount { Cooldown = .1f, LastGun = spec.Guns[i] };
                    int slot = i;
                    var tips = model.Fixed.FirstOrDefault(o => o.Slot == slot).Tips ??
                        model.Parts.FirstOrDefault(p => p.Motion == Motion.Gun && p.Index == slot).Tips;
                    if (tips != null && tips.Length > 1)
                    {
                        rotating++;
                        openings += tips.Length;
                        bool valid = tips.Distinct().Count() == tips.Length && tips.All(p => p.sqrMagnitude > .00001f);
                        for (int j = 0; j <= tips.Length; j++)
                        {
                            actor.Mounts[slot].Sequence = j + 1;
                            valid &= ActiveTip(actor, slot, tips[0], tips) == tips[j % tips.Length];
                            int active = model.Parts.Count(p => p.Motion == Motion.Gun && p.Index == slot &&
                                FiredBarrel(actor, p));
                            int expected = model.Parts.Count(p => p.Motion == Motion.Gun && p.Index == slot);
                            valid &= active == (spec.Guns[slot].Linked ? expected : Mathf.Min(expected, 1));
                        }
                        if (!valid)
                        {
                            Debug.LogError($"TIDE {spec.Id} invalid firing sequence at slot {slot}");
                            errors++;
                        }
                    }
                    if (model.Fixed.Any(o => o.Slot == slot) || model.Parts.Any(p => p.Motion == Motion.Gun && p.Index == slot))
                        connections++;
                    else
                    {
                        Debug.LogError($"TIDE {spec.Id} missing attachment {slot} {spec.Guns[i].Kind}");
                        errors++;
                    }
                }
                bool strider = spec.Role == Role.Commander || spec.Role == Role.Walker;
                bool aircraft = spec.Layer == Layer.Air && actor.Mounts.Length > 0;
                if (!strider && !aircraft) continue;
                for (int step = 0; step < 24; step++)
                {
                    float yaw = 15 * step;
                    foreach (Mount arm in actor.Mounts)
                    {
                        arm.Yaw = arm.PrevYaw = yaw;
                        arm.Pitch = arm.PrevPitch = aircraft ? -58 : (step % 5 - 2) * 19;
                    }
                    var position = new Vector3(actor.Pos.x, actor.Y, actor.Pos.y);
                    if ((strider || spec.Role == Role.FlyingCarrier) && actor.Mounts.Length > 0 && spec.Guns[0].Kind == ShotKind.Beam)
                    {
                        Mount mount = actor.Mounts[0];
                        mount.Fired = world.Tick;
                        Vector3 aim = new Vector3(.2f, aircraft ? -6 : .4f, 8);
                        mount.BeamEnd = position + Quaternion.AngleAxis(yaw, Vector3.up) * aim * ScaleOf(actor);
                    }
                    Quaternion orientation = Quaternion.AngleAxis(strider ? StriderFacing(actor, 0) : 0, Vector3.up);
                    Quaternion torso = strider ? WaistRotation(actor, orientation, step, step, 1) : Quaternion.identity;
                    foreach (Part part in model.Parts)
                    {
                        bool offHand = part.Motion == Motion.Gun && part.Index > 0 && spec.Guns[part.Index].OffHand;
                        if (part.Motion != Motion.Tool && (part.Motion != Motion.Gun || part.Index != 0 && !offHand)) continue;
                        Pose(part, spec, actor, orientation, step, step, .9f, step, out var pivot, out var rotation, position);
                        if (part.Motion == Motion.Gun && actor.Mounts[part.Index].BeamEnd is Vector3 hit)
                        {
                            Vector3 tip = position + orientation * (pivot + rotation * part.Tip) * ScaleOf(actor);
                            float error = Vector3.Angle(orientation * rotation * Vector3.forward, hit - tip);
                            if (!(error < .1f))
                            {
                                Debug.LogError($"TIDE {spec.Id} beam misaligned by {error} degrees at {yaw}");
                                errors++;
                            }
                            rays++;
                        }
                        Vector3 end = Quaternion.Inverse(torso) * (pivot + rotation * part.Tip);
                        bool badArm = CentralRack(spec) ? end.y <= 0 || part.Tip.sqrMagnitude < .00001f :
                            part.Motion == Motion.Tool || offHand ? end.x >= 0 : end.x <= 0;
                        if (strider && badArm ||
                            aircraft && end.y >= 0 && (spec.Guns[0].Hits & Targets.Surface) != 0)
                        {
                            Debug.LogError($"TIDE {spec.Id} {part.Motion} invalid tip {end} at {yaw}");
                            errors++;
                            break;
                        }
                        poses++;
                    }
                }
            }
            Debug.Log($"TIDE multiport groups={rotating} openings={openings}");
            Debug.Log($"TIDE articulation connections={connections} poses={poses} rays={rays} errors={errors}");
            return errors == 0;
        }

        internal int ArtParts(Spec d) => GetDesign(d, 0).Parts.Count;
    }
}
