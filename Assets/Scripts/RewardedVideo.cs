// [INPUT]: 广告平台的就绪状态与最终回调、当前牌局和角色碎片。
// [OUTPUT]: 局间插屏节奏、满槽续玩、钻石、技能、道具及扩槽，当前尝试的确认回调只生效一次。
// [POS]: 独立于广告 SDK 的请求与发奖边界。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using System;
using System.Collections.Concurrent;
using System.Linq;

namespace SatinBloom {
public enum VideoPlacement { Rescue, ExtraShards, SkillRefill, ExtraSlot, Shuffle, Hint, Undo, ExtendTime }
public enum VideoResult { Closed, Failed, Earned }
public interface IRewardedVideo {
    bool Ready(VideoPlacement placement);
    // Send one final result after dismissal. Only a confirmed reward is Earned.
    void Show(VideoPlacement placement,Action<VideoResult> finished);
}

// Only present at the break between the result and the next level. Never grants a reward.
public interface ILevelInterstitial {
    bool Ready {get;}
    void Show(Action dismissedOrFailed);
}
public sealed class LevelBreaks {
    const int Gap=3;
    const float Cooldown=120f;
    int clears,ticket;
    float earliest=Cooldown,remaining;
    readonly ConcurrentQueue<int> closed=new ConcurrentQueue<int>();
    public bool Busy {get;private set;}
    public void FirstClear(){clears=Math.Min(Gap,clears+1);}
    public void Rewarded(float now){earliest=now+Cooldown;clears=0;}
    public bool Begin(ILevelInterstitial ad,SlotGame game,float now,bool allowed){
        if(Busy||!allowed||ad==null||game==null||game.mode!=0||!game.done||!game.firstClear||
           game.level<3||game.level>=287||game.doubled||clears<Gap||now<earliest)return false;
        try{
            if(!ad.Ready)return false;
            int id=++ticket;
            Busy=true;remaining=90;earliest=now+Cooldown;clears=0;
            ad.Show(()=>closed.Enqueue(id));
            return true;
        }catch(Exception){Busy=false;return false;}
    }
    // Native callbacks may be duplicated or arrive late on a worker thread.
    public bool Completed(float frameSeconds,float now){
        if(!Busy)return false;
        remaining-=Math.Min(.25f,frameSeconds);
        while(closed.TryDequeue(out int id))if(id==ticket)remaining=0;
        if(remaining>0)return false;
        Busy=false;earliest=now+Cooldown;return true;
    }
}

public sealed class RewardFlow {
    readonly ConcurrentQueue<(long id,VideoResult result)> messages=new ConcurrentQueue<(long,VideoResult)>();
    SlotGame pending;
    VideoPlacement offered;
    long id;
    int attempt;
    float remaining;
    public bool Busy=>pending!=null;
    public void Cancel(){pending=null;}
    public static bool Eligible(SlotGame game,VideoPlacement placement){
        if(game==null||game.board==null)return false;
        if(placement==VideoPlacement.ExtendTime)return game.TimedOut&&!game.done&&!game.NoMoves;
        if(game.TimedOut)return false;
        if(placement==VideoPlacement.ExtraSlot)return game.CanExpand;
        if(placement==VideoPlacement.Undo)return !game.done&&!game.Won&&game.freeUndos==0&&game.undo.Count>0;
        if(placement==VideoPlacement.Hint)return !game.done&&!game.Won&&!game.Lost&&game.freeHints==0;
        if(placement==VideoPlacement.Shuffle)return game.freeShuffles==0&&game.CanShuffle;
        if(!game.FourSlotRound)return false;
        if(placement==VideoPlacement.SkillRefill)return game.cast&&!game.done&&!game.Won&&!game.Lost;
        if(game.mode!=0)return false;
        if(placement==VideoPlacement.ExtraShards)return game.done&&game.firstClear&&!game.doubled;
        return placement==VideoPlacement.Rescue&&!game.done&&!game.rescued&&game.capacity==4&&game.board.tray.Count==4;
    }
    public bool Available(IRewardedVideo video,SlotGame game,VideoPlacement placement){
        if(Busy||video==null||!Eligible(game,placement))return false;
        try{return video.Ready(placement);}catch(Exception){return false;}
    }
    public bool Begin(IRewardedVideo video,SlotGame game,VideoPlacement placement){
        if(!Available(video,game,placement))return false;
        long ticket=++id;
        pending=game;attempt=game.attempts;offered=placement;remaining=120;
        try{video.Show(placement,result=>messages.Enqueue((ticket,result)));}
        catch(Exception){messages.Enqueue((ticket,VideoResult.Failed));}
        return true;
    }
    // Run on the game thread. A stale SDK message can never target a new
    // attempt. The caller commits the reward and the one-shot flag together.
    public bool Poll(float dt,SlotGame active,int[] shards,int hero,out VideoPlacement placement,out VideoResult result){
        placement=offered;result=VideoResult.Failed;
        while(messages.TryDequeue(out var item)){
            if(!Busy||item.id!=id)continue;
            var g=pending;pending=null;
            if(g!=active||attempt!=g.attempts||!Eligible(g,placement))return true;
            if(item.result!=VideoResult.Earned){result=item.result;return true;}
            if(placement==VideoPlacement.ExtraShards){
                if(hero<0||hero>=shards.Length)return true;
                shards[hero]+=3;g.doubled=true;
            }else if(placement==VideoPlacement.ExtendTime){
                g.duration=g.timeLimit+g.extraSeconds;
                g.extraSeconds+=30;
            }else if(placement==VideoPlacement.SkillRefill){
                g.cast=false;
            }else if(placement==VideoPlacement.ExtraSlot){
                g.capacity++;g.extraSlots++;
            }else if(placement==VideoPlacement.Hint){
                g.freeHints+=1+g.bonusHints;g.bonusHints=0;
            }else if(placement==VideoPlacement.Shuffle){
                g.freeShuffles+=1+g.bonusShuffles;g.bonusShuffles=0;
            }else if(placement==VideoPlacement.Undo){
                g.freeUndos+=1+g.bonusUndos;g.bonusUndos=0;
            }else if(placement!=VideoPlacement.Rescue||!Rescue(g))return true;
            result=VideoResult.Earned;return true;
        }
        if(!Busy)return false;
        remaining-=dt;
        if(remaining>0)return false;
        pending=null;return true;
    }
    static bool Rescue(SlotGame g){
        var s=g.board;
        var matches=s.tray.Select(i=>s.order.Where(j=>g.Live(j)&&g.Face(j)==g.Face(i))
                             .DefaultIfEmpty(-1).First()).ToArray();
        if(matches.Any(i=>i<0)||matches.Distinct().Count()!=4)return false;
        foreach(int i in matches)s.present[i]=false;
        s.tray.Clear();g.undo.Clear();g.rescued=true;
        // Keep the existing faces whenever a safe continuation is available.
        // Otherwise restore pairs along the remaining legal order. No new tiles.
        if(!g.Won&&g.Advice()<0){
            var live=s.order.Where(g.Live).ToArray();
            var faces=live.Select(g.Face).OrderBy(f=>f).ToArray();
            s.faces=(int[])s.faces.Clone();
            for(int k=0;k<live.Length;k++)s.faces[live[k]]=faces[k];
            if(!s.triggered&&s.prize.Length>0)s.prize=live.Take(2).ToArray();
        }
        return true;
    }
}
}
