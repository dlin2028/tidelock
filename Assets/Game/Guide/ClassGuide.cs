using System.Collections.Generic;

namespace Tide
{
    public partial class Game
    {
        static string ClassSearch(Spec spec)
        {
            var tags = new List<string>();
            foreach (var gun in spec.Guns)
            {
                tags.Add(gun.Kind.ToString());
                if (gun.Debuff != Debuff.None) tags.Add(gun.Debuff.ToString());
                if (gun.Barrels > 1) tags.Add(gun.Linked ? "linked simultaneous" : "alternating");
                if (gun.Salvo > 1) tags.Add("burst");
                if (gun.Splash > 0) tags.Add("area splash");
            }
            return string.Join(" ", tags);
        }

        static string ClassRisk(Spec d)
        {
            if (d.Role == Role.Scout && d.Layer != Layer.Air)
                return "Avoid dead ends. Leave a clear path back to your line so you can draw pursuers into range of your guns.";
            if (d.Capacity > 0) return "Carried units cannot fire or escape if their transport is destroyed.";
            if (d.Builder) return "Construction draws from the same reserves as your production queues. Watch income when several builders are active.";
            if (d.Drain > 0) return "Keep a reserve of energy. A shortage can interrupt support while the army is moving.";
            if (d.Layer == Layer.Air) return "Watch fuel and leave a safe route back to a service pad.";
            return "Keep an escort nearby. This unit can be lost quickly if the rest of the formation pulls ahead.";
        }

        static string WeaponFacts(Gun gun)
        {
            string barrels = gun.Barrels <= 1 ? "" : gun.Linked ? $"{gun.Barrels} linked · " : $"{gun.Barrels} alternating · ";
            string series = gun.Salvo > 1 ? $"{gun.Salvo} × {GuideNumber(gun.Damage)} at {gun.SalvoDelay:0.##} s" :
                $"{GuideNumber(gun.Damage)} damage";
            string area = gun.Splash > 0 ? $" · {GuideDistance(gun.Splash)} splash" : "";
            string effect = gun.Debuff switch
            {
                Debuff.Slow => "speed −22%",
                Debuff.Suppress => "reload time +20%",
                Debuff.Expose => "damage taken +10%",
                Debuff.Corrode => "corrosion",
                _ => ""
            };
            if (effect != "") effect = $" · {effect} for {gun.Duration:0.##} s";
            string min = gun.Min > 0 ? GuideDistance(gun.Min) + "–" : "";
            if (gun.Battery) area += $" · {gun.Range / (gun.Speed * .6f):0.#} s flight at maximum range";
            if (gun.ContinuousBeam)
                return $"Continuous · {GuideNumber(gun.Damage / World.Dt)} damage/s · {min}{GuideDistance(gun.Range)} reach{area}{effect}";
            return $"{barrels}{series} · {gun.Reload:0.##} s reload · {min}{GuideDistance(gun.Range)} reach{area}{effect}";
        }

        string Conditions(Unit unit)
        {
            int now = W.Tick;
            string status = "";
            void Add(int until, string label)
            {
                if (until > now) status += (status == "" ? "" : " · ") + label;
            }
            Add(unit.DriveOfflineUntil, unit.Layer == Layer.Air ? "Engine damaged" : "Drive offline");
            Add(unit.SaturatedUntil, "Shield saturated");
            for (int i = 0; i < unit.Mounts.Length; i++)
                if (unit.Mounts[i]?.DisabledUntil > now) Add(unit.Mounts[i].DisabledUntil, $"Gun {i + 1} offline");
            Add(unit.SlowedUntil, "Slowed");
            Add(unit.ExposedUntil, "Exposed");
            Add(unit.SuppressedUntil, "Suppressed");
            Add(unit.CorrodedUntil, "Corroding");
            return status;
        }
    }
}
