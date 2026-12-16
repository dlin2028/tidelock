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

        private readonly BeamVoice[] beams = new BeamVoice[4];
        private AudioClip beamLoop;

        private void LoadBeams()
        {
            Define(field, "beamStart", .32f, .46f, 2.5f, .05f, b =>
            {
                b.Tone(0, .22, 66, 220, .54, .009, 7, .41);
                b.Tone(.024, .24, 275, 660, .33, .013, 9, .37);
                b.Noise(0, .11, 760, 5900, .48, .004, 25);
            });
            Define(field, "beamEnd", .46f, .40f, 2.2f, .05f, b =>
            {
                b.Tone(0, .34, 220, 55, .57, .007, 8, .48);
                b.Tone(0, .18, 660, 115, .26, .004, 14, .33);
                b.Noise(.01, .28, 120, 3100, .45, .019, 11);
            });
            beamLoop = Clip("Iskur beam", SoundSynthesis.BeamLoop(), 1);
            for (int i = 0; i < beams.Length; i++)
            {
                var loop = Source(host);
                loop.clip = beamLoop;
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
                        PlayVoice(field["beamEnd"], voice.Sound.Gain, voice.Sound.Pan, voice.Loop.pitch, now, voice.Sound.Cutoff);
                    voice.Mount = null;
                    voice.Emitter = null;
                }
                voice.Sound.Gain = 0;
            }

            if (camera && !game.Paused && world.Winner == -1 && Volume > 0)
            {
                foreach (var (source, slot) in world.SweepingBeams)
                {
                    if (!source.Powered) continue;
                    Mount mount = source.Mounts[slot];
                    if (!Listen(camera, World.CombatMuzzle(source, mount.LastGun), out Heard sound) &&
                        !Listen(camera, mount.BeamPoint(game.Alpha), out sound)) continue;
                    BeamVoice voice = null;
                    foreach (var candidate in beams)
                    {
                        if (candidate.Mount == mount) { voice = candidate; break; }
                        if (candidate.Mount == null && candidate.Level == 0) voice = candidate;
                    }
                    if (voice == null) continue;
                    voice.Sound = sound;
                    if (voice.Mount == mount) continue;
                    voice.Mount = mount;
                    voice.Emitter = source;
                    voice.Started = mount.Sweep.Started;
                    voice.Loop.pitch = source.Role == Role.Ark ? .91f : 1.09f;
                    voice.Loop.panStereo = sound.Pan;
                    voice.Loop.Play();
                    // Panning onto an existing beam or resuming a game should not replay its ignition.
                    if (voice.Started >= worldTick)
                        PlayVoice(field["beamStart"], sound.Gain, sound.Pan, voice.Loop.pitch, now, sound.Cutoff);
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
