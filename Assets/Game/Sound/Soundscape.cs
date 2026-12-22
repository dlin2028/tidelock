using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Tide
{
    public sealed partial class Soundscape : IDisposable
    {
        public float Volume = .5f;

        private sealed class Cue
        {
            public AudioClip[] Variants;
            public float Gain, Importance, Interval;
            public double NextPlay;
            private int next;

            public AudioClip Take(System.Random shuffle)
            {
                if (Variants.Length == 1) return Variants[0];
                // Draw without replacement. At the start of a new group the
                // previous shot is still in the last slot, so exclude it.
                int limit = next == 0 ? Variants.Length - 1 : Variants.Length;
                int pick = shuffle.Next(next, limit);
                (Variants[next], Variants[pick]) = (Variants[pick], Variants[next]);
                int current = next;
                next = (next + 1) % Variants.Length;
                return Variants[current];
            }

            public void Reset()
            {
                NextPlay = 0;
                next = 0;
            }
        }

        private sealed class Voice
        {
            public AudioSource Source;
            public AudioLowPassFilter Filter;
            public double Start, End;
            public float InputGain, Gain, Strength;
            public bool Battlefield;
        }

        private struct Heard
        {
            public Cue Cue;
            public float Gain, Pan, Rank, Pitch, Cutoff, Delay, Trim;
        }

        private const int OrderVoices = 4;
        private const int FieldVoices = 20;
        private const float MixBudget = .62f;
        private const float HeavyDischarge = .52f;
        private readonly GameObject host;
        private readonly AudioSource score, siloSiren, announcer;
        private readonly AudioClip launchVoice, interceptVoice;
        private int announcedLaunch = -1, announcedIntercept = -1;
        private int InterceptTick => world != null && (uint)viewer < (uint)world.Players.Length
            ? world.Players[viewer].LastNukeInterceptTick : -1;
        private readonly Voice[] voices = new Voice[OrderVoices + FieldVoices];
        private readonly Dictionary<string, Cue> orders = new Dictionary<string, Cue>(StringComparer.Ordinal);
        private readonly Dictionary<string, Cue> field = new Dictionary<string, Cue>(StringComparer.Ordinal);
        private readonly List<Heard> scene = new List<Heard>(32);
        private readonly System.Random shuffle = new System.Random();
        private World world;
        private int viewer = int.MinValue;
        private int worldTick, flashTick = int.MinValue, observedAtTick, flashCount;
        private double duckUntil;
        private float scoreLevel;
        private bool disposed;

        public Soundscape()
        {
            if (Application.isBatchMode) return;

            host = new GameObject("Tidelock Audio") { hideFlags = HideFlags.DontSave };
            DefineCues();
            LoadSystems();
            LoadBeams();
            siloSiren = Source(host);
            siloSiren.loop = true;
            siloSiren.clip = LoadSound("Field/siloSiren");
            for (int i = 0; i < voices.Length; i++)
            {
                if (i < OrderVoices)
                {
                    voices[i] = new Voice { Source = Source(host) };
                    continue;
                }
                var emitter = new GameObject("Field voice") { hideFlags = HideFlags.DontSave };
                emitter.transform.SetParent(host.transform, false);
                voices[i] = new Voice
                {
                    Source = Source(emitter), Battlefield = true, Filter = emitter.AddComponent<AudioLowPassFilter>()
                };
            }

            announcer = Source(host);
            launchVoice = LoadSound("StrategicLaunch");
            interceptVoice = LoadSound("StrategicIntercept");
            announcer.priority = 32;
            score = Source(host);
            score.clip = LoadSound("Score/EstuaryWatch");
            score.loop = true;
            score.priority = 150;
        }

        public void Play(string cue, Spec unit = null)
        {
            if (disposed || string.IsNullOrEmpty(cue) || !orders.TryGetValue(cue, out Cue sound)) return;
            AudioClip clip = null;
            if (unit != null && !unit.Debris && (cue == "select" || cue == "order"))
            {
                var signature = signatures[(int)FamilyOf(unit)];
                clip = cue == "select" ? signature.Select : signature.Order;
            }
            PlayVoice(sound, 1, 0, clip ? VoicePitch(unit) : 1, AudioSettings.dspTime, response: clip);
        }

        public void Draw(Game game)
        {
            if (disposed || score == null) return;
            if (!score.isPlaying && !AudioListener.pause) score.Play();

            World current = game.Menu ? null : game.W;
            if (world != current || viewer != game.Viewer || (world != null && world.Tick < worldTick))
            {
                StopBattlefield();
                world = current;
                announcedLaunch = world?.LastNukeLaunchTick ?? -1;
                viewer = game.Viewer;
                announcedIntercept = InterceptTick;
                worldTick = -1;
                flashTick = int.MinValue;
                flashCount = observedAtTick = 0;
                if (world != null) ReadFlashes(null, AudioSettings.dspTime);
            }

            double now = AudioSettings.dspTime;
            Camera camera = world != null && game.Views.Count > 0 ? game.Views[0] : null;
            UpdateMotors(game, camera, now);
            UpdateBeams(game, camera, now);
            UpdateSiloSiren(game, camera);
            // Speak in event order, coalescing volleys while the previous call finishes.
            if (world != null && (!announcer.isPlaying || Volume <= 0))
            {
                int launch = world.LastNukeLaunchTick, intercept = InterceptTick;
                bool pendingLaunch = launch != announcedLaunch;
                if (pendingLaunch || intercept != announcedIntercept)
                {
                    bool launching = pendingLaunch && (intercept == announcedIntercept || launch <= intercept);
                    if (launching) announcedLaunch = launch;
                    else announcedIntercept = intercept;
                    announcer.clip = launching ? launchVoice : interceptVoice;
                    if (Volume > 0) announcer.Play();
                }
            }
            if (world != null)
            {
                if (camera != null && !game.Paused && worldTick != world.Tick && Volume > 0)
                    Incoming(camera, now, game.Speed);
                ReadFlashes(camera, now, World.Dt * game.Alpha, game.Speed);
            }

            float master = Mathf.Clamp01(Volume);
            announcer.volume = master * .88f;
            float level = game.Menu ? .39f : .51f;
            if (now < duckUntil || announcer.isPlaying) level *= .55f;
            float change = level < scoreLevel ? 2.4f : .6f;
            scoreLevel = Mathf.MoveTowards(scoreLevel, level, Time.unscaledDeltaTime * change);
            score.volume = master * scoreLevel;
            foreach (Voice voice in voices)
                if (voice.End > now) voice.Source.volume = master * voice.Gain;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            world = null;
            if (host == null) return;

            score.Stop();
            announcer.Stop();
            siloSiren.Stop();
            StopMotors();
            StopBeams();
            foreach (Voice voice in voices) voice.Source.Stop();
            Destroy(host);
            orders.Clear();
            field.Clear();
            scene.Clear();
        }

        private readonly List<Unit> warningSilos = new();

        private void UpdateSiloSiren(Game game, Camera camera)
        {
            // Use the loudest visible silo so coordinated launches don't stack identical tones.
            Heard best = default;
            if (camera && !game.Paused && Volume > 0 && world.Winner == -1)
            {
                world.CollectWarningSilos(warningSilos);
                foreach (Unit unit in warningSilos)
                {
                    if (world.Seen(viewer, unit) != Visibility.Visible) continue;
                    Vector3 point = new Vector3(unit.Pos.x, unit.Y + .8f * unit.Def.Radius, unit.Pos.y);
                    if (Listen(camera, point, out Heard sound) && sound.Gain > best.Gain) best = sound;
                }
            }
            if (best.Gain <= 0)
            {
                if (siloSiren.isPlaying) siloSiren.Stop();
                return;
            }
            siloSiren.panStereo = best.Pan;
            siloSiren.volume = Mathf.Clamp01(Volume) * best.Gain * .32f;
            if (!siloSiren.isPlaying) siloSiren.Play();
        }

        void Incoming(Camera camera, double now, float speed)
        {
            Cue whistle = field["incoming"];
            if (now < whistle.NextPlay || worldTick < 0) return;
            float step = (world.Tick - worldTick) * World.Dt;
            foreach (Shot shot in world.Shots)
            {
                if (!shot.Gun.Battery || !shot.Launch.HasValue || shot.Velocity.y >= 0) continue;
                float left = shot.Launch.Value.AimTime - shot.Age;
                float length = Mathf.Min(1.25f, shot.Launch.Value.AimTime * .42f);
                if (left <= 0 || left > length || left + step <= length) continue;
                Vector3 point = shot.Pos + shot.Velocity * left;
                point.y = Mathf.Max(0, world.Map.Height(new Vector2(point.x, point.z)));
                if (!Listen(camera, point, out var heard)) continue;
                PlayVoice(whistle, heard.Gain, heard.Pan, Mathf.Clamp(1.2f * speed / length, .7f, 2), now, heard.Cutoff);
                return;
            }
        }

        private void ReadFlashes(Camera camera, double now, float elapsed = 0, float speed = 1)
        {
            List<Flash> flashes = world.Flashes;
            int count = flashes.Count;
            if (count == 0)
            {
                worldTick = world.Tick;
                flashCount = observedAtTick = 0;
                return;
            }
            int latest = flashes[count - 1].Tick;
            if (worldTick == world.Tick && flashCount == count && flashTick == latest) return;

            scene.Clear();
            int newestStart = FirstInTick(flashes, count - 1);
            int oldest = Math.Max(flashTick, world.Tick - 6);
            for (int i = count - 1; i >= 0 && flashes[i].Tick >= oldest;)
            {
                int tick = flashes[i].Tick;
                int first = tick == latest ? newestStart : FirstInTick(flashes, i);
                int lower = tick == flashTick ? first + observedAtTick : first;
                if (camera != null && Volume > 0)
                    for (int j = i; j >= lower; j--)
                    {
                        Flash flash = flashes[j];
                        float delay = flash.Flight != null && tick == world.Tick - 1
                            ? Mathf.Max(0, Signals.ContactDelay(flash.Flight) - elapsed) / speed : 0;
                        if (flash.Kind is "blast" or "nuke" or "crash" or "splash" || ExplosiveHit(flash))
                        {
                            Ray ray = camera.ViewportPointToRay(new Vector3(.5f,.5f,0));
                            if (ray.direction.y < -.001f)
                            {
                                Vector3 focus = ray.GetPoint((flash.Pos.y - ray.origin.y) / ray.direction.y);
                                float distance = (focus - flash.Pos).magnitude;
                                delay += Mathf.Clamp((distance - 6) / 34.3f, 0, 3.5f) / speed;
                            }
                        }
                        Consider(flash, camera, now, j, delay);
                    }
                i = first - 1;
            }
            flashTick = latest;
            observedAtTick = count - newestStart;
            flashCount = count;
            worldTick = world.Tick;

            if (scene.Count == 0) return;
            int countToPlay = Math.Min(4, scene.Count);
            for (int i = 0; i < countToPlay; i++)
            {
                int best = i;
                for (int j = i + 1; j < scene.Count; j++)
                    if (scene[j].Rank > scene[best].Rank) best = j;
                Heard heard = scene[best];
                scene[best] = scene[i];
                scene[i] = heard;
            }

            // Distant impacts can be scheduled seconds ahead. Only share headroom
            // between sounds whose attacks overlap at the listener.
            for (int i = 0; i < countToPlay; i++)
            {
                Heard heard = scene[i];
                double start = now + heard.Delay;
                float power = 0;
                foreach (Voice voice in voices)
                    if (voice.Battlefield && voice.End > start)
                        power += AttackPower(voice.InputGain, voice.Start - start);
                for (int j = 0; j < countToPlay; j++)
                {
                    Heard other = scene[j];
                    power += AttackPower(other.Gain * other.Cue.Gain, other.Delay - heard.Delay);
                }
                heard.Trim = BattleTrim(power, heard.Rank);
                scene[i] = heard;
            }
            for (int i = 0; i < countToPlay; i++)
            {
                Heard heard = scene[i];
                PlayVoice(heard.Cue, heard.Gain, heard.Pan, heard.Pitch, now, heard.Cutoff, heard.Delay, trim: heard.Trim);
            }
        }

        private static float AttackPower(float gain, double separation) =>
            gain * gain * Mathf.Clamp01(1 - Mathf.Abs((float)separation) / .5f);

        private static float BattleTrim(float power, float rank)
        {
            // Keep an isolated shot at full level. In a barrage, give nearby
            // heavy weapons more room by pushing the quieter layers back.
            float trim = MixBudget / Mathf.Max(MixBudget, Mathf.Sqrt(power));
            float foreground = Mathf.InverseLerp(.76f, 2.5f, rank);
            return trim * Mathf.Lerp(trim * trim, 1, foreground);
        }

        private static bool ExplosiveHit(Flash flash) =>
            flash.Kind == "hit" && flash.Gun?.Kind is ShotKind.Rocket or ShotKind.Tactical;

        private static int FirstInTick(List<Flash> flashes, int last)
        {
            int tick = flashes[last].Tick;
            int first = last;
            while (first > 0 && flashes[first - 1].Tick == tick) first--;
            return first;
        }

        private string FieldSound(Flash flash)
        {
            switch (flash.Kind)
            {
                case "fire":
                case "beam":
                case "launch":
                    return Discharge(flash);
                case "nuke":
                    if (flash.Emitter == null) return "detonation";
                    var bank = flash.Emitter.Role == Role.Commander ? Cores : Warheads;
                    return bank[Mathf.Clamp(flash.Emitter.Faction, 0, 3)];
                case "crash" when flash.Ruin != null:
                    return flash.Ruin.Def.FixedWing ? "jetLoss" : "rotorLoss";
                case "shatter":
                    return flash.Pos.y <= .12f && world.Map.Height(new Vector2(flash.Pos.x, flash.Pos.z)) < -.1f
                        ? "splash" : "scrap";
                case "blast" when flash.Ruin != null:
                    return LossSound(flash.Ruin.Def);
                case "blast" when flash.Gun == null && flash.Emitter != null:
                    // A volatile unit reports its wreck and the resulting area
                    // damage in the same tick. Both belong to the same cue.
                    return LossSound(flash.Emitter);
                case "hit":
                case "blast":
                    return ContactSound(flash);
                default:
                    return flash.Kind;
            }
        }

        private bool Listen(Camera camera, Vector3 point, out Heard heard)
        {
            heard = default;
            Vector3 screen = camera.WorldToViewportPoint(point);
            if (screen.z < camera.nearClipPlane || screen.z > camera.farClipPlane) return false;
            float horizontal = (screen.x - .5f) * 2;
            float vertical = (screen.y - .5f) * 2;
            float edge = Mathf.Max(Mathf.Abs(horizontal), Mathf.Abs(vertical));
            if (edge > 1.15f || !world.Lit(viewer, new Vector2(point.x, point.z))) return false;
            float proximity = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.12f, 1.15f, edge)) * .88f;
            float zoom = Mathf.InverseLerp(32, 185, camera.orthographicSize);
            heard.Gain = proximity * Mathf.Lerp(1, .26f, zoom);
            heard.Pan = Mathf.Clamp(horizontal * .86f, -.86f, .86f);
            heard.Cutoff = 21500 / (1 + 9 * zoom + 2 * edge * edge);
            return true;
        }

        private void Consider(Flash flash, Camera camera, double now, int index, float contactDelay)
        {
            if (flash.Gun?.Sweeping == true) return;
            // Commander destruction also emits an ordinary wreck. The core mix
            // already contains the chassis failure at the correct time.
            if (flash.Kind == "blast" && flash.Ruin?.Def.Role == Role.Commander) return;
            if (flash.Kind == "crash" && flash.Ruin != null && flash.Ruin.Drop < .2f) return;
            if (flash.Kind == null || flash.Kind == "tracer" ||
                !field.TryGetValue(FieldSound(flash), out Cue cue) || now < cue.NextPlay) return;
            if (!Listen(camera, flash.Pos, out Heard candidate)) return;
            bool firing = flash.Kind is "fire" or "launch" or "beam";
            float scale = firing ? 1 : Mathf.Lerp(.75f, 1, Mathf.InverseLerp(1, 12, flash.Radius));
            float gain = candidate.Gain * scale;
            float pitch = 1;
            if (firing && flash.Gun != null)
                pitch = Mathf.Lerp(1.06f, .91f, Mathf.InverseLerp(3, 19, Mathf.Sqrt(Mathf.Max(0, flash.Gun.Damage))));
            int variation = index * 11 + flash.Tick * 7;
            if (flash.Kind != "nuke") pitch += ((variation & 15) - 7.5f) * .008f;
            if (flash.Ruin != null)
            {
                if (flash.Kind == "crash")
                {
                    pitch = Mathf.Clamp(cue.Variants[0].length / flash.Ruin.Drop, .5f, 3f);
                    gain *= .57f;
                }
                else if (flash.Kind == "blast")
                {
                    gain *= Mathf.Lerp(.72f, 1.15f, flash.Ruin.Weight);
                    // Ships and subs include water in the hull mix. An aircraft
                    // or an amphibious chassis may come down on either surface.
                    if (flash.Ruin.Sinks && flash.Ruin.Def.Layer is not (Layer.Naval or Layer.Sub))
                        QueueSound(candidate, field["ditch"], gain * .87f, pitch, contactDelay, now);
                }
            }
            QueueSound(candidate, cue, gain, pitch, contactDelay, now);
        }

        private void QueueSound(Heard candidate, Cue cue, float gain, float pitch, float contactDelay, double now)
        {
            if (now < cue.NextPlay) return;
            candidate.Cue = cue;
            candidate.Gain = gain;
            candidate.Rank = gain * cue.Importance;
            candidate.Pitch = pitch;
            candidate.Delay = contactDelay;
            for (int i = 0; i < scene.Count; i++)
            {
                if (scene[i].Cue != cue) continue;
                if (candidate.Rank > scene[i].Rank) scene[i] = candidate;
                return;
            }
            scene.Add(candidate);
        }

        private void PlayVoice(Cue cue, float strength, float pan, float pitch, double now, float cutoff = 0, float delay = 0,
            AudioClip response = null, float trim = 1)
        {
            float master = Mathf.Clamp01(Volume);
            if (master <= 0 || cue.NextPlay > now) return;

            bool battlefield = cutoff > 0;
            Voice chosen = null;
            float rank = strength * cue.Importance;
            float weakest = rank;
            foreach (Voice voice in voices)
            {
                if (voice.Battlefield != battlefield) continue;
                if (voice.End <= now || voice.Start <= now && !voice.Source.isPlaying)
                {
                    chosen = voice;
                    break;
                }
                float remaining = Mathf.Min(1, (float)(voice.End - now) * 4);
                float value = voice.Strength * remaining;
                if (value >= weakest) continue;
                chosen = voice;
                weakest = value;
            }
            if (chosen == null) return;

            cue.NextPlay = now + cue.Interval;
            chosen.Source.Stop();
            AudioClip clip = response ? response : cue.Take(shuffle);
            if (battlefield) chosen.Filter.cutoffFrequency = cutoff;
            chosen.Source.clip = clip;
            chosen.Source.pitch = pitch;
            chosen.Source.panStereo = pan;
            chosen.Source.priority = battlefield ? 110 : 36;
            chosen.InputGain = strength * cue.Gain;
            chosen.Gain = chosen.InputGain * trim;
            chosen.Strength = rank;
            chosen.Start = now + delay;
            chosen.End = chosen.Start + clip.length / pitch;
            chosen.Source.volume = chosen.Gain * master;
            if (delay > 0) chosen.Source.PlayDelayed(delay);
            else chosen.Source.Play();

            if (cue.Importance >= 3) duckUntil = Math.Max(duckUntil, chosen.End);
        }

        private void StopBattlefield()
        {
            StopMotors();
            StopBeams();
            siloSiren.Stop();
            warningSilos.Clear();
            announcer.Stop();
            foreach (Voice voice in voices)
            {
                if (!voice.Battlefield) continue;
                voice.Source.Stop();
                voice.End = 0;
            }
            foreach (Cue cue in field.Values) cue.Reset();
        }

        private static AudioSource Source(GameObject owner)
        {
            AudioSource source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.dopplerLevel = 0;
            source.reverbZoneMix = 0;
            source.volume = 0;
            return source;
        }

        private static AudioClip LoadSound(string path)
        {
            var clip = Resources.Load<AudioClip>(path);
            if (!clip) throw new InvalidOperationException("Missing sound " + path);
            return clip;
        }

        private static void Destroy(Object item)
        {
            if (Application.isPlaying) Object.Destroy(item);
            else Object.DestroyImmediate(item);
        }

        private void Define(Dictionary<string, Cue> bank, string name, float gain, float importance, float interval)
        {
            string folder = bank == orders ? "Orders/" : "Field/";
            bank.Add(name, new Cue
            {
                Variants = new[] { LoadSound(folder + name) },
                Gain = gain, Importance = importance, Interval = interval
            });
        }

        private void Combat(string name, float gain, float importance, float interval)
        {
            var clips = new AudioClip[3];
            for (int i = 0; i < clips.Length; i++) clips[i] = LoadSound("Combat/" + name + i);
            field.Add(name, new Cue { Variants = clips, Gain = gain, Importance = importance, Interval = interval });
        }

        private void DefineCues()
        {
            Define(orders, "ui", .46f, 1.2f, .045f);
            Define(orders, "select", .44f, 1.25f, .11f);
            Define(orders, "order", .54f, 1.5f, .085f);
            Define(orders, "build", .57f, 1.7f, .13f);
            Define(orders, "error", .63f, 2.2f, .17f);
            Define(orders, "ping", .66f, 2.8f, .19f);
            Define(orders, "victory", .76f, 4.4f, 1);
            Define(orders, "defeat", .75f, 4.4f, 1);

            DefineBattleSounds();
            Combat("bolt", .51f, 1.5f, .075f);
            Combat("heavybolt", .56f, 1.7f, .09f);
            Combat("shell", .56f, 1.7f, .09f);
            Combat("siege", .62f, 2.2f, .14f);
            Combat("beam", .48f, 1.5f, .075f);
            Combat("heavybeam", .54f, 1.8f, .10f);
            Combat("rocket", .58f, 1.95f, .075f);
            Combat("torpedo", .55f, 1.8f, .12f);
            Combat("bomb", .49f, 1.6f, .10f);
            Combat("disruptor", .50f, 1.8f, .10f);
            Combat("tractor", .52f, 1.8f, .12f);
            Combat("tactical", .57f, 2.2f, .15f);
            Combat("strategic", .62f, 3.4f, .30f);
            Combat("antimissile", .44f, 1.5f, .08f);
            Combat("antitorpedo", .45f, 1.5f, .08f);
            Combat("antinuke", .56f, 2.5f, .20f);
            Combat("overcharge", .60f, 2.4f, .15f);
            Combat("hit", .32f, .95f, .085f);
            Combat("blast", .53f, 1.65f, .12f);
            Combat("splash", .44f, 1.4f, .12f);
            Combat("scorch", .33f, 1f, .085f);
            Combat("shield", .44f, 1.5f, .12f);
            Combat("detonation", .64f, 5f, .80f);

            Define(field, "crash", .69f, 1.75f, .21f);
            Define(field, "build", .49f, 1.15f, .24f);

            Combat("colossus", .62f, 2.95f, .175f);
            Combat("lance", .55f, 2.65f, .21f);
            Combat("cascade", .59f, 2.55f, .075f);
            Combat("eruption", .57f, 2.45f, .21f);
            Combat("collapse", .55f, 2.65f, .33f);
            Combat("fall", .52f, 2.25f, .25f);
            Define(field, "incoming", .43f, 2.65f, .4f);
        }
    }
}
