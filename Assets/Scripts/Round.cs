// [INPUT]: 角色目录和参考牌面。
// [OUTPUT]: Catalog 与参考牌局状态。
// [POS]: 游戏运行时中的Round。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using System;
using System.Linq;
using System.Collections.Generic;

namespace SatinBloom {
[Serializable] public class Person {
    public string name,title,place,spell,detail;
    public int unlock;
    public int[] tiles,power,styles;
    public string[] lines;
    public int Pose(int style)=>style>=8?30+Array.IndexOf(styles,style)*27-27+Array.IndexOf(Catalog.Current.people,this):
      style==5?(unlock==11?29:27+unlock):Array.IndexOf(Catalog.Current.people,this);
    public string OutfitName(int style)=>style==0?"Original":style==3?"Midnight Rose":style==4?"Lotus Dancer":
        style==5?(unlock==0?"Pearl Rose":unlock==1?"Solar Eclipse":"Violet Frost"):style==styles[1]?"Midnight Lace":"Silk & Jewels";
    public int Required(int style)=>style==0?unlock:style==5?(unlock==11?35:24+unlock):style>=8?style-8:-1;
}
[Serializable] public class Level { public int fairy,kinds,style; public int[] tools;public string label,grade; }
[Serializable] public class Pose {public float[] points,hip;}
[Serializable] public class Catalog {
    public static Catalog Current;
    public Person[] people;public Level[] levels;public string[] journeys,garmentNames,kit;public Pose[] poses;
    public string Art(int who,int style,bool spell=false){
        string key=style==5?(spell?"encore":"gala"):style==3||style==4?(spell?"spell":"look"):
           spell?"magic":style<8?"hero":style==people[who].styles[1]?"lace":"silk";
        if(key=="magic" && (who==10 || who==18)) return Art(who,style,false);
        return key+who;
    }
}
[Serializable] public class Move {
    public int id,bench,cursor,best,left;
    public List<int> tray;
}
[Serializable] public class Round {
    public Tile[] t; public int[] path;
    public uint seed;
    public int level,layers,left,combo,best,cursor,hints,undos,shuffles,rescue=1,daily,beneficiary,grade;
    public bool done,used,stalled,extra,bridge,bloom,star,first,doubled,record,claimed;
    public float elapsed,lastMatch=-10;
    public List<int> tray=new List<int>(),park=new List<int>();
    public List<Move> history=new List<Move>();
    [NonSerialized] Links[] graph;
    public int StarFace=>level>=24?7+level%3:-1;
    public int Bond=>(int)Math.Floor(.5+100.0*(1.0-(double)left/t.Length));
    public void Link(){
        if(t==null)return;
        int[] all=Enumerable.Range(0,t.Length).ToArray();
        graph=all.Select(i=>new Links(t,i,all)).ToArray();
    }
    public int Reason(int i,HashSet<int> ignore=null){
        if(i<0||i>=t.Length||t[i].gone||ignore!=null&&ignore.Contains(i))return 3;
        return graph[i].Block(j=>!t[j].gone&&(ignore==null||!ignore.Contains(j)));
    }
    public IEnumerable<int> Blocks(int i)=>Reason(i)==1?graph[i].top:graph[i].left.Concat(graph[i].right);
    public List<int> Free()=>Enumerable.Range(0,t.Length).Where(i=>Reason(i)==0).ToList();
    public bool CanTake(int i)=>i>=0&&i<t.Length&&(park.Contains(i)||Reason(i)==0);
    public int Pick(int id){
        if(done||tray.Count==4||!CanTake(id))return -2;
        int p=park.IndexOf(id);
        history.Add(new Move{id=id,bench=p,cursor=cursor,tray=new List<int>(tray),best=best,left=left});
        if(history.Count>18)history.RemoveAt(0);
        cursor=cursor>=0&&cursor<path.Length&&path[cursor]==id?cursor+1:-1;
        if(p>=0)park.RemoveAt(p);
        t[id].gone=true;
        int match=tray.FindIndex(j=>t[j].f==t[id].f);
        if(match<0){tray.Add(id);if(tray.Count>=2)combo=0;return -1;}
        tray.RemoveAt(match);left-=2;
        if(t[id].f==StarFace&&!star){star=true;hints++;}
        RewardCombo(1);return match;
    }
    public void RewardCombo(int pairs){
        combo=(elapsed-lastMatch<4.6f?combo:0)+pairs;lastMatch=elapsed;best=Math.Max(best,combo);
        if(level>0&&combo>=5&&!bloom&&(level<6||level%4==0)){bloom=true;hints++;}
    }
    public bool Undo(bool free){
        if(history.Count==0||!free&&undos<=0||done)return false;
        Move m=history[history.Count-1];history.RemoveAt(history.Count-1);
        if(m.bench<0)t[m.id].gone=false;else park.Insert(m.bench,m.id);
        cursor=m.cursor;tray=m.tray;best=m.best;left=m.left;combo=0;lastMatch=-10;
        if(!free)undos--;return true;
    }
    public bool Park(bool paid=false){
        if(done||tray.Count!=4||park.Count>0||(paid?extra||rescue!=0||level<1:rescue==0))return false;
        if(paid)extra=true;else rescue--;
        park.AddRange(tray.Take(3));tray.RemoveRange(0,3);history.Clear();combo=0;return true;
    }
    public void Shuffle(){
        foreach(int id in tray.Concat(park))t[id].gone=false;
        tray.Clear();park.Clear();history.Clear();combo=0;cursor=-1;
        var rand=new Random();var gone=new HashSet<int>();
        var groups=t.Where(a=>!a.gone).GroupBy(a=>a.f).SelectMany(gr=>Enumerable.Repeat(gr.Key,gr.Count()/2)).OrderBy(_=>rand.Next()).ToList();
        var active=Enumerable.Range(0,t.Length).Where(i=>!t[i].gone).ToList();
        var order=new List<int>();
        foreach(int face in groups){
            var pair=active.Where(i=>Reason(i,gone)==0).OrderBy(i=>rand.Next()).ToList();
            if(order.Count==0)pair=pair.OrderByDescending(i=>t[i].z).ThenBy(i=>t[i].y).ToList();
            for(int k=0;k<2;k++){
                int i=k<pair.Count?pair[k]:active.First(j=>Reason(j,gone)==0);
                t[i].f=face;gone.Add(i);order.Add(i);
            }
        }
        path=order.ToArray();
    }
    public int[] Suggest(){
        if(done||tray.Count==4||left==0)return Array.Empty<int>();
        if(cursor>=0&&cursor<path.Length&&CanTake(path[cursor])){
            int i=path[cursor];if(tray.Any(j=>t[j].f==t[i].f))return new[]{i};
            if(tray.Count==3)return Array.Empty<int>();
            int n=cursor+1<path.Length?path[cursor+1]:-1;
            return CanTake(n)&&t[n].f==t[i].f?new[]{i,n}:new[]{i};
        }
        var free=Free().Concat(park).OrderBy(i=>Array.IndexOf(path,i)).ToList();
        foreach(int i in tray.Concat(free)){
            var match=free.Where(j=>t[j].f==t[i].f).Take(tray.Contains(i)?1:2).ToArray();
            if(match.Length==(tray.Contains(i)?1:2)&&tray.Count+match.Length<=4)return match;
        }
        int budget=180;
        bool Walk(HashSet<int> removed,List<int> hand,List<int> opts){
            if(--budget<0)return false;
            if(opts.Any(i=>hand.Any(j=>t[j].f==t[i].f)))return true;
            if(hand.Count>=3)return false;
            foreach(int i in opts){
                var gone=new HashSet<int>(removed){i};
                var next=park.Where(k=>!gone.Contains(k)).Concat(path.Where(k=>Reason(k,gone)==0)).Distinct().ToList();
                if(Walk(gone,new List<int>(hand){i},next))return true;
                if(budget<=0)break;
            }
            return false;
        }
        if(tray.Count<3)foreach(int i in free){
            var gone=new HashSet<int>{i};
            if(Walk(gone,new List<int>(tray){i},park.Where(j=>j!=i).Concat(path.Where(j=>Reason(j,gone)==0)).Distinct().ToList()))return new[]{i};
        }
        return Array.Empty<int>();
    }
    public bool Dry(){
        if(tray.Count<2||tray.Count>=4)return false;
        var faces=Free().Concat(park).Select(i=>t[i].f).ToList();
        return !tray.Any(i=>faces.Contains(t[i].f))&&(tray.Count!=2||faces.Distinct().Count()==faces.Count);
    }
    public void Cast(int fairy,Catalog data,bool aid=false){
        var power=data.people[fairy].power;
        var pool=tray.Concat(park).Concat(Free()).Concat(path.Where(i=>!t[i].gone)).Distinct().ToList();
        bool frost=fairy==11&&tray.Count>0;
        int count=frost?tray.Count:power[0],removed=0;
        while(pool.Count>0&&count-->0){
            int face=t[pool[0]].f;
            foreach(int i in pool.Where(j=>t[j].f==face).Take(fairy==5||frost?int.MaxValue:2).ToList()){
                t[i].gone=true;pool.Remove(i);park.Remove(i);tray.Remove(i);removed++;
            }
        }
        left-=removed;cursor=-1;history.Clear();
        if(aid){combo=0;bridge=true;return;}
        used=true;hints+=power[1];undos+=power[2];shuffles+=power[3];RewardCombo(removed/2);
    }
    public static Round Tutorial(){
        var r=new Round{level=0,layers=2,left=10,path=new[]{0,7,8,9,3,4,1,6,2,5},
          t=new[]{1,0,6,2,2,6,0,1,4,4}.Select((f,i)=>new Tile(i<8?i%4:i==8?1:2,i<8?i/4:i-8,i>=8?1:0,f)).ToArray()};
        r.Link();return r;
    }
}
}
