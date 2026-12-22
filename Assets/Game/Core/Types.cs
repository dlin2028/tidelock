using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public enum Role { Commander, Engineer, Scout, Tank, Heavy, Artillery, AA, Shield, Radar, Transport, Fighter, Bomber, Gunship, TorpedoBomber, Frigate, Destroyer, Cruiser, Battleship, Battlecruiser, Submarine, MissileSub, Carrier, Extractor, Generator, Hydro, Fabricator, MassStorage, EnergyStorage, Factory, Station, Staging, Sonar, Omni, Jammer, Stealth, Wall, Turret, Torpedo, Interceptor, Silo, AntiNuke, Walker, Behemoth, FlyingCarrier, Ark, Supergun, Reactor, Missile, Rock, Tree, Wreck }
    public enum Layer { Land, Air, Naval, Sub, Amphibious, Hover }
    public enum Branch { None, Land, Air, Naval }
    [Flags] public enum Targets { None=0, Ground=1, Air=2, Sea=4, Sub=8, Surface=5, All=15 }
    public enum Debuff { None, Slow, Suppress, Expose, Corrode }
    public enum ShotKind { Bolt, Shell, Rocket, Torpedo, Bomb, Beam, Disruptor, Tractor, Tactical, Nuke, AntiMissile, AntiTorpedo, AntiNuke }
    // Commands and enhancements keep their serialized IDs when entries are retired.
    public enum ActionKind { Move, Attack, Advance, Patrol, Guard, Assist, Repair, Reclaim, Capture, Load, Unload, Ferry, Stop, Pause, SelfDestruct, Ground, Build, Train, Upgrade, Enhance, RemoveEnhancement, Missile, Ammo, Overcharge=24, AutoCharge, Toggle, Dive, Repeat, Stance, Priority, Edit, Delete, RemoveProduction, Gift, ShareMass, ShareEnergy, Ping, Chat, Resign, Spawn, Rally, AreaReclaim, Formation, Coordinate, Cloak, EndLesson, PrioritizeProduction, FinishProduction }
    public enum Enhancement { None, Engineering, Industry, Range, Damage, Shield, Regen, Stealth, Resource=10, Missile, Torpedo, Special }
    public enum Visibility { Hidden, Memory, Unknown, Tracked, Visible }
    public enum Rule { Assassination, Supremacy, Annihilation, Sandbox, Survival, Scenario=6 }
    public enum Inheritance { FullShare, UntilDeath, Destroy }
    // Serialized chart IDs. Keep these stable for replays and the multiplayer service.
    public enum MapKind
    {
        Estuary, Islands, Strait, Highlands, Desert, Scarcity, Frontier, Bounty, Delta,
        Archipelago, Team, Survival, Asymmetric, Procedural, Custom,
        Ares, Nix, Pelagos, Umbra, Viridia, RandomPlanet,
        Neris, Vela, Kestrel, Bastion
    }
    public enum StartFormation { Automatic, Clustered, Spread, Random, Custom }
    public enum TerrainStyle { Random, Continents, Islands, Mountains, Rivers, Plateaus, Mixed }
    public enum Biome { Random, Temperate, Desert, Volcanic, Frozen, Tropical, Lunar }
    public enum MapSymmetry { Automatic, Rotational, Mirrored, Asymmetric }
    public enum MountainDensity { Normal, Low, High, Extreme }
    public enum ResourceDensity { Normal, Scarce, Rich, Abundant }
    public enum OpeningMass { Automatic, Four, Five, Six }
    public enum ReclaimDensity { Normal, None, Low, High, Extreme }
    public enum Chokepoints { Balanced, Open, Restricted }
    public enum SceneryStyle { Automatic, Forest, Boulders, Ruins, Battlefield }
    public enum SeabedResources { Automatic, Disabled, Enabled }

    [Serializable]
    public struct GenerationSettings
    {
        public TerrainStyle Terrain;
        public Biome Biome;
        public int WaterPercent;
        public MountainDensity Mountains;
        public ResourceDensity Resources;
        public OpeningMass MassSites;
        public ReclaimDensity Reclaim;
        public MapSymmetry Symmetry;
        public Chokepoints Chokes;
        public SceneryStyle Scenery;
        public SeabedResources Seabed;

        public static GenerationSettings Default => new GenerationSettings { WaterPercent = -1 };

        public void Validate()
        {
            if (WaterPercent < -1 || WaterPercent > 95 || (uint)Terrain > (uint)TerrainStyle.Mixed ||
                (uint)Biome > (uint)Tide.Biome.Lunar || (uint)Mountains > (uint)MountainDensity.Extreme ||
                (uint)Resources > (uint)ResourceDensity.Abundant || (uint)MassSites > (uint)OpeningMass.Six ||
                (uint)Reclaim > (uint)ReclaimDensity.Extreme ||
                (uint)Symmetry > (uint)MapSymmetry.Asymmetric || (uint)Chokes > (uint)Chokepoints.Restricted ||
                (uint)Scenery > (uint)SceneryStyle.Battlefield || (uint)Seabed > (uint)SeabedResources.Enabled)
                throw new ArgumentException("Invalid procedural map settings.");
        }
    }
    public enum DepositKind { Mass, Hydro }
    internal enum PlacementIssue
    {
        None, MissingPlan, MapEdge, Slope, Water, NeedsDeepWater, TooDeep, Shoreline,
        NeedsMass, NeedsHydro, CoversMass, CoversHydro, Occupied,
        NoBuilder, IncompatibleBuilder, OutOfReach, OverlappingPlan
    }
    [Serializable] public class Deposit { public Vector2 Pos; public DepositKind Kind; }
    [Serializable] public class Seat { public int Team, Faction, Spawn; public string Name; public bool AI; }
    [Serializable] public class Setup
    {
        public const int SkirmishKm = 10;
        public int Seed=ChartPreset.Default.Seed, Km=SkirmishKm, Cap=1000, MaxTier=4, Difficulty=1, Army=0;
        public bool Guided, Fog=true, Share=true, Ranked=false;
        internal const float InitialMass = 650, InitialEnergy = 3900;
        public float StartMass=InitialMass, StartEnergy=InitialEnergy, Income=1;
        public MapKind Map=ChartPreset.Default.Id;
        public StartFormation Formation;
        public GenerationSettings Generation = GenerationSettings.Default;
        public Rule Mode=Rule.Assassination;
        public Inheritance Inherit=Inheritance.FullShare;
        public string[] Banned=Array.Empty<string>(), BannedFactions=Array.Empty<string>();
        public Seat[] Seats={new Seat{Name="Commander"},new Seat{Name="Kestrel",Team=1,Faction=1,Spawn=1,AI=true}};
        public string Custom="", Mods="", Scenario="";

        public static Setup GuidedMatch() => new Setup { Guided = true, Km = 15, Army = 1, Difficulty = 0 };
    }
    [Serializable] public class Gun
    {
        public ShotKind Kind;
        public Targets Hits=Targets.Surface;
        public float Range=27, Min, Damage=25, Speed=58, Reload=1.2f, Splash, Turn, Spread, Arc=360, Traverse=180, Elevation=90, SalvoDelay=.18f;
        public int Salvo=1, Barrels=1;
        public bool Linked;
        public Debuff Debuff;
        public float Duration=2.5f;
        public bool Stationary, FriendlyFire;
        internal bool HighArc, Sweeping, OffHand;
        internal float ChargeCost, ChargeRate, InnerRadius, OuterDamage;
        internal bool ReferenceBallistics, LightAntiSurface;
        internal float Bearing;
        [SerializeField] float profileRange;
        internal float ProfileRange => profileRange > 0 ? profileRange : Range;
        internal bool Battery => Kind == ShotKind.Shell && !DirectProjectile && ProfileRange >= 150;
        [SerializeField] internal float UpgradedRange;
        internal void SetRange(float max, float min = 0)
        {
            profileRange = ProfileRange;
            Range = max;
            Min = min;
        }
        internal int BeamTicks;
        internal bool ContinuousBeam => BeamTicks == int.MaxValue;
        internal bool TracksBeam => Sweeping || BeamTicks > 0;
        internal const float DirectFireSpeed = 60f;
        internal bool DirectProjectile;
        internal bool UsesHighArc(Spec emitter) => emitter.Role switch
        {
            Role.Artillery or Role.Supergun => (Kind is ShotKind.Shell or ShotKind.Rocket) && (Hits & Targets.Surface) != 0,
            Role.Behemoth when emitter.Factory == Branch.Land && this == emitter.Guns[0] && Kind == ShotKind.Shell => true,
            Role.Battleship when Kind == ShotKind.Shell => false,
            _ => HighArc
        };
        internal ShotKind Trajectory => HighArc ? ShotKind.Shell : DirectProjectile ? ShotKind.Bolt : Kind;
        internal DeckMount Deck;
        internal Gun Copy() => (Gun)MemberwiseClone();
        public string Effect="";
    }
    [Serializable] public class Spec
    {
        public string Id, Name, ClassName="", Description="", Upgrade="", SupportUpgrade="";
        public Role Role;
        internal int MaxPassengerSlots;
        public int Tier=1, Faction, Slots=1, Capacity, AmmoMax, Staging;
        public Layer Layer;
        public Branch Factory, MadeAt;
        internal bool Reinforcement, StagedEngineering, UpgradeOnly;
        internal Spec ShieldStage(string id, string name, bool upgradeOnly)
        {
            Spec stage = (Spec)MemberwiseClone();
            stage.Id = id;
            stage.Name = name;
            stage.UpgradeOnly = upgradeOnly;
            return stage;
        }
        internal float ShieldDelay, ShieldRestart, MinAirspeed, BreakOff, ReclaimTime = 1;
        internal int AdjacencySize;
        internal bool SharedEngineer => Role == Role.Engineer && MadeAt == Branch.Land && !Reinforcement;
        internal bool Deputy => Reinforcement && Role == Role.Engineer && Tier == 3;
        internal bool CanRefit => Role == Role.Commander || Deputy;
        // Float-equipped chassis use surface pathing, with no hover gap under their running gear.
        internal bool Pontoons => SharedEngineer && Layer == Layer.Hover && Faction != 2;
        internal const float PontoonDraft = .18f;
        internal float HoverClearance => Pontoons ? 0 : .35f;
        internal bool MadeAtBranch(Branch branch) => branch != Branch.None &&
            (MadeAt == branch || SharedEngineer && branch is Branch.Air or Branch.Naval);
        internal bool ProducedBy(Spec factory) => MadeAtBranch(factory.Factory) &&
            (!SharedEngineer || factory.Factory != Branch.Air || factory.Building);
        internal bool HasGroundRamp => Factory == Branch.Land || Factory == Branch.Air && Building;
        internal float FactoryRoof => (Factory == Branch.Air ? .421f : Factory == Branch.Naval ? .36f : .51f)
            + Mathf.Clamp(Tier, 1, 4) * .082f;
        internal float HullLength;
        public bool Building, HQ, Stealth, Cloak, CanDive, Explosive, Support;
        public float Radius=1.25f, HP=200, Speed=5, Accel=9, Turn=135, Altitude=9, Fuel, Regen, DeathBlast;
        public float Mass=50, Energy=300, Work=60, Power, Reach=12, MassIn, EnergyIn, Drain, MassStore, EnergyStore;
        internal float BaseWork;
        internal float ServiceWork => BaseWork > 0 ? BaseWork : Work;
        public float Vision=35, WaterVision, Radar, Sonar, Omni, Jamming, Veil, Shield, Bubble, Recharge;
        public Gun[] Guns=Array.Empty<Gun>();
        internal Gun MainBattery, DeckAirDefense, BowTorpedo, SternSecondary;
        internal bool HasLongGun => Guns.Length > 0 && Guns[0].Kind == ShotKind.Shell &&
            (Role is Role.Artillery or Role.Supergun || Role == Role.Behemoth && Factory == Branch.Land);
        internal bool FixedWing => Layer == Layer.Air &&
            Role is Role.Fighter or Role.Scout or Role.Radar or Role.Bomber or Role.TorpedoBomber;
        public bool Builder => Power>0 && (Role==Role.Commander||Role==Role.Engineer||Role==Role.Station);
        public bool Debris => Role==Role.Tree || Role==Role.Rock || Role==Role.Wreck;
    }
    [Serializable] public class Command
    {
        public int Player, Target, Value;
        public ActionKind Kind;
        public int[] Ids=Array.Empty<int>();
        public Vector2 Pos;
        public bool Append;
        public string Text="";
    }
    [Serializable] public class Order
    {
        public ActionKind Kind;
        public Vector2 Pos, Origin;
        public int Target, Value, Started, Stamp;
        public string Text="";
        public Order Copy() => (Order)MemberwiseClone();
    }
    internal sealed class BeamSweep
    {
        internal int Started;
        internal Vector3? Previous;
        internal bool Miss;
    }
    public class Mount
    {
        public int Target, Burst, Sequence, Fired = -1;
        internal int DisabledUntil, BraceStart = -1;
        internal float Charged;
        internal int PreviousFired = -1, PreviousBarrelFired = -1, PrimeStart = -1, Primed = -100, Heated = -100;
        internal float StoredHeat, ResidualHeat, PrimeDuration;
        internal Gun LastGun, PrimingGun;
        internal int[] BarrelTicks;
        internal Vector3 FiredDirection;
        internal Vector3? FiredSight;
        public Vector3? BeamEnd;
        internal int BeamVictim;
        internal Vector3 BeamLocalOffset;
        internal BeamSweep Sweep;
        internal Vector3 BeamPoint(float alpha) => Sweep?.Previous is Vector3 previous
            ? Vector3.Lerp(previous, BeamEnd.Value, alpha) : BeamEnd.Value;
        public float Yaw, Pitch, Cooldown, PrevYaw, PrevPitch;
        internal (int Tick, float Yaw, float Pitch) InterceptPose = (-1, 0, 0), PreviousInterceptPose = (-1, 0, 0);
        internal bool Returning;
        internal bool Tracking => Returning || Target != 0 || Cooldown > 0;

        // Rest angles affect traverse time and are part of the replay checksum.
        internal static float RestPitch(Spec spec, int slot, int version = Tape.CurrentVersion) => spec.Role switch
        {
            Role.Artillery when version >= 61 && spec.HasLongGun => spec.Building ? 50f : 34f,
            Role.Supergun when version >= 61 => 50f,
            Role.Behemoth when version >= 61 && slot == 0 && spec.HasLongGun => 22f,
            Role.AA or Role.Artillery => 13f,
            Role.Gunship or Role.FlyingCarrier when slot == 0 => -18f,
            Role.Commander or Role.Walker when slot == 0 => -13f,
            _ => 0f
        };
    }
    public partial class Unit
    {
        public int Id, Owner, OriginalOwner, Carrier, Level, Kills, Ammo, Stance, Priority, Target, LastHit=-1000, NextPath, Birth;
        internal int DriveOfflineUntil, SaturatedUntil, LastAbsorbed = -1000, Strikes;
        internal int SlowedUntil, SuppressedUntil, ExposedUntil, CorrodedUntil, CorrodedBy, CorrosionOwner, NextCorrosion;
        internal float CorrosionDamage;
        public Spec Def;
        public Vector2 Pos, Prev, Velocity, Goal, PrevVelocity;
        public float PrevFacing, PrevHeight;
        internal float PrevProject;
        internal float PrevHealthFraction = -1;
        public float Y, Facing, HP, MaxHP, Shield, Fuel, Experience, Progress=1, Capture, Project, Power, MassBonus, EnergyBonus, DiscountMass, DiscountEnergy, Cooldown;
        public bool Dead, Paused, Off, Repeat, Diving, AutoCharge, Cloaked, Active=true;
        internal bool PowerStarved;
        internal float MaintenanceDiscount, WeaponDiscount, ReloadDiscount, ReclaimWork;
        internal int ShieldReadyTick;
        internal bool ShieldOffline;
        internal bool CombinedGun => Def.StagedEngineering && Def.Faction != 2 &&
            (Has(Enhancement.Range) || Has(Enhancement.Damage));
        internal FactoryLaunch Launch;
        internal CargoHoist Hoist;
        internal int DoorOpenUntil, LaunchStep, RampUnitId;
        public string Upgrade="";
        public Enhancement Enhancing;
        public readonly List<Enhancement> Enhancements=new List<Enhancement>();
        public readonly List<int> Cargo=new List<int>();
        public readonly List<Order> Orders=new List<Order>(), Rally=new List<Order>();
        public readonly List<string> Queue=new List<string>();
        public readonly List<Vector2> Route=new List<Vector2>();
        public Mount[] Mounts;
        public readonly Dictionary<int,float> DamageBy=new Dictionary<int,float>();
        public bool CanPlan => Ready || (!Dead && Carrier == 0 && Def.Building && Def.Factory != Branch.None);
        public bool Ready => !Dead && Progress>=1 && Carrier==0;
        internal bool Enabled => Ready && !Off;
        public bool Powered => Enabled && Active;
        public Role Role => Def.Role;
        public bool Has(Enhancement e) => Enhancements.Contains(e);
        public Order First => Orders.Count==0 ? null : Orders[0];
        public Layer Layer => Diving ? Layer.Sub : Def.CanDive && Def.Layer == Layer.Sub ? Layer.Naval : Def.Layer;
        public Ruin Ruin;
        public float Salvage, SalvageEnergy;
    }
    public class Player
    {
        public Seat Seat;
        internal int LastNukeInterceptTick = -1;
        public int Id, Count, Commander, Lost, Kills;
        public bool Out;
        public float Mass, Energy, MassCap=1200, EnergyCap=6000, MassRate, EnergyRate, MassSpend, EnergySpend, MassDemand, EnergyDemand, Efficiency=1, OverflowMass, OverflowEnergy, Reclaimed, Built, Damage;
    }
    internal readonly struct FreeFlight
    {
        internal readonly Vector3 Velocity;
        internal readonly float Gravity, AimTime;

        internal FreeFlight(Vector3 velocity, float gravity, float aimTime)
        {
            Velocity = velocity;
            Gravity = gravity;
            AimTime = aimTime;
        }

        internal Vector3 Position(Vector3 origin, float time)
        {
            Vector3 point = origin + Velocity * time;
            point.y -= .5f * Gravity * time * time;
            return point;
        }
    }

    public class Shot
    {
        public Spec Emitter;
        public int Source, Owner, Target, Slot, Barrel;
        public Gun Gun;
        public Vector3 Pos, Prev, Velocity, Goal, Origin, TargetLocalOffset;
        public float Age, Life, Damage;
        internal FreeFlight? Launch;
        internal float ContactSeconds;
        internal uint Observers, Reported;
        public bool Dead;
    }
    public struct Flash
    {
        public Ruin Ruin; public Spec Emitter; public Shot Flight; public Gun Gun;
        public Vector3 Pos, End; public float Radius; public int Tick, Owner, Source, Slot, Barrel; public string Kind;
        internal Unit[] ArcTargets;
        internal Vector3? TerrainImpact;
    }
    public struct Notice { public string Text; public Vector2 Pos; public int Tick, Owner; public bool Ping, Annotation; }
    public struct Contact { public Vector2 Pos; public Spec Def; public int Tick, Owner, Id; }
    [Serializable] public class Frame { public int Tick; public Command[] Commands=Array.Empty<Command>(); public int Hash; }
}
