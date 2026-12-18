using UnityEngine;
using System.Linq;

namespace Tide
{
    public static class HotbuildChecks
    {
        public static void Run()
        {
            var host = new GameObject("Hotbuild fixture");
            host.SetActive(false);
            using var w = new World(new Setup { Army=0, Fog=false });
            var game = host.AddComponent<Game>();
            try { game.W=w; game.CheckHotbuild(); }
            finally { game.W=null; Object.DestroyImmediate(host); }
        }
    }

    public partial class Game
    {
        public void CheckHotbuild()
        {
            Hot=true;
            SetKeyLayout(true);
            foreach(var d in defaults) chords[d.name]=(d.key,d.mods);
            void Tap(KeyCode key, bool shift=false, bool ctrl=false, bool alt=false)
                => HandleFieldKeys(new FieldKeys(this,alt,shift,ctrl,k=>key==k));
            void Flush()
            {
                foreach(var c in pending) W.Issue(c);
                pending.Clear();
            }
            var commander=W.Get(W.Players[0].Commander);
            Cursor=commander.Pos;
            Selected.Add(commander.Id);
            Tap(KeyCode.W);
            Test.Check("22.18",Blueprint?.Factory==Branch.Land,"First W selects a land factory");
            Tap(KeyCode.W);
            Test.Check("22.18",Blueprint?.Factory==Branch.Air,"Second W cycles to air");
            Tap(KeyCode.F);
            Test.Check("22.18",Blueprint?.Role==Role.Extractor,"F selects extraction");
            var yard=W.Add(W.Find(0,Role.Factory,1,Branch.Land),0,Cursor+Vector2.right*20,.25f);
            Tap(KeyCode.D,true,true);
            Test.Check("22.18",Lead==yard && !yard.Ready && Tool==null,"Nearest land factory includes active construction");
            Tap(KeyCode.T,true);
            Tap(KeyCode.W);
            Tap(KeyCode.E);
            Tap(KeyCode.Z);
            Flush();
            Test.Check("22.18",yard.Repeat && yard.Queue.Count==7 && yard.Queue.Take(5).All(id=>W.Specs[id].Role==Role.Tank)
                && W.Specs[yard.Queue[5]].Role==Role.Engineer && W.Specs[yard.Queue[6]].Role==Role.Scout,"Batch, engineer, scout and repeat before completion");
            HudSend(ActionKind.PrioritizeProduction,yard.Queue.Last(),6,unit:yard);
            Flush();
            Test.Check("22.18",W.Specs[yard.Queue[1]].Role==Role.Scout,"Prioritize preserves active slot");
            QueueAction("Finish current only");
            Flush();
            Test.Check("22.18",!yard.Repeat && yard.Queue.Count==1,"Finish current keeps one job");
            var tank=W.Add(W.Find(0,Role.Tank),0,Cursor+Vector2.up*10);
            var scout=W.Add(W.Find(0,Role.Scout),0,Cursor+Vector2.up*12);
            Tap(KeyCode.D,ctrl:true);
            Test.Check("22.18",Selected.Contains(tank.Id) && Selected.Contains(scout.Id) && !Selected.Contains(commander.Id),"Land army excludes commander");
            int shape=80<<11;
            var start=Cursor+Vector2.up*15;
            var expected=W.LineSlot(start,shape,1,2,Mathf.Max(3.8f,Mathf.Max(tank.Def.Radius,scout.Def.Radius)*2.4f),scout);
            W.Issue(new Command{Kind=ActionKind.Formation,Value=shape,Ids=new[]{tank.Id,scout.Id},Pos=start});
            Test.Check("22.18",scout.Orders.Last().Pos==expected && tank.Orders.Last().Pos!=expected,"Formation preview agrees with committed slots");
            Selected.Clear();
            Selected.Add(tank.Id);
            Tap(KeyCode.C,ctrl:true);
            Selected[0]=scout.Id;
            Tap(KeyCode.V,ctrl:true);
            Flush();
            Test.Check("22.18",scout.Orders.Last().Pos==tank.Orders.Last().Pos,"Copy and paste transfer a route");
            Tap(KeyCode.V,shift:true,ctrl:true);
            Flush();
            Test.Check("22.18",scout.Orders.Count==2,"Append retains existing queue");
            scout.Orders[1].Pos+=Vector2.up*3;
            Selected.Add(tank.Id);
            Tap(KeyCode.Z,shift:true);
            Flush();
            Test.Check("22.18",scout.Orders.Count==1 && tank.Orders.Count==1 &&
                scout.Orders[0].Pos!=tank.Orders[0].Pos,"Distribute assigns separate waypoints");
            Tap(KeyCode.Alpha1,ctrl:true);
            Selected.Clear();
            Tap(KeyCode.Alpha1,alt:true);
            Test.Check("22.18",Selected.Count==2,"Group one can be recalled independently of Move");
            Tap(KeyCode.Alpha1);
            Test.Check("22.18",Tool==ActionKind.Move,"Unmodified 1 arms Move");
            Tap(KeyCode.Alpha2);
            Test.Check("22.18",Tool==ActionKind.Attack,"Unmodified 2 arms Attack");
            var engineer=W.Add(W.Find(0,Role.Engineer),0,Cursor+Vector2.right*10);
            Tap(KeyCode.Period,alt:true);
            Test.Check("22.18",Lead==engineer && Tool==null,"Idle engineer selection cancels targeting");
            Tap(KeyCode.S);
            Test.Check("22.18",Blueprint?.Role==Role.Generator,"Engineer S selects power");
            Tap(KeyCode.X);
            Test.Check("22.18",Blueprint?.Role==Role.Turret,"X prefers ground defense to a wall");
        }
    }
}
