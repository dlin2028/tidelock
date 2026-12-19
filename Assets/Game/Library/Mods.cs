using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using UnityEngine;

namespace Tide
{
    [Serializable] public sealed class ModPack
    {
        public int Format=1;
        public string Id="", Name="", Version="1.0.0", Author="", Description="";
        public ModRequirement[] Requires;
        public ModFaction[] Factions;
        public ModBlueprint[] Units;
        public ModAI[] AI;
        public ModEnhancement[] Enhancements;
        public ModEffect[] Effects;
        public ModIncome[] Economy;
        public ModWin[] Victory;
        public ModPreset[] Presets;
        public ModInterface UI;
    }

    [Serializable] public sealed class ModRequirement { public string Id="", AtLeast="1.0.0"; }
    [Serializable] public sealed class ModFaction
    {
        public string Id="", Name="";
        public int CopyFrom;
        public float Armor=1, Speed=1, Income=1, BuildPower=1;
    }

    [Serializable] public sealed class ModBlueprint
    {
        public string Id="", From="", Faction="", Override="{}";
    }

    [Serializable] public sealed class ModAI
    {
        public string Faction="";
        public float Harvest=1, Expand=1, Aggression=1, Tech=1, Defense=1;
        public int AssaultAt;
        public Branch Focus;
    }

    [Serializable] public sealed class ModEnhancement
    {
        public string Faction="";
        public Enhancement Slot;
        public float Work=-1, Mass=-1, Energy=-1;
        public float Hull=1;
        public bool Disabled;
    }

    [Serializable] public sealed class ModEffect { public string Id="", Color=""; }
    [Serializable] public sealed class ModPreset
    {
        public string Name="", Summary="", Map="", Scenario="";
        public int Km=5;
    }

    [Serializable] public sealed class ModKey { public string Action="", Key=""; }
    [Serializable] public sealed class ModInterface
    {
        public string Accent="", Label="";
        public string[] Show, Hide;
        public ModKey[] Keys;
    }

    public static partial class Mods
    {
        const string EnabledKey="Tidelock.ModPacks";
        internal const int PackLimit=4*1024*1024;
        const int BundleLimit=4*1024*1024;
        static readonly ConditionalWeakTable<World, ModRules> Rules=new ConditionalWeakTable<World, ModRules>();
        static readonly ConditionalWeakTable<Game, ModUIRestore> UiState=new ConditionalWeakTable<Game, ModUIRestore>();
        static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
        static List<LocalPack> localCache;
        static string localError="";
        public static int Revision { get; private set; }

        internal static void Refresh()
        {
            localCache=null;
            Revision++;
        }

        [Serializable] sealed class Bundle { public ModPack[] Packs; }
        internal sealed class LocalPack
        {
            public string Path, Error;
            public ModPack Pack;
            public bool Requested, Active;
        }

        sealed class ModRules
        {
            public readonly Dictionary<string,int> FactionIds=new Dictionary<string,int>(StringComparer.Ordinal);
            public readonly Dictionary<int,ModAI> AI=new Dictionary<int,ModAI>();
            public readonly Dictionary<(int,Enhancement),ModEnhancement> Enhancements=new Dictionary<(int,Enhancement),ModEnhancement>();
            public readonly Dictionary<string,Color> Effects=new Dictionary<string,Color>(StringComparer.Ordinal);
            public readonly List<IncomeRule> Income=new List<IncomeRule>();
            public readonly List<WinRule> Victory=new List<WinRule>();
        }

        sealed class ModUIRestore
        {
            public readonly Dictionary<string,bool> Options=new Dictionary<string,bool>();
            public readonly Dictionary<string,(KeyCode? Before,KeyCode Latest)> Keys=new Dictionary<string,(KeyCode?,KeyCode)>();
            public ModInterface Theme;
        }

        public static string Folder => Path.Combine(Application.persistentDataPath,"Mods");
        public static string SamplesFolder => Path.Combine(Application.persistentDataPath,"Samples");

        public static void Prepare(Setup config)
        {
            if (config.Ranked)
            {
                config.Mods="";
                return;
            }
            Refresh();
            config.Mods=Embed(Local(out _));
        }

        internal static string Embed(IEnumerable<LocalPack> enabled)
        {
            var packs=enabled.Where(x=>x.Active && IsSimulation(x.Pack)).Select(x=>Simulation(x.Pack)).ToArray();
            if (packs.Length==0) return "";
            string json=JsonUtility.ToJson(new Bundle{Packs=packs});
            if (Utf8.GetByteCount(json)<=BundleLimit) return json;
            Debug.LogWarning("Tidelock mod bundle exceeds 4 MiB.");
            return "";
        }

        public static void Apply(World world)
        {
            Rules.Remove(world);
            var packs=world.Config.Ranked ? Array.Empty<ModPack>() : Embedded(world.Config.Mods);
            Rules.Add(world,LoadCatalog(world.Specs,world.Factions,packs,message=>Debug.LogWarning(message)));
            ConfigureSource(world);
        }

        static partial void ConfigureSource(World world);
        static partial void EvaluateSource(World world);

        public static List<string> FactionNames(string embedded=null)
        {
            var specs=new Dictionary<string,Spec>(StringComparer.Ordinal);
            var factions=new List<string>();
            Catalog.Fill(specs,factions);
            LoadCatalog(specs,factions,ForPreview(embedded),null);
            return factions;
        }

        public static Dictionary<string,Spec> CatalogSpecs(string embedded=null)
        {
            var specs=new Dictionary<string,Spec>(StringComparer.Ordinal);
            var factions=new List<string>();
            Catalog.Fill(specs,factions);
            LoadCatalog(specs,factions,ForPreview(embedded),null);
            return specs;
        }

        static ModPack[] ForPreview(string embedded)
        {
            return embedded==null ? Local(out _).Where(x=>x.Active && IsSimulation(x.Pack)).Select(x=>x.Pack).ToArray() : Embedded(embedded);
        }

        public static ModAI AI(World world,int faction)
        {
            return Rules.TryGetValue(world,out var data) && data.AI.TryGetValue(faction,out var ai) ? ai : null;
        }

        public static ModEnhancement Enhance(World world,int faction,Enhancement enhancement)
        {
            if (!Rules.TryGetValue(world,out var data)) return null;
            if (data.Enhancements.TryGetValue((faction,enhancement),out var selected)) return selected;
            return data.Enhancements.TryGetValue((-1,enhancement),out var shared) ? shared : null;
        }

        public static Color Effect(World world,string id,Color fallback)
        {
            if (string.IsNullOrEmpty(id) || !Rules.TryGetValue(world,out var data)) return fallback;
            if (id.StartsWith("mod:",StringComparison.Ordinal)) id=id.Substring(4);
            return data.Effects.TryGetValue(id,out var color) ? color : fallback;
        }

        public static void Style(Game game) => Style(game,Local(out _).Where(entry=>entry.Active).Select(entry=>entry.Pack));

        internal static void Style(Game game,IEnumerable<ModPack> active)
        {
            if (UiState.TryGetValue(game,out var previous))
            {
                foreach (var item in previous.Options)
                    if (UiToggle(game,item.Key,out _,out var apply)) apply(item.Value);
                foreach (var item in previous.Keys)
                {
                    if (!game.Keys.TryGetValue(item.Key,out var key) || key!=item.Value.Latest) continue;
                    if (item.Value.Before.HasValue) game.Keys[item.Key]=item.Value.Before.Value;
                    else game.Keys.Remove(item.Key);
                }
                UiState.Remove(game);
            }
            var restore=new ModUIRestore();
            UiState.Add(game,restore);
            foreach (var pack in active)
            {
                var ui=pack?.UI;
                if (ui==null) continue;
                if (!string.IsNullOrWhiteSpace(ui.Label) || TryAccent(ui.Accent,out _))
                {
                    restore.Theme ??= new ModInterface();
                    if (!string.IsNullOrWhiteSpace(ui.Label))
                    {
                        string label=ui.Label.Trim().Replace('\n',' ').Replace('\r',' ');
                        restore.Theme.Label=label.Substring(0,Math.Min(label.Length,30));
                    }
                    if (TryAccent(ui.Accent,out _)) restore.Theme.Accent=ui.Accent;
                }
                foreach (string name in ui.Show ?? Array.Empty<string>()) SetUiToggle(game,restore,name,true);
                foreach (string name in ui.Hide ?? Array.Empty<string>()) SetUiToggle(game,restore,name,false);
                foreach (var bind in ui.Keys ?? Array.Empty<ModKey>())
                {
                    if (bind==null || string.IsNullOrWhiteSpace(bind.Action) || bind.Action.Length>80 ||
                        !Enum.TryParse(bind.Key,true,out KeyCode key) || !Enum.IsDefined(typeof(KeyCode),key)) continue;
                    if (!restore.Keys.TryGetValue(bind.Action,out var existing))
                        existing.Before=game.Keys.TryGetValue(bind.Action,out var prior) ? prior : (KeyCode?)null;
                    restore.Keys[bind.Action]=(existing.Before,key);
                    game.Keys[bind.Action]=key;
                }
            }
        }

        public static ModInterface Interface(Game game) => UiState.TryGetValue(game,out var style) ? style.Theme : null;

        public static Color Accent(Game game,Color fallback)
        {
            return TryAccent(Interface(game)?.Accent,out var color) ? color : fallback;
        }

        static bool TryAccent(string text,out Color color)
        {
            color=Color.clear;
            return !string.IsNullOrEmpty(text) && ColorUtility.TryParseHtmlString(text,out color);
        }

        static void SetUiToggle(Game game,ModUIRestore restore,string name,bool shown)
        {
            if (!UiToggle(game,name,out bool prior,out var apply)) return;
            if (!restore.Options.ContainsKey(name)) restore.Options.Add(name,prior);
            apply(shown);
        }

        static bool UiToggle(Game game,string option,out bool old,out Action<bool> set)
        {
            switch (option)
            {
                case "Ranges": old=game.Ranges; set=x=>game.Ranges=x; return true;
                case "Sensors": old=game.Sensors; set=x=>game.Sensors=x; return true;
                case "Salvage": old=game.Salvage; set=x=>game.Salvage=x; return true;
                case "Paths": old=game.Paths; set=x=>game.Paths=x; return true;
                case "Health": old=game.Health; set=x=>game.Health=x; return true;
                case "Economy": old=game.Economy; set=x=>game.Economy=x; return true;
                case "Labels": old=game.Labels; set=x=>game.Labels=x; return true;
                default: old=false; set=null; return false;
            }
        }

        internal static ModPack Read(byte[] bytes)
        {
            if (bytes.Length==0 || bytes.Length>PackLimit) throw new InvalidDataException("A mod pack must be between 1 byte and 4 MiB.");
            var pack=new ModPack();
            JsonUtility.FromJsonOverwrite(Utf8.GetString(bytes).TrimStart('\uFEFF'),pack);
            if (!ValidPack(pack)) throw new InvalidDataException("Use format 1, a lowercase pack ID, a name and a numeric version.");
            return pack;
        }

        static bool ValidPack(ModPack pack)
        {
            return pack!=null && pack.Format==1 && Token(pack.Id,48) && !string.IsNullOrWhiteSpace(pack.Name) &&
                pack.Name.Length<=128 && Version.TryParse(pack.Version,out _) && (pack.Requires?.Length ?? 0)<=24 &&
                (pack.Factions?.Length ?? 0)<=16 && (pack.Units?.Length ?? 0)<=1024 &&
                (pack.AI?.Length ?? 0)<=32 && (pack.Enhancements?.Length ?? 0)<=192 &&
                (pack.Effects?.Length ?? 0)<=128 && (pack.Presets?.Length ?? 0)<=32 &&
                (pack.Economy?.Length ?? 0)<=24 && (pack.Victory?.Length ?? 0)<=12 &&
                (pack.UI?.Keys?.Length ?? 0)<=128;
        }

        internal static byte[] ReadFile(string path,int limit)
        {
            using var file=File.OpenRead(path);
            if (file.Length==0 || file.Length>limit) throw new InvalidDataException("This file is empty or exceeds the size limit.");
            var bytes=new byte[(int)file.Length];
            int read=0;
            while (read<bytes.Length)
            {
                int count=file.Read(bytes,read,bytes.Length-read);
                if (count==0) throw new IOException("The file changed while it was open.");
                read+=count;
            }
            return bytes;
        }

        internal static void SaveNew(string directory,string name,byte[] bytes)
        {
            Directory.CreateDirectory(directory);
            string path=Path.Combine(directory,name);
            if (File.Exists(path))
            {
                if (new FileInfo(path).Length==bytes.Length && File.ReadAllBytes(path).SequenceEqual(bytes)) return;
                throw new IOException("A different file named "+name+" already exists.");
            }
            string temp=Path.Combine(directory,Guid.NewGuid().ToString("N")+".tmp");
            try
            {
                File.WriteAllBytes(temp,bytes);
                File.Move(temp,path);
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }

        internal static string Install(byte[] bytes)
        {
            string name=Install(bytes,Folder);
            Refresh();
            return name;
        }

        internal static string Install(byte[] bytes,string folder)
        {
            ModPack pack=Read(bytes);
            string name=pack.Id+"-"+pack.Version+".json";
            SaveNew(folder,name,bytes);
            return name;
        }

        internal static List<LocalPack> Local(out string error)
        {
            if (localCache!=null)
            {
                error=localError;
                return localCache;
            }
            error="";
            var entries=new List<LocalPack>();
            var requested=Requested();
            try
            {
                Directory.CreateDirectory(Folder);
                foreach (string path in Directory.EnumerateFiles(Folder,"*.json").OrderBy(p=>p,StringComparer.Ordinal).Take(128))
                {
                    var entry=new LocalPack{Path=path};
                    entries.Add(entry);
                    try
                    {
                        entry.Pack=Read(ReadFile(path,PackLimit));
                        entry.Requested=requested.Contains(entry.Pack.Id);
                    }
                    catch (Exception ex) when (FileProblem(ex)) { entry.Error=ex.Message; }
                }
            }
            catch (Exception ex) when (FileProblem(ex)) { error=ex.Message; }
            localCache=Resolve(entries,requested);
            ValidateActive(localCache);
            localError=error;
            return localCache;
        }

        internal static void ValidateActive(List<LocalPack> entries)
        {
            var specs=new Dictionary<string,Spec>(StringComparer.Ordinal);
            var factions=new List<string>();
            Catalog.Fill(specs,factions);
            var rules=BaseRules(factions.Count);
            var loaded=new HashSet<string>(StringComparer.Ordinal);
            int bundleBytes=16;
            foreach (var entry in entries)
            {
                if (!entry.Active) continue;
                try
                {
                    foreach (var need in entry.Pack.Requires ?? Array.Empty<ModRequirement>())
                        if (!loaded.Contains(need.Id)) throw new InvalidDataException("Blocked by "+need.Id+".");
                    if (IsSimulation(entry.Pack))
                    {
                        int entryBytes=Utf8.GetByteCount(JsonUtility.ToJson(Simulation(entry.Pack)))+1;
                        if (bundleBytes+entryBytes>BundleLimit)
                            throw new InvalidDataException("The enabled simulation packs exceed 4 MiB.");
                        ApplyPack(entry.Pack,specs,factions,rules);
                        bundleBytes+=entryBytes;
                    }
                    loaded.Add(entry.Pack.Id);
                }
                catch (Exception ex) when (FileProblem(ex))
                {
                    entry.Active=false;
                    entry.Error=ex.Message;
                }
            }
        }

        internal static bool FileProblem(Exception ex)
        {
            return ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException || ex is FormatException;
        }

        static HashSet<string> Requested()
        {
            return new HashSet<string>(PlayerPrefs.GetString(EnabledKey,"").Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries),StringComparer.Ordinal);
        }

        internal static void SetEnabled(LocalPack target,bool on,List<LocalPack> entries)
        {
            if (target.Pack==null) return;
            var enabled=Requested();
            if (on)
            {
                var candidates=Candidates(entries);
                var pending=new Stack<string>();
                var seen=new HashSet<string>(StringComparer.Ordinal);
                pending.Push(target.Pack.Id);
                while (pending.Count>0)
                {
                    string id=pending.Pop();
                    if (!seen.Add(id) || !candidates.TryGetValue(id,out var entry)) continue;
                    enabled.Add(id);
                    foreach (var item in entry.Pack.Requires ?? Array.Empty<ModRequirement>())
                        if (item!=null && Token(item.Id,48)) pending.Push(item.Id);
                }
            }
            else enabled.Remove(target.Pack.Id);
            PlayerPrefs.SetString(EnabledKey,string.Join("\n",enabled.OrderBy(x=>x,StringComparer.Ordinal)));
            PlayerPrefs.Save();
            Refresh();
        }

        static Dictionary<string,LocalPack> Candidates(List<LocalPack> entries)
        {
            var result=new Dictionary<string,LocalPack>(StringComparer.Ordinal);
            foreach (var entry in entries)
            {
                if (entry.Pack==null) continue;
                if (!result.TryGetValue(entry.Pack.Id,out var previous) || Version.Parse(entry.Pack.Version)>Version.Parse(previous.Pack.Version))
                    result[entry.Pack.Id]=entry;
            }
            return result;
        }

        internal static List<LocalPack> Resolve(List<LocalPack> entries,HashSet<string> requested)
        {
            var candidates=Candidates(entries);
            var ordered=new List<LocalPack>();
            var visiting=new HashSet<string>(StringComparer.Ordinal);
            var finished=new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in entries)
                if (entry.Pack!=null && candidates[entry.Pack.Id]!=entry) entry.Error="Superseded by "+candidates[entry.Pack.Id].Pack.Version+".";
            foreach (string id in requested.OrderBy(x=>x,StringComparer.Ordinal))
                if (candidates.TryGetValue(id,out var entry)) Visit(entry,candidates,requested,visiting,finished,ordered);
            ordered.AddRange(entries.Where(x=>!x.Active));
            return ordered;
        }

        static void Visit(LocalPack entry,Dictionary<string,LocalPack> candidates,HashSet<string> requested,
            HashSet<string> visiting,HashSet<string> finished,List<LocalPack> ordered)
        {
            string id=entry.Pack.Id;
            if (finished.Contains(id)) return;
            if (!visiting.Add(id))
            {
                entry.Error="Dependency cycle includes "+id+".";
                return;
            }
            foreach (var need in entry.Pack.Requires ?? Array.Empty<ModRequirement>())
            {
                if (need==null || !Token(need.Id,48) || !Version.TryParse(need.AtLeast,out var minimum))
                    entry.Error="Invalid dependency declaration.";
                else if (!candidates.TryGetValue(need.Id,out var dep) || Version.Parse(dep.Pack.Version)<minimum)
                    entry.Error="Requires "+need.Id+" "+need.AtLeast+" or newer.";
                else if (!requested.Contains(need.Id))
                    entry.Error="Enable "+need.Id+" to use this pack.";
                else
                {
                    Visit(dep,candidates,requested,visiting,finished,ordered);
                    if (!dep.Active && string.IsNullOrEmpty(entry.Error)) entry.Error="Blocked by "+need.Id+".";
                }
                if (!string.IsNullOrEmpty(entry.Error)) break;
            }
            visiting.Remove(id);
            finished.Add(id);
            entry.Active=string.IsNullOrEmpty(entry.Error);
            if (entry.Active) ordered.Add(entry);
        }

        static bool IsSimulation(ModPack pack)
        {
            return (pack.Factions?.Length ?? 0)+(pack.Units?.Length ?? 0)+(pack.AI?.Length ?? 0)+
                (pack.Enhancements?.Length ?? 0)+(pack.Effects?.Length ?? 0)+(pack.Economy?.Length ?? 0)+(pack.Victory?.Length ?? 0)>0;
        }

        static ModPack Simulation(ModPack pack)
        {
            return new ModPack
            {
                Id=pack.Id, Name=pack.Name, Version=pack.Version, Author=pack.Author, Factions=pack.Factions, Units=pack.Units,
                AI=pack.AI, Enhancements=pack.Enhancements, Effects=pack.Effects, Economy=pack.Economy, Victory=pack.Victory
            };
        }

        static ModPack[] Embedded(string json)
        {
            if (string.IsNullOrEmpty(json) || json.Length>BundleLimit) return Array.Empty<ModPack>();
            try
            {
                var packs=JsonUtility.FromJson<Bundle>(json)?.Packs;
                return packs?.Where(ValidPack).Take(128).ToArray() ?? Array.Empty<ModPack>();
            }
            catch (ArgumentException) { return Array.Empty<ModPack>(); }
        }

        static ModRules LoadCatalog(Dictionary<string,Spec> specs,List<string> factions,ModPack[] packs,Action<string> warn)
        {
            var result=BaseRules(factions.Count);
            var applied=new HashSet<string>(StringComparer.Ordinal);
            foreach (var pack in packs)
            {
                if (!applied.Add(pack.Id)) continue;
                try { ApplyPack(pack,specs,factions,result); }
                catch (Exception ex) when (FileProblem(ex))
                {
                    warn?.Invoke("Tidelock skipped "+pack.Id+". "+ex.Message);
                }
            }
            return result;
        }

        static ModRules BaseRules(int factionCount)
        {
            var result=new ModRules();
            for (int i=0;i<factionCount;i++) result.FactionIds[i.ToString(System.Globalization.CultureInfo.InvariantCulture)]=i;
            return result;
        }

        static void ApplyPack(ModPack pack,Dictionary<string,Spec> specs,List<string> factions,ModRules rules)
        {
            var staged=new Dictionary<string,Spec>(StringComparer.Ordinal);
            var newFactions=new List<ModFaction>();
            var factionIds=new Dictionary<string,int>(rules.FactionIds,StringComparer.Ordinal);
            foreach (var faction in pack.Factions ?? Array.Empty<ModFaction>())
            {
                if (faction==null || !NamedToken(faction.Id,32) || string.IsNullOrWhiteSpace(faction.Name) || faction.Name.Length>64 ||
                    faction.CopyFrom<0 || faction.CopyFrom>=factions.Count || factionIds.ContainsKey(faction.Id) || factions.Count+newFactions.Count>=32)
                    throw new InvalidDataException("Invalid or duplicate faction.");
                int id=factions.Count+newFactions.Count;
                factionIds.Add(faction.Id,id);
                factionIds.Add(id.ToString(System.Globalization.CultureInfo.InvariantCulture),id);
                newFactions.Add(faction);
                foreach (var original in specs.Values)
                {
                    if (original.Faction!=faction.CopyFrom) continue;
                    var clone=Copy(original);
                    clone.Id=FactionId(original.Id,faction.Id);
                    clone.Faction=id;
                    clone.Upgrade=FactionId(original.Upgrade,faction.Id);
                    clone.SupportUpgrade=FactionId(original.SupportUpgrade,faction.Id);
                    clone.HP*=Factor(faction.Armor);
                    clone.Speed*=Factor(faction.Speed);
                    clone.MassIn*=Factor(faction.Income);
                    clone.EnergyIn*=Factor(faction.Income);
                    clone.Power*=Factor(faction.BuildPower);
                    staged.Add(clone.Id,clone);
                }
            }
            foreach (var unit in pack.Units ?? Array.Empty<ModBlueprint>())
            {
                if (unit==null || !Token(unit.Id,96)) throw new InvalidDataException("Invalid blueprint ID.");
                string from=string.IsNullOrEmpty(unit.From) ? unit.Id : unit.From;
                if (!staged.TryGetValue(from,out var basis) && !specs.TryGetValue(from,out basis))
                    throw new InvalidDataException("Blueprint "+from+" is unavailable.");
                var clone=Copy(basis);
                if (!string.IsNullOrWhiteSpace(unit.Override)) JsonUtility.FromJsonOverwrite(unit.Override,clone);
                if (clone.Work!=basis.Work) clone.BaseWork=0;
                clone.Id=unit.Id;
                clone.Faction=string.IsNullOrEmpty(unit.Faction) ? basis.Faction : ResolveFaction(factionIds,unit.Faction);
                if (staged.TryGetValue(unit.Id,out var old) || specs.TryGetValue(unit.Id,out old))
                {
                    if (clone.Faction!=old.Faction)
                        throw new InvalidDataException("A patch cannot move "+unit.Id+" to another faction.");
                    if ((old.Role==Role.Commander || old.Debris) && (old.Role!=clone.Role || old.Tier!=clone.Tier))
                        throw new InvalidDataException("A patch must preserve the role and tier of "+unit.Id+".");
                }
                if (clone.Debris!=(clone.Faction<0))
                    throw new InvalidDataException("Debris blueprints must use the neutral faction.");
                Validate(clone,basis);
                staged[clone.Id]=clone;
            }

            var aiRules=new List<KeyValuePair<int,ModAI>>();
            foreach (var ai in pack.AI ?? Array.Empty<ModAI>())
            {
                if (ai==null || ai.AssaultAt<0 || ai.AssaultAt>10000 || !Enum.IsDefined(typeof(Branch),ai.Focus))
                    throw new InvalidDataException("Invalid AI profile.");
                ai.Harvest=Factor(ai.Harvest);
                ai.Expand=Factor(ai.Expand);
                ai.Aggression=Factor(ai.Aggression);
                ai.Tech=Factor(ai.Tech);
                ai.Defense=Factor(ai.Defense);
                aiRules.Add(new KeyValuePair<int,ModAI>(ResolveFaction(factionIds,ai.Faction),ai));
            }
            var enhanceRules=new List<KeyValuePair<(int,Enhancement),ModEnhancement>>();
            foreach (var skill in pack.Enhancements ?? Array.Empty<ModEnhancement>())
            {
                if (skill==null || skill.Slot==Enhancement.None || !Enum.IsDefined(typeof(Enhancement),skill.Slot) ||
                    !Bounded(skill.Work,-1,1000000) || !Bounded(skill.Mass,-1,1000000) || !Bounded(skill.Energy,-1,10000000) ||
                    !Bounded(skill.Hull,0,4) || (skill.Hull!=0 && skill.Hull<.25f))
                    throw new InvalidDataException("Invalid enhancement override.");
                int faction=string.IsNullOrEmpty(skill.Faction) ? -1 : ResolveFaction(factionIds,skill.Faction);
                enhanceRules.Add(new KeyValuePair<(int,Enhancement),ModEnhancement>((faction,skill.Slot),skill));
            }
            var effects=new List<KeyValuePair<string,Color>>();
            foreach (var fx in pack.Effects ?? Array.Empty<ModEffect>())
            {
                if (fx==null || !Token(fx.Id,96) || !ColorUtility.TryParseHtmlString(fx.Color,out var color))
                    throw new InvalidDataException("Use a named effect and a hex color.");
                effects.Add(new KeyValuePair<string,Color>(fx.Id,color));
            }

            var income=CompileIncome(pack,specs,staged,factionIds,rules.Income.Count);
            var victory=CompileVictory(pack,specs,staged,rules.Victory.Count);
            foreach (var spec in staged) specs[spec.Key]=spec.Value;
            foreach (var faction in newFactions)
            {
                int id=factionIds[faction.Id];
                factions.Add(faction.Name);
                rules.FactionIds[faction.Id]=id;
                rules.FactionIds[id.ToString(System.Globalization.CultureInfo.InvariantCulture)]=id;
            }
            foreach (var item in aiRules) rules.AI[item.Key]=item.Value;
            foreach (var item in enhanceRules) rules.Enhancements[item.Key]=item.Value;
            foreach (var item in effects) rules.Effects[item.Key]=item.Value;
            rules.Income.AddRange(income);
            rules.Victory.AddRange(victory);
        }

        static Spec Copy(Spec basis)
        {
            var copy=JsonUtility.FromJson<Spec>(JsonUtility.ToJson(basis));
            copy.BaseWork=basis.BaseWork;
            copy.MaxPassengerSlots=basis.MaxPassengerSlots;
            return copy;
        }

        static string FactionId(string original,string faction)
        {
            if (string.IsNullOrEmpty(original)) return "";
            int dot=original.IndexOf('.');
            return faction+"."+(dot>=0 ? original.Substring(dot+1) : original);
        }

        static int ResolveFaction(Dictionary<string,int> ids,string key)
        {
            if (!string.IsNullOrEmpty(key) && ids.TryGetValue(key,out int id)) return id;
            throw new InvalidDataException("Unknown faction "+key+".");
        }

        static void Validate(Spec spec, Spec basis)
        {
            if (string.IsNullOrWhiteSpace(spec.Name) || spec.Name.Length>128 || spec.Tier<1 || spec.Tier>4 ||
                !Enum.IsDefined(typeof(Role),spec.Role) || !Enum.IsDefined(typeof(Layer),spec.Layer) ||
                !Enum.IsDefined(typeof(Branch),spec.Factory) || !Enum.IsDefined(typeof(Branch),spec.MadeAt) ||
                spec.Slots<0 || spec.Slots>32 || spec.Staging<0 || spec.Staging>128 || spec.Capacity<0 || spec.Capacity>128 ||
                spec.AmmoMax<0 || spec.AmmoMax>1024 ||
                !Bounded(spec.HP,1,10000000) || !Bounded(spec.Radius,.1f,120) || !Bounded(spec.Work,0,1000000) ||
                !Bounded(spec.Mass,0,10000000) || !Bounded(spec.Energy,0,10000000) ||
                !Bounded(spec.Speed,0,200) || !Bounded(spec.Accel,0,200) || !Bounded(spec.Reach,0,500) ||
                spec.Guns==null || spec.Guns.Length>12 || !NumericFields(spec))
                throw new InvalidDataException("Invalid stats on "+spec.Id+".");
            for (int i=0; i<spec.Guns.Length; i++)
            {
                var gun=spec.Guns[i];
                float limit=i<basis.Guns.Length ? Mathf.Max(4000,basis.Guns[i].Range) : 4000;
                if (gun==null || !Enum.IsDefined(typeof(ShotKind),gun.Kind) || (gun.Hits & ~Targets.All)!=0 ||
                    gun.Salvo<1 || gun.Salvo>32 || gun.Barrels<1 || gun.Barrels>8 ||
                    !Enum.IsDefined(typeof(Debuff),gun.Debuff) || !Bounded(gun.Duration,0,15) || !Bounded(gun.Range,0,limit) || !Bounded(gun.Speed,0,1500) ||
                    !Bounded(gun.Reload,.05f,300) || !Bounded(gun.Damage,0,1000000) || !NumericFields(gun))
                    throw new InvalidDataException("Invalid weapon on "+spec.Id+".");
            }
        }

        static bool NumericFields<T>(T item)
        {
            foreach (var field in typeof(T).GetFields())
                if (field.FieldType==typeof(float) && !Bounded((float)field.GetValue(item),-10000000,10000000)) return false;
            return true;
        }

        static float Factor(float x)
        {
            if (x==0) return 1;
            if (!Bounded(x,.15f,5)) throw new InvalidDataException("Mod stat multipliers must be between 0.15 and 5.");
            return x;
        }
        static bool Bounded(float x,float min,float max) => !float.IsNaN(x) && !float.IsInfinity(x) && x>=min && x<=max;
        static bool NamedToken(string value,int max) => Token(value,max) && value[0]>='a' && value[0]<='z';
        internal static bool Token(string value,int max)
        {
            if (string.IsNullOrEmpty(value) || value.Length>max || value[0]=='.') return false;
            foreach (char c in value)
                if (!(c>='a' && c<='z') && !(c>='0' && c<='9') && c!='-' && c!='_' && c!='.') return false;
            return true;
        }
    }
}
