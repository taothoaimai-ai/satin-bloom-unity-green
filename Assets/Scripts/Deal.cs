// [INPUT]: Catalog 与种子。
// [OUTPUT]: 参考牌局的牌面和解法。
// [POS]: 游戏运行时中的Deal。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using System;
using System.Collections.Generic;
using System.Linq;

namespace SatinBloom {
[Serializable] public class Tile {
    public float x,y;
    public int z,f;
    public bool gone;
    public Tile(float x,float y,int z,int f){ this.x=x;this.y=y;this.z=z;this.f=f; }
}

// Half-tile geometry and unsigned LCG are part of the deal format.
public sealed class Deal {
    uint state;
    readonly int level, kinds, phase;
    readonly double pressure;
    readonly List<Tile> board=new List<Tile>();
    readonly List<int> path=new List<int>();
    readonly bool flip,mirror;
    int depth=-1;
    static readonly string[] Shapes={
        "6B4B6","5B3B5","4C6C4","3D5D3","B665B","D454D","46C64","35D53",
        "6C2C6","5D1D5","C565C","D454D","66466","55355","35553","24442",
        "26562","15451","C464C","D353D","64446","53335","5C6C5","4D5D4"};
    static IEnumerable<int> Seq(int n)=>Enumerable.Range(0,n);
    double Next(){state=unchecked(state*1664525u+1013904223u);return state/4294967296.0;}
    int Roll(int n)=>(int)(Next()*n);
    List<int> Mix(IEnumerable<int> values){
        var a=values.ToList();
        for(int i=a.Count-1;i>0;i--){int j=Roll(i+1); (a[i],a[j])=(a[j],a[i]);}
        return a;
    }
    public static Round Create(int level,uint seed,Catalog data){
        var cfg=data.levels[level];var d=new Deal(level,seed,cfg.kinds);
        var r=new Round{level=level,seed=seed,t=d.board.ToArray(),path=d.path.ToArray(),layers=d.depth+1,left=d.board.Count,
            hints=cfg.tools[0],undos=cfg.tools[1],shuffles=cfg.tools[2]};
        r.Link();return r;
    }
    int Add(float x,float y,int f){
        board.Add(new Tile(mirror?5-x:x,flip?6-y:y,depth,f));return board.Count-1;
    }
    static float[] X(char n){
        if(n=='B')return new[]{0f,5};
        if(n=='C')return new[]{0f,1,4,5};
        if(n=='D')return new[]{.5f,4.5f};
        int w=n-'0';return Seq(w).Select(i=>i+(6-w)*.5f).ToArray();
    }
    static List<(float y,float[] xs)> Shelf(string s)=>s.Select((c,j)=>(1f+j,X(c))).ToList();
    Deal(int l,uint seed,int kinds){
        this.kinds=kinds;level=l;phase=l%4;
        unchecked {
            state=seed^((uint)(l+11)*0x9e3779b1u);
            state=(state^(state>>16))*0x7feb352du;
            state=(state^(state>>15))*0x846ca68bu;
            state^=state>>16;
        }
        int act=l<8?0:l<24?1:l<96?2:l<192?3:4;
        pressure=Math.Min(.98,new[]{.15,.48,.72,.86}[phase]+act*.065);
        double odds=phase==3?new[]{0,.20,.32,.40,.46}[act]:phase==2?new[]{0,.06,.13,.20,.25}[act]:phase==1&&act>=3?.07:0;
        bool peak=kinds>=20&&Next()<odds;
        var gates=new List<int>{l<2||Next()>pressure?1:2,phase==0&&Next()<.6?1:2};
        if(l==0)gates[1]=1;
        if(peak)gates[1]=3;
        if(l>=3&&phase!=0&&!peak&&Next()<pressure*.66)gates.Insert(1,Next()<.14?1:2);
        flip=Roll(2)>0;mirror=Roll(2)>0;
        int motif=(l+l/4*3+Roll(3))%12;
        var crown=new List<List<(float y,float[] xs)>>{Shelf(Shapes[2*motif])};
        if(Roll(2)>0||l==0)crown.Insert(0,Shelf(Shapes[2*motif+1]));
        if(Roll(2)>0){
            var a=crown[0];crown.Insert(0,new List<(float,float[])>{(.5f,a[0].xs),(5.5f,a[a.Count-1].xs)});
        }
        if(crown.Sum(a=>a.Sum(b=>b.xs.Length))%2!=0){
            var row=crown[0][0];crown.Insert(0,new List<(float,float[])>{(row.y,new[]{row.xs[Roll(row.xs.Length)]})});
        }
        Calm(crown,true);
        for(int i=0;i<gates.Count;i++){
            if(i>0&&(gates.Count==3?Roll(3)==0:Roll(4)!=0)){
                int a=Roll(3);Relief(a==1?5:6,a==2?5:4);
            }
            if(gates[i]==3)Summit();else Ramp(gates[i]);
        }
        if(Next()<.3)Relief(5,4);
        foreach(var t in board)t.z=depth-t.z;
    }
    void Relief(int w,int h){
        Calm(new List<List<(float,float[])>>{Seq(h).Select(i=>(i+3-(h-1)*.5f,X((char)('0'+w)))).ToList()},false);
    }
    void Calm(List<List<(float y,float[] xs)>> rows,bool open){
        int start=path.Count;
        var ids=new List<int>();
        foreach(var slab in rows){
            depth++;
            foreach(var row in slab)foreach(float x in row.xs)ids.Add(Add(x,row.y,-1));
        }
        var live=new HashSet<int>(ids);
        var links=ids.ToDictionary(i=>i,i=>new Links(board,i,ids,true));
        bool Free(int i)=>live.Contains(i)&&links[i].Block(live.Contains)==0;
        var normal=Seq(kinds).Where(f=>f<7||f>9);
        var symbols=Mix(new[]{7,8,9});var bag=new List<int>();
        while(live.Count>0){
            var opts=Mix(ids.Where(Free));int index=(path.Count-start)/2;
            int special=!open?-1:index==0?symbols[0]:index==ids.Count/4?symbols[1]:live.Count==2?symbols[2]:-1;
            if(bag.Count==0)bag=Mix(normal);
            int f=special>=0?special:Pop(bag);
            for(int h=0;h<2;h++){
                int i=opts.Count>0?Pop(opts):ids.First(Free);
                live.Remove(i);board[i].f=f;path.Add(i);
            }
        }
    }
    static int Pop(List<int> a){int i=a.Count-1,v=a[i];a.RemoveAt(i);return v;}
    void Ramp(int d){
        var f=Mix(Seq(kinds));var rows=Mix(Seq(4));var cols=new int[4][];var tails=new int[4][];
        bool spread=d==2&&phase>0&&Next()<pressure*.67;
        for(int i=0;i<4;i++){
            int a=f[2*i],x=f[2*i+1],e=f[8+(spread?i/2:0)],b=spread?f[8+(i/2+1)%(kinds-8)]:i%2==1?f[9]:e;
            var v=Mix(f.Take(spread?kinds:8).Where(z=>z!=a&&z!=x&&z!=b&&z!=e));
            cols[i]=new[]{a,b,v[0],v[1],e,x};tails[i]=new[]{d==1?a:x,b,v[0],v[1],d==1?x:a};
        }
        var flips=Seq(4).Select(_=>Roll(2)>0).ToArray();
        int top=board.Count;depth++;
        for(int i=0;i<4;i++)for(int x=0;x<6;x++)Add(flips[i]?5-x:x,1.5f+rows[i],cols[i][x]);
        depth++;
        for(int i=0;i<4;i++)for(int x=0;x<5;x++)Add(.5f+(flips[i]?4-x:x),1.5f+rows[i],tails[i][x]);
        for(int i=0;i<4;i++){
            int[] order=i%2==0?(d==1?new[]{0,1,6,2,7,3,8,4,9,5,10}:new[]{0,1,6,5,2,7,3,8,4,9,10}):
              (d==1?new[]{5,4,10,0,1,6,2,7,3,8,9}:new[]{5,4,0,1,6,2,7,3,8,9,10});
            foreach(int n in order)path.Add(top+(n<6?i*6+n:24+i*5+n-6));
        }
    }
    void Summit(){
        var f=Mix(Seq(kinds));int top=board.Count;
        int[] faces={0,1,2,9,3,4,5,2,1,9,6,7,8,9,3,1,10,11,12,13,6,2,14,15,16,17,6,2,18,19};
        int[] lows={0,5,7,4,6,8,9,1,10,11,12,13,2,14,15,16,17,2,18,19};
        depth++;for(int i=0;i<30;i++)Add(i%6,i/6+1,f[faces[i]]);
        depth++;for(int i=0;i<20;i++)Add(i%5+.5f,i/5+1.5f,f[lows[i]]);
        foreach(int n in new[]{0,1,6,7,30,0,2,8,1,31,6,3,9,32,11,4,10,5,33,34,
          12,13,14,35,36,15,16,37,38,17,39,18,19,40,20,41,21,42,22,43,23,44,24,25,45,26,46,27,47,28,48,29,49})path.Add(top+n);
    }
}
public sealed class Links {
    public readonly List<int> top=new List<int>(),left=new List<int>(),right=new List<int>();
    public Links(IList<Tile> t,int i,IEnumerable<int> ids,bool reverse=false){
        var a=t[i];
        foreach(int j in ids){
            var b=t[j];if(Math.Abs(b.y-a.y)>=1)continue;
            float dx=b.x-a.x;
            if((reverse?a.z>b.z:a.z<b.z)&&Math.Abs(dx)<1)top.Add(j);
            if(a.z==b.z){if(dx==-1)left.Add(j);if(dx==1)right.Add(j);}
        }
    }
    public int Block(Func<int,bool> live)=>top.Exists(new Predicate<int>(live))?1:left.Exists(new Predicate<int>(live))&&right.Exists(new Predicate<int>(live))?2:0;
}
}
