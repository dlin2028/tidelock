using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class World
    {
        readonly HashSet<int> commandSeen = new HashSet<int>();
        int commandOrderStamp;
        int NextOrderStamp()
        {
            unchecked { if (++commandOrderStamp == 0) commandOrderStamp++; }
            return commandOrderStamp;
        }

        internal bool CanSpawnEnemy(int player, int owner) =>
            sandboxSides && Config.Mode == Rule.Sandbox && (uint)player < Config.Seats.Length &&
            (uint)owner < Players.Length && !Players[owner].Out && !Allies(player, owner);

        public void Issue(Command c)
        {
            CancelPreparation();
            if (c == null || c.Player < 0 || c.Player >= Config.Seats.Length || Players[c.Player].Out ||
                c.Ids == null || c.Ids.Length > Config.Cap + 256 || c.Text?.Length > 320 ||
                !IsCoordinate(c.Pos.x) || !IsCoordinate(c.Pos.y) || (uint)c.Kind > (uint)ActionKind.FinishProduction) return;
            Player p = Players[c.Player];
            Vector2 pos = Map.Clamp(c.Pos);
            string text = c.Text ?? "";
            bool recipient = Allies(c.Player, c.Value) && c.Value != c.Player && !Players[c.Value].Out;
            switch (c.Kind)
            {
                case ActionKind.Ping:
                case ActionKind.Chat:
                    Notify(c.Player, text, pos, c.Kind == ActionKind.Ping, c.Kind == ActionKind.Ping && c.Value == 1);
                    return;
                case ActionKind.EndLesson:
                    if (c.Player == 0) Coaching = false;
                    return;
                case ActionKind.Resign: Defeat(c.Player); return;
                case ActionKind.ShareMass:
                case ActionKind.ShareEnergy:
                    if (!recipient || c.Target <= 0) return;
                    var other = Players[c.Value];
                    if (c.Kind == ActionKind.ShareMass)
                    {
                        float amount = Mathf.Clamp(Mathf.Min(p.Mass, c.Target), 0, Mathf.Max(0, other.MassCap - other.Mass));
                        p.Mass -= amount;
                        other.Mass += amount;
                    }
                    else
                    {
                        float amount = Mathf.Clamp(Mathf.Min(p.Energy, c.Target), 0, Mathf.Max(0, other.EnergyCap - other.Energy));
                        p.Energy -= amount;
                        other.Energy += amount;
                    }
                    return;
                case ActionKind.Spawn:
                    if (Config.Mode != Rule.Sandbox || !Specs.TryGetValue(text, out var prototype) ||
                        prototype.Debris || !Allowed(prototype)) return;
                    int owner = c.Player;
                    if (sandboxSides && c.Value != 0)
                    {
                        if (c.Value < 1 || !CanSpawnEnemy(c.Player, c.Value - 1)) return;
                        owner = c.Value - 1;
                    }
                    if (Players[owner].Count < Config.Cap) Add(prototype, owner, pos);
                    return;
                case ActionKind.Build:
                    if (!Specs.TryGetValue(text, out var plan) || !Allowed(plan) || plan.Debris) return;
                    pos = Snap(plan, pos);
                    if (ConflictsWithBuild(c.Player, plan, pos)) return;
                    break;
            }
            Unit target = CommandUsesTarget(c.Kind) ? Get(c.Target) : null;
            bool targetAllied = target != null && Allies(c.Player, target.Owner);
            bool targetHostile = target != null && target.Owner >= 0 && !targetAllied &&
                Seen(c.Player, target) > Visibility.Memory;
            if (!targetHostile && (c.Kind == ActionKind.Attack || c.Kind == ActionKind.Coordinate && c.Target != 0)) return;
            int started = c.Kind == ActionKind.Coordinate ? TeamVolleyTick(c.Player, target, pos) : Tick;
            int formationCount = 0, formationIndex = 0;
            float linePitch = 3.8f;
            if (c.Kind == ActionKind.Move || c.Kind == ActionKind.Formation)
            {
                commandSeen.Clear();
                foreach (int id in c.Ids)
                    if (commandSeen.Add(id) && Get(id) is Unit member && member.Owner == c.Player &&
                        member.Ready && CommandMobile(member) && !CommandRally(member, c.Kind))
                    {
                        formationCount++;
                        linePitch = Mathf.Max(linePitch, member.Def.Radius * 2.4f);
                    }
            }
            commandSeen.Clear();
            for (int i = 0; i < c.Ids.Length; i++)
            {
                Unit u = Get(c.Ids[i]);
                if (u == null || u.Owner != c.Player || !commandSeen.Add(u.Id)) continue;
                switch (c.Kind)
                {
                    case ActionKind.Stop:
                        if (motionStates.TryGetValue(u.Id, out var stopped)) stopped.Stand = u.Pos;
                        u.Orders.Clear(); u.Route.Clear(); u.Rally.Clear(); u.Target = 0; u.NextPath = 0;
                        continue;
                    case ActionKind.Pause: u.Paused = !u.Paused; continue;
                    case ActionKind.Toggle: u.Off = !u.Off; continue;
                    case ActionKind.Repeat: u.Repeat = !u.Repeat; continue;
                    case ActionKind.Priority: u.Priority = Mathf.Clamp(c.Value, 0, 5); foreach (var mount in u.Mounts) mount.Target = 0; continue;
                    case ActionKind.Stance: u.Stance = Mathf.Clamp(c.Value, 0, 2); continue;
                    case ActionKind.Gift:
                        if (recipient && u.Role != Role.Commander && Players[c.Value].Count < Config.Cap) Transfer(u, c.Value);
                        continue;
                    case ActionKind.Edit:
                    case ActionKind.Delete:
                        CommandEdit(u, c, pos);
                        continue;
                    case ActionKind.FinishProduction:
                        if (!u.CanPlan || u.Def.Factory == Branch.None) continue;
                        u.Repeat = false;
                        int keep = u.Upgrade.Length > 0 || u.Enhancing != Enhancement.None ? 0 : 1;
                        if (u.Queue.Count > keep) u.Queue.RemoveRange(keep, u.Queue.Count - keep);
                        continue;
                    case ActionKind.PrioritizeProduction:
                        if (u.CanPlan && u.Def.Factory != Branch.None && c.Value > 1 && c.Value < u.Queue.Count && u.Queue[c.Value] == text)
                        {
                            u.Queue.RemoveAt(c.Value);
                            u.Queue.Insert(Mathf.Clamp(c.Target, 1, u.Queue.Count), text);
                        }
                        continue;
                    case ActionKind.Train:
                    case ActionKind.Upgrade:
                    case ActionKind.Enhance:
                    case ActionKind.RemoveEnhancement:
                    case ActionKind.Ammo:
                    case ActionKind.RemoveProduction:
                        if (u.Ready || (u.CanPlan && c.Kind is ActionKind.Train or ActionKind.RemoveProduction)) EconomicOrder(u, c);
                        continue;
                    case ActionKind.Teleport:
                    case ActionKind.Overcharge:
                    case ActionKind.Missile:
                    case ActionKind.AutoCharge:
                    case ActionKind.Dive:
                    case ActionKind.Cloak:
                    case ActionKind.SelfDestruct:
                        if (u.Ready) SpecialOrder(u, c);
                        continue;
                }
                if (!u.CanPlan || (!u.Ready && !CommandRally(u, c.Kind))) continue;
                bool rally = CommandRally(u, c.Kind);
                if (!CommandCanQueue(u, c, target, targetAllied, targetHostile, rally)) continue;
                var queue = rally ? u.Rally : u.Orders;
                var kind = c.Kind;
                if (kind == ActionKind.Rally)
                    kind = c.Value == (int)ActionKind.Advance ? ActionKind.Advance : c.Value == (int)ActionKind.Patrol ? ActionKind.Patrol : ActionKind.Move;
                // Mixed builder groups share one placement. Only the leading builders replace their queues.
                bool append = c.Append || (reserveBuildOrders && kind == ActionKind.Build && c.Value > 0 && i >= c.Value);
                if (!append)
                {
                    queue.Clear();
                    if (!rally) { u.Route.Clear(); u.Target = 0; u.NextPath = 0; }
                }
                int anchor = CommandUsesTarget(kind) && target != null ? target.Id : 0;
                var point = anchor != 0 ? target.Pos : pos;
                if (!rally && kind == ActionKind.Formation && c.Value >= 2048 && formationCount > 1)
                    point = LineSlot(pos, c.Value, formationIndex++, formationCount, linePitch, u);
                else if (!rally && (kind == ActionKind.Formation || kind == ActionKind.Move) && formationCount > 1)
                {
                    int cols = Mathf.CeilToInt(Mathf.Sqrt(formationCount));
                    int rows = (formationCount + cols - 1) / cols;
                    int slot = formationIndex++;
                    point = Map.Clamp(pos + new Vector2(slot % cols - (cols - 1) * .5f,
                        slot / cols - (rows - 1) * .5f) * Mathf.Max(3.8f, u.Def.Radius * 2.4f));
                }
                if (kind == ActionKind.Formation) kind = ActionKind.Move;
                Vector2 origin = queue.Count > 0 ? queue[queue.Count - 1].Pos : u.Pos;
                queue.Add(new Order { Kind = kind, Pos = point, Target = anchor, Value = c.Value, Text = text,
                    Origin = origin, Started = started, Stamp = NextOrderStamp() });
            }
        }

        static bool CommandMobile(Unit u) => !u.Def.Building && u.Def.Speed > 0 && !u.Def.Debris;

        static bool CommandRally(Unit u, ActionKind kind) => u.Def.Factory != Branch.None &&
            (kind == ActionKind.Rally || u.Def.Building && (kind == ActionKind.Move || kind == ActionKind.Patrol ||
                kind == ActionKind.Advance || kind == ActionKind.Attack || kind == ActionKind.Guard || kind == ActionKind.Formation));

        static bool CommandUsesTarget(ActionKind kind)
        {
            switch (kind)
            {
                case ActionKind.Attack: case ActionKind.Coordinate: case ActionKind.Guard: case ActionKind.Assist:
                case ActionKind.Repair: case ActionKind.Reclaim: case ActionKind.Capture: case ActionKind.Load:
                    return true;
                default: return false;
            }
        }

        bool CommandCanQueue(Unit u, Command c, Unit target, bool allied, bool hostile, bool rally)
        {
            if (CommandUsesTarget(c.Kind) && target == u) return false;
            switch (c.Kind)
            {
                case ActionKind.Rally: return rally;
                case ActionKind.Move: case ActionKind.Advance: case ActionKind.Patrol: case ActionKind.Formation:
                    return rally || CommandMobile(u);
                case ActionKind.Guard: return (rally || CommandMobile(u)) && (allied || c.Target == 0);
                case ActionKind.Attack: case ActionKind.Ground: case ActionKind.Coordinate:
                    return rally || u.Def.Guns.Length > 0 || u.Role == Role.Commander;
                case ActionKind.Build: return CanMake(u, Specs[c.Text]);
                case ActionKind.Assist: return allied && u.Def.Id != "1.cell" && (u.Def.Builder || u.Def.Factory != Branch.None);
                case ActionKind.Repair: return allied && u.Def.Builder;
                case ActionKind.Reclaim: return u.Def.Builder && target != null && target.Role != Role.Commander &&
                    (target.Def.Debris || allied || hostile);
                case ActionKind.Capture: return u.Def.Builder && hostile && !target.Def.Debris && target.Role != Role.Commander;
                case ActionKind.AreaReclaim: return u.Def.Builder;
                case ActionKind.Load:
                    if (!allied) return false;
                    if (Doctrines) return CanCarry(u, target) || CanCarry(target, u);
                    return u.Def.Capacity > 0 && CommandMobile(target) ||
                        target.Def.Capacity > 0 && CommandMobile(u);
                case ActionKind.Unload: case ActionKind.Ferry: return u.Def.Capacity > 0;
                default: return false;
            }
        }

        void CommandEdit(Unit u, Command c, Vector2 pos)
        {
            bool rally = c.Value < 0;
            var orders = rally ? u.Rally : u.Orders;
            int index = rally ? -1 - c.Value : c.Value;
            if (c.Target != 0)
            {
                if (index >= orders.Count || orders[index].Stamp != c.Target)
                    index = orders.FindIndex(order => order.Stamp == c.Target);
            }
            if (index < 0 || index >= orders.Count) return;
            if (c.Kind == ActionKind.Delete) orders.RemoveAt(index);
            else
            {
                var order = orders[index];
                if (order.Target != 0 && order.Kind != ActionKind.AreaReclaim) return;
                if (order.Kind == ActionKind.Build && Specs.TryGetValue(order.Text, out var plan))
                {
                    pos = Snap(plan, pos);
                    if (ConflictsWithBuild(c.Player, plan, pos, order)) return;
                }
                order = order.Copy();
                order.Pos = pos;
                order.Target = 0;
                orders[index] = order;
            }
            if (index < orders.Count)
            {
                int following = c.Kind == ActionKind.Edit ? index + 1 : index;
                if (following < orders.Count)
                    orders[following].Origin = following == 0 ? u.Pos : orders[following - 1].Pos;
            }
            if (!rally && index == 0) { u.Route.Clear(); u.NextPath = 0; }
        }

        static bool IsCoordinate(float x) => x >= -100000 && x <= 100000;
    }
}
