// [INPUT]: Journey 和角色目录。
// [OUTPUT]: 海盐贝母首页、图鉴的动态剪影、章节进度、同行选择、结算及失败反馈。
// [POS]: 游戏运行时中的SlotJourney。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using UnityEngine;
using System;
using System.Linq;

namespace SatinBloom {
public partial class BloomGame {
    string Number(int level)=>(level+1).ToString("00");
    void CenterMap(int l)=>CenterBookmark(l);
    int SelectedLevel=>chapter*24+Mathf.Clamp(Mathf.RoundToInt(23*scroll/layout.maxScroll),0,23);
    void CenterBookmark(int l){chapter=l/24;scroll=layout.maxScroll*(l%24)/23f;}
    void Browse(int l){CenterBookmark(Mathf.Clamp(l,0,data.levels.Length-1));dirty=true;}
    void OpenMap(){
        if(moving)return;
        shelfPreview=false;sheet="";peeking=false;CenterMap(MapLevel);Go("Map");
    }
    bool shelfPreview;
    void GoShelf(){shelfPreview=false;save.favoritesOnly=false;save.shelfPage=0;Go("Collection");}
    void Gate(int level){
        if(level>save.cleared){Notice(L("请先通过第 "+Number(level-1)+" 关","Clear level "+Number(level-1)+" first"));return;}
        focusLevel=level;Overlay("gate");
    }
    void PageMap(int delta){Browse(Mathf.Clamp(chapter+delta,0,11)*24);}
    void ReturnToShelf(){shelfPreview=false;Go("Collection");}
    void PreviewFromShelf(int who){
        shelfPreview=true;CenterBookmark(data.people[who].unlock);Go("Map");
    }
    void DrawBookmark(){
        if(sheet=="gate"){DrawPortraitCard(false);return;}
        int level=SelectedLevel;
        var cfg=data.levels[level];int who=cfg.fairy;
        var person=data.people[who];
        float top=layout.Top,bottom=layout.Bottom,ht=layout.content.height;
        float left=layout.Left,right=layout.Right,rail=right-54,middle=top+ht*.47f;
        float cx=195-layout.content.width*.10f;
        bool locked=!save.Has(who);
        Garden(who,false,.09f);
        Pic("dusk",layout.screen);
        Sparkles(12);
        var space=Box(cx,middle-4,layout.content.width*.79f,ht*.665f);
        int style=cfg.style<0?save.wearing[who]:cfg.style;
        PrintFigure(data.Art(who,style),who,space,locked);
        Zone(space,()=>Gate(level));
        float gap=Mathf.Min(104,(ht-350)/4);
        float railMid=Mathf.Max(top+228+2*gap,middle+27);
        Fill(Box(rail,railMid,2,gap*4),Col(0xe5f5ff,.4f),1);
        int first=Mathf.Clamp(level-2,chapter*24,chapter*24+19);
        for(int n=0;n<5;n++){
            int l=first+n;
            float y=railMid+(n-2)*gap;
            bool focus=l==level,done=l<save.cleared;
            float d=focus?63:48;
            var disk=Box(rail,y,d,d);
            Fill(Box(rail,y+4,d+2,d+2),Col(0x092033,.29f),d/2+1);
            Fill(disk,focus?PearlFace:Col(0x142841,.84f),d/2,true);
            if(done){
                CompanionIcon(data.levels[l].fairy,rail,y-3,d-10);
                Fill(Box(rail,y+d*.33f,35,18),Deep,9);
                Txt(Number(l),Box(rail,y+d*.33f,35,18),12,Cream);
            }else{
                Pearl(l==MapLevel?15:9,Box(rail,y-7,d*.52f,d*.5f));
                Txt(Number(l),Box(rail,y+d*.24f,d,21),14,focus?Ink:Cream);
            }
            Zone(Grow(disk,3),()=>{if(l==level)Gate(l);else Browse(l);});
        }
        float head=layout.MapRow(0);
        Fill(Box(195,head,218,42),Col(0x102b43,.62f),21);
        Txt((chapter+1)+" · "+data.journeys[chapter],Box(195,head,142,31),15);
        Txt("‹",Box(108,head,30,31),24);Txt("›",Box(282,head,30,31),24);
        Zone(Box(109,head,48,48),()=>PageMap(-1));Zone(Box(281,head,48,48),()=>PageMap(1));
        Zone(Box(195,head,123,48),()=>Overlay("progress"));
        void ToolIcon(bool rightSide,int row,int idx,Action action){
            var p=layout.MapButton(rightSide,row).center;
            PearlButton(idx,p.x,p.y,43,action);
        }
        if(shelfPreview)ToolIcon(false,0,30,ReturnToShelf);
        else ToolIcon(false,0,0,()=>{if(save.CheckIn()){Commit();Notice(L("已签到","Daily gift collected"));}else Notice(L("今天已签到","Already collected today"));});
        ToolIcon(false,1,1,()=>Overlay("chapters"));
        ToolIcon(false,2,2,()=>Overlay("daily"));
        ToolIcon(true,0,3,()=>Go("Settings"));
        ToolIcon(true,1,4,()=>Overlay("help"));
        ToolIcon(true,2,5,OpenMap);
        Txt(person.name,Box(cx,bottom-141,274,49),33,Cream);
        Txt(person.place,Box(cx,bottom-109,266,26),15,Col(0xd9efff));
        Btn((level>save.cleared?L("未解锁 ","Locked "):L("开始 ","Play "))+Number(level),195,bottom-53,168,()=>Gate(level),true,56);
        if(Partner>=0){CompanionIcon(Partner,69,bottom-51,49);Zone(Box(69,bottom-51,60,56),ShowCompanions);}
        else PearlButton(15,69,bottom-51,49,ShowCompanions);
        PearlButton(18,321,bottom-51,49,GoShelf);
        if(sheet!="")DrawSheet();
    }
    Material homeWindow;
    int FirstArc=>Mathf.Clamp(SelectedLevel-2,chapter*24,chapter*24+19);
    Vector2 ArcPoint(int n){
        float h=layout.content.height;
        return new Vector2(195+(n-2)*(layout.content.width-94)/4,layout.Top+h*.686f-(n==2?0:n%2==1?.024f:.065f)*h);
    }
    void DrawMap(){
        if(shelfPreview){DrawBookmark();return;}
        if(sheet=="gate"){DrawPortraitCard(false);return;}
        int level=SelectedLevel,who=data.levels[level].fairy;
        float top=layout.Top,bottom=layout.Bottom,h=layout.content.height;
        float l=layout.Left,r=layout.Right,w=layout.content.width;
        Pic("pearlWash"+Theme,layout.screen);
        // Crop the selected location to a circle, independently of the
        // full animated figure. Both the crown and feet overhang the frame.
        float diameter=Mathf.Min(w*.84f,h*.447f),cy=top+h*.366f;
        var disc=Box(195,cy,diameter,diameter);
        var shadow=disc;shadow.y+=5;
        Fill(Grow(shadow,3),Col(0x507596,.06f),diameter/2+3);
        Fill(shadow,Col(0x507596,.09f),diameter/2);
        string place=SceneCell(who,true,out var cell);
        var atlas=Art(place);
        float ratio=cell.width*atlas.width/(cell.height*atlas.height);
        float u=cell.width/Mathf.Max(1,ratio),v=cell.height*Mathf.Min(1,ratio);
        if(!homeWindow){
            homeWindow=new Material(shader);
            homeWindow.SetVector("_Shape",new Vector4(.5f,1,0,1));
        }
        homeWindow.SetVector("_Crop",new Vector4(cell.center.x-u/2,cell.center.y-v/2,u,v));
        Pic(place,disc).material=homeWindow;
        var outfit=data.levels[level].style;
        if(outfit<0||!save.Available(who,outfit))outfit=save.wearing[who];
        float heroTop=Mathf.Max(76,h*.083f);
        float height=Mathf.Min(h*.615f-heroTop,w*1.32f);
        var portrait=Box(195,top+heroTop+height*.5f,w*.8f,height);
        PrintFigure(data.Art(who,outfit),who,portrait,!save.Has(who));
        Zone(portrait,()=>Gate(level));
        for(int i=0;i<5;i++){
            int target=FirstArc+i;
            var p=ArcPoint(i);bool selected=target==level,done=target<save.cleared;
            float size=selected?Mathf.Min(67,h*.086f):48;
            var node=Box(p.x,p.y,size,size);
            if(selected)Fill(Grow(node,5),Fade(White,.54f),size*.5f+5);
            SoftControl(node,size*.5f,PearlFace);
            if(done)CompanionIcon(data.levels[target].fairy,p.x,p.y,size-4);
            else Pearl(target==MapLevel?15:9,Grow(node,target==MapLevel?-8:-12));
            var tag=Box(p.x,p.y+size*.41f,selected?45:37,selected?27:22);
            Fill(tag,selected?PearlAccent:PearlFace,tag.height/2);
            Txt((target+1).ToString(),tag,selected?16:13,selected?White:Ink);
            Zone(Box(p.x,p.y+5,Mathf.Max(54,size),size+18),()=>{if(target==level)Gate(target);else Browse(target);});
        }
        float titleY=top+h*.796f;
        var stars=Box(253,titleY,100,36);
        Txt(data.people[who].name,Box(133,titleY,137,47),29,Ink);
        SoftControl(stars,18,Fade(PearlFace,.96f));
        Pearl(17,Box(224,titleY,23,23));
        Txt(save.stars.Skip(chapter*24).Take(24).Sum()+" / 72",Box(266,titleY,63,25),14,Ink);
        Zone(Grow(stars,6),()=>Overlay("progress"));
        float head=layout.MapRow(0);
        var heading=Box(195,head,194,40);
        SoftControl(heading,20,PearlFace);
        Txt(L("第"+(chapter+1)+"章  "+ChapterName(chapter),(chapter+1)+" · "+data.journeys[chapter]),Grow(heading,-4),16,Ink);
        Zone(Grow(heading,4),()=>Overlay("progress"));
        void Side(bool right,int row,int icon,Action click){
            var pt=layout.MapButton(right,row).center;PearlButton(icon,pt.x,pt.y,47,click);
        }
        Side(false,0,0,()=>{if(save.CheckIn()){Commit();Notice(L("已签到","Daily gift collected"));}else Notice(L("今天已签到","Already collected today"));});
        Side(false,1,1,()=>Overlay("chapters"));Side(false,2,2,()=>Overlay("daily"));
        Side(true,0,3,()=>Go("Settings"));Side(true,1,4,()=>Overlay("help"));Side(true,2,5,OpenMap);
        float bar=bottom-58;
        SoftControl(Box(195,bar,w-38,75),22,Fade(PearlFace,.79f));
        if(Partner>=0){CompanionIcon(Partner,69,bar,50);Zone(Box(69,bar,60,60),ShowCompanions);}
        else PearlButton(15,69,bar,50,ShowCompanions);
        PearlButton(18,321,bar,50,GoShelf);
        var action=Box(195,bar,163,55);
        SoftControl(action,18,PearlAccent);
        Pearl(level>save.cleared?9:33,Box(146,bar,28,29));
        Txt(level>save.cleared?L("未解锁","Locked"):L("第 "+(level+1)+" 关","Level "+(level+1)),Box(213,bar,105,32),18,White);
        Zone(action,()=>Gate(level));
        if(sheet!="")DrawSheet();
    }
    void Replay(){
        journey.campaign.Restart(book,play,journey.seed,CurrentRun);
        SetTable(play);
    }
    void NextPuzzle(){
        int next=play.mode==0?play.level+1:MapLevel;
        OpenMap();if(next<288)Gate(next);
    }
    bool CanOffer(VideoPlacement spot){
        save.Midnight();
        if(!save.ads||save.rewards>=8)return false;
        if(spot==VideoPlacement.SkillRefill&&(!SkillAvailable||save.refills>=3))return false;
        if(spot==VideoPlacement.Rescue&&(!CurrentRun||play.TimedOut))return false;
        return videoFlow.Available(RewardedVideo,play,spot);
    }
    VideoPlacement supply;
    void CloseSupply(){Overlay(play.Lost?"lost":"");}
    void OfferSupply(VideoPlacement spot){
        if(moving||videoFlow.Busy||play.done)return;
        if(!RewardFlow.Eligible(play,spot)){VideoNotice(L("现在无法使用","Unavailable right now"));return;}
        supply=spot;Overlay("supply");
    }
    string SupplyName(VideoPlacement kind){
        switch(kind){
            case VideoPlacement.ExtraSlot:return L("本局暂存槽 +1","Extra slot +1");
            case VideoPlacement.Shuffle:return L("洗牌 +","Shuffle +")+(1+play.bonusShuffles);
            case VideoPlacement.Hint:return L("提示 +","Hint +")+(1+play.bonusHints);
            default:return L("撤销 +","Undo +")+(1+play.bonusUndos);
        }
    }
    void DrawSupply(){
        Fill(layout.screen,Col(0x081829,.70f));
        Panel(Box(195,422,343,310));
        Pearl(supply==VideoPlacement.ExtraSlot?35:supply==VideoPlacement.Shuffle?6:supply==VideoPlacement.Hint?7:8,Box(195,323,65,65));
        Label(SupplyName(supply),387,22);
        Label(L("完整观看激励视频后，本局可用","Watch a full video for this round"),431,15);
        if(!CanOffer(supply))Label(save.rewards>=8?L("今日次数已用完","Daily limit reached"):L("视频暂时不可用","Video unavailable"),466,14,Gold);
        Btn(L("取消","Cancel"),110,520,133,CloseSupply);
        Btn(L("看视频领取","Watch video"),265,520,144,()=>Watch(supply),true);
    }
    void Watch(VideoPlacement spot){
        if(!CanOffer(spot)||!videoFlow.Begin(RewardedVideo,play,spot)){
            VideoNotice(L("视频暂时不可用","Video unavailable."));return;
        }
        CancelTouch();dirty=true;
    }
    void CheckVideo(){
        if(videoFlow.Busy){
            if(!videoFlow.Poll(Mathf.Min(Time.unscaledDeltaTime,.25f),play,save.shards,Hero,out var spot,out var result))return;
            readyCheck=0;videoReady=false;dirty=true;CancelTouch();
            if(result!=VideoResult.Earned){
                VideoNotice(result==VideoResult.Closed?L("未看完视频","Video closed."):L("视频暂时不可用","Video unavailable."));
                return;
            }
            save.Midnight();save.rewards++;
            if(spot==VideoPlacement.SkillRefill){
                save.refills++;sheet="";Commit();Tone(784,.19f,.035f);
                Notice(L("技能已恢复","Skill restored"));
            }else if(spot==VideoPlacement.ExtraShards){
                Commit();Tone(1047,.24f,.05f);
            }else if(spot==VideoPlacement.ExtraSlot||spot==VideoPlacement.Shuffle||spot==VideoPlacement.Hint||spot==VideoPlacement.Undo){
                sheet=play.Lost?"lost":"";
                if(spot==VideoPlacement.ExtraSlot){marks.Clear();selected=queued=-1;Positions();}
                Commit();Tone(880,.21f,.05f);
                VideoNotice(spot==VideoPlacement.ExtraSlot?L("暂存槽已增加","Slot added"):L("道具已到账，点击使用","Tool ready · tap to use"));
            }else{
                sheet="";marks.Clear();selected=queued=-1;
                Settle(4);Positions();
                if(play.Won)sheet="win";
            }
            return;
        }
        if(Time.unscaledTime<readyCheck)return;
        readyCheck=Time.unscaledTime+.5f;
        bool ready=CanOffer(sheet=="win"?VideoPlacement.ExtraShards:sheet=="lost"?VideoPlacement.Rescue:VideoPlacement.SkillRefill);
        if(ready!=videoReady){videoReady=ready;dirty=true;}
    }
    void VideoNotice(string text){
        Notice(text);videoNotice=true;
    }
    void CancelVideo(){
        videoFlow.Cancel();CancelTouch();dirty=true;
    }
    void WaitingForVideo(){
        taps.Clear();Fill(layout.screen,Col(0x081829,.72f));
        Panel(Box(195,422,302,168));
        Label(L("正在等待视频…","Waiting for video…"),393,17);
        Btn(L("取消","Cancel"),195,461,155,CancelVideo);
    }
    void ProgressCard(bool daily){
        Label(daily?L("每日首胜","Daily Bloom"):L("闯关进度","Journey"),273,23);
        if(daily){
            Label(save.dailyWon>=Profile.Day?L("今日奖励已领取","Collected today"):L("今天首次通关","First clear today"),347,19,Gold);
            Label(L("角色碎片 +3","Portrait shards +3"),406,17);
            Label(L("每天刷新，自动到账","Granted automatically each day"),449,14);
        }else{
            int c=MapLevel/24;
            Label(data.journeys[c],336,20,Gold);
            Label(save.cleared+" / 288",387,22);
            Label("★  "+save.stars.Skip(c*24).Take(24).Sum()+" / 72",437,18,Gold);
            int who=data.levels[MapLevel].fairy;
            Label(data.people[who].name+L("  ·  碎片 ","  ·  Shards ")+save.shards[who],480,15);
        }
        Btn(L("继续闯关","Continue"),195,546,196,()=>Gate(MapLevel),true);
    }
    void DrawSheet(){
        taps.Clear();
        if(sheet=="casting"){DrawSpell();return;}
        if(sheet=="supply"){DrawSupply();return;}
        if(sheet=="companions"||sheet=="refill"){CompanionSheet();return;}
        Fill(layout.screen,Col(0x081829,.68f));Zone(layout.safe,()=>{if(sheet!="win"&&sheet!="lost")Overlay("");});
        bool large=sheet=="chapters";
        Rect box=Box(195,416,354,large?546:390);Panel(box);Zone(box,()=>{});
        if(sheet!="lost")Btn("×",344,box.y+26,34,()=>{if(sheet=="win")OpenMap();else Overlay("");},false,34);
        if(sheet=="progress"||sheet=="daily"){ProgressCard(sheet=="daily");return;}
        if(sheet=="chapters"){
            Label("Journey",191,22);
            for(int i=0;i<12;i++){
                int j=i;
                Btn(data.journeys[i],115+i%2*160,253+i/2*67,154,()=>{
                    if(j<=save.cleared/24){CenterMap(j*24);Overlay("");}else Notice("Unlock at Level "+Number(j*24));
                },chapter==j);
            }
            return;
        }
        if(sheet=="help"){
            Label(L("玩法说明","How to play"),279,22);
            var help=Txt(L("选上方无遮挡、左右至少一侧\n空着的牌。点两张相同的牌，\n或在它们之间滑动，就能消除。\n\n记得留一个空槽。点槽里的牌\n能找到另一张。洗牌只打乱\n桌上剩余的牌。","Tap an uncovered tile with a free side. Two identical tiles vanish. You can also slide between a matching pair.\n\nKeep one slot free. Tap a stored tile to find its match. Shuffle only changes the board."),Box(195,406,283,180),16);
            if(save.chinese){help.resizeTextForBestFit=false;help.horizontalOverflow=HorizontalWrapMode.Overflow;}
            Btn(L("重看引导","Tutorial"),110,550,136,()=>BeginGuide());
            Btn(L("知道了","Got it"),277,550,138,()=>Overlay(""),true);return;
        }
        if(sheet=="win"){
            Label(play.mode==5?"Daily Bloom":play.mode==0?data.people[Hero].name:"Puzzle cleared",264,22);
            Pic("paper"+Hero,Box(195,376,138,176),White,17);
            var art=Pic(data.Art(Hero,Look),Box(195,376,97,176));
            Float(art,2);
            Label(L("配对完成","All pairs cleared"),485,15);
            Btn("Map",109,550,123,OpenMap);
            Btn(L("继续闯关","Continue"),266,550,157,NextPuzzle,true);return;
        }
        bool lost=sheet=="lost";
        if(lost){
            float width=Mathf.Min(414,layout.content.width+8);
            var cloud=Pic("storm",Box(195,box.y+56,width,width/1.5f));
            Float(cloud,2.3f,1.5f);
            Btn("×",344,box.y+26,34,OpenMap,false,34);
            bool full=play.capacity>0&&play.board.tray.Count>=play.capacity;
            string reason=play.TimedOut?L("时间已到","Time’s up"):full?L("暂存已满","Tray full"):L("没有可用配对","No moves");
            Fill(Box(195,271,210,68),Col(0x10283e,.73f),26);
            Label(reason,258,22);Label(L("第 "+Number(play.level)+" 关","Level "+Number(play.level)),287,15,Gold);
            if(CurrentRun&&play.losses>=2)Label(L("重试时自动换一副牌","Retry with a fresh board"),342,13);
            bool canUndo=!play.TimedOut&&play.undo.Count>0;
            bool rescue=CanOffer(VideoPlacement.Rescue);
            bool expand=play.CanExpand;
            if(expand&&rescue){
                Btn(L("视频 · 消 4 对","Video · 4 pairs"),115,398,148,()=>Watch(VideoPlacement.Rescue),true);
                Btn(L("视频 · 加一格","Video · +1 slot"),275,398,148,()=>OfferSupply(VideoPlacement.ExtraSlot),true);
            }else if(expand)Btn(L("看视频 · 暂存槽 +1","Watch video · +1 slot"),195,398,245,()=>OfferSupply(VideoPlacement.ExtraSlot),true);
            else if(rescue)Btn(L("看视频消除槽内 4 对","Video · Clear 4 pairs"),195,398,272,()=>Watch(VideoPlacement.Rescue),true);
            if(canUndo){
                Btn(play.freeUndos>0?L("撤销","Undo"):L("视频 · 撤销","Video · Undo"),116,457,147,()=>Tool(2));
                Btn(L("重试","Retry"),273,457,143,Replay,!expand&&!rescue);
            }else Btn(L("重试","Retry"),195,expand||rescue?457:398,212,Replay,true);
        }else{
            Label(L("暂停","Paused"),277,22);Label(L("第 "+Number(play.level)+" 关","Level "+Number(play.level)),315,15,Gold);
            Btn(L("继续","Continue"),195,398,212,()=>Overlay(""),true);
            if(SkillAvailable){
                Btn(L("重试","Retry"),119,457,130,Replay);
                Btn(L("同行花灵","Companion"),269,457,147,ShowCompanions);
            }else Btn(L("重试","Retry"),195,457,212,Replay);
        }
        Btn(L("地图","Map"),118,526,130,OpenMap);
        Btn(save.sound?L("声音 开","Sound on"):L("声音 关","Sound off"),269,526,147,()=>{save.sound=!save.sound;dirty=true;Commit();});
    }
}
}
