using System.Collections.Generic;
using UnityEngine;
using static Tide.Ink;

namespace Tide
{
    public partial class Game
    {
        Rect QuickRow => new Rect(8, 142, 213, 29);
        Rect ScoreRect => new Rect(Width-204, 99, 196, Mathf.Min(W.Players.Length,6)*22);
        Rect GroupChip(int slot) => new Rect(8 + slot%2*108, 176 + slot/2*30, 104, 28);
        bool HotSideHit(Vector2 mouse)
        {
            if (QuickRow.Contains(mouse)) return true;
            if (!InLesson && hudDrawer==HudDrawer.None && ScoreRect.Contains(mouse)) return true;
            for(int i=0;i<fieldGroups.Length;i++)
                if(fieldGroups[i]!=null && GroupChip(i).Contains(mouse)) return true;
            return false;
        }

        void HotScores()
        {
            Rect r=ScoreRect;
            if(HudPress(r,false,true,"Players and kills • Open the team panel")) HudToggleDrawer(HudDrawer.Team);
            if(Event.current.type!=EventType.Repaint) return;
            for(int i=0;i<Mathf.Min(W.Players.Length,6);i++)
            {
                var player=W.Players[i];
                float y=r.y+22*i;
                Ink.Box(new Rect(r.x+4,y+5,3,12),Team(i));
                Ink.Label(new Rect(r.x+12,y,108,22),HudFit(player.Seat.Name,108,13),13,player.Out?hudMute:hudText);
                Ink.Label(new Rect(r.x+122,y,66,22),player.Out?"Out":player.Kills+" kills",12,hudMute,TextAnchor.MiddleRight);
            }
        }

        void HotGroups()
        {
            var r=QuickRow;
            if (HudPill(new Rect(r.x,r.y,78,29),"Idle  "+hudIdleEngineers.Label,false,hudIdleEngineers.Value>0,
                "Cycle idle engineers • "+HotLabel("Cycle engineers")+" • Shift selects all"))
                QuickSelect(QuickPick.Engineer,Event.current.shift);
            if (HudPill(new Rect(r.x+81,r.y,77,29),"Factories "+hudReadyFactories.Label,false,hudReadyFactories.Value>0,
                "Cycle factories • "+HotLabel("Cycle factories")+" • Shift selects idle"))
                QuickSelect(QuickPick.Factory,Event.current.shift);
            if (HudPill(new Rect(r.x+161,r.y,52,29),"Army",false,true,"Select combat units • "+HotLabel("Select army")))
                QuickSelect(QuickPick.Army,Event.current.shift);
            for (int i=0;i<fieldGroups.Length;i++)
            {
                if (fieldGroups[i]==null) continue;
                int count=0;
                Unit first=null;
                foreach(int id in fieldGroups[i])
                {
                    var u=W.Get(id);
                    if(u==null || !FieldSelectable(u)) continue;
                    first??=u;
                    count++;
                }
                if(first==null) continue;
                var cell=GroupChip(i);
                string key=(i<2?"Alt+":"")+((i+1)%10);
                if(HudPress(cell,Selected.Contains(first.Id),true,key+" • Recall group. Shift adds, Ctrl replaces."))
                {
                    if(Event.current.control || Event.current.command) SetFieldGroup(i);
                    else RecallFieldGroup(i,Event.current.shift);
                }
                StrategicIcon(new Rect(cell.x+4,cell.y+3,22,22),first.Def,hudTeal);
                Ink.Label(new Rect(cell.x+28,cell.y,72,28),key+"   ×"+count,12,hudText,TextAnchor.MiddleCenter,true);
            }
        }

        readonly List<Order> savedOrders = new();
        void QueueAction(string action)
        {
            Unit lead=SyncDeckSelection();
            if(lead==null || lead.Owner!=Local) return;
            if(action=="Finish current only")
            {
                HudSend(ActionKind.FinishProduction);
                return;
            }
            if(action=="Save production" || action=="Apply production")
            {
                if(lead.Def.Factory==Branch.None) return;
                string key="production."+lead.Def.Id;
                if(action=="Save production")
                {
                    PlayerPrefs.SetString(key,string.Join("|",lead.Queue));
                    PlayerPrefs.Save();
                    Toast("Saved "+lead.Queue.Count+" jobs");
                }
                else
                {
                    foreach(string id in PlayerPrefs.GetString(key,"").Split('|'))
                        if(W.Specs.TryGetValue(id,out var spec) && W.CanMake(lead,spec))
                            HudSend(ActionKind.Train,text:id);
                }
                return;
            }
            bool distribute=action=="Distribute orders";
            var source=lead.Def.Factory==Branch.None?lead.Orders:lead.Rally;
            if(action=="Copy orders")
            {
                savedOrders.Clear();
                foreach(var o in source) savedOrders.Add(o.Copy());
                Toast("Copied "+savedOrders.Count+" orders");
                return;
            }
            var list=distribute?source:savedOrders;
            if(list.Count==0){ Toast("No orders"); return; }
            // Send one command per destination, preserving normal multi-unit move spacing.
            var eligible = new List<Unit>();
            foreach (var unit in hudSelected)
                if (unit.Owner == Local && unit.CanPlan) eligible.Add(unit);
            if (eligible.Count == 0) return;
            var ids = new List<int>();
            for (int j = 0; j < list.Count; j++)
            {
                Order order = list[j];
                ids.Clear();
                for (int i = distribute ? j % eligible.Count : 0; i < eligible.Count; i += distribute ? list.Count : 1)
                {
                    var unit = eligible[i];
                    if (order.Kind == ActionKind.Build &&
                        (!W.Specs.TryGetValue(order.Text, out var spec) || !W.CanMake(unit, spec))) continue;
                    ids.Add(unit.Id);
                }
                if (ids.Count == 0) continue;
                Send(new Command {
                    Kind = order.Kind, Pos = order.Pos, Target = order.Target, Text = order.Text,
                    Value = order.Value, Ids = ids.ToArray(),
                    Append = action == "Append orders" || j >= (distribute ? eligible.Count : 1)
                });
            }
        }

        void ArmyStrip(Rect r,Unit lead)
        {
            HudTallySelection(out _,out _);
            int columns=Mathf.Max(1,(int)((r.width-54)/76));
            int pages=Mathf.Max(1,(hudComposition.Count+columns-1)/columns);
            Rect lane=HudStripRow(new Rect(r.x,r.y,r.width,68),ref hudCompositionPage,pages);
            for(int i=0;i<columns;i++)
            {
                int index=hudCompositionPage*columns+i;
                if(index>=hudComposition.Count) break;
                var group=hudComposition[index];
                Rect cell=new Rect(lane.x+76*i,lane.y,70,68);
                Portrait(cell,group.Def);
                var badge=new Rect(cell.xMax-42,cell.yMax-20,42,20);
                Ink.Box(badge,hudDeep);
                Ink.Label(badge,"×"+group.Count,14,hudText,TextAnchor.MiddleCenter,true);
                PreviewPlan(cell,group.Def,"Click to isolate • Right-click or Shift to remove • Ctrl to select on screen");
                var e=Event.current;
                if(cell.Contains(Pointer) && e.type==EventType.MouseDown && e.button<2)
                {
                    if(e.control || e.command) SelectFieldUnits(u=>u.Def==group.Def,true,false);
                    else HudFilterComposition(group.Def,e.button==1 || e.shift);
                    e.Use();
                    break;
                }
            }
            CombatUtilities(new Rect(r.x,r.yMax-32,r.width,32),lead);
        }

        string searchHot="",editingHot="",feedbackHot="";
        int pageHot;
        void HotGuide(Rect r)
        {
            float x=r.x,y=r.y+48;
            if(guidePage==0)
            {
                editingHot="";
                string[] hints={
                    "Select your commander with "+HotLabel("Commander")+"  •  Press "+HotLabel("Factories")+" repeatedly to cycle factories. Shift-click to queue sites.",
                    "Power   "+HotLabel("Power")+"      Extraction   "+HotLabel("Extraction")+"      Ground defense   "+HotLabel("Ground defenses")+"      Intel   "+HotLabel("Intel"),
                    "Select the nearest land factory with "+HotLabel("Land factory")+" even while it is under construction.",
                    "Engineer   "+HotLabel("Engineer")+"      Recon   "+HotLabel("Recon")+"      Frontline   "+HotLabel("Frontline")+"      Hold Shift for five units.",
                    "Repeat   "+HotLabel("Repeat production")+"      Finish current only   Shift+Esc      Save / append production   "+HotLabel("Save production")+" / "+HotLabel("Apply production"),
                    "Nearest idle engineer   "+HotLabel("Nearest engineer")+"      Center on engineer   "+HotLabel("Focus engineer")+"      Add   "+HotLabel("Add engineer"),
                    "Land army   "+HotLabel("Land army")+"      Air army   "+HotLabel("Air army")+"      Navy   "+HotLabel("Naval army")+"      Split   "+HotLabel("Split selection"),
                    "Right-click for a context order. Shift adds waypoints. Shift-right-click a waypoint to remove it.",
                    "Copy   "+HotLabel("Copy orders")+"      Paste   "+HotLabel("Paste orders")+"      Append   "+HotLabel("Append orders")+"      Distribute   "+HotLabel("Distribute orders"),
                    "Pin map   "+HotLabel("Pin map")+"      Hold Space + WASD to pan. Esc cancels targeting before stopping units.",
                    "Click a portrait to isolate its type. Right-click to subtract. Right-drag terrain to draw a formation.",
                    "Drag pending jobs to reorder. Shift-click to build next. Home / End open and close split view.",
                    "Ctrl + number saves a group. Alt+1 / Alt+2 recall groups 1 and 2. Other groups use the number alone."};
                foreach(string hint in hints){ Label(new Rect(x,y,1050,35),hint,16,hudText); y+=35; }
                Label(new Rect(x,y,220,36),"Wheel zoom   "+zoomFactor.ToString("0.0")+"×",16,hudTeal);
                if(Button(new Rect(x+220,y,60,36),"−")) SetWheel(zoomFactor-.1f);
                if(Button(new Rect(x+288,y,60,36),"+")) SetWheel(zoomFactor+.1f);
                return;
            }
            if(Button(new Rect(x,y+490,184,34),"Copy profile"))
            {
                var values=new List<string>{"Tidelock-1"};
                foreach(var d in defaults)
                {
                    var c=chords[d.name];
                    values.Add(((int)c.key*8+c.mods).ToString());
                }
                GUIUtility.systemCopyBuffer=string.Join(",",values);
                feedbackHot="Copied to clipboard";
            }
            if(Button(new Rect(x+196,y+490,184,34),"Paste profile"))
                feedbackHot=ImportHot()? "Profile loaded":"Invalid profile";
            var ev=Event.current;
            if(editingHot!="" && ev.type==EventType.KeyDown && ev.keyCode!=KeyCode.None)
            {
                var key=ev.keyCode;
                if(key is not (KeyCode.LeftShift or KeyCode.RightShift or KeyCode.LeftControl or KeyCode.RightControl or KeyCode.LeftAlt or KeyCode.RightAlt))
                {
                    int mods=(ev.shift?1:0)+(ev.control?2:0)+(ev.alt?4:0);
                    feedbackHot=key==KeyCode.Escape || ReservedHot(key)?"Reserved key":"";
                    foreach(var d in defaults)
                    {
                        if(d.name==editingHot || (HotContext(d.name)*HotContext(editingHot)==-1)) continue;
                        var c=chords[d.name];
                        if(c.key==key && (c.mods==mods || (c.mods&6)==(mods&6) && (HotContext(d.name)!=0 || HotContext(editingHot)!=0)))
                            feedbackHot="Used by "+d.name;
                    }
                    if(feedbackHot==""){
                        PlayerPrefs.SetInt("hotbind."+editingHot,(int)key*8+mods);
                        PlayerPrefs.Save(); LoadChords();
                    }
                    editingHot="";
                }
                ev.Use();
            }
            Label(new Rect(x,y,86,34),"Search",16,hudMute);
            var query=GUI.TextField(new Rect(x+88,y,290,32),searchHot,32);
            if(searchHot!=query){searchHot=query;pageHot=0;}
            Label(new Rect(x+390,y,330,34),editingHot==""?feedbackHot:"Press keys for "+editingHot,15,hudGold);
            if(Button(new Rect(x+724,y,100,34),"Reset")){
                foreach(var d in defaults) PlayerPrefs.DeleteKey("hotbind."+d.name);
                PlayerPrefs.Save(); LoadChords(); editingHot=feedbackHot="";
            }
            if(Button(new Rect(x+840,y,90,34),"Previous")) pageHot=Mathf.Max(0,pageHot-1);
            int n=0;
            foreach(var d in defaults)
            {
                if(d.name.IndexOf(searchHot,System.StringComparison.OrdinalIgnoreCase)<0) continue;
                int slot=n++-pageHot*22;
                if(slot<0 || slot>=22) continue;
                float left=x+535*(slot/11),top=y+46+39*(slot%11);
                Label(new Rect(left,top,250,35),d.name,16,hudText);
                if(Button(new Rect(left+255,top,246,35),HotLabel(d.name),editingHot==d.name) && d.key!=KeyCode.Escape)
                {editingHot=d.name;GUI.FocusControl(null);}
            }
            if(n>(pageHot+1)*22 && Button(new Rect(x+940,y,90,34),"Next")) pageHot++;
        }
        bool ImportHot()
        {
            var parts=GUIUtility.systemCopyBuffer.Trim().Split(',');
            if(parts.Length!=defaults.Length+1 || parts[0]!="Tidelock-1") return false;
            var values=new int[defaults.Length];
            for(int i=0;i<values.Length;i++)
            {
                var d=defaults[i];
                if(!int.TryParse(parts[i+1],out int v) || v<8 || v>=(int)KeyCode.Mouse0*8) return false;
                var k=(KeyCode)(v/8);
                if(!System.Enum.IsDefined(typeof(KeyCode),k) || ReservedHot(k)) return false;
                if((k==KeyCode.Escape || d.key==KeyCode.Escape) && v!=(int)d.key*8+d.mods) return false;
                for(int j=0;j<i;j++)
                    if(values[j]==v && HotContext(d.name)*HotContext(defaults[j].name)!=-1) return false;
                values[i]=v;
            }
            for(int i=0;i<values.Length;i++) PlayerPrefs.SetInt("hotbind."+defaults[i].name,values[i]);
            PlayerPrefs.Save();
            LoadChords();
            return true;
        }
        // A factory and a builder can share the same key. Global actions cannot.
        static int HotContext(string name) => name switch
        {
            "Factories" or "Power" or "Extraction" or "Ground defenses" or "Air defenses" or "Coastal defenses"
                or "Intel" or "Shields" or "Storage" or "Strategic weapons" or "Support buildings" => 1,
            "Engineer" or "Recon" or "Frontline" or "Indirect" or "Anti-air" or "Heavy" or "Support"
                or "Transport" or "Strike" or "Upgrade factory" => -1,
            _ => 0
        };

        static bool ReservedHot(KeyCode key) => key is KeyCode.F1 or KeyCode.Return or KeyCode.Space or KeyCode.Slash
            or KeyCode.P or KeyCode.Equals or KeyCode.Minus or KeyCode.Home or KeyCode.End or KeyCode.Backspace
            or KeyCode.LeftShift or KeyCode.RightShift or KeyCode.LeftControl or KeyCode.RightControl
            or KeyCode.LeftAlt or KeyCode.RightAlt or KeyCode.LeftCommand or KeyCode.RightCommand;

        void SetWheel(float value){
            zoomFactor=Mathf.Clamp(value,.4f,2);
            PlayerPrefs.SetFloat("hotZoom",zoomFactor);
            PlayerPrefs.Save();
        }
    }
}
