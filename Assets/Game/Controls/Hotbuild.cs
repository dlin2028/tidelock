using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        float zoomFactor = 1;
        bool mapPinned;
        readonly Dictionary<ActionKind,string> hotOrders = new()
        {
            [ActionKind.Move]="Move", [ActionKind.Attack]="Attack", [ActionKind.Advance]="Attack move",
            [ActionKind.Patrol]="Patrol", [ActionKind.Stop]="Stop", [ActionKind.Assist]="Assist",
            [ActionKind.Guard]="Guard", [ActionKind.Ground]="Ground fire", [ActionKind.Formation]="Formation",
            [ActionKind.Repeat]="Repeat production", [ActionKind.Repair]="Repair", [ActionKind.Reclaim]="Reclaim",
            [ActionKind.AreaReclaim]="Area reclaim", [ActionKind.Coordinate]="Synchronize"
        };
        static readonly (string name,KeyCode key,int mods)[] defaults =
        {
            ("Factories",KeyCode.W,0), ("Power",KeyCode.S,0), ("Extraction",KeyCode.F,0),
            ("Ground defenses",KeyCode.X,0), ("Air defenses",KeyCode.C,0), ("Coastal defenses",KeyCode.V,0),
            ("Intel",KeyCode.E,0), ("Shields",KeyCode.R,0), ("Storage",KeyCode.D,0),
            ("Strategic weapons",KeyCode.T,0), ("Support buildings",KeyCode.Y,0),
            ("Nearest engineer",KeyCode.Period,4), ("Focus engineer",KeyCode.Period,1),
            ("Add engineer",KeyCode.Period,5), ("Nearest scout",KeyCode.E,2),
            ("Land army",KeyCode.D,2), ("Air army",KeyCode.A,2), ("Naval army",KeyCode.S,2),
            ("Land factory",KeyCode.D,3), ("Air factory",KeyCode.A,3), ("Naval factory",KeyCode.S,3),
            ("Same blueprint",KeyCode.F5,4), ("Same tier",KeyCode.F6,4),
            ("Same category",KeyCode.F7,4), ("Next category",KeyCode.F8,4),
            ("Cycle factories",KeyCode.F3,4), ("Select army",KeyCode.F9,4),
            ("Cycle engineers",KeyCode.F2,4), ("Commander",KeyCode.Comma,0), ("Select commander",KeyCode.Comma,4),
            ("Distribute orders",KeyCode.Z,1), ("Copy orders",KeyCode.C,2), ("Paste orders",KeyCode.V,2),
            ("Append orders",KeyCode.V,3), ("Split selection",KeyCode.H,2),
            ("Save production",KeyCode.F,2), ("Apply production",KeyCode.F,3),
            ("Finish current only",KeyCode.Escape,1), ("Pin map",KeyCode.M,2),
            ("Move",KeyCode.Alpha1,0), ("Attack",KeyCode.Alpha2,0), ("Attack move",KeyCode.A,0),
            ("Patrol",KeyCode.Q,0), ("Stop",KeyCode.Escape,0), ("Assist",KeyCode.I,0),
            ("Guard",KeyCode.G,0), ("Ground fire",KeyCode.R,4), ("Formation",KeyCode.F,4),
            ("Repeat production",KeyCode.Z,0), ("Repair",KeyCode.U,4), ("Reclaim",KeyCode.I,4),
            ("Area reclaim",KeyCode.V,4), ("Synchronize",KeyCode.T,4),
            ("Alert",KeyCode.F5,0), ("Move ping",KeyCode.F6,0), ("Attack ping",KeyCode.F7,0), ("Marker",KeyCode.F8,0),
            ("Engineer",KeyCode.W,0), ("Recon",KeyCode.E,0), ("Frontline",KeyCode.T,0),
            ("Indirect",KeyCode.Y,0), ("Anti-air",KeyCode.U,0), ("Heavy",KeyCode.R,0),
            ("Support",KeyCode.S,0), ("Transport",KeyCode.F,0), ("Strike",KeyCode.X,0), ("Upgrade factory",KeyCode.M,0)
        };
        readonly Dictionary<string,(KeyCode key,int mods)> chords = new();
        void LoadChords()
        {
            foreach (var d in defaults)
            {
                int v = PlayerPrefs.GetInt("hotbind."+d.name, (int)d.key*8+d.mods);
                chords[d.name] = ((KeyCode)(v/8),v%8);
            }
            zoomFactor=PlayerPrefs.GetFloat("hotZoom",1);
        }
        string HotLabel(string name)
        {
            if (!chords.TryGetValue(name,out var c)) return "";
            return ((c.mods&2)!=0?"Ctrl+":"")+((c.mods&4)!=0?"Alt+":"")+((c.mods&1)!=0?"Shift+":"")+ShortKey(c.key);
        }
        static string Family(Spec d,bool factory)
        {
            if (factory) return d.Role switch {
                Role.Cruiser when d.Id == "1.escort3" => "Indirect",
                Role.Engineer=>"Engineer",Role.Scout=>"Recon",Role.Artillery or Role.Bomber or Role.MissileSub=>"Indirect",
                Role.AA or Role.Cruiser=>"Anti-air",Role.Heavy or Role.Battleship or Role.Battlecruiser=>"Heavy",
                Role.Transport or Role.Carrier=>"Transport",Role.Shield or Role.Radar or Role.Stealth=>"Support",
                Role.Submarine or Role.Gunship or Role.TorpedoBomber=>"Strike",_=>"Frontline"};
            return d.Role switch {
                Role.Factory=>"Factories",Role.Generator or Role.Reactor=>"Power",Role.Extractor or Role.Hydro=>"Extraction",
                Role.AA or Role.Interceptor or Role.AntiNuke=>"Air defenses",Role.Torpedo=>"Coastal defenses",
                Role.Radar or Role.Sonar or Role.Omni or Role.Jammer=>"Intel",Role.Shield or Role.Stealth=>"Shields",
                Role.MassStorage or Role.EnergyStorage or Role.Fabricator=>"Storage",Role.Wall or Role.Turret=>"Ground defenses",
                Role.Silo or Role.Supergun or Role.Artillery or Role.Missile=>"Strategic weapons",_=>"Support buildings"};
        }
        string FamilyLabel(Spec d,bool factory)=>HotLabel(Family(d,factory));
        readonly List<Spec> cyclePlans=new();
        float cycleUntil;
        string lastFamily;
        int cycleIndex,cycleLead;
        bool HotInput(FieldKeys k)
        {
            int mods=(k.Shift?1:0)+(k.Control?2:0)+(k.Alt?4:0);
            Unit lead=Lead;
            bool factory=lead!=null && lead.Def.Factory!=Branch.None;
            foreach (var d in defaults)
            {
                var c=chords[d.name];
                if (!k.Down(c.key)) continue;
                if (Tool==ActionKind.Build && constructionSlot>=0 && c.key==KeyCode.R && !k.Alt && !k.Control) return false;
                int context = HotContext(d.name);
                bool production = context < 0;
                bool build = context > 0;
                if ((build || production) && (factory!=production || lead==null || !lead.CanPlan || (!factory && !lead.Def.Builder))) continue;
                if (c.mods!=mods && !(c.mods==(mods&~1) && (build || production || hotOrders.ContainsValue(d.name)))) continue;
                SyncDeckSelection();
                if (d.name=="Upgrade factory")
                {
                    if (W.CanUpgrade(lead,lead.Def.Upgrade)) HudSend(ActionKind.Upgrade,text:lead.Def.Upgrade);
                    else Toast("Factory upgrade unavailable");
                    return true;
                }
                if (build || production)
                {
                    cyclePlans.Clear();
                    foreach(var spec in W.Specs.Values)
                        if(factory==(spec.MadeAt!=Branch.None) && Family(spec,factory)==d.name && hudBuilders.Exists(u=>W.CanMake(u,spec))) cyclePlans.Add(spec);
                    if(cyclePlans.Count==0){ Toast("Unavailable • "+d.name); return true; }
                    cyclePlans.Sort((a,b)=>a.Tier!=b.Tier?b.Tier.CompareTo(a.Tier):
                        a.Factory!=b.Factory?a.Factory.CompareTo(b.Factory):
                        a.Role!=b.Role ? (a.Role==Role.Wall?1:b.Role==Role.Wall?-1:a.Role.CompareTo(b.Role)) : CompareVariants(a,b));
                    cycleIndex=!factory && Tool==ActionKind.Build && lastFamily==d.name && cycleLead==lead.Id && Time.unscaledTime<cycleUntil
                        ? (cycleIndex+1)%cyclePlans.Count : 0;
                    cycleLead=lead.Id; lastFamily=d.name; cycleUntil=Time.unscaledTime+.95f;
                    var plan=cyclePlans[cycleIndex];
                    ChoosePlan(plan,factory,false,k.Shift);
                    if(!factory) Toast(RoleTitle(plan)+"   "+(cycleIndex+1)+" / "+cyclePlans.Count);
                    return true;
                }
                switch(d.name)
                {
                    case "Nearest engineer": case "Focus engineer": case "Add engineer": case "Nearest scout":
                    case "Land factory": case "Naval factory": case "Air factory": Nearest(d.name); break;
                    case "Land army": case "Naval army": case "Air army":
                        SelectFieldUnits(u=>u.Ready && !u.Def.Building && !u.Def.Builder && u.Role!=Role.Commander &&
                            u.Role!=Role.Transport && (u.Layer==Layer.Air?"Air army":u.Layer is Layer.Sub or Layer.Naval?"Naval army":"Land army")==d.name,false,false); break;
                    case "Same blueprint": SelectFieldMatch(FieldMatch.Blueprint); break;
                    case "Same tier": SelectFieldMatch(FieldMatch.Tier); break;
                    case "Same category": SelectFieldMatch(FieldMatch.Category); break;
                    case "Next category": CycleFieldCategory(); break;
                    case "Cycle factories": QuickSelect(QuickPick.Factory,false); break;
                    case "Cycle engineers": QuickSelect(QuickPick.Engineer,false); break;
                    case "Select army": QuickSelect(QuickPick.Army,false); break;
                    case "Commander": case "Select commander":
                        SelectFieldUnits(u=>u.Role==Role.Commander,false,false);
                        if(d.name=="Commander" && Lead?.Role==Role.Commander) Focus(Lead.Pos); break;
                    case "Split selection":
                        Selected.Sort((a,b)=> (W.Get(a).Pos-Cursor).sqrMagnitude.CompareTo((W.Get(b).Pos-Cursor).sqrMagnitude));
                        Selected.RemoveRange((Selected.Count+1)/2,Selected.Count/2); CancelTool(); break;
                    case "Pin map":
                        mapPinned=!mapPinned;
                        if(hudDrawer==HudDrawer.Map) DismissHudDrawer();
                        break;
                    case "Alert": case "Move ping": case "Attack ping": case "Marker":
                        if(fieldPointerInWorld) Send(new Command{Kind=ActionKind.Ping,Pos=Cursor,Text=d.name,Value=d.name=="Marker"?1:0}); break;
                    case "Copy orders": case "Paste orders": case "Append orders": case "Distribute orders":
                    case "Save production": case "Apply production": case "Finish current only": QueueAction(d.name); break;
                    case "Repeat production": if(factory) ActivateUtility(lead,ActionKind.Repeat); break;
                    default:
                        foreach(var pair in hotOrders)
                            if(pair.Value==d.name && lead!=null && new OrderOptions(hudSelected,Local).Allows(pair.Key))
                                ActivateOrder(pair.Key);
                        break;
                }
                return true;
            }
            return false;
        }
        void Nearest(string action)
        {
            Unit best=null;
            float distance=float.PositiveInfinity;
            foreach(var u in W.Units)
            {
                if(!FieldSelectable(u) || !u.CanPlan) continue;
                bool ok=action switch {
                    "Land factory"=>u.Def.Factory==Branch.Land,"Naval factory"=>u.Def.Factory==Branch.Naval,
                    "Air factory"=>u.Def.Factory==Branch.Air,"Nearest scout"=>u.Role==Role.Scout && FieldIdle(u),
                    _=>u.Role==Role.Engineer && FieldIdle(u) && (action!="Add engineer" || !Selected.Contains(u.Id))};
                if(!ok) continue;
                float range=(u.Pos-Cursor).sqrMagnitude;
                if(range<distance){best=u;distance=range;}
            }
            if(best==null){Toast("No available match");return;}
            fieldIds.Clear();fieldIds.Add(best.Id);
            SelectFieldIds(fieldIds,action=="Add engineer");
            if(action=="Focus engineer") Focus(best.Pos);
        }
    }
}
