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
            Begin(new Setup { Mode = Rule.Sandbox, Fog = false });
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
            OpenGuide(home.Def);
            yield return Capture(directory, "directory");
            inspecting = true;
            ResetModelView();
            yield return Capture(directory, "inspect");
            viewYaw = 218;
            viewTilt = 34;
            yield return Capture(directory, "rotate");
            GuideFocus(W.Specs["1.walker4"]);
            inspecting = true;
            ResetModelView();
            yield return Capture(directory, "walker");
            GuideFocus(W.Specs["3.gunship4"]);
            inspecting = true;
            ResetModelView();
            yield return Capture(directory, "flight");
            GuideFocus(W.Specs["2.carrier3"]);
            inspecting = true;
            ResetModelView();
            yield return Capture(directory, "carrier");
            inspecting = false;
            var roster = W.Specs.Values.Where(d => !d.Debris).OrderBy(d => d.Id).ToArray();
            if (!fleet.CheckArticulation(roster))
            {
                Application.Quit(2);
                yield break;
            }
            var reader = new Texture2D(208, 208, TextureFormat.RGBA32, false);
            var rows = new System.Text.StringBuilder("Id\tName\tRole\tTier\tCategory\tParts\tMotionPixels\n");
            var reference = new Color32[reader.width * reader.height];
            int progress = 0;
            foreach (Spec d in roster)
            {
                var old = RenderTexture.active;
                var portrait = fleet.Portrait(d);
                fleet.RenderPortraits(Team(0));
                RenderTexture.active = portrait;
                reader.ReadPixels(new Rect(0, 0, reader.width, reader.height), 0, 0);
                reader.Apply();
                RenderTexture.active = old;
                File.WriteAllBytes(Path.Combine(directory, d.Id + ".png"), reader.EncodeToPNG());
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
                rows.AppendLine($"{d.Id}\t{d.Name}\t{d.Role}\t{d.Tier}\t{(d.Building ? "Building" : d.Layer.ToString())}\t{fleet.ArtParts(d)}\t{changed}");
                if (++progress % 20 == 0) yield return null;
            }
            File.WriteAllText(Path.Combine(directory, "manifest.tsv"), rows.ToString());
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
            Debug.Log("TIDE OK Art " + roster.Length);
            Application.Quit();
        }
    }

    public sealed partial class Fleet
    {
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
                var actor = new Unit { Id = -1, Owner = 0, Def = spec, Pos = new Vector2(156, 87), Mounts = new Mount[spec.Guns.Length] };
                actor.Y = world.Map.Height(actor.Pos);
                for (int i = 0; i < actor.Mounts.Length; i++)
                {
                    actor.Mounts[i] = new Mount { Cooldown = .1f };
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
                            valid &= active == 1 || active == 0 && model.Fixed.Any(o => o.Slot == slot);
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
                        if (part.Motion != Motion.Tool && (part.Motion != Motion.Gun || part.Index != 0)) continue;
                        Pose(part, spec, actor, orientation, step, step, .9f, step, out var pivot, out var rotation, position);
                        if (part.Motion == Motion.Gun && actor.Mounts[0].BeamEnd is Vector3 hit)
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
                        if (strider && (part.Motion == Motion.Tool ? end.x >= 0 : end.x <= 0) ||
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
