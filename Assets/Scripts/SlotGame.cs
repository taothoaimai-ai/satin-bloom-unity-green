// [INPUT]: FourSlots 题库与序列种子。
// [OUTPUT]: 选题、暂存、配对、同行技能选牌与重试、撤销。
// [POS]: 游戏运行时中的SlotGame。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SatinBloom {
[Serializable] public class SlotPuzzle {
    public string id;
    public int tier,wait;
    public int[] xyz,faces,path;
    public int X(int i)=>xyz[3*i];
    public int Y(int i)=>xyz[3*i+1];
    public int Z(int i)=>xyz[3*i+2];
}
[Serializable] public class SlotRoute {
    public string tag,key,strategy,@base;
    public int[] tile,win,fx;
    public string[] branches;
}
[Serializable] public class SlotBank { public string key; public string[] rows; }
[Serializable] public class Sequence {
    public int cycle=-1,level=-1,streak,fails,round,adjust;
    public List<int> recent=new List<int>();
    public bool[] cleared=new bool[36];
}
[Serializable] public class PuzzleBook {
    public SlotPuzzle[] boards;
    public SlotRoute[] prof;
    public SlotBank[] banks;
    public int[] curve,referenceCount;
    public string retry;
    public static uint Hash(string s){
        uint h=0;foreach(char c in s)h=unchecked(h*31+c);return h;
    }
    public int Choose(Sequence seq,int level,int group,int seed,bool adapt,bool smart,bool change,out int fx,int requestedTier=0){
        var p=prof[group];int k=level%36;
        if(seq.cycle!=level/36){
            seq.cycle=level/36;seq.streak=0;seq.cleared=new bool[36];
        }
        if(seq.level!=level){seq.level=level;seq.round=0;seq.fails=0;}
        if(change)seq.round++;
        bool relief=change&&smart&&seq.fails>=2;
        int adjust=relief?-2:change?seq.adjust:!adapt?0:seq.fails>0?-Math.Min(2,seq.fails):seq.streak>=2?1:0;
        seq.adjust=adjust;
        int tier=requestedTier>0?Mathf.Clamp(requestedTier,1,10):Mathf.Clamp(curve[k]+group-1+adjust,1,10);
        int win=Mathf.Clamp(p.win[0]+(tier-1)*(p.win[1]-p.win[0])/9+adjust,p.win[0],p.win[1]);
        int layer=Math.Min(p.tile[1],p.tile[0]+(tier-1)/4);
        string branch="",bank=p.@base;
        if(change&&seq.fails>0&&!relief)bank=retry;
        else if(change||adjust!=0){
            int idx=relief||adjust<0?0:change?seq.round%p.branches.Length:p.branches.Length-1;
            string[] parts=p.branches[idx].Split('/');branch=parts[0];bank=parts[1];
        }
        string[] rows=banks.First(b=>b.key==bank).rows;
        uint h=Hash(string.Join(".",seed+seq.cycle,p.tag,p.key,layer,win,k,seq.round,branch));
        uint offset=Hash(string.Join("/",rows[h%rows.Length],p.strategy,seq.round,layer,win));
        int first=(int)(offset%4)+4*(layer-p.tile[0]);
        var candidates=Enumerable.Range(0,120).Where(i=>boards[i].tier==tier).OrderBy(i=>boards[i].wait).ToArray();
        int[] order=Enumerable.Range(0,12).Select(i=>candidates[(first+i)%12]).ToArray();
        int pick=order.FirstOrDefault(i=>!seq.recent.Contains(i));
        if(!order.Contains(pick)||seq.recent.Contains(pick))pick=order.First(i=>seq.recent.Last()!=i);
        seq.recent.Remove(pick);seq.recent.Add(pick);if(seq.recent.Count>32)seq.recent.RemoveAt(0);
        fx=relief?0:p.fx[k];return pick;
    }
}
[Serializable] public class SlotFrame {
    public int[] faces,order,key,gate,prize;
    public bool[] present;
    public List<int> tray=new List<int>();
    public bool turned,triggered;
    public int combo,best,reasoning,quick;
    // One point per player match. Parking pieces costs no progress or time.
    // Award thresholds survive undo outside this frame.
    public bool MatchFeedback(bool rapid,int matched,ref int rewarded){
        if(matched<=0)return false;
        reasoning++;quick=rapid?quick+1:1;
        best=Math.Max(best,reasoning);
        if(reasoning%3!=0||reasoning<=rewarded)return false;
        rewarded=reasoning;return true;
    }
    public SlotFrame Copy(){
        var cp=(SlotFrame)MemberwiseClone();
        cp.present=(bool[])present.Clone();cp.tray=new List<int>(tray);return cp;
    }
}
[Serializable] public class SlotGame {
    public int index,level,capacity,mode,mechanic,attempts,tools,day,partner;
    public bool failed,done,cast,firstClear;
    public int losses,pastTools;
    public float activeSeconds,pastSeconds;
    public bool rescued,doubled,dailyBonus;
    public int freeHints,freeUndos,freeShuffles;
    public int bonusHints,bonusUndos,bonusShuffles,extraSlots;
    public bool FourSlotRound=>capacity-extraSlots==4;
    public bool CanExpand=>FourSlotRound&&capacity<6&&!done&&!TimedOut&&!Won&&(!Lost||board.tray.Count>=capacity&&all.Any(Free));
    public int praised;
    public float duration,timeLimit,extraSeconds;
    public float SecondsLeft=>Math.Max(0,timeLimit+extraSeconds-duration);
    public bool TimedOut=>timeLimit>0&&SecondsLeft<=0&&!Won;
    public bool CanShuffle=>!done&&!Won&&!TimedOut&&(!NoMoves||capacity==0&&StuckSwap()!=null)
        &&all.Where(Live).Select(Face).Distinct().Take(2).Count()==2;
    public SlotFrame board;
    public List<SlotFrame> undo=new List<SlotFrame>();
    // 0 map, 1 course practice, 2 tray, 3 classic, 4 Mah, 5 daily.
    [NonSerialized] public SlotPuzzle puzzle;
    [NonSerialized] public int[] all,queue,hidden;
    [NonSerialized] public int[][] above,left,right;
    public int Left=>board.present.Count(x=>x)+board.tray.Count;
    public bool Won=>Left==0;
    public bool Lost=>!Won&&(TimedOut||NoMoves);
    public bool NoMoves=>(capacity>0?board.tray.Count>=capacity||!all.Any(Free):!FreePair().Any());
    public int Face(int i)=>board.faces[i];
    public bool Live(int i)=>i>=0&&i<board.present.Length&&board.present[i];
    public bool Free(int i)=>Live(i)&&Blocked(i,board.present)==0;
    public int Blocked(int i,bool[] mask){
        if(above[i].Any(j=>mask[j]))return 1;
        if(left[i].Any(j=>mask[j])&&right[i].Any(j=>mask[j]))return 2;
        if((mechanic==1||mechanic==9)&&board.gate.Contains(i)&&board.key.Any(j=>mask[j]))return 3;
        if(mechanic==5&&queue.Contains(i)&&queue.First(j=>mask[j])!=i)return 4;
        return 0;
    }
    public bool Covered(int i)=>((mechanic==4||mechanic==6)&&hidden.Contains(i)&&above[i].Any(Live))||
        ((mechanic==1||mechanic==9)&&board.gate.Contains(i)&&board.key.Any(Live));
    public void Link(PuzzleBook book){
        puzzle=book.boards[index];var p=puzzle;
        all=Enumerable.Range(0,p.faces.Length).ToArray();
        int[][] Edges(Func<int,int,bool> test)=>all.Select(i=>all.Where(j=>Math.Abs(p.Y(j)-p.Y(i))<2&&test(i,j)).ToArray()).ToArray();
        above=Edges((i,j)=>p.Z(j)>p.Z(i)&&Math.Abs(p.X(j)-p.X(i))<2);
        left=Edges((i,j)=>p.Z(j)==p.Z(i)&&p.X(j)==p.X(i)-2);
        right=Edges((i,j)=>p.Z(j)==p.Z(i)&&p.X(j)==p.X(i)+2);
        var a=p.path;
        queue=new[]{a[0],a[a.Length/4],a[a.Length/2]};
        var hide=a.Where(i=>above[i].Length>0);
        hidden=(mechanic==4?hide.Take(3):hide.Where((_,i)=>i%2==0)).ToArray();
    }
    IEnumerable<int[]> Pairs(IEnumerable<int> order){
        var held=new Dictionary<int,int>();
        foreach(int i in order){
            int f=Face(i);
            if(held.TryGetValue(f,out int j)){held.Remove(f);yield return new[]{j,i};}
            else held[f]=i;
        }
    }
    public void Reset(PuzzleBook book){
        capacity-=extraSlots;extraSlots=0;extraSeconds=0;
        bonusHints=bonusUndos=bonusShuffles=0;
        freeHints=freeUndos=freeShuffles=0;
        Link(book);undo.Clear();praised=0;failed=done=cast=firstClear=false;duration=activeSeconds=0;tools=0;
        board=new SlotFrame{faces=puzzle.faces,order=puzzle.path,present=all.Select(_=>true).ToArray(),
          key=Array.Empty<int>(),gate=Array.Empty<int>(),prize=Array.Empty<int>()};
        if(mechanic==0)return;
        var pairs=Pairs(puzzle.path).ToArray();
        board.key=pairs[0];
        board.gate=pairs.FirstOrDefault(pair=>Array.IndexOf(puzzle.path,pair[0])>Array.IndexOf(puzzle.path,board.key[1]))??Array.Empty<int>();
        if(board.gate.Length==0&&(mechanic==1||mechanic==9))mechanic=0;
        if(mechanic!=3&&mechanic!=7&&mechanic!=8)return;
        var mask=(bool[])board.present.Clone();
        bool again;
        do{
            again=false;
            foreach(var pair in pairs)if(pair.All(i=>mask[i]&&Blocked(i,mask)==0)){
                foreach(int i in pair)mask[i]=false;
                again=true;
            }
        }while(again);
        board.prize=pairs.FirstOrDefault(t=>t.All(i=>mask[i]))??pairs[0];
    }
    public int[] FreePair()=>Pairs(board.order.Where(Free)).FirstOrDefault()??Array.Empty<int>();
    public int Advice(){
        var live=(bool[])board.present.Clone();var hand=new HashSet<int>(board.tray.Select(Face));
        int budget=all.Length>60?80:2400;
        void Flip(int f){if(!hand.Add(f))hand.Remove(f);}
        int Search(int count){
            if(count==0)return hand.Count==0?int.MaxValue:-1;
            if(--budget<0)return -1;
            var steps=board.order.Where(i=>live[i]).ToArray();
            var test=new HashSet<int>(hand);var rest=(bool[])live.Clone();bool ok=true;
            foreach(int i in steps){
                if(Blocked(i,rest)>0){ok=false;break;}
                rest[i]=false;
                if(!test.Add(Face(i)))test.Remove(Face(i));
                if(test.Count>=capacity){ok=false;break;}
            }
            if(ok&&test.Count==0)return steps[0];
            var free=steps.Where(i=>Blocked(i,live)==0).ToArray();
            var match=free.Where(i=>hand.Contains(Face(i))).ToArray();
            if(match.Length==0&&hand.Count==capacity-1)return -1;
            int[] choices=match.Length>0?match:Pairs(free).FirstOrDefault()?.Take(1).ToArray()??free;
            foreach(int i in choices){
                live[i]=false;Flip(Face(i));int next=Search(count-1);Flip(Face(i));live[i]=true;
                if(next>=0)return i;if(budget<0)return -1;
            }
            return -1;
        }
        if(capacity==0)return FreePair().DefaultIfEmpty(-1).First();
        int result=Search(live.Count(x=>x));
        return result>=0?result:all.Where(i=>Free(i)&&hand.Contains(Face(i))).DefaultIfEmpty(-1).First();
    }
    public int Place(int i,int j=-1){
        if(!Free(i)||j>=0&&(j==i||!Free(j)||Face(j)!=Face(i))||capacity==0&&j<0)return -1;
        undo.Add(board.Copy());var s=board;var tray=s.tray;
        int before=Left;
        int slot=tray.FindIndex(id=>Face(id)==Face(i));
        s.present[i]=false;if(slot>=0)tray.RemoveAt(slot);
        if(j>=0){s.present[j]=false;if(slot>=0)tray.Add(j);}
        else if(slot<0)tray.Add(i);
        if(mechanic==2)s.turned=!s.turned;
        ResolvePrize();
        return (before-Left)/2;
    }
    void ResolvePrize(){
        var s=board;
        if(!s.triggered&&s.prize.Length>0&&s.prize.All(id=>!Live(id)&&!s.tray.Contains(id))){
            s.triggered=true;
            if(mechanic!=7||PuzzleBook.Hash(puzzle.id)%2==0){
                foreach(var pair in Pairs(s.order.Where(Live)).Take(mechanic==8?3:1).ToArray())
                    foreach(int id in pair)s.present[id]=false;
            }
        }
    }
    // Match the companion's original target order: tray, exposed tiles,
    // then underlying tiles. Never leave half a pair on the board.
    public int[] SpellTargets(int who,int pairs){
        if(done||cast||!FourSlotRound||Won||Lost)return Array.Empty<int>();
        var pool=board.tray.Concat(all.Where(Free)).Concat(board.order.Where(Live)).Distinct().ToList();
        bool frost=who==11&&board.tray.Count>0;
        int count=frost?board.tray.Select(Face).Distinct().Count():pairs;
        var targets=new List<int>();
        while(count-->0&&pool.Count>0){
            int face=Face(pool[0]);
            var group=pool.Where(i=>Face(i)==face).Take(who==5||frost?int.MaxValue:2).ToArray();
            if(group.Length<2||group.Length%2!=0)break;
            targets.AddRange(group);
            foreach(int i in group)pool.Remove(i);
        }
        return targets.ToArray();
    }
    public int ApplySpell(int who,int[] power){
        var targets=SpellTargets(who,power[0]);
        if(targets.Length==0)return 0;
        int before=Left;
        foreach(int i in targets){board.present[i]=false;board.tray.Remove(i);}
        ResolvePrize();
        cast=true;undo.Clear();tools++;
        bonusHints+=power[1];bonusUndos+=power[2];bonusShuffles+=power[3];
        return (before-Left)/2;
    }
    public bool Undo(){
        if(undo.Count==0)return false;
        board=undo.Last();undo.RemoveAt(undo.Count-1);tools++;return true;
    }
    // A permutation of face names cannot free a classic board with no pair.
    // Swap an existing twin onto a second exposed position. Never touch the tray.
    int[] StuckSwap(){
        var free=all.Where(Free).ToArray();
        if(free.Length<2)return null;
        foreach(var a in free){
            int b=free.First(i=>i!=a);
            int twin=Array.FindIndex(all,j=>j!=a&&Live(j)&&Face(j)==Face(a));
            if(twin>=0&&twin!=b)return new[]{b,twin};
        }
        return null;
    }
    public bool Shuffle(){
        var s=board;var alive=all.Where(Live).ToArray();
        var types=alive.Select(Face).Distinct().ToList();
        if(types.Count<2)return false;
        int[] next=(int[])s.faces.Clone(),order=s.order;
        var rng=new System.Random();
        if(capacity==0&&NoMoves){
            var pair=StuckSwap();if(pair==null)return false;
            int tmp=next[pair[0]];next[pair[0]]=next[pair[1]];next[pair[1]]=tmp;
        }else if((index<120&&s.tray.Count==0)||capacity==0){
            var perm=types.OrderBy(_=>rng.Next()).ToList();
            if(types.SequenceEqual(perm)){perm.Add(perm[0]);perm.RemoveAt(0);}
            foreach(int i in alive)next[i]=perm[types.IndexOf(Face(i))];
        }else{
            var bag=alive.Select(Face).ToList();
            foreach(int i in s.tray)bag.Remove(Face(i));
            var twins=bag.OrderBy(f=>f).Where((_,k)=>k%2==0).OrderBy(_=>rng.Next());
            var deal=s.tray.Select(Face).OrderBy(_=>rng.Next()).Concat(twins.SelectMany(f=>new[]{f,f})).ToArray();
            for(int trial=0;trial<18;trial++){
                var mask=(bool[])s.present.Clone();order=new int[alive.Length];
                for(int n=0;n<order.Length;n++){
                    var candidates=alive.Where(i=>mask[i]&&Blocked(i,mask)==0).ToArray();
                    if(candidates.Length==0)return false;
                    int id=candidates[rng.Next(candidates.Length)];order[n]=id;mask[id]=false;next[id]=deal[n];
                }
                if(!next.SequenceEqual(s.faces))break;
            }
        }
        if(next.SequenceEqual(s.faces))return false;
        undo.Add(s.Copy());s.order=order;s.faces=next;tools++;
        if(s.tray.Count>0){
            if(!s.triggered&&s.prize.Length>0)s.prize=Pairs(alive).FirstOrDefault()??Array.Empty<int>();
            if((mechanic==1||mechanic==9)&&s.key.Any(Live)){
                s.key=order.Skip(s.tray.Count).Take(2).ToArray();
                s.gate=order.Skip(s.tray.Count+2).Take(2).ToArray();
            }
        }
        return true;
    }
}
}
