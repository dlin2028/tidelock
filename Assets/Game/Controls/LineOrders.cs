using UnityEngine;
using System.Collections.Generic;

namespace Tide
{
    public partial class World
    {
        // A quarter-degree heading and quarter-unit span travel with the ordinary formation order.
        internal Vector2 LineSlot(Vector2 start, int shape, int slot, int count, float pitch, Unit unit)
        {
            float angle = (shape & 2047) * Mathf.Deg2Rad * .25f;
            var along = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            var back = new Vector2(-along.y, along.x);
            float span = Mathf.Min(Size * 1.5f, (shape >> 11) * .25f);
            int columns = Mathf.Clamp(1 + Mathf.FloorToInt(span / pitch), 1, count);
            int row = slot / columns, inRow = Mathf.Min(columns, count - row * columns);
            float offset = inRow == 1 ? .5f : (slot % columns) / (float)(inRow - 1);
            Vector2 point = Map.Clamp(start + along * (offset * span) + back * (row * pitch));
            if (Map.Pass(point, unit.Layer, unit.Def.Radius)) return point;
            for (int i = 1; i <= 4; i++)
            {
                foreach (var axis in lineSearch)
                {
                    var near = Map.Clamp(point + axis * (i * pitch));
                    if (Map.Pass(near, unit.Layer, unit.Def.Radius)) return near;
                }
            }
            return point;
        }
        static readonly Vector2[] lineSearch = { Vector2.right, Vector2.up, Vector2.left, Vector2.down };
    }

    public partial class Game
    {
        readonly List<int> lineUnits = new();
        Camera lineCamera;
        Vector2 lineStart, linePixel;
        float linePitch;
        bool lineAppend;
        int LineShape
        {
            get
            {
                Vector2 v = Cursor - lineStart;
                int quarterDegrees = Mathf.RoundToInt((Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg+360)*4)%1440;
                return (Mathf.Clamp(Mathf.RoundToInt(v.magnitude*4),1,1048575)<<11) | quarterDegrees;
            }
        }
        bool BeginLine()
        {
            if (!Hot || Selected.Count < 2 || PickFieldUnit(false)!=null || PickFalseContact(out _)) return false;
            lineUnits.Clear();
            linePitch = 3.8f;
            foreach (int id in Selected)
            {
                var u = W.Get(id);
                if (u == null || !u.Ready || u.Def.Building || u.Def.Speed <= 0) continue;
                lineUnits.Add(id);
                linePitch = Mathf.Max(linePitch,u.Def.Radius*2.4f);
            }
            if (lineUnits.Count < 2) return false;
            lineStart = Cursor;
            linePixel = fieldPointerPixel;
            lineCamera = fieldPointerCamera;
            lineAppend = ChartShift;
            return true;
        }
        bool LineDragged => (fieldPointerPixel-linePixel).sqrMagnitude > 36*UiScale*UiScale;
        static int LineRank(Unit u) => u.Role switch
        {
            Role.Artillery or Role.Engineer or Role.Radar => 2,
            Role.Shield or Role.AA or Role.Commander => 1,
            _ => 0
        };
        void UpdateLine()
        {
            if (!lineCamera) return;
            if (!FieldHasAuthority || fieldPointerCamera != lineCamera || !fieldPointerInWorld || Tool.HasValue ||
                !Input.GetMouseButton(1) && !Input.GetMouseButtonUp(1)) { lineCamera=null; return; }
            lineUnits.RemoveAll(id=>W.Get(id) is not Unit u || !u.Ready || u.Owner!=Local);
            if (LineDragged)
            {
                var axis=Cursor-lineStart;
                lineUnits.Sort((a,b)=>{
                    Unit left=W.Get(a), right=W.Get(b);
                    int rank=LineRank(left).CompareTo(LineRank(right));
                    if(rank!=0) return rank;
                    int side=Vector2.Dot(left.Pos,axis).CompareTo(Vector2.Dot(right.Pos,axis));
                    return side!=0 ? side : a.CompareTo(b);
                });
            }
            if (!Input.GetMouseButtonUp(1)) return;
            lineCamera=null;
            if (lineUnits.Count>0)
                Send(new Command { Kind=LineDragged?ActionKind.Formation:ActionKind.Move, Value=LineDragged?LineShape:0,
                    Ids=lineUnits.ToArray(), Pos=lineStart, Append=lineAppend });
        }
        void PreviewLine()
        {
            if (!lineCamera || !LineDragged || lineCamera.targetDisplay!=0 || Event.current.type!=EventType.Repaint) return;
            int shape=LineShape;
            for (int i=0;i<lineUnits.Count;i++)
            {
                var unit=W.Get(lineUnits[i]);
                if(unit==null) continue;
                var p=W.LineSlot(lineStart,shape,i,lineUnits.Count,linePitch,unit);
                var screen=ScreenPoint(lineCamera,p,Mathf.Max(0,W.Map.Height(p))+.6f);
                if (!ViewRect(lineCamera).Contains(screen)) continue;
                var rect=new Rect(screen.x-6,screen.y-6,12,12);
                Ink.Box(rect,hudDeep);
                Ink.Border(rect,W.Map.Pass(p,unit.Layer,unit.Def.Radius)?hudTeal:hudDanger,2);
            }
        }
    }
}
