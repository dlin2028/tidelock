using UnityEngine;

namespace Tide
{
    public sealed partial class Soundscape
    {
        private sealed class BeamVoice
        {
            public AudioSource Loop;
            public Unit Emitter;
            public Mount Mount;
            public int Started;
            public Heard Sound;
            public float Level;
        }

        // Keep two voices available to the Meridian even during a mass volley.
        private const int BurstVoices = 4;
        private readonly BeamVoice[] beams = new BeamVoice[BurstVoices + 2];
        private AudioClip beamLoop, meridianLoop;

        private void LoadBeams()
        {
            Define(field, "beamStart", .32f, .46f, 2.5f, .05f, b =>
            {
                b.Strike(0, 133, .98, 24);
                b.Noise(0, .19, 730, 7000, .91, .001, 22);
                b.Noise(.007, .28, 64, 1260, 1.47, .008, 8);
            });
            Define(field, "beamEnd", .46f, .40f, 2.2f, .05f, b =>
            {
                b.Strike(0, 236, .67, 32);
                b.Strike(.032, 109, .79, 17);
                b.Noise(.003, .41, 230, 4100, .86, .013, 7);
            });
            Define(field, "meridianStart", .38f, .52f, 2.9f, .05f, b =>
            {
                b.Tone(0, .33, 68, 184, .68, .012, 6, .42);
                b.Tone(.024, .32, 210, 736, .36, .018, 9, .29);
                b.Noise(.013, .25, 340, 5600, 1.07, .004, 13);
            });
            Define(field, "meridianEnd", .56f, .44f, 2.6f, .05f, b =>
            {
                b.Tone(0, .48, 184, 51, .63, .004, 6, .25);
                b.Tone(0, .26, 736, 97, .34, .004, 11);
                b.Noise(.01, .45, 145, 2850, .82, .014, 8);
            });
            beamLoop = Clip("Iskur beam", SoundSynthesis.BeamLoop(), 1);
            meridianLoop = Clip("Floating Meridian laser", SoundSynthesis.BeamLoop(meridian: true), 1);
            for (int i = 0; i < beams.Length; i++)
            {
                var loop = Source(host);
                loop.loop = true;
                loop.priority = 105;
                beams[i] = new BeamVoice { Loop = loop };
            }
        }

        private void UpdateBeams(Game game, Camera camera, double now)
        {
            if (world == null) return;
            foreach (var voice in beams)
            {
                if (voice.Mount == null) continue;
                // A target switch or damage pulse keeps the same start tick.
                if (world.Winner != -1 || !voice.Emitter.Powered || !voice.Mount.BeamEnd.HasValue ||
                    voice.Started != voice.Mount.Sweep.Started)
                {
                    if (voice.Sound.Gain > 0)
                        PlayVoice(field[voice.Loop.clip == meridianLoop ? "meridianEnd" : "beamEnd"],
                            voice.Sound.Gain, voice.Sound.Pan, voice.Loop.pitch, now, voice.Sound.Cutoff);
                    voice.Mount = null;
                    voice.Emitter = null;
                }
                voice.Sound.Gain = 0;
            }

            if (camera && !game.Paused && world.Winner == -1 && Volume > 0)
            {
                foreach (var (source, slot) in world.SweepingBeams)
                {
                    Mount mount = source.Mounts[slot];
                    if (!source.Powered || !mount.BeamEnd.HasValue || !mount.LastGun.Sweeping) continue;
                    if (!Listen(camera, World.CombatMuzzle(source, mount.LastGun), out Heard sound) &&
                        !Listen(camera, mount.BeamPoint(game.Alpha), out sound)) continue;
                    BeamVoice voice = null;
                    bool continuous = mount.LastGun.ContinuousBeam;
                    int capacity = continuous ? beams.Length : BurstVoices;
                    for (int i = 0; i < capacity; i++)
                    {
                        var candidate = beams[i];
                        if (candidate.Mount == mount) { voice = candidate; break; }
                        if (candidate.Mount == null && candidate.Level == 0) voice = candidate;
                    }
                    if (voice == null) continue;
                    voice.Sound = sound;
                    if (voice.Mount == mount) continue;
                    voice.Mount = mount;
                    voice.Emitter = source;
                    voice.Started = mount.Sweep.Started;
                    voice.Loop.clip = continuous ? meridianLoop : beamLoop;
                    voice.Loop.pitch = source.Role == Role.Ark ? .91f : 1.09f;
                    voice.Loop.panStereo = sound.Pan;
                    voice.Loop.Play();
                    // Panning onto an existing beam or resuming a game should not replay its ignition.
                    if (voice.Started >= worldTick)
                        PlayVoice(field[continuous ? "meridianStart" : "beamStart"],
                            sound.Gain, sound.Pan, voice.Loop.pitch, now, sound.Cutoff);
                }
            }

            float delta = Time.unscaledDeltaTime;
            foreach (var voice in beams)
            {
                if (voice.Mount == null && voice.Level == 0) continue;
                voice.Level = Mathf.MoveTowards(voice.Level, voice.Sound.Gain, delta * 9);
                voice.Loop.volume = Mathf.Clamp01(Volume) * voice.Level * .29f;
                voice.Loop.panStereo = Mathf.MoveTowards(voice.Loop.panStereo, voice.Sound.Pan, delta * 4);
                if (voice.Level == 0)
                {
                    voice.Loop.Stop();
                    voice.Mount = null;
                    voice.Emitter = null;
                }
            }
        }

        private void StopBeams()
        {
            foreach (var voice in beams)
            {
                voice.Loop.Stop();
                voice.Loop.volume = voice.Level = 0;
                voice.Mount = null;
                voice.Emitter = null;
            }
        }
    }
}
