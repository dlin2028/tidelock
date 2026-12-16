using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        const int VaultReplayLimit=16*1024*1024;
        static readonly string[] LibraryTabs={"Installed mods","Mod vault","Replay vault","Examples"};
        static readonly string[] LibrarySamples={"Harbor Foundry","Observer Lens","Oxhead Reach","Hold at Oxhead","Crosswind Reach"};
        static readonly string[] LibrarySampleFiles={"harbor-foundry","observer-lens","oxhead-reach","hold-at-oxhead","crosswind-reach"};
        static readonly string[] LibrarySampleDescriptions=
        {
            "Adds the Deltaworks faction, a violet pulse tank, tuned industry and a land-focused opponent.",
            "Shows contacts and travel paths while hiding range circles. Depends on Harbor Foundry.",
            "A symmetrical 5 km estuary. Contest the shoals and bridge the ford near the center.",
            "Hold the western bank against timed assaults. Keep your commander alive for three minutes.",
            "A 10 km alpine river valley. Three shallow crossings connect the two banks. Use four players on each side for the trailer layout."
        };

        [Serializable] sealed class VaultItem
        {
            public string Id="", Name, Author, Description, Version, FileName;
            public int Size=0;
            public string Data;
        }

        [Serializable] sealed class VaultListing
        {
            public VaultItem[] Items=Array.Empty<VaultItem>();
            public int Total=0, Next=-1;
        }

        int libraryTab, librarySample, libraryPreset, libraryRequest, libraryTotal, libraryNext=-1;
        bool libraryBusy, libraryPublishing;
        string libraryStatus="", librarySearch="", libraryLastQuery="", libraryMod, libraryImport="", librarySelected;
        string libraryUpload, libraryUploadName="", libraryUploadDescription="", libraryHost;
        readonly List<VaultItem> libraryItems=new List<VaultItem>();
        string[] libraryReplayPaths=Array.Empty<string>();
        Vector2 libraryScroll;
        static string LibraryKind(int tab) => tab==2 ? "replays" : "mods";

        public void DrawLibrary(Rect r)
        {
            GUI.BeginGroup(r);
            float width=r.width;
            float height=r.height;
            float tabWidth=Mathf.Min(185,(width-24)/4);
            for (int i=0;i<LibraryTabs.Length;i++)
            {
                if (!Ink.Button(new Rect(6+i*tabWidth,0,tabWidth-5,37),LibraryTabs[i],libraryTab==i) || libraryTab==i) continue;
                libraryTab=i;
                libraryPublishing=false;
                libraryScroll=Vector2.zero;
                libraryStatus="";
                libraryBusy=false;
                libraryRequest++;
                if (i==1 || i==2) LibraryBrowse(false);
            }
            Ink.Box(new Rect(6,44,width-12,1),Ink.Line);
            if (libraryTab==0) DrawInstalledLibrary(width,height);
            else if (libraryTab==3) DrawLibraryExamples(width,height);
            else
            {
                if (libraryHost!=Hub.Url && !libraryPublishing) LibraryBrowse(false);
                DrawLibraryVault(width,height);
            }
            Ink.Box(new Rect(6,height-32,width-12,1),Ink.Line);
            Ink.Label(new Rect(10,height-31,width-20,29),LibraryLine(libraryStatus),13,Ink.Muted);
            GUI.EndGroup();
        }

        void DrawInstalledLibrary(float width,float height)
        {
            var entries=Mods.Local(out string scanError);
            if (!string.IsNullOrEmpty(scanError)) libraryStatus=scanError;
            float split=width*.56f;
            Ink.Label(new Rect(10,50,split-115,32),entries.Count+" installed",18,Ink.White,bold:true);
            if (Ink.Button(new Rect(split-123,53,103,27),"Refresh"))
            {
                Mods.Refresh();
                libraryStatus="Mod folder refreshed.";
            }
            libraryScroll=LibraryScroll(new Rect(6,88,split-16,height-178),libraryScroll,entries.Count);
            for (int i=0;i<entries.Count;i++)
            {
                var entry=entries[i];
                string title=entry.Pack?.Name ?? Path.GetFileName(entry.Path);
                string secondary=entry.Pack==null ? "Unreadable pack" : entry.Pack.Id+"   ·   "+entry.Pack.Version;
                string tag=entry.Active ? "ENABLED" : entry.Requested || entry.Pack==null ? "BLOCKED" : "DISABLED";
                if (LibraryRow(i,split-36,title,secondary,tag,entry.Path==libraryMod,entry.Active?Ink.Cyan:Ink.Muted))
                {
                    libraryMod=entry.Path;
                    libraryPreset=0;
                    Click();
                }
            }
            GUI.EndScrollView();
            if (entries.Count==0) LibraryParagraph(new Rect(15,106,split-45,80),"Import a mod pack or install Harbor Foundry from Examples.",Ink.Muted);
            float x=split+8;
            float right=width-x-8;
            Ink.Box(new Rect(x,88,right,height-178),Ink.Fade(Ink.Panel,.78f));
            Ink.Border(new Rect(x,88,right,height-178),Ink.Line);
            var selected=entries.Find(item=>item.Path==libraryMod) ?? entries.FirstOrDefault();
            if (selected!=null) DrawInstalledDetails(selected,entries,new Rect(x+16,104,right-32,height-212));
            else
            {
                Ink.Label(new Rect(x+16,105,right-32,32),"Mods folder",20,Ink.White,bold:true);
                LibraryParagraph(new Rect(x+16,143,right-32,125),Mods.Folder,Ink.Muted);
            }

            float inputY=height-78;
            Ink.Label(new Rect(10,inputY-22,width-20,20),"Import a .json file by path",12,Ink.Muted);
            libraryImport=Ink.InputBox(new Rect(8,inputY,width-246,33),libraryImport,1024);
            if (Ink.Button(new Rect(width-229,inputY,102,33),"Import"))
            {
                try
                {
                    string path=libraryImport.Trim();
                    if (path.StartsWith("~/",StringComparison.Ordinal))
                        path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),path.Substring(2));
                    if (!string.Equals(Path.GetExtension(path),".json",StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Select a .json mod pack.");
                    string name=Mods.Install(Mods.ReadFile(path,Mods.PackLimit));
                    libraryMod=Path.Combine(Mods.Folder,name);
                    libraryStatus="Imported "+name+".";
                    libraryImport="";
                }
                catch (Exception ex) when (Mods.FileProblem(ex)) { libraryStatus=ex.Message; }
            }
            if (Ink.Button(new Rect(width-120,inputY,110,33),"Open folder")) LibraryOpenFolder(Mods.Folder);
        }

        void DrawInstalledDetails(Mods.LocalPack entry,List<Mods.LocalPack> entries,Rect rect)
        {
            GUI.BeginGroup(rect);
            var pack=entry.Pack;
            string title=pack?.Name ?? Path.GetFileName(entry.Path);
            Ink.Label(new Rect(0,0,rect.width,34),LibraryLine(title),23,Ink.White,bold:true);
            if (pack!=null)
            {
                Ink.Label(new Rect(0,38,rect.width,20),LibraryLine(pack.Id+"   ·   "+pack.Version+"   ·   "+pack.Author),13,Ink.Cyan);
                LibraryParagraph(new Rect(0,70,rect.width,75),pack.Description,Ink.Muted);
                int y=151;
                Ink.Label(new Rect(0,y,rect.width,25),"Dependencies",14,Ink.White,bold:true);
                y+=29;
                if (pack.Requires==null || pack.Requires.Length==0) Ink.Label(new Rect(0,y,rect.width,21),"None",13,Ink.Muted);
                else
                {
                    foreach (var need in pack.Requires.Take(5))
                    {
                        var dependency=entries.FirstOrDefault(p=>p.Pack?.Id==need?.Id && p.Active);
                        Ink.Label(new Rect(0,y,rect.width,21),LibraryLine((need?.Id ?? "Invalid")+"   "+(need?.AtLeast ?? "")+"+"),13,dependency!=null?Ink.Cyan:Ink.Gold);
                        y+=21;
                    }
                }
                var presets=Mods.Presets(pack);
                if (presets.Length>0)
                {
                    Ink.Label(new Rect(0,rect.height-153,rect.width,19),
                        "MATCH PRESETS  "+(libraryPreset%presets.Length+1)+" / "+presets.Length,12,Ink.Muted);
                    libraryPreset%=presets.Length;
                    ModPreset preset=presets[libraryPreset];
                    var use=new Rect(0,rect.height-132,rect.width-(presets.Length>1?49:0),32);
                    if (Ink.Button(use,"Use "+LibraryLine(preset.Name),false,LibraryLine(preset.Summary))) LibraryUsePreset(preset);
                    if (presets.Length>1 && Ink.Button(new Rect(use.xMax+5,use.y,44,32),"Next",false,"Next match preset",12))
                        libraryPreset=(libraryPreset+1)%presets.Length;
                }

                bool superseded=entry.Error?.StartsWith("Superseded",StringComparison.Ordinal)==true;
                if (!superseded && Ink.Button(new Rect(0,rect.height-38,Mathf.Min(216,rect.width),35),
                    entry.Active ? "Disable pack" : entry.Requested ? "Disable request" : "Enable with dependencies",entry.Active))
                {
                    Mods.SetEnabled(entry,!entry.Requested,entries);
                    libraryStatus=entry.Requested ? "Disabled for new matches." : "Enabled packs apply to new matches.";
                }
            }
            if (!string.IsNullOrWhiteSpace(entry.Error))
                LibraryParagraph(new Rect(0,rect.height-88,rect.width,45),entry.Error,Ink.Gold);
            GUI.EndGroup();
        }

        void DrawLibraryVault(float width,float height)
        {
            if (libraryPublishing)
            {
                DrawLibraryPublish(width,height);
                return;
            }
            float split=width*.56f;
            librarySearch=Ink.InputBox(new Rect(8,54,split-125,33),librarySearch,128);
            if (Ink.Button(new Rect(split-110,54,96,33),"Search")) LibraryBrowse(false);
            Ink.Label(new Rect(9,96,split-30,23),libraryBusy ? "Contacting service…" : libraryTotal+" results",14,Ink.Muted);
            if (Ink.Button(new Rect(width-151,54,143,33),libraryTab==1?"Publish a mod":"Publish a replay"))
            {
                libraryPublishing=true;
                libraryUpload=null;
                libraryUploadName="";
                libraryUploadDescription="";
                libraryStatus="";
                libraryScroll=Vector2.zero;
                if (libraryTab==2) LibraryFindReplays();
            }
            libraryScroll=LibraryScroll(new Rect(6,125,split-16,height-205),libraryScroll,libraryItems.Count);
            for (int i=0;i<libraryItems.Count;i++)
            {
                var item=libraryItems[i];
                if (LibraryRow(i,split-36,item.Name,LibraryByline(item),LibrarySize(item.Size),item.Id==librarySelected,Ink.Muted))
                {
                    librarySelected=item.Id;
                    Click();
                }
            }
            GUI.EndScrollView();
            if (libraryItems.Count==0 && !libraryBusy)
                LibraryParagraph(new Rect(15,142,split-45,80),"Search by title, author, version, or description.",Ink.Muted);
            if (libraryNext>=0 && !libraryBusy && Ink.Button(new Rect(8,height-68,136,29),"Load more"))
                LibraryBrowse(true);
            float x=split+8;
            float right=width-x-8;
            Ink.Box(new Rect(x,101,right,height-143),Ink.Fade(Ink.Panel,.78f));
            Ink.Border(new Rect(x,101,right,height-143),Ink.Line);
            var selected=libraryItems.Find(p=>p.Id==librarySelected) ?? libraryItems.FirstOrDefault();
            if (selected==null)
            {
                Ink.Label(new Rect(x+16,115,right-32,31),"Community service",20,Ink.White,bold:true);
                Ink.Label(new Rect(x+16,150,right-32,25),LibraryLine(libraryHost),13,Ink.Cyan);
                LibraryParagraph(new Rect(x+16,192,right-32,90),"Set the server address in Online. Select an item to inspect and download it.",Ink.Muted);
                return;
            }

            Ink.Label(new Rect(x+16,115,right-32,38),LibraryLine(selected.Name),23,Ink.White,bold:true);
            Ink.Label(new Rect(x+16,156,right-32,22),LibraryByline(selected)+"   ·   "+LibrarySize(selected.Size),13,Ink.Cyan);
            LibraryParagraph(new Rect(x+16,195,right-32,height-310),
                string.IsNullOrWhiteSpace(selected.Description) ? selected.FileName : selected.Description,Ink.Muted);
            if (!libraryBusy && Ink.Button(new Rect(x+16,height-92,Mathf.Min(220,right-32),35),
                libraryTab==1?"Install mod":"Save to local replays",true))
                LibraryDownload(selected);
        }

        void DrawLibraryPublish(float width,float height)
        {
            bool replay=libraryTab==2;
            if (Ink.Button(new Rect(8,55,118,31),"Back to vault"))
            {
                libraryPublishing=false;
                LibraryBrowse(false);
                return;
            }
            float split=width*.52f;
            Ink.Label(new Rect(138,54,split-145,34),replay?"Saved replays":"Installed mods",18,Ink.White,bold:true);
            var packs=replay ? null : Mods.Local(out _);
            int count=replay ? libraryReplayPaths.Length : packs.Count;
            libraryScroll=LibraryScroll(new Rect(6,101,split-16,height-143),libraryScroll,count);
            for (int i=0;i<count;i++)
            {
                var pack=replay ? null : packs[i].Pack;
                string path=replay ? libraryReplayPaths[i] : packs[i].Path;
                string title=pack?.Name ?? Path.GetFileNameWithoutExtension(path);
                string secondary=replay ? Path.GetFileName(path) : pack?.Author ?? "Unreadable";
                if (LibraryRow(i,split-36,title,secondary,"",path==libraryUpload,Ink.Cyan))
                {
                    libraryUpload=path;
                    libraryUploadName=LibraryCut(title,96);
                    libraryUploadDescription=LibraryCut(pack?.Description,256);
                    Click();
                }
            }
            GUI.EndScrollView();
            if (count==0)
                LibraryParagraph(new Rect(15,117,split-45,70),replay?"No local replays are available.":"Import a mod before publishing to the vault.",Ink.Muted);
            float x=split+8;
            float right=width-x-8;
            Ink.Box(new Rect(x,101,right,height-143),Ink.Fade(Ink.Panel,.78f));
            Ink.Border(new Rect(x,101,right,height-143),Ink.Line);
            x+=16;
            right-=32;
            Ink.Label(new Rect(x,112,right,38),"Publish to "+(replay?"replay":"mod")+" vault",22,Ink.White,bold:true);
            Ink.Label(new Rect(x,160,right,24),"Title",13,Ink.Muted);
            libraryUploadName=Ink.InputBox(new Rect(x,189,right,32),libraryUploadName,96);
            Ink.Label(new Rect(x,232,right,24),"Description",13,Ink.Muted);
            libraryUploadDescription=Ink.InputBox(new Rect(x,260,right,32),libraryUploadDescription,256);
            LibraryParagraph(new Rect(x,310,right,60),libraryUpload==null?"Select a local file to publish.":"Selected file · "+Path.GetFileName(libraryUpload),Ink.Muted);
            if (!libraryBusy && libraryUpload!=null && Ink.Button(new Rect(x,height-90,174,35),"Publish",true)) LibraryPublish();
        }

        void DrawLibraryExamples(float width,float height)
        {
            float split=width*.55f;
            Ink.Label(new Rect(10,50,split-25,32),"Example packs and scenarios",18,Ink.White,bold:true);
            GUI.BeginGroup(new Rect(6,87,split-16,height-146));
            for (int i=0;i<LibrarySamples.Length;i++)
            {
                if (!LibraryRow(i,split-17,LibrarySamples[i],i<2?"JSON mod pack":i==3?"Survival scenario":"Custom map","",i==librarySample,Ink.Muted)) continue;
                librarySample=i;
                Click();
            }
            GUI.EndGroup();
            float x=split+7;
            float right=width-x-8;
            Ink.Box(new Rect(x,87,right,height-129),Ink.Fade(Ink.Panel,.78f));
            Ink.Border(new Rect(x,87,right,height-129),Ink.Line);
            x+=16;
            right-=32;
            Ink.Label(new Rect(x,101,right,38),LibrarySamples[librarySample],22,Ink.White,bold:true);
            LibraryParagraph(new Rect(x,150,right,112),LibrarySampleDescriptions[librarySample],Ink.Muted);
            if (Ink.Button(new Rect(x,256,Mathf.Min(235,right),38),librarySample<2?"Install example":"Use in match setup",true))
                LibraryApplyExample(librarySample);
            if (Ink.Button(new Rect(x,303,Mathf.Min(235,right),34),"Export examples and guide"))
            {
                try
                {
                    for (int i=0;i<LibrarySampleFiles.Length;i++)
                        Mods.SaveNew(Mods.SamplesFolder,LibrarySampleFiles[i]+".json",LibraryResource(LibrarySampleFiles[i]).bytes);
                    Mods.SaveNew(Mods.SamplesFolder,"Modding.md",LibraryResource("Modding").bytes);
                    libraryStatus="Exported examples and Modding.md.";
                    LibraryOpenFolder(Mods.SamplesFolder);
                }
                catch (Exception ex) when (Mods.FileProblem(ex)) { libraryStatus=ex.Message; }
            }
        }

        static Vector2 LibraryScroll(Rect rect,Vector2 scroll,int count)
        {
            return GUI.BeginScrollView(rect,scroll,new Rect(0,0,rect.width-18,Mathf.Max(rect.height-1,count*56)),false,false);
        }

        bool LibraryRow(int index,float width,string title,string description,string tag,bool selected,Color color)
        {
            float y=index*56;
            var row=new Rect(0,y,width,52);
            Ink.Box(row,selected?Ink.Fade(Ink.Cyan,.11f):Ink.Fade(Ink.Panel,.67f));
            if (selected) Ink.Box(new Rect(0,y,3,52),Ink.Cyan);
            Ink.Border(row,selected?Ink.Fade(Ink.Cyan,.43f):Ink.Fade(Ink.Line,.7f));
            float titleWidth=width-(string.IsNullOrEmpty(tag)?24:119);
            Ink.Label(new Rect(13,y+3,titleWidth,24),LibraryLine(title),16,Ink.White,bold:true);
            Ink.Label(new Rect(13,y+28,titleWidth,19),LibraryLine(description),12,Ink.Muted);
            Ink.Label(new Rect(width-103,y+3,93,44),tag,12,color,TextAnchor.MiddleRight,true);
            return GUI.Button(row,GUIContent.none,GUIStyle.none);
        }

        static void LibraryParagraph(Rect rect,string text,Color color)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            GUI.BeginGroup(rect);
            int lineLimit=Mathf.Max(10,Mathf.FloorToInt(rect.width/7.5f));
            int y=0;
            string remaining=LibraryCut(text.Replace('\t',' '),2000).Trim();
            while (remaining.Length>0 && y+21<=rect.height)
            {
                int length=Math.Min(lineLimit,remaining.Length);
                int newline=remaining.IndexOf('\n',0,length);
                if (newline>=0) length=newline;
                else if (length<remaining.Length && remaining[length]!=' ')
                {
                    int space=remaining.LastIndexOf(' ',length-1,length);
                    if (space>lineLimit/2) length=space;
                }
                Ink.Label(new Rect(0,y,rect.width,21),LibraryLine(remaining.Substring(0,length)),14,color);
                remaining=remaining.Substring(length).TrimStart();
                y+=21;
            }
            GUI.EndGroup();
        }

        static string LibraryCut(string text,int max) => string.IsNullOrEmpty(text) ? "" : text.Length<=max ? text : text.Substring(0,max);
        static string LibraryLine(string text) => LibraryCut(text,240).Replace('\r',' ').Replace('\n',' ').Replace('<','‹').Replace('>','›');
        static string LibrarySize(int bytes) => bytes>=1024*1024 ? (bytes/(1024f*1024f)).ToString("0.0")+" MiB" : Mathf.Max(1,bytes/1024)+" KiB";

        static string LibraryByline(VaultItem item)
        {
            string author=string.IsNullOrWhiteSpace(item.Author)?"Anonymous":LibraryLine(item.Author);
            return string.IsNullOrWhiteSpace(item.Version)?author:author+"   ·   "+LibraryLine(item.Version);
        }

        void LibraryBrowse(bool more)
        {
            string kind=LibraryKind(libraryTab);
            if (!more)
            {
                libraryItems.Clear();
                librarySelected=null;
                libraryScroll=Vector2.zero;
                libraryLastQuery=librarySearch;
                libraryTotal=0;
                libraryNext=-1;
            }
            int request=++libraryRequest;
            libraryHost=Hub.Url;
            libraryBusy=true;
            libraryStatus="";
            int offset=more?libraryNext:0;
            Hub.Get("/v1/vault/"+kind+"?q="+Uri.EscapeDataString(libraryLastQuery)+"&offset="+offset,json=>
            {
                if (request!=libraryRequest) return;
                libraryBusy=false;
                try
                {
                    var list=JsonUtility.FromJson<VaultListing>(json);
                    if (list?.Items==null) throw new InvalidDataException("The service returned an invalid vault listing.");
                    foreach (var item in list.Items)
                        if (item!=null && Mods.Token(item.Id,96) && libraryItems.All(p=>p.Id!=item.Id)) libraryItems.Add(item);
                    if (librarySelected==null && libraryItems.Count!=0) librarySelected=libraryItems[0].Id;
                    libraryTotal=list.Total;
                    libraryNext=list.Next>offset ? list.Next : -1;
                }
                catch (Exception ex) when (Mods.FileProblem(ex)) { libraryStatus=ex.Message; }
            },error=>LibraryFail(request,error));
        }

        void LibraryDownload(VaultItem selected, string folder = null)
        {
            bool replay=libraryTab==2;
            int request=++libraryRequest;
            libraryBusy=true;
            libraryStatus="Downloading "+selected.Name+"…";
            Hub.Get("/v1/vault/"+LibraryKind(libraryTab)+"/"+Uri.EscapeDataString(selected.Id),json=>
            {
                if (request!=libraryRequest) return;
                libraryBusy=false;
                try
                {
                    var item=JsonUtility.FromJson<VaultItem>(json);
                    int limit=replay?VaultReplayLimit:Mods.PackLimit;
                    if (item?.Id!=selected.Id) throw new InvalidDataException("The service returned a different vault item.");
                    byte[] bytes=ReadVaultPayload(item.Data,selected.Id,item.Size,limit);
                    if (replay)
                    {
                        using var replayFile=new MemoryStream(bytes,false);
                        Records.Load(replayFile);
                        string title=ReplayVaultName(selected.Name);
                        Mods.SaveNew(folder ?? Records.Folder,"vault-"+selected.Id.Substring(0,16)+"-"+title+".tide",bytes);
                        libraryStatus="Saved. Open Match history to watch this replay.";
                    }
                    else
                    {
                        string name=folder==null ? Mods.Install(bytes) : Mods.Install(bytes,folder);
                        libraryMod=Path.Combine(folder ?? Mods.Folder,name);
                        libraryStatus="Installed "+selected.Name+". Enable it under Installed mods.";
                    }
                    Click();
                }
                catch (Exception ex) when (Mods.FileProblem(ex)) { libraryStatus=ex.Message; }
            },error=>LibraryFail(request,error));
        }

        internal static byte[] ReadVaultPayload(string encoded,string digest,int size,int limit)
        {
            if (encoded==null || digest?.Length!=64 || size<=0 || size>limit || encoded.Length>4*((limit+2)/3))
                throw new InvalidDataException("The service returned an invalid vault file.");
            byte[] bytes=Convert.FromBase64String(encoded);
            if (bytes.Length!=size)
                throw new InvalidDataException("The downloaded file size differs from the vault listing.");
            using var hash=SHA256.Create();
            string computed=BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
            if (computed!=digest) throw new InvalidDataException("The downloaded file checksum differs from the vault listing.");
            return bytes;
        }

        static string ReplayVaultName(string title)
        {
            title=LibraryCut(title,64).Trim();
            if (title.Length==0) return "recording";
            return new string(title.Select(c=>char.IsLetterOrDigit(c) || c=='-' || c==' ' ? c : '_').ToArray());
        }

        void LibraryPublish()
        {
            bool replay=libraryTab==2;
            byte[] bytes;
            ModPack pack=null;
            string version;
            try
            {
                if (string.IsNullOrWhiteSpace(libraryUploadName)) throw new InvalidDataException("Enter a title.");
                bytes=Mods.ReadFile(libraryUpload,replay?VaultReplayLimit:Mods.PackLimit);
                if (replay)
                {
                    using var replayFile=new MemoryStream(bytes,false);
                    version=Records.Load(replayFile).Version.ToString(System.Globalization.CultureInfo.InvariantCulture);
                }
                else
                {
                    pack=Mods.Read(bytes);
                    version=LibraryCut(pack.Version,32);
                }
            }
            catch (Exception ex) when (Mods.FileProblem(ex))
            {
                libraryStatus=ex.Message;
                return;
            }

            var item=new VaultItem
            {
                Name=libraryUploadName.Trim(), Author=LibraryCut(string.IsNullOrWhiteSpace(pack?.Author)?Hub.Name:pack.Author,64),
                Description=libraryUploadDescription, Version=version,
                FileName=Path.GetFileName(libraryUpload), Data=Convert.ToBase64String(bytes)
            };
            int request=++libraryRequest;
            libraryBusy=true;
            libraryStatus="Publishing "+item.Name+"…";
            Hub.Post("/v1/vault/"+LibraryKind(libraryTab),JsonUtility.ToJson(item),_=>
            {
                if (request!=libraryRequest) return;
                libraryBusy=false;
                libraryStatus="Published "+item.Name+".";
                Click();
            },error=>LibraryFail(request,error));
        }

        void LibraryFail(int request,string error)
        {
            if (request!=libraryRequest) return;
            libraryBusy=false;
            libraryStatus=string.IsNullOrWhiteSpace(error) ? "The vault could not be reached." : error;
        }

        void LibraryFindReplays()
        {
            try
            {
                Directory.CreateDirectory(Records.Folder);
                libraryReplayPaths=Directory.EnumerateFiles(Records.Folder,"*.tide")
                    .OrderByDescending(File.GetLastWriteTimeUtc).Take(128).ToArray();
            }
            catch (Exception ex) when (Mods.FileProblem(ex)) { libraryStatus=ex.Message; }
        }

        static TextAsset LibraryResource(string name)
        {
            return Resources.Load<TextAsset>("TidelockLibrary/"+name) ?? throw new IOException("Missing example "+name+".");
        }

        void LibraryOpenFolder(string folder)
        {
            try
            {
                Directory.CreateDirectory(folder);
                Application.OpenURL(new Uri(folder+Path.DirectorySeparatorChar).AbsoluteUri);
            }
            catch (Exception ex) when (Mods.FileProblem(ex)) { libraryStatus=ex.Message; }
        }

        void LibraryApplyExample(int sample)
        {
            try
            {
                if (sample<2)
                {
                    if (sample==1) Mods.Install(LibraryResource(LibrarySampleFiles[0]).bytes);
                    string installed=Mods.Install(LibraryResource(LibrarySampleFiles[sample]).bytes);
                    libraryMod=Path.Combine(Mods.Folder,installed);
                    libraryStatus="Example installed. Enable it under Installed mods.";
                    libraryTab=0;
                    libraryScroll=Vector2.zero;
                }
                else
                {
                    LibraryUsePreset(new ModPreset
                    {
                        Name=LibrarySamples[sample], Km=sample==4 ? 10 : 5,
                        Map=LibraryResource(sample==3 ? "oxhead-reach" : LibrarySampleFiles[sample]).text,
                        Scenario=sample==3 ? LibraryResource("hold-at-oxhead").text : ""
                    });
                    if (sample==3)
                    {
                        Options.Army=1;
                        Options.Seats=new[]
                        {
                            new Seat{Name="Commander",Faction=0,Team=0,Spawn=0},
                            new Seat{Name="Froth patrol",Faction=1,Team=1,Spawn=1,AI=true}
                        };
                    }
                }
            }
            catch (Exception ex) when (Mods.FileProblem(ex)) { libraryStatus=ex.Message; }
        }

        void LibraryUsePreset(ModPreset preset)
        {
            Mods.UsePreset(Options,preset,out libraryStatus);
        }
    }
}
