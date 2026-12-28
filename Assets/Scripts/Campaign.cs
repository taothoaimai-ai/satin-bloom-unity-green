// [INPUT]: 36 关难度曲线、暂存题库、玩家最近六次首通和当前尝试。
// [OUTPUT]: 主线配牌、机关、重试与历史回放，计算不依赖引擎。
// [POS]: 游戏和远程验证共用的单人闯关策略。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using System;
using System.Collections.Generic;
using System.Linq;

namespace SatinBloom {
[Serializable] public sealed class ClearSample {
    public int level,losses,tools,restarts,pairs;
    public float seconds;
    public int Score {
        get {
            if(losses>=2)return -2;
            if(losses>0||restarts>0||tools>=Math.Max(3,pairs/4)||seconds>10*pairs)return -1;
            return tools==0&&seconds>0&&seconds<=4*pairs?1:0;
        }
    }
}

[Serializable] public sealed class Campaign {
    // Each row is one wave, split into six groups of six stages. The book's
    // original difficulty curve sets tile count. The mark selects the rule.
    const string Marks=".KWSLDFBXC";
    static readonly string[] Waves={
        "....S. ..K..S .L..DK .S..WF .K.S.B .L.WXC",
        "..S.K. .L..FW .B..KC .S.W.L .X.D.K .F.BCW",
        ".K..LS .W..BK .F.C.D .X..WL .S.F.K .B.WDC",
        "..S.BK .F..DC .W.L.S .K..BX .L.W.F .D.XCK",
        ".L..WK .S.B.F .D..XC .K.W.S .B.L.D .F.KWX",
        ".S..FD .B.K.L .W..CX .L.S.K .D.F.W .X.BKC",
        "..K.LX .D..WF .S.C.B .W.K.L .X.F.D .B.SCW",
        ".S..BK .L.W.D .F..XC .B.D.K .W.S.F .X.LCK"
    };
    public static int Rule(int level){
        var row=Waves[level/36];int n=level%36;
        return Marks.IndexOf(row[n+n/6]);
    }
    public List<ClearSample> recent=new List<ClearSample>();
    public Sequence picks=new Sequence();
    // Original deal and rule on first completion. Zero means a pre-update save.
    public int[] history=new int[288];
    public void Restore(){
        if(recent==null)recent=new List<ClearSample>();
        if(picks==null)picks=new Sequence();
        if(picks.recent==null)picks.recent=new List<int>();
        if(history==null||history.Length!=288)history=new int[288];
    }
    public int Adjustment(int level){
        if(level<4||recent.Count==0)return 0;
        var last=recent.Last();
        if(last.losses>=2)return -2;
        if(last.Score<0)return -1;
        // Weight the last two first clears more strongly. A single fast win
        // never promotes a player, and a chapter boundary never erases form.
        int points=0;
        for(int i=0;i<recent.Count;i++)points+=recent[i].Score*(i>=recent.Count-2?2:1);
        if(points<=-5)return -2;
        if(points<=-2)return -1;
        return points>=4&&recent.Count>=2&&last.Score>0&&recent[recent.Count-2].Score>0?1:0;
    }
    public SlotGame Deal(PuzzleBook book,int level,int seed,bool replay=false){
        Restore();
        int delta=replay?0:Adjustment(level);
        int tier=Math.Max(1,Math.Min(10,book.curve[level%36]+delta));
        int rule=Rule(level);
        if(delta<=-2||(delta<0&&(rule==2||rule==5||rule==9)))rule=0;
        var game=new SlotGame{level=level,mode=0,capacity=4,mechanic=rule};
        int saved=replay?history[level]:0;
        if(saved>0){
            game.index=(saved-1)/10;
            game.mechanic=(saved-1)%10;
        }else if(level==0){
            game.index=0;
        }else{
            // A replay must not advance the live puzzle bank or its de-duplication window.
            var seq=replay?new Sequence():picks;
            game.index=book.Choose(seq,level,1+Math.Sign(delta),seed,false,false,false,out _,tier);
        }
        game.Reset(book);
        return game;
    }
    public static void NoteLoss(SlotGame game){
        if(game.done||game.failed)return;
        game.failed=true;game.losses++;
    }
    public void Restart(PuzzleBook book,SlotGame game,int seed,bool current){
        bool relieve=current&&game.failed&&game.losses>=2;
        game.pastTools+=game.tools;game.pastSeconds+=game.activeSeconds;
        game.attempts++;
        if(relieve){
            int old=game.index;
            int tier=Math.Max(1,book.boards[old].tier-(game.losses==2?2:1));
            picks.fails=game.losses;
            picks.recent.Remove(old);picks.recent.Add(old);
            int next=book.Choose(picks,game.level,0,seed,false,true,true,out _,tier);
            game.index=next;game.mechanic=0;
        }
        game.Reset(book);
    }
    public bool Complete(SlotGame game){
        if(game.mode!=0||!game.firstClear||!game.Won||history[game.level]!=0)return false;
        history[game.level]=game.index*10+game.mechanic+1;
        recent.Add(new ClearSample{level=game.level,losses=game.losses,tools=game.tools+game.pastTools,
            restarts=game.attempts,seconds=game.activeSeconds+game.pastSeconds,pairs=game.board.faces.Length/2});
        while(recent.Count>6)recent.RemoveAt(0);
        return true;
    }
}
}
