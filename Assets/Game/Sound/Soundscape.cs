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
            public AudioClip Generated;
            public AudioClip[] Variants;
            public float Gain, Importance, Interval, Offset;
            public double NextPlay;
            private int next;

            public AudioClip Take()
            {
                if (Variants == null) return Generated;
                AudioClip clip = Variants[next];
                next = (next + 1) % Variants.Length;
                return clip;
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
            public float Gain, Strength;
            public bool Battlefield;
        }

        private struct Heard
        {
            public Cue Cue;
            public float Gain, Pan, Rank, Pitch, Cutoff, Delay;
        }

        private const int OrderVoices = 4;
        private const int FieldVoices = 20;
        private const float MixBudget = .62f;
        private const float HeavyDischarge = .52f;
        private const float CollapseWeight = .27f;
        private const float CrashImpactTime = .64f;
        private readonly GameObject host;
        private readonly AudioSource score;
        private readonly Voice[] voices = new Voice[OrderVoices + FieldVoices];
        private readonly Dictionary<string, Cue> orders = new Dictionary<string, Cue>(StringComparer.Ordinal);
        private readonly Dictionary<string, Cue> field = new Dictionary<string, Cue>(StringComparer.Ordinal);
        private readonly List<Heard> scene = new List<Heard>(32);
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

            score = Source(host);
            score.clip = Clip("Estuary Watch", SoundSynthesis.Score(), 2);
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
                viewer = game.Viewer;
                worldTick = -1;
                flashTick = int.MinValue;
                flashCount = observedAtTick = 0;
                if (world != null) ReadFlashes(null, AudioSettings.dspTime);
            }

            double now = AudioSettings.dspTime;
            Camera camera = world != null && game.Views.Count > 0 ? game.Views[0] : null;
            UpdateMotors(game, camera, now);
            UpdateBeams(game, camera, now);
            if (world != null) ReadFlashes(camera, now, World.Dt * game.Alpha, game.Speed);

            float master = Mathf.Clamp01(Volume);
            float level = game.Menu ? .39f : .51f;
            if (now < duckUntil) level *= .55f;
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
            StopMotors();
            StopBeams();
            Destroy(beamLoop);
            foreach (Voice voice in voices) voice.Source.Stop();
            foreach (Cue cue in orders.Values) Destroy(cue.Generated);
            foreach (Cue cue in field.Values)
                if (cue.Generated != null) Destroy(cue.Generated);
            Destroy(score.clip);
            Destroy(host);
            orders.Clear();
            field.Clear();
            scene.Clear();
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
            float power = 0;
            for (int i = 0; i < countToPlay; i++)
            {
                int best = i;
                for (int j = i + 1; j < scene.Count; j++)
                    if (scene[j].Rank > scene[best].Rank) best = j;
                Heard heard = scene[best];
                scene[best] = scene[i];
                scene[i] = heard;
                float gain = heard.Gain * heard.Cue.Gain;
                power += gain * gain;
            }
            foreach (Voice voice in voices)
                if (voice.Battlefield && voice.End > now)
                    power += voice.Gain * voice.Gain * Mathf.Clamp01(1 - (float)(now - voice.Start) * 5);

            float trim = MixBudget / Mathf.Max(MixBudget, Mathf.Sqrt(power));
            for (int i = 0; i < countToPlay; i++)
            {
                Heard heard = scene[i];
                PlayVoice(heard.Cue, heard.Gain * trim, heard.Pan, heard.Pitch, now, heard.Cutoff, heard.Delay);
            }
        }

        private static int FirstInTick(List<Flash> flashes, int last)
        {
            int tick = flashes[last].Tick;
            int first = last;
            while (first > 0 && flashes[first - 1].Tick == tick) first--;
            return first;
        }

        private string FieldSound(Flash flash)
        {
            Gun gun = flash.Gun;
            switch (flash.Kind)
            {
                case "fire":
                case "beam":
                case "launch":
                    bool heavy = Spectacle.Force(gun, flash.Emitter) >= HeavyDischarge;
                    return gun?.Kind switch
                    {
                        ShotKind.Bolt when flash.Kind == "launch" => "overcharge",
                        ShotKind.Bolt or ShotKind.Shell when heavy => "colossus",
                        ShotKind.Beam or ShotKind.Disruptor when heavy => "lance",
                        ShotKind.Rocket or ShotKind.Tactical when heavy => "cascade",
                        ShotKind.Bolt => gun.Damage * gun.Salvo >= 100 ? "heavybolt" : "bolt",
                        ShotKind.Shell => gun.Damage >= 180 || gun.Splash >= 4 ? "siege" : "shell",
                        ShotKind.Beam => gun.Damage >= 100 ? "heavybeam" : "beam",
                        ShotKind.Rocket => "rocket",
                        ShotKind.Torpedo => "torpedo",
                        ShotKind.Bomb => "bomb",
                        ShotKind.Disruptor => "disruptor",
                        ShotKind.Tractor => "tractor",
                        ShotKind.Tactical => "tactical",
                        ShotKind.Nuke => "strategic",
                        ShotKind.AntiMissile => "antimissile",
                        ShotKind.AntiTorpedo => "antitorpedo",
                        ShotKind.AntiNuke => "antinuke",
                        _ => flash.Kind
                    };
                case "blast" when flash.Ruin?.Def.Layer == Layer.Air:
                    return flash.Ruin.Sinks ? "splash" : "fall";
                case "nuke":
                    return "detonation";
                case "hit":
                case "blast":
                    if (flash.Ruin != null && flash.Ruin.Weight >= CollapseWeight) return "collapse";
                    if (gun?.Kind is ShotKind.Torpedo or ShotKind.AntiTorpedo ||
                        flash.Pos.y <= .12f && world.Map.Height(new Vector2(flash.Pos.x, flash.Pos.z)) < -.1f)
                        return "splash";
                    if (gun?.Kind is ShotKind.Beam or ShotKind.Tractor or ShotKind.Disruptor) return "scorch";
                    if (flash.Kind == "blast" && Spectacle.Force(gun, flash.Emitter) >= HeavyDischarge) return "eruption";
                    if (gun == null && flash.Radius >= 9) return "detonation";
                    return flash.Kind;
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
            if (flash.Gun?.Sweeping == true) return; // The live mount owns the sound, including its contact.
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
            pitch += ((variation & 15) - 7.5f) * .005f;
            if (flash.Ruin != null)
            {
                if (flash.Kind == "crash")
                {
                    pitch = Mathf.Clamp(.82f / flash.Ruin.Drop, .55f, 1.6f);
                    gain *= .57f;
                }
                else if (flash.Ruin.Weight >= CollapseWeight) pitch *= Mathf.Lerp(1.23f, .85f, flash.Ruin.Weight);
            }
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
            AudioClip response = null)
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
                if (voice.End <= now || !voice.Source.isPlaying)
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
            AudioClip clip = response ? response : cue.Take();
            if (battlefield) chosen.Filter.cutoffFrequency = cutoff;
            chosen.Source.clip = clip;
            chosen.Source.time = cue.Offset;
            chosen.Source.pitch = pitch;
            chosen.Source.panStereo = pan;
            chosen.Source.priority = battlefield ? 110 : 36;
            chosen.Gain = strength * cue.Gain;
            chosen.Strength = rank;
            chosen.Start = now + delay;
            chosen.End = chosen.Start + (clip.length - cue.Offset) / pitch;
            chosen.Source.volume = chosen.Gain * master;
            if (delay > 0) chosen.Source.PlayDelayed(delay);
            else chosen.Source.Play();

            if (cue.Importance >= 3) duckUntil = Math.Max(duckUntil, chosen.End);
        }

        private void StopBattlefield()
        {
            StopMotors();
            StopBeams();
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

        private static AudioClip Clip(string name, float[] samples, int channels)
        {
            AudioClip clip = AudioClip.Create(name, samples.Length / channels, channels, SoundSynthesis.Rate, false);
            clip.hideFlags = HideFlags.DontSave;
            clip.SetData(samples, 0);
            return clip;
        }

        private static void Destroy(Object item)
        {
            if (Application.isPlaying) Object.Destroy(item);
            else Object.DestroyImmediate(item);
        }

        private void Define(Dictionary<string, Cue> bank, string name, float seconds, float gain,
            float importance, float interval, Action<SoundSynthesis.CueBuilder> compose)
        {
            uint seed = (uint)(7123 + (orders.Count + field.Count) * 89107);
            var builder = new SoundSynthesis.CueBuilder(seconds, seed);
            compose(builder);
            bank[name] = new Cue { Generated = Clip(name, builder.Finish(), 1), Gain = gain, Importance = importance, Interval = interval };
        }

        private void Combat(string name, float gain, float importance, float interval, float offset = 0)
        {
            var clips = new AudioClip[3];
            for (int i = 0; i < clips.Length; i++)
            {
                string path = "Combat/" + name + i;
                clips[i] = Resources.Load<AudioClip>(path);
                if (clips[i] != null) continue;
                Debug.LogError("Missing combat sound " + path);
                return;
            }
            field.Add(name, new Cue { Variants = clips, Gain = gain, Importance = importance, Interval = interval, Offset = offset });
        }

        private void DefineCues()
        {
            Define(orders, "ui", .14f, .46f, 1.2f, .045f, b =>
            {
                b.Tone(0, .063, 960, 820, .42, .004, 42, .24);
                b.Noise(0, .027, 780, 4800, .30, .002, 72);
            });
            Define(orders, "select", .17f, .44f, 1.25f, .11f, b =>
            {
                b.Tone(0, .09, 725, 930, .36, .006, 26, .19);
                b.Tone(.029, .065, 1480, 1380, .21, .004, 34, .13);
            });
            Define(orders, "order", .24f, .54f, 1.5f, .085f, b =>
            {
                b.Tone(0, .12, 415, 470, .48, .004, 22, .35);
                b.Tone(.057, .105, 700, 705, .37, .006, 20, .21);
                b.Noise(0, .047, 290, 2600, .43, .002, 55);
            });
            Define(orders, "build", .33f, .57f, 1.7f, .13f, b =>
            {
                b.Tone(0, .22, 345, 460, .36, .023, 15, .28);
                b.Tone(.065, .18, 690, 920, .34, .011, 13, .25);
                b.Tone(.125, .15, 980, 1380, .22, .007, 19);
            });
            Define(orders, "error", .38f, .63f, 2.2f, .17f, b =>
            {
                b.Tone(0, .14, 275, 192, .53, .009, 17, .83);
                b.Tone(.12, .17, 247, 155, .49, .009, 15, .67);
                b.Noise(.010, .25, 180, 1020, .31, .008, 14);
            });
            Define(orders, "ping", .69f, .66f, 2.8f, .19f, b =>
            {
                b.Tone(0, .31, 1260, 1090, .54, .016, 11, .20);
                b.Tone(.19, .38, 756, 727, .41, .015, 9, .25);
                b.Tone(.32, .29, 1190, 1090, .16, .011, 11);
            });
            Define(orders, "victory", 2.55f, .76f, 4.4f, 1, b =>
            {
                b.Tone(0, 1.51, 146.8, 146.8, .39, .13, .65, .10);
                b.Tone(.16, 1.43, 220, 220, .29, .11, .90, .29);
                b.Tone(.34, 1.36, 293.7, 293.7, .33, .07, .82, .26);
                b.Tone(.54, 1.43, 370, 370, .30, .043, 1.2, .22);
                b.Tone(.80, 1.63, 554.4, 554.4, .33, .025, 1.6, .35);
                b.Tone(1.205, 1.21, 740, 740, .18, .035, 2.1, .29);
                b.Noise(.13, 1.46, 870, 5100, .16, .52, 1.5);
            });
            Define(orders, "defeat", 2.7f, .75f, 4.4f, 1, b =>
            {
                b.Tone(0, 2.34, 103, 73.4, .48, .11, .57, .30);
                b.Tone(.19, 1.80, 293.7, 261.6, .35, .14, 1.07, .48);
                b.Tone(.56, 1.94, 233.1, 207.7, .31, .19, .67, .37);
                b.Tone(.79, 1.48, 174.6, 146.8, .31, .22, .91, .22);
                b.Noise(0, 1.4, 120, 1300, .35, .24, 1.8);
            });

            Combat("bolt", .51f, 1.5f, .075f);
            Combat("heavybolt", .56f, 1.7f, .09f);
            Combat("shell", .56f, 1.7f, .09f);
            Combat("siege", .62f, 2.2f, .14f);
            Combat("beam", .48f, 1.5f, .075f);
            Combat("heavybeam", .54f, 1.8f, .10f);
            Combat("rocket", .51f, 1.5f, .075f);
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
            Combat("blast", .46f, 1.5f, .12f);
            Combat("splash", .44f, 1.4f, .12f);
            Combat("scorch", .33f, 1f, .085f);
            Combat("shield", .44f, 1.5f, .12f);
            Combat("detonation", .64f, 5f, .80f);

            Define(field, "crash", 1.24f, .69f, 1.75f, .21f, b =>
            {
                b.Tone(0, .64, 601, 71, .56, .044, 4.8, 1.43);
                b.Noise(.04, .88, 210, 3650, .88, .052, 4.8);
                b.Tone(.21, .80, 133, 45, .46, .022, 6.1, .49);
                b.Noise(.24, .65, 42, 960, .66, .012, 6.8);
            });
            Define(field, "teleport", 1.17f, .65f, 2f, .24f, b =>
            {
                b.Tone(0, .64, 84, 388, .45, .12, 3.8, 1.13);
                b.Tone(.13, .86, 410, 770, .51, .076, 4.1, .27);
                b.Tone(.24, .82, 1320, 920, .35, .028, 4.4, .25);
                b.Noise(.14, .90, 330, 6300, .55, .085, 4.1);
            });
            Define(field, "build", .63f, .49f, 1.15f, .24f, b =>
            {
                b.Tone(0, .33, 232, 348, .36, .018, 12, .62);
                b.Tone(.074, .32, 554, 696, .39, .008, 9.8, .33);
                b.Tone(.16, .37, 931, 1044, .24, .006, 10, .18);
                b.Noise(0, .21, 280, 4300, .56, .014, 19);
            });

            Combat("colossus", .62f, 2.95f, .175f);
            Combat("lance", .55f, 2.65f, .21f);
            Combat("cascade", .57f, 2.55f, .28f);
            Combat("eruption", .57f, 2.45f, .21f);
            Combat("collapse", .55f, 2.65f, .33f);
            Combat("fall", .52f, 2.25f, .25f, CrashImpactTime);
        }
    }
}
