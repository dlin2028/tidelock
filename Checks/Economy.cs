using System;
using System.Globalization;
using UnityEngine;

namespace Tide
{
    public static class Economy
    {
        static readonly Vector2 Home = new Vector2(78.37f, 82.21f);
        static readonly Vector2 Frontier = new Vector2(127, 82);
        static readonly Vector2 Vent = new Vector2(98.25f, 113.6f);

        public static void Run()
        {
            OpeningTimes();
            Streaming();
            PoweredConsumers();
            Capacity();
            DepositsAndRefits();
            IndustrialTransition();
            Raid();
            BuildingSizes();
            BuildReservations();
            FactoryLayout();
            Artillery();
            Cascade();
        }

        static void OpeningTimes()
        {
            CheckTime("mex1", 61, 6);
            CheckTime("gen1", 83, 12.5f);
            CheckTime("land1", 190, 30);
            CheckTime("engineer1", 44, 13);
            CheckTime("tank1", 65, 15);
            CheckTime("scout1", 30, 3);

            void CheckTime(string key, float original, float seconds)
            {
                using var w = Arena();
                var product = w.Specs["0." + key];
                var producer = w.Specs[product.Building ? "0.commander" : "0.land1"];
                var site = product.Role == Role.Extractor ? Home : new Vector2(60, 60);
                var actor = w.Add(producer, 0, site + Vector2.left * 10);
                w.Players[0].Mass = 1200;
                w.Players[0].Energy = 6000;
                Send(w, actor, product.Building ? ActionKind.Build : ActionKind.Train, product, site);
                bool Ready() => w.Units.Exists(u => u.Def == product && u.Ready);
                while (!Ready() && w.Tick * World.Dt < seconds + 1) w.Step(null);
                float elapsed = w.Tick * World.Dt;
                Test.Check("03.05", Ready() && Mathf.Abs(elapsed - seconds) <= World.Dt + .001f
                    && product.ServiceWork == original,
                    $"{product.Name} with {producer.Name} at {N(elapsed)}s, ready {Ready()}, service work {product.ServiceWork}");
            }
        }

        static void Streaming()
        {
            using var w = Arena();
            var p = w.Players[0];
            var yard = Spec(w, Role.Factory, branch: Branch.Land);
            var tank = Spec(w, Role.Tank, branch: Branch.Land);
            var a = w.Add(yard, 0, new Vector2(52, 62));
            var b = w.Add(yard, 0, new Vector2(77, 62));
            p.Mass = .1f; p.Energy = 27;
            Send(w, a, ActionKind.Train, tank);
            Send(w, b, ActionKind.Train, tank);
            w.Step(null);
            float first = a.Project, initial = p.Efficiency;
            bool equal = Near(a.Project, b.Project);
            float massPaid = p.MassSpend * World.Dt, energyPaid = p.EnergySpend * World.Dt;
            Test.Check("03.05 03.06", first > 0 && first < 1 && .1f < tank.Mass && 27 < tank.Energy
                && Near(massPaid, tank.Mass * (a.Project + b.Project)) && Near(energyPaid, tank.Energy * (a.Project + b.Project)),
                $"Two tanks began with 0.10 mass and 27 energy, paying {N(massPaid)} mass and {N(energyPaid)} energy for {N(first * 100)}% work each");
            p.Mass = 30; p.Energy = 0;
            w.Step(null);
            bool energyStopped = Near(a.Project, first) && Near(b.Project, first);
            p.Mass = 0; p.Energy = 100;
            w.Step(null);
            Test.Check("03.01 03.10", energyStopped && Near(a.Project, first) && Near(b.Project, first)
                && a.Queue.Count == 1 && b.Queue.Count == 1,
                $"Removing either reserve stalled two queued projects at {N(first * 100)}%");
            var mex = w.Add(Spec(w, Role.Extractor), 0, Home);
            var gen = w.Add(Spec(w, Role.Generator), 0, new Vector2(99, 53));
            p.Energy = 0;
            w.Step(null);
            float both = a.Project - first, recovered = p.Efficiency;
            Test.Check("03.11 03.12 03.13", equal && Near(a.Project, b.Project) && both > first
                && a.Queue.Count == 1 && b.Queue.Count == 1 && recovered > initial && recovered < 1,
                $"The same projects shared {N(p.MassRate)} mass/s and {N(p.EnergyRate)} energy/s, rising to {N(both * 100)}% work per tick each");
            float oldA = a.Project, oldB = b.Project;
            Send(w, a, ActionKind.Pause);
            w.Step(null);
            float solo = b.Project - oldB;
            Test.Check("03.14 03.21 03.22", a.Paused && Near(a.Project, oldA) && solo > both * 1.85f
                && p.Efficiency > recovered && Near(solo / (yard.Power * World.Dt / tank.Work), p.Efficiency),
                $"Pausing one factory held its slot, doubled the other's work to {N(solo * 100)}% per tick, and raised build speed from {N(recovered * 100)}% to {N(p.Efficiency * 100)}%");
            w.Remove(a); w.Remove(b);
            float m = p.Mass, e = p.Energy;
            Advance(w, 10);
            Test.Check("03.02 03.04", Near(p.MassRate, mex.Def.MassIn) && Near(p.EnergyRate, gen.Def.EnergyIn)
                && Near(p.Mass - m, p.MassRate) && Near(p.Energy - e, p.EnergyRate - mex.Def.Drain),
                $"Ten 0.1-second ticks supplied {N(p.Mass - m)} mass and {N(p.Energy - e)} energy, matching income per second");
            var engineer = w.Add(Spec(w, Role.Engineer), 0, new Vector2(64, 62));
            p.Mass = 200; p.Energy = 300;
            var site = Start(w, engineer, gen.Def, new Vector2(70, 62));
            float progress = site?.Progress ?? 0;
            if (site != null) Send(w, site, ActionKind.Pause);
            Advance(w, 4);
            float paused = site?.Progress ?? 0, pausedSpend = p.EnergySpend;
            if (site != null) Send(w, site, ActionKind.Pause);
            w.Step(null);
            Test.Check("03.15", site != null && progress > 0 && Near(progress, paused) && Near(pausedSpend, mex.Def.Drain) && site.Progress > paused,
                $"Pausing the foundation held {N(paused * 100)}% and zero energy spend, then work resumed to {N((site?.Progress ?? 0) * 100)}%");
        }

        static void PoweredConsumers()
        {
            using var w = Arena(fog: true);
            var p = w.Players[0];
            var radar = w.Add(Spec(w, Role.Radar), 0, new Vector2(68, 65));
            var shield = w.Add(Spec(w, Role.Shield, 2, building: true), 0, new Vector2(78, 65));
            var fab = w.Add(Spec(w, Role.Fabricator, 2), 0, new Vector2(88, 65));
            var contact = w.Add(w.Find(1, Role.Wall), 2, new Vector2(186, 65));
            shield.Shield = 0;
            Advance(w, 3);
            bool dark = !radar.Powered && w.Seen(0, contact) < Visibility.Unknown;
            bool noShield = !shield.Powered && shield.Shield == 0;
            bool noFab = !fab.Powered && p.MassRate == 0;
            w.Add(Spec(w, Role.Generator, 3), 0, new Vector2(100, 50));
            Advance(w, 52);
            float charge = shield.Shield, spend = p.EnergySpend;
            Test.Check("03.17", dark && radar.Powered && w.Seen(0, contact) >= Visibility.Unknown,
                $"The out-of-vision target was hidden during a blackout and became {w.Seen(0, contact)} with power");
            Test.Check("03.18", noShield && shield.Powered && charge > 0,
                $"The shield stayed at zero in blackout and recharged {N(charge)} points after the five-second restart");
            Test.Check("03.03 03.19 04.08", noFab && fab.Powered && Near(p.MassRate, fab.Def.MassIn)
                && Near(spend, radar.Def.Drain + shield.Def.Drain + fab.Def.Drain)
                && Near(p.Energy, Mathf.Min(p.EnergyCap, (p.EnergyRate - spend) * 52 * World.Dt)),
                $"Radar, shield and fabrication spent {N(spend)} energy/s, and fabrication converted power into {N(p.MassRate)} mass/s");
            Send(w, fab, ActionKind.Toggle);
            w.Step(null);
            Test.Check("03.16", !fab.Powered && p.MassRate == 0 && Near(spend - p.EnergySpend, fab.Def.Drain),
                $"Disabling fabrication saved {N(spend - p.EnergySpend)} energy/s and stopped its mass output");
        }

        static void Capacity()
        {
            using var w = Arena();
            var p = w.Players[0];
            var ally = w.Players[1];
            var enemy = w.Players[2];
            w.Config.Share = false;
            w.Add(Spec(w, Role.Extractor), 0, Home);
            w.Add(Spec(w, Role.Generator), 0, new Vector2(98, 64));
            w.Step(null);
            float capM = p.MassCap, capE = p.EnergyCap;
            p.Mass = capM; p.Energy = capE;
            w.Step(null);
            float lostM = p.OverflowMass, lostE = p.OverflowEnergy;
            Test.Check("03.07 03.08", Near(p.Mass, capM) && Near(p.Energy, capE)
                && Near(lostM, p.MassRate * World.Dt) && Near(lostE, (p.EnergyRate - p.EnergySpend) * World.Dt),
                $"At caps of {N(capM)} mass and {N(capE)} energy, a tick discarded {N(lostM)} mass and {N(lostE)} energy");
            Gift(w, ActionKind.ShareMass, 1, 73);
            Gift(w, ActionKind.ShareEnergy, 1, 169);
            Gift(w, ActionKind.ShareMass, 2, 85);
            bool manual = Near(ally.Mass, 73) && Near(ally.Energy, 169)
                && Near(capM - p.Mass, 73) && Near(capE - p.Energy, 169);
            w.Config.Share = true;
            p.Mass = capM; p.Energy = capE;
            w.Step(null);
            Test.Check("03.09", manual && Near(ally.Mass - 73, lostM) && Near(ally.Energy - 169, lostE)
                && enemy.Mass == 0 && enemy.Energy == 0,
                $"After gifts and overflow the ally held {N(ally.Mass)} mass and {N(ally.Energy)} energy, with no enemy transfer");
            w.Config.Share = false;
            var eng = Spec(w, Role.Engineer);
            var a = w.Add(eng, 0, new Vector2(51, 61));
            var b = w.Add(eng, 0, new Vector2(60, 66));
            var mass = Spec(w, Role.MassStorage);
            var energy = Spec(w, Role.EnergyStorage);
            Send(w, a, ActionKind.Build, mass, new Vector2(46, 63));
            Send(w, b, ActionKind.Build, energy, new Vector2(64, 70));
            Advance(w, 520);
            p.Mass = capM + 100; p.Energy = capE + 200;
            w.Step(null);
            Test.Check("03.20", Near(p.MassCap, capM + mass.MassStore + 2 * eng.MassStore) && Near(p.EnergyCap, capE + energy.EnergyStore)
                && p.Mass > capM && p.Energy > capE && p.OverflowMass == 0 && p.OverflowEnergy == 0,
                $"Constructed depots raised caps to {N(p.MassCap)} mass and {N(p.EnergyCap)} energy and retained reserves above the old limits");
        }

        static void DepositsAndRefits()
        {
            using var w = Arena();
            var p = w.Players[0];
            p.Mass = 650; p.Energy = 6000;
            var worker = w.Add(Spec(w, Role.Engineer), 0, Home + Vector2.left * 8);
            var mex = Spec(w, Role.Extractor);
            var snap = w.Snap(mex, Home + Vector2.up * 4);
            bool fixedSite = !w.CanPlace(mex, Home + Vector2.up * 4) && snap == Home;
            Send(w, worker, ActionKind.Build, mex, Home + Vector2.up * 4);
            Advance(w, 160);
            var a = At(w, mex, Home);
            float early = p.MassRate;
            Send(w, worker, ActionKind.Build, mex, Frontier + Vector2.left * 3);
            Advance(w, 330);
            float doubled = p.MassRate;
            Test.Check("04.01 04.02", fixedSite && a != null && !w.CanPlace(mex, Home) && At(w, mex, Frontier) != null
                && Near(early, mex.MassIn) && Near(doubled, early * 2),
                $"The first extractor snapped to {N(snap.x)}, {N(snap.y)} and a second deposit raised income from {N(early)} to {N(doubled)} mass/s");
            var hydro = Spec(w, Role.Hydro);
            bool ventOnly = !w.CanPlace(hydro, Home) && w.Snap(hydro, Vent + Vector2.up * 4) == Vent;
            Send(w, worker, ActionKind.Build, hydro, Vent + Vector2.up * 4);
            Advance(w, 1000);
            float hydroYield = p.EnergyRate;
            Test.Check("04.06", ventOnly && At(w, hydro, Vent) != null && Near(hydroYield, hydro.EnergyIn),
                $"Hydro on its required vent supplied {N(hydroYield)} energy/s");

            if (a == null)
            {
                Test.Missing("04.03 04.04 04.10", "No first extractor completed for an in-place upgrade");
            }
            else
            {
                int id = a.Id;
                // Hold the full 225-second payback without losing overflow.
                for (int i = 0; i < 4; i++)
                    w.Add(Spec(w, Role.MassStorage), 0, new Vector2(28 + i * 6, 160));
                p.Mass = 900;
                Send(w, a, ActionKind.Upgrade);
                float cost = 0;
                for (int i = 0; i < 950 && a.Def.Tier == 1; i++)
                {
                    w.Step(null);
                    cost += p.MassSpend * World.Dt;
                }
                w.Step(null);
                float mid = p.MassRate, reserve = p.Mass, cumulative = 0;
                int ticks = 0;
                while (cumulative + .01f < cost && ticks < 2300)
                {
                    w.Step(null);
                    cumulative += (p.MassRate - doubled) * World.Dt;
                    ticks++;
                }
                float realised = p.Mass - reserve - doubled * ticks * World.Dt;
                Test.Check("04.10", Mathf.Abs(cost - 900) < .1f && mid == 8 && Mathf.Abs(ticks - 2250) <= 1
                    && realised + .15f >= cost && realised - cost < (mid - doubled) * World.Dt + .15f,
                    $"The paid Tier II upgrade cost {N(cost)} mass and repaid {N(realised)} extra mass after {N(ticks * World.Dt)} seconds");
                p.Mass = 1200;
                Send(w, a, ActionKind.Upgrade);
                Advance(w, 4600);
                Test.Check("04.03 04.04", ReferenceEquals(w.Get(id), a) && a.Pos == Home && a.Def.Tier == 3
                    && mid > doubled && p.MassRate > mid,
                    $"Extractor ID {id} remained on its deposit and raised total income from {N(doubled)} through {N(mid)} to {N(p.MassRate)} mass/s at Tier {a.Def.Tier}");
            }
            float before = p.EnergyRate;
            float[] outputs = new float[3];
            for (int tier = 1; tier <= 3; tier++)
            {
                var gen = Spec(w, Role.Generator, tier);
                w.Add(gen, 0, new Vector2(60 + 12 * tier, 139));
                outputs[tier - 1] = gen.EnergyIn;
            }
            w.Step(null);
            Test.Check("04.07", outputs[0] > 0 && outputs[1] > outputs[0] && outputs[2] > outputs[1]
                && Near(p.EnergyRate - before, outputs[0] + outputs[1] + outputs[2]),
                $"The three operating generator tiers supplied {N(outputs[0])}, {N(outputs[1])}, and {N(outputs[2])} energy/s");
        }

        static void IndustrialTransition()
        {
            using var w = Arena(faction: 3);
            var p = w.Players[0];
            p.Energy = 200;
            var worker = w.Add(Spec(w, Role.Engineer, 3, Branch.Land), 0, new Vector2(151, 110));
            var mex = w.Add(Spec(w, Role.Extractor), 0, Home);
            w.Step(null);
            float territorial = p.MassRate;
            for (int i = 0; i < 5; i++)
                w.Add(Spec(w, Role.Generator, 3), 0, new Vector2(46 + 10 * i, 149));
            var fab = Spec(w, Role.Fabricator, 3);
            for (int i = 0; i < 7; i++)
                w.Add(Spec(w, Role.MassStorage), 0, new Vector2(30 + i * 6, 185));
            p.Mass = 4000;
            Send(w, worker, ActionKind.Build, fab, new Vector2(141, 110));
            Advance(w, 1600);
            var firstFab = At(w, fab, new Vector2(141, 110));
            float localIndustry = p.MassRate;
            for (int i = 0; i < 3; i++)
                w.Add(fab, 0, new Vector2(55 + 10 * i, 169));
            w.Remove(mex);
            w.Step(null);
            float independent = p.MassRate;
            Test.Check("04.09 04.11", territorial > 0 && firstFab != null && localIndustry > territorial
                && independent >= fab.MassIn * 4 - .01f,
                $"Mass income moved from {N(territorial)} territorial to {N(localIndustry)} with the first factory, then reached {N(independent)}/s with no extractors");
            var station = Spec(w, Role.Station, 3);
            var hearth = Spec(w, Role.Reactor, 4);
            var site = w.Snap(hearth, new Vector2(162, 110));
            var offset = Vector2.up * w.SiteSpacing(hearth, station);
            w.Add(station, 0, site - offset);
            w.Add(station, 0, site + offset);
            p.Mass = 0; p.Energy = 0;
            var foundation = Start(w, worker, hearth, site);
            float initialWork = foundation?.Progress ?? 0;
            Advance(w, 41000);
            Test.Check("04.14", foundation != null && foundation.Ready && initialWork > 0 && hearth.Tier == 4
                && Near(p.MassRate - independent, hearth.MassIn) && p.EnergyRate >= hearth.EnergyIn && p.MassCap > 1200 && p.EnergyCap > 6000,
                $"The experimental Living Hearth began at empty reserves with {N(initialWork * 100)}% work, completed, and supplied {N(p.MassRate - independent)} additional mass/s");
        }

        static void Raid()
        {
            using var w = Arena();
            var p = w.Players[0];
            var spec = Spec(w, Role.Extractor);
            var mex = w.Add(spec, 0, Home);
            w.Add(spec, 0, Frontier);
            w.Add(Spec(w, Role.Generator), 0, new Vector2(98, 64));
            var enemy = w.Add(w.Find(1, Role.Tank, 1, Branch.Land), 2, Home + new Vector2(18, 0));
            w.Step(null);
            float before = p.MassRate;
            Send(w, enemy, ActionKind.Attack, target: mex.Id);
            for (int i = 0; i < 290 && !mex.Dead; i++)
                w.Step(null);
            w.Step(null);
            float after = p.MassRate;
            Test.Check("04.12", mex.Dead && w.Players[2].Kills > 0 && Near(before - after, spec.MassIn),
                $"A targeted hostile tank raid destroyed the extractor and cut income from {N(before)} to {N(after)} mass/s");
            w.Remove(enemy);
            Unit wreck = null;
            foreach (var u in w.Near(Home, 1))
                if (u.Role == Role.Wreck && u.Salvage > 0) wreck = u;
            float salvage = wreck?.Salvage ?? 0, reclaimed = p.Reclaimed;
            p.Mass = 0; p.Energy = 400;
            var engineer = w.Add(Spec(w, Role.Engineer), 0, Home + Vector2.down * 8);
            Send(w, engineer, ActionKind.Build, spec, Home);
            Advance(w, 260);
            var replacement = At(w, spec, Home);
            Test.Check("04.13", wreck != null && wreck.Dead && replacement != null && replacement.Ready
                && Near(p.Reclaimed - reclaimed, salvage) && Near(p.MassRate, before),
                $"The replacement recovered {N(p.Reclaimed - reclaimed)} mass from its own footprint and restored income to {N(p.MassRate)}/s");
        }

        static void BuildReservations()
        {
            using var w = Arena();
            var a = w.Add(Spec(w, Role.Engineer), 0, new Vector2(42, 52));
            var b = w.Add(a.Def, 0, new Vector2(48, 52));
            var gen = Spec(w, Role.Generator);
            var site = new Vector2(48, 60);
            var next = site + Vector2.right * w.SiteSpacing(gen, gen);
            Send(w, a, ActionKind.Build, gen, site);
            Send(w, b, ActionKind.Move, point: next);
            var move = b.First;
            Send(w, b, ActionKind.Build, gen, site + Vector2.one * 2);
            w.Issue(new Command { Kind = ActionKind.Build, Ids = new[] { a.Id }, Text = gen.Id, Pos = site, Append = true });
            bool rejected = b.First == move && a.Orders.Count == 1;
            Send(w, b, ActionKind.Build, gen, next);
            Send(w, b, ActionKind.Edit, point: site);
            bool protectedSite = b.First.Pos == next;
            var shifted = next + Vector2.up * 2;
            Send(w, b, ActionKind.Edit, point: shifted);
            Test.Check("22.07", rejected && protectedSite && b.First.Pos == shifted,
                "A duplicate and a diagonal overlap preserved both queues. An adjacent plan could move within its own footprint only.");
            Send(w, b, ActionKind.Delete);
            w.Issue(new Command { Kind = ActionKind.Build, Ids = new[] { b.Id, a.Id }, Text = gen.Id, Pos = next, Value = 1 });
            Test.Check("22.12", a.Orders.Count == 2 && b.Orders.Count == 1 && a.Orders[1].Pos == b.First.Pos,
                "Deleting a plan released its site for one shared command with mixed append and replace behavior.");
        }

        static void BuildingSizes()
        {
            using var w = Arena();
            bool correct = true;
            foreach (var d in w.Specs.Values)
            {
                if (!d.Building) continue;
                int expected = d.Role switch
                {
                    Role.Factory => 4,
                    Role.Extractor or Role.MassStorage or Role.EnergyStorage => 2,
                    Role.Generator => d.Tier == 1 ? 2 : 4,
                    Role.Fabricator => d.Tier == 2 ? 2 : 4,
                    _ => 0
                };
                if (expected > 0) correct &= BuildingGrid.Cells(w.SiteRadius(d)) == expected;
            }
            Test.Check("07.05", correct, "Factory, storage, extractor, generator and fabricator sizes across all factions and tiers.");
        }

        static void FactoryLayout()
        {
            using var w = Arena();
            var p = w.Players[0];
            p.Mass = 1100; p.Energy = 5500;
            w.Map.Deposits[0].Pos = BuildingGrid.Center(Home, BuildingGrid.DepositRadius(DepositKind.Mass));
            var extractor = w.Add(Spec(w, Role.Extractor), 0, Home);
            var yard = Spec(w, Role.Factory, branch: Branch.Land);
            Vector2 site = extractor.Pos + Vector2.right * (3 * BuildingGrid.Cell);
            bool fits = w.CanPlace(yard, site) && !w.CanPlace(yard, site - Vector2.right * BuildingGrid.Cell);
            var compact = w.Add(yard, 0, site);
            var plain = w.Add(yard, 0, new Vector2(140, 58));
            var gen = Spec(w, Role.Generator);
            float spacing = w.SiteSpacing(yard, gen);
            Vector2 attached = compact.Pos + Vector2.right * spacing;
            Vector2 snapped = w.Snap(gen, attached + new Vector2(.02f, .02f));
            Test.Check("07.05", fits && BuildingGrid.Cells(w.SiteRadius(yard)) == 4
                && BuildingGrid.Cells(w.SiteRadius(extractor.Def)) == 2 && BuildingGrid.Cells(w.SiteRadius(gen)) == 2
                && w.CanPlace(gen, snapped) && !w.CanPlace(gen, snapped - Vector2.right * BuildingGrid.Cell),
                "A 4×4 factory fits between a 2×2 extractor and a 2×2 generator with no gap. One cell of overlap blocks placement.");
            var east = w.Add(gen, 0, snapped);
            var north = w.Add(gen, 0, w.Snap(gen, compact.Pos + Vector2.up * spacing));
            var vault = Spec(w, Role.EnergyStorage);
            w.Add(vault, 0, w.Snap(vault, east.Pos + Vector2.right * w.SiteSpacing(gen, vault)));
            var mass = Spec(w, Role.MassStorage);
            float offset = w.SiteSpacing(extractor.Def, mass);
            var m1 = w.Add(mass, 0, w.Snap(mass, extractor.Pos + Vector2.left * offset));
            var m2 = w.Add(mass, 0, w.Snap(mass, extractor.Pos + Vector2.down * offset));
            var gap = w.Add(gen, 0, plain.Pos + Vector2.right * (spacing + BuildingGrid.Cell));
            var corner = w.Add(gen, 0, plain.Pos + new Vector2(spacing, spacing));
            var tank = Spec(w, Role.Tank, branch: Branch.Land);
            Send(w, plain, ActionKind.Train, tank);
            w.Step(null);
            float plainMass = p.MassSpend * World.Dt / plain.Project;
            float plainEnergy = (p.EnergySpend - extractor.Def.Drain) * World.Dt / plain.Project;
            bool noEdge = plain.DiscountEnergy == 0 && w.AdjacencyEdge(plain, gap) == 0 && w.AdjacencyEdge(plain, corner) == 0;
            Send(w, plain, ActionKind.Pause);
            Send(w, compact, ActionKind.Train, tank);
            w.Step(null);
            float compactMass = p.MassSpend * World.Dt / compact.Project;
            float compactEnergy = (p.EnergySpend - extractor.Def.Drain) * World.Dt / compact.Project;
            float stacked = compact.DiscountEnergy;
            float upMass = extractor.MassBonus, upEnergy = east.EnergyBonus;
            float wide = w.AdjacencyEdge(east, compact), narrow = w.AdjacencyEdge(compact, east);
            float twoStores = p.MassRate;
            Send(w, north, ActionKind.Toggle);
            Send(w, m2, ActionKind.Toggle);
            w.Step(null);
            float single = compact.DiscountEnergy, oneStore = p.MassRate;
            Test.Check("07.01 07.02 07.08", plainMass > compactMass && plainEnergy > compactEnergy
                && Near(compactMass, tank.Mass * (1 - compact.DiscountMass)) && Near(stacked, .03126f) && Near(compact.DiscountMass, .075f),
                $"The compact factory paid {N(compactMass)} instead of {N(plainMass)} mass and {N(compactEnergy)} instead of {N(plainEnergy)} energy per tank");
            Test.Check("04.05 07.03 07.04 07.09", upMass > 0 && upEnergy > 0 && twoStores > extractor.Def.MassIn
                && upMass > extractor.MassBonus && w.AdjacencyEdge(extractor, m1) > 0,
                $"The extraction block added {N(upMass)} mass/s and the power bank added {N(upEnergy)} energy/s to its adjacent plant");
            Test.Check("07.05 07.06 07.13", noEdge && Near(snapped.x, attached.x) && Near(snapped.y, attached.y)
                && Near(wide, 1) && Near(narrow, .5f),
                $"A full narrow plant edge covered {N(narrow * 100)}% of a factory edge; a corner and a one-cell gap gave no bonus");
            Test.Check("07.07", single > 0 && oneStore > extractor.Def.MassIn && Near(stacked, 2 * single)
                && Near(twoStores - extractor.Def.MassIn, 2 * (oneStore - extractor.Def.MassIn)),
                $"Two powered edges saved {N(stacked * 100)}% energy versus {N(single * 100)}% with one, and two vaults gave double the extraction boost");
        }

        static void Artillery()
        {
            using var w = Arena(size: 500);
            w.Add(w.Specs["3.reactor4"], 0, new Vector2(340, 340));
            var gun = Spec(w, Role.Artillery, 3, building: true);
            var a = w.Add(gun, 0, new Vector2(65, 64));
            var b = w.Add(gun, 0, new Vector2(120, 64));
            var generator = Spec(w, Role.Generator);
            w.Add(generator, 0, a.Pos + Vector2.right * w.SiteSpacing(gun, generator));
            Send(w, a, ActionKind.Ground, point: a.Pos + Vector2.up * 330);
            Send(w, b, ActionKind.Ground, point: b.Pos + Vector2.up * 330);
            for (int i = 0; i < 300 && b.Mounts[0].Fired < 0; i++) w.Step(null);
            float shortReload = a.Mounts[0].Cooldown, fullReload = b.Mounts[0].Cooldown;
            Test.Check("07.10", shortReload > 0 && fullReload > shortReload && Near(fullReload, gun.Guns[0].Reload)
                && Near(shortReload, fullReload * (1 - a.ReloadDiscount)),
                $"After identical ground fire the powered edge gave a {N(shortReload)}-second reload versus {N(fullReload)} seconds in isolation");
        }

        static void Cascade()
        {
            using var w = Arena();
            var gen = Spec(w, Role.Generator);
            var a = w.Add(gen, 0, new Vector2(45, 140));
            var b = w.Add(gen, 0, new Vector2(49, 140));
            var c = w.Add(gen, 0, new Vector2(53, 140));
            var isolated = w.Add(gen, 0, new Vector2(65, 140));
            var yard = Spec(w, Role.Factory, branch: Branch.Land);
            var factory = w.Add(yard, 0, b.Pos + Vector2.up * w.SiteSpacing(gen, yard));
            w.Step(null);
            float atRisk = factory.DiscountEnergy, before = w.Players[0].EnergyRate;
            w.Hit(b, b.HP - 20);
            w.Hit(c, c.HP - 20);
            w.Hit(isolated, isolated.HP - 20);
            w.Hit(a, a.HP + 1);
            Advance(w, 2);
            Test.Check("07.11 07.12", a.Dead && b.Dead && c.Dead && !isolated.Dead && Near(isolated.HP, 20)
                && atRisk > 0 && factory.DiscountEnergy == 0 && Near(w.Players[0].EnergyRate, gen.EnergyIn),
                $"Clustered generators gave the factory {N(atRisk * 100)}% savings; a chain killed three and cut generation from {N(before)} to {N(w.Players[0].EnergyRate)}/s, while the equally damaged isolated plant survived");
        }

        static World Arena(bool fog = false, int faction = 0, int size = 250)
        {
            const int width = 21;
            var map = new CustomMap
            {
                Size = size, Resolution = width, Heights = new float[width * width],
                Starts = new[] { new Vector2(28, 32), new Vector2(30, 212), new Vector2(211, 32) },
                Rocks = Array.Empty<Vector2>(), Trees = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>()
            };
            for (int i = 0; i < map.Heights.Length; i++) map.Heights[i] = 2;
            var w = new World(new Setup
            {
                Map = MapKind.Custom, Custom = JsonUtility.ToJson(map), Mode = Rule.Sandbox, Army = 0,
                Fog = fog, StartMass = 0, StartEnergy = 0,
                Seats = new[] { new Seat { Faction = faction }, new Seat { Faction = faction, Spawn = 1 },
                    new Seat { Faction = 1, Spawn = 2, Team = 1 } }
            });
            foreach (var u in w.Units) w.Remove(u);
            w.Map.Deposits.Clear();
            w.Map.Deposits.Add(new Deposit { Pos = Home });
            w.Map.Deposits.Add(new Deposit { Pos = Frontier });
            w.Map.Deposits.Add(new Deposit { Pos = Vent, Kind = DepositKind.Hydro });
            return w;
        }

        static Spec Spec(World w, Role role, int tier = 1, Branch branch = Branch.None, bool building = false)
        {
            int faction = w.Players[0].Seat.Faction;
            foreach (var d in w.Specs.Values)
                if (d.Faction == faction && d.Role == role && d.Tier == tier && (!building || d.Building)
                    && (branch == Branch.None || d.Factory == branch || d.MadeAt == branch))
                    return d;
            throw new InvalidOperationException($"Fixture blueprint unavailable for {role} T{tier}");
        }

        static Unit Start(World w, Unit worker, Spec d, Vector2 point)
        {
            Send(w, worker, ActionKind.Build, d, point);
            w.Step(null);
            return w.Get(worker.First?.Target ?? 0);
        }

        static Unit At(World w, Spec d, Vector2 point)
        {
            foreach (var u in w.Near(point, 1))
                if (u.Def == d && u.Ready) return u;
            return null;
        }

        static void Send(World w, Unit actor, ActionKind kind, Spec d = null, Vector2 point = default, int target = 0)
        {
            w.Issue(new Command { Player = actor.Owner, Ids = new[] { actor.Id }, Kind = kind,
                Text = d?.Id ?? "", Pos = point, Target = target });
        }

        static void Gift(World w, ActionKind kind, int recipient, int amount)
        {
            w.Issue(new Command { Player = 0, Kind = kind, Value = recipient, Target = amount });
        }

        static void Advance(World w, int ticks)
        {
            for (int i = 0; i < ticks; i++) w.Step(null);
        }

        static bool Near(float a, float b) => Mathf.Abs(a - b) <= .005f;
        static string N(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
