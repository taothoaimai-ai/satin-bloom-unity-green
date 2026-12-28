// [INPUT]: Journey 和角色目录。
// [OUTPUT]: 花园选关地图、压花书签图鉴、章节进度、同行选择、闯关结算与失败反馈。
// [POS]: 游戏运行时中的SlotJourney。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using UnityEngine;
using System;
using System.Linq;

namespace SatinBloom {
public partial class BloomGame {
    GardenPath gardenPath;
    Material gardenMap,trailMaterial;
    string Number(int level)=>(level+1).ToString("00");
    int centerLevel=-1;
    float mapScale,mapHeight;
    void CenterMap(int l){chapter=l/24;centerLevel=l;}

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
    void PageMap(int delta){if(shelfPreview)Browse(Mathf.Clamp(chapter+delta,0,11)*24);else{chapter=Mathf.Clamp(chapter+delta,0,Math.Min(11,save.cleared/24));scroll=0;dirty=true;}}
    void ReturnToShelf(){shelfPreview=false;Go("Collection");}
    void PreviewFromShelf(int who){
        shelfPreview=true;centerLevel=-1;CenterBookmark(data.people[who].unlock);Go("Map");
    }
    void DrawBookmark(){
        if(sheet=="gate"){DrawPortraitCard(false);return;}
        int level=SelectedLevel;
        var cfg=data.levels[level];int who=cfg.fairy;
        var person=data.people[who];
        float top=layout.Top,bottom=layout.Bottom,ht=layout.content.height;
        float left=layout.Left,right=layout.Right,rail=right-54,middle=top+ht*.47f;
        float cx=195-layout.content.width*.10f;
        bool locked=level>=save.cleared;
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
    void RoadBackground(Rect road){
        if(!gardenMap){
            var shader=Resources.Load<Shader>("GardenMap");
            gardenMap=new Material(shader);trailMaterial=new Material(shader);
            trailMaterial.EnableKeyword("GARDEN_TRAIL");
            gardenPath=new GameObject("Garden trail",typeof(RectTransform),typeof(GardenPath)).GetComponent<GardenPath>();
            gardenPath.material=trailMaterial;gardenPath.raycastTarget=false;
            var tr=gardenPath.rectTransform;
            tr.SetParent(root,false);tr.anchorMin=tr.anchorMax=tr.pivot=Vector2.up;
            tr.sizeDelta=new Vector2(390,2065);
        }
        var full=layout.screen;
        var uv=new Rect((full.x-road.x)/road.width,1-(full.yMax-road.y)/road.height,
                        full.width/road.width,full.height/road.height);
        gardenMap.SetFloat("_ExtraSky",Mathf.Max(0,(road.y-full.y)/layout.roadScale));
        gardenMap.SetTexture("_River",Art("Board/road"));
        Pic("vale",full,uv:uv).material=gardenMap;
        var path=gardenPath.rectTransform;
        path.anchoredPosition=new Vector2(road.x,-road.y);
        path.localScale=Vector3.one*layout.roadScale;
        path.SetAsLastSibling();
    }
    void GardenTools(){
        // Slice on the gaps of the source strips. Their circle centers are
        // two source pixels apart horizontally, and the shadow extends below.
        void ToolIcon(bool right,int row,int cell,Action action){
            var hit=layout.MapButton(right,row);var center=hit.center;
            if(cell<0){
                const float d=69;
                Plate("cog",Box(center.x+.575f,center.y-.575f,d,d));
            }else{
                int x=right?78:80,y=70+118*cell;
                var uv=new Rect((x-64)/158f,1-(y+64)/372f,128/158f,116/372f);
                Pic(right?"Board/right":"Board/left",Box(center.x,center.y+3,64,58),uv:uv);
            }
            Zone(hit,action);
        }
        ToolIcon(false,0,0,()=>{if(save.CheckIn()){Commit();Notice("Daily gift collected");}else Notice("Already collected today");});
        ToolIcon(false,1,1,()=>Overlay("chapters"));
        ToolIcon(false,2,2,()=>Overlay("daily"));
        ToolIcon(true,0,-1,()=>Go("Settings"));
        ToolIcon(true,1,0,()=>Overlay("help"));
        ToolIcon(true,2,2,OpenMap);
    }
    void DrawMap(){
        if(shelfPreview){DrawBookmark();return;}
        if(sheet=="gate"){DrawPortraitCard(false);return;}
        float zoomRoad=layout.roadScale,ht=layout.content.height;
        float top=layout.Top,bottom=layout.Bottom,left=layout.Left,right=layout.Right;
        if(centerLevel>=0){
            scroll=GardenPath.Node(centerLevel%24).y*zoomRoad-ht*.46f;
            centerLevel=-1;
        }else if(mapScale>0&&(mapScale!=zoomRoad||mapHeight!=ht)){
            scroll=(scroll+mapHeight*.5f)*zoomRoad/mapScale-ht*.5f;
        }
        scroll=Mathf.Clamp(scroll,0,layout.maxScroll);
        mapScale=zoomRoad;mapHeight=ht;
        var road=new Rect(left,top-scroll,layout.content.width,2065*zoomRoad);
        RoadBackground(road);
        int current=MapLevel;
        for(int n=0;n<24;n++){
            int l=chapter*24+n;
            var anchor=GardenPath.Node(n)*zoomRoad;
            float x=road.x+anchor.x,y=road.y+anchor.y;
            if(y<top-50||y>bottom-66)continue;
            bool here=current==l,locked=l>save.cleared;
            // Fade the pin before its label passes underneath the fixed title
            // or the play button. Keep the underlying trail continuous.
            float margin=Mathf.Abs(x-195)<(here?160:97)?64:0;
            float opacity=Mathf.SmoothStep(0,1,Mathf.Min(y-top-margin+10,bottom-y-(here?130:108))/23);
            if(opacity<=0)continue;
            int firstImage=usedImages,firstLabel=usedText;
            if(here){
                var bud=Plate("active",Box(x,y-6,96,96));Float(bud,2);
                float pin=Mathf.Clamp(x,left+83,right-83);
                var r=Box(pin,y+39,145,30);Plate("pin",Box(pin,y+40,166,52));
                Txt(Number(l)+" · "+data.people[data.levels[l].fairy].place,r,14);
            }else{
                if(locked)Plate("locked",Box(x,y,52,52));
                else if(l==save.cleared)Icon("bloom",Box(x,y,42,42));
                else CompanionIcon(data.levels[l].fairy,x,y-5,42);
                var r=Box(x,y+23,37,18);Plate("tiny",Box(x,y+25,50,36));Txt(Number(l),r,13);
            }
            if(opacity<1){
                for(int i=firstImage;i<usedImages;i++)images[i].color=Fade(images[i].color,images[i].color.a*opacity);
                for(int i=firstLabel;i<usedText;i++)labels[i].color=Fade(labels[i].color,labels[i].color.a*opacity);
            }
            if(opacity>=.5f&&y>=top+26&&y<=bottom-109)
                Zone(Box(x,y,here?100:48,here?88:52),()=>Gate(l));
        }
        float header=layout.MapRow(0);
        Plate("chapter",Box(195,header,180,60));
        Txt((chapter+1)+" · "+data.journeys[chapter],Box(195,header,102,27),13);
        Txt("‹",Box(135,header,23,27),20);Txt("›",Box(255,header,23,27),20);
        Zone(Box(126,header,48,48),()=>PageMap(-1));Zone(Box(264,header,48,48),()=>PageMap(1));
        Zone(layout.MapProgress,()=>Overlay("progress"));
        GardenTools();
        Footer("dock",bottom-117,117);
        Plate("action",new Rect(106,bottom-73,178,68));
        Txt("▶  "+Number(current),Box(195,bottom-39,100,33),16,Col(0x693e21));
        Zone(Box(195,bottom-56,160,93),()=>Gate(current));
        if(Partner>=0)CompanionIcon(Partner,69,bottom-43,49);
        Zone(Box(69,bottom-43,60,56),ShowCompanions);Zone(Box(321,bottom-43,60,56),GoShelf);
        Sparkles(16);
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
                    if(j<=save.cleared/24){if(shelfPreview)CenterBookmark(j*24);else CenterMap(j*24);Overlay("");}else Notice("Unlock at Level "+Number(j*24));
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
