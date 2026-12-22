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

        private const int BurstVoices = 4;
        private readonly BeamVoice[] beams = new BeamVoice[BurstVoices + 2];
        private AudioClip beamLoop, meridianLoop;

        private void LoadBeams()
        {
            Define(field, "beamStart", .46f, 2.5f, .05f);
            Define(field, "beamEnd", .40f, 2.2f, .05f);
            Define(field, "meridianStart", .52f, 2.9f, .05f);
            Define(field, "meridianEnd", .44f, 2.6f, .05f);
            beamLoop = LoadSound("Field/beamLoop");
            meridianLoop = LoadSound("Field/meridianLoop");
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
