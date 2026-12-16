using System;
using UnityEngine;

namespace Tide
{
    public sealed partial class Soundscape
    {
        internal enum Family { Command, Armor, Scout, Engineer, Support, Wing, Lift, Hull, Deep, Factory, Grid, Bastion }

        internal static Family FamilyOf(Spec unit)
        {
            if (unit.Building)
                return unit.Role switch
                {
                    Role.Factory or Role.Station or Role.Staging => Family.Factory,
                    Role.Extractor or Role.Generator or Role.Hydro or Role.Fabricator or Role.MassStorage or
                    Role.EnergyStorage or Role.Reactor or Role.Radar or Role.Sonar or Role.Omni or
                    Role.Jammer or Role.Stealth => Family.Grid,
                    _ => Family.Bastion
                };
            if (unit.Tier >= 4 || unit.Role is Role.Commander or Role.Walker or Role.Ark or Role.Behemoth) return Family.Command;
            return unit.Role switch
            {
                Role.Engineer => Family.Engineer,
                Role.Shield or Role.Radar or Role.Jammer or Role.Sonar or Role.Stealth or Role.Omni => Family.Support,
                Role.Submarine or Role.MissileSub => Family.Deep,
                Role.FlyingCarrier or Role.Transport or Role.Gunship => Family.Lift,
                Role.Destroyer => Family.Hull,
                _ when unit.Layer == Layer.Air => Family.Wing,
                _ when unit.Layer == Layer.Sub => Family.Deep,
                _ when unit.Layer == Layer.Naval => Family.Hull,
                _ when unit.Role == Role.Scout || unit.Layer == Layer.Hover => Family.Scout,
                _ => Family.Armor
            };
        }

        private sealed class Signature
        {
            public AudioClip Select, Order, Drive;
            public Unit Emitter;
            public float Gain, Pitch, Pan;
        }

        private sealed class Motor
        {
            public AudioSource Source;
            public Signature Sound;
            public float Level;
        }

        private readonly Motor[] motors = new Motor[3];
        private Signature[] signatures;
        private double nextSample;
        private Spec inspecting;

        private void LoadSystems()
        {
            var families = (Family[])Enum.GetValues(typeof(Family));
            signatures = new Signature[families.Length];
            foreach (Family family in families)
            {
                string path = "UnitSystems/" + family.ToString().ToLowerInvariant();
                var sound = new Signature
                {
                    Select = Resources.Load<AudioClip>(path + "Select"),
                    Order = Resources.Load<AudioClip>(path + "Order"),
                    Drive = Resources.Load<AudioClip>(path + "Drive")
                };
                if (!sound.Select || !sound.Order || !sound.Drive) Debug.LogWarning("Incomplete unit sound bank at " + path);
                signatures[(int)family] = sound;
            }
            for (int i = 0; i < motors.Length; i++)
            {
                var source = Source(host);
                source.priority = 160;
                source.loop = true;
                motors[i] = new Motor { Source = source };
            }
        }

        private static float VoicePitch(Spec unit)
        {
            float faction = unit.Faction switch { 1 => 1.055f, 2 => 1.105f, 3 => .94f, _ => 1 };
            return faction * Mathf.Lerp(1.045f, .84f, Mathf.InverseLerp(0, 40, Mathf.Sqrt(Mathf.Max(0, unit.Mass))));
        }

        private void SampleUnit(Camera camera, Unit u, bool selected)
        {
            if (u == null || !u.Powered || u.Paused || u.Def.Debris || u.Owner < 0 || world.Seen(viewer, u) != Visibility.Visible) return;
            Vector3 screen = camera.WorldToViewportPoint(new Vector3(u.Pos.x, u.Y, u.Pos.y));
            float x = 2 * screen.x - 1, y = 2 * screen.y - 1;
            float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
            if (edge >= 1 || screen.z < camera.nearClipPlane || screen.z > camera.farClipPlane) return;

            if (world.AircraftGrounded(u)) return;
            Spec unit = u.Def;
            float speed = Mathf.Clamp01(u.Velocity.magnitude / Mathf.Max(.1f, unit.Speed));
            bool operating = u.Power > .001f;
            float idle = selected ? .10f : unit.Building ? .044f : unit.Layer == Layer.Air ? .065f : .018f;
            float gain = Mathf.Lerp(idle, selected ? .26f : .19f, Mathf.Max(speed, operating ? .85f : 0));
            gain *= Mathf.SmoothStep(0, 1, 1 - edge) * Mathf.InverseLerp(56, 12, camera.orthographicSize);
            Signature sound = signatures[(int)FamilyOf(unit)];
            if (gain < .012f || gain <= sound.Gain || !sound.Drive) return;
            sound.Gain = gain;
            sound.Emitter = u;
            sound.Pan = x * .8f;
            sound.Pitch = VoicePitch(unit) * (.86f + .26f * speed + (operating ? .08f : 0));
        }

        private void SampleMotors(Game game, Camera camera)
        {
            foreach (var sound in signatures) sound.Gain = 0;
            if (inspecting != null)
            {
                var demo = signatures[(int)FamilyOf(inspecting)];
                demo.Emitter = null;
                demo.Gain = .22f;
                demo.Pitch = VoicePitch(inspecting);
                demo.Pan = 0;
            }
            else if (camera && camera.orthographicSize < 56 && !game.Paused)
            {
                for (int i = 0; i < Math.Min(12, game.Selected.Count); i++)
                    SampleUnit(camera, world.Get(game.Selected[i]), true);
                int count = 0;
                foreach (Unit unit in world.Near(game.SoundFocus, Mathf.Clamp(camera.orthographicSize, 9, 24)))
                {
                    SampleUnit(camera, unit, false);
                    if (++count >= 128) break;
                }
            }

            Signature first = null, second = null;
            foreach (var sound in signatures)
            {
                if (sound.Gain <= 0 || !sound.Drive) continue;
                if (first == null || sound.Gain > first.Gain) { second = first; first = sound; }
                else if (second == null || sound.Gain > second.Gain) second = sound;
            }
            foreach (var sound in signatures)
                if (sound != first && sound != second) sound.Gain = 0;
            Engage(first);
            Engage(second);
        }

        private void Engage(Signature sound)
        {
            if (sound == null) return;
            Motor available = null;
            foreach (Motor motor in motors)
            {
                if (motor.Sound == sound) return;
                if (motor.Sound == null) available = motor;
            }
            if (available == null) return;
            available.Sound = sound;
            var source = available.Source;
            source.clip = sound.Drive;
            source.volume = 0;
            source.panStereo = sound.Pan;
            source.pitch = sound.Pitch;
            // A motor is already running when it comes into earshot.
            source.timeSamples = (int)(AudioSettings.dspTime * source.clip.frequency % source.clip.samples);
            source.Play();
        }

        private void UpdateMotors(Game game, Camera camera, double now)
        {
            Spec preview = game.InspectedUnit;
            if (now >= nextSample || preview != inspecting)
            {
                inspecting = preview;
                SampleMotors(game, camera);
                nextSample = now + .1;
            }

            float delta = Time.unscaledDeltaTime;
            foreach (var motor in motors)
            {
                Signature sound = motor.Sound;
                if (sound == null) continue;
                var source = motor.Source;
                if (sound.Emitter != null && world.Seen(viewer, sound.Emitter) != Visibility.Visible)
                    sound.Gain = motor.Level = 0;
                motor.Level = Mathf.MoveTowards(motor.Level, sound.Gain, delta * (sound.Gain == 0 ? 1.1f : .72f));
                if (motor.Level <= 0 && sound.Gain == 0)
                {
                    source.Stop();
                    motor.Sound = null;
                    continue;
                }
                source.volume = Mathf.Clamp01(Volume) * motor.Level;
                source.panStereo = Mathf.MoveTowards(source.panStereo, sound.Pan, delta * 3);
                float response = source.pitch < sound.Pitch ? .58f : .34f;
                source.pitch = Mathf.MoveTowards(source.pitch, sound.Pitch, delta * response);
            }
        }

        private void StopMotors()
        {
            nextSample = 0;
            inspecting = null;
            foreach (var sound in signatures) sound.Emitter = null;
            foreach (var motor in motors)
            {
                motor.Source.Stop();
                motor.Sound = null;
                motor.Level = 0;
            }
        }
    }
}
