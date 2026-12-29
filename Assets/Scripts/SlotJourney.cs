// [INPUT]: Journey 和角色目录。
// [OUTPUT]: 角色名居中的青金首页、图鉴的动态剪影、章节进度、同行选择、结算及失败反馈。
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
        float gap=Mathf.Min(104,(ht-366)/4);
        float railMid=Mathf.Min(bottom-133-2*gap,Mathf.Max(top+254+2*gap,middle+51));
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
                Txt(Number(l),Box(rail,y+d*.24f,d,21),14,focus?PearlInk:Cream);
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
    Material homeWindow,homeMist,homeShadow;
    // One curved glass finish for the six side controls and their related
    // surfaces. The highlight follows the radius, not the length of a bar.
    void HomeBubble(Rect rect,float radius,Color tint,bool primary=false){
        float blur=Mathf.Clamp(rect.height*.17f,3,12);
        Shadow(rect,radius,blur,blur*.46f,Fade(Deep,.5f));
        Enamel(rect,radius,tint,primary?Finish.Champagne:Finish.Bubble);
    }
    void HomeLabel(string text,Rect box,float size){
        if(Classic){
            var offset=box;offset.y+=Mathf.Max(1.2f,size*.0625f);
            Txt(text,offset,size,Fade(Deep,.68f));
        }
        Txt(text,box,size,PearlInk);
    }
    int FirstArc=>Mathf.Clamp(SelectedLevel-2,chapter*24,chapter*24+19);
    Vector2 ArcPoint(int n){
        float x=n==0?40:n==1?104:n==2?180:n==3?256:320;
        return new Vector2(layout.X(x),layout.Y(n==2?517:n%2==1?499:471));
    }
    void DrawMap(){
        if(shelfPreview){DrawBookmark();return;}
        if(sheet=="gate"){DrawPortraitCard(false);return;}
        int level=SelectedLevel,who=data.levels[level].fairy;
        float u=layout.Unit,w=layout.content.width,h=layout.content.height;
        float pictureScale=Mathf.Min(w/360,h/754);
        // The same painted location appears in the ellipse and behind the
        // opaque controls. Blur only the backing layer, never the rig.
        var area=layout.screen;
        var window=Box(195,layout.Y(276),296*pictureScale,316*pictureScale);
        string place=SceneCell(who,true,out var cell);
        var atlas=Art(place);
        float ratio=cell.width*atlas.width/(cell.height*atlas.height);
        if(!homeWindow){
            homeWindow=new Material(shader);homeMist=new Material(shader);homeShadow=new Material(shader);
            homeWindow.SetVector("_Scene",new Vector4(0,1,0,0));
        }
        Vector4 Crop(Rect target,float zoom){
            float aspect=target.width/target.height;
            float dx=cell.width*Mathf.Min(1,aspect/ratio)/zoom;
            float dy=cell.height*Mathf.Min(1,ratio/aspect)/zoom;
            return new Vector4(cell.center.x-dx/2,cell.center.y-dy/2,dx,dy);
        }
        Fill(area,Col(Pales[Theme]));
        homeMist.SetVector("_Crop",Crop(area,1.12f));
        homeMist.SetVector("_Scene",new Vector4(Mathf.Max(1,Mathf.Log(31*scale,2)),0,0,0));
        if(Classic)homeMist.SetVector("_Scene",new Vector4(Mathf.Max(1,Mathf.Log(13*scale,2)),0,1,0));
        Pic(place,area,Fade(White,Classic?1:.28f)).material=homeMist;
        Shadow(window,window.width/2,20*u,10*u,Col(0x19577b,.145f));
        homeWindow.SetVector("_Crop",Crop(window,1));
        if(Classic)Sparkles(10);
        Pic(place,window).material=homeWindow;
        var outfit=data.levels[level].style;
        if(outfit<0||!save.Available(who,outfit))outfit=save.wearing[who];
        float height=405*pictureScale;
        float eye=data.poses[data.people[who].Pose(outfit)].points[0];
        float cx=195+(50-eye)*height*.002f;
        var portrait=Box(cx,layout.Y(266.5f),.55f*height,height);
        var key=data.Art(who,outfit);
        var cast=portrait;cast.y+=9*u;
        homeShadow.SetVector("_Scene",new Vector4(Mathf.Max(1,Mathf.Log(11*scale,2)),0,0,0));
        Pic(key,cast,Col(0x31132d,.188f)).material=homeShadow;
        // The native rig has a 3% projection margin inside its mesh.
        float rigHeight=height*(save.motion||!save.Has(who)?1.033f:1f);
        PrintFigure(key,who,Box(cx,portrait.center.y,rigHeight*.55f,rigHeight),!save.Has(who));
        Zone(portrait,()=>Gate(level));
        for(int i=0;i<5;i++){
            int target=FirstArc+i;
            var p=ArcPoint(i);bool selected=target==level,done=target<save.cleared;
            float size=(selected?65:48)*u;
            var node=Box(p.x,p.y,size,size);
            if(Classic){
                if(selected)Shadow(Grow(node,4*u),size*.5f+4*u,10*u,0,Col(0xffda86,.5f));
                HomeBubble(node,size*.5f,selected?Col(0x76b2b0):Col(0x347684));
                if(selected){
                    float y=node.y-((h/w>1.96f)?9:3)*u;
                    Inlay(p.x,y,12*u,Col(0xd69949));Inlay(p.x,y,9.5f*u,Cream);
                }
            }else{
                if(selected)Fill(Grow(node,6*u),Fade(White,.533f),size*.5f+6*u);
                SoftControl(node,size*.5f,selected?PearlFace:PearlGlass);
            }
            if(!selected&&done)CompanionIcon(data.levels[target].fairy,p.x,p.y,Classic?size-2.6f*u:size);
            else{
                bool flower=selected&&target<=save.cleared;
                float d=(Classic?(flower?55:30):(flower?50:26))*u;
                Pearl(flower?15:9,Box(p.x,p.y,d,d));
            }
            string number=(target+1).ToString();
            float badgeH=(selected?28:23)*u;
            float badgeW=(20+number.Length*(selected?9.8f:7.3f))*u;
            var tag=Box(p.x,node.yMax+11*u-badgeH/2,badgeW,badgeH);
            if(Classic)HomeBubble(tag,tag.height/2,selected?PearlFace:Col(0x163d52));
            else Fill(tag,selected?PearlAccent:PearlFace,tag.height/2);
            Txt(number,Grow(tag,1),u*(selected?17:13),selected?White:PearlInk);
            Zone(Box(p.x,p.y+5,Mathf.Max(54,size),size+18),()=>{if(target==level)Gate(target);else Browse(target);});
        }
        float titleY=layout.Y(595.5f);
        var name=data.people[who].name;
        // Chapter progress remains accessible from the chapter title.
        HomeLabel(name,Box(195,titleY,layout.content.width-80*u,46*u),30*u);
        float head=layout.MapRow(0);
        string caption=L("第"+new[]{"一","二","三","四","五","六","七","八","九","十","十一","十二"}[chapter]+"章　"+ChapterName(chapter),(chapter+1)+" · "+data.journeys[chapter]);
        var heading=Box(195,head,Mathf.Min(199,save.chinese?40+17*caption.Length:192)*u,38*u);
        if(Classic)HomeBubble(heading,19*u,PearlFace);
        else SoftControl(heading,19*u,PearlGlass);
        if(Classic && save.chinese){
            Inlay(heading.x+9*u,head,4.5f*u,Gold);
            Inlay(heading.xMax-9*u,head,4.5f*u,Gold);
        }
        HomeLabel(caption,Grow(heading,-3),17*u);
        Zone(Grow(heading,4),()=>Overlay("progress"));
        void Side(bool right,int row,int icon,Action click){
            var pt=layout.MapButton(right,row).center;PearlButton(icon,pt.x,pt.y,48*u,click,bubble:Classic);
        }
        if(tryTheme<0)Side(false,0,0,()=>{if(save.CheckIn()){Commit();Notice(L("已签到","Daily gift collected"));}else Notice(L("今天已签到","Already collected today"));});
        Side(false,1,1,()=>Overlay("chapters"));Side(false,2,2,()=>Overlay("daily"));
        Side(true,0,3,()=>Go("Settings"));Side(true,1,4,()=>Overlay("help"));Side(true,2,5,OpenMap);
        if(tryTheme>=0)return;
        float bar=layout.BarY;
        var dock=Box(195,bar,w-36*u,74*u);
        if(Classic)HomeBubble(dock,26*u,Col(0x18465a));
        else Fill(dock,PearlGlass,26*u);
        float ax=layout.Left+53.5f*u;
        if(Partner>=0){
            if(Classic)HomeBubble(Box(ax,bar,55*u,55*u),27.5f*u,PearlFace);
            CompanionIcon(Partner,ax,bar,51*u);Zone(Box(ax,bar,60*u,60*u),ShowCompanions);}
        else PearlButton(15,ax,bar,50*u,ShowCompanions,bubble:Classic);
        PearlButton(18,layout.Right-53*u,bar,50*u,GoShelf,bubble:Classic);
        var action=Box(195,bar,151*u,54*u);
        if(Classic)HomeBubble(action,17*u,level>save.cleared?PearlFace:PearlAccent,level<=save.cleared);
        else SoftControl(action,17*u,PearlAccent);
        Pearl(level>save.cleared?9:33,Box(195-38*u,bar,27*u,27*u));
        Txt(level>save.cleared?L("未解锁","Locked"):L("第 "+(level+1)+" 关","Level "+(level+1)),Box(195+18*u,bar,86*u,32*u),18*u,level>save.cleared?White:PrimaryInk);
        Zone(action,()=>Gate(level));
        if(sheet!="")DrawSheet();
    }
    void Replay(){
        journey.campaign.Restart(book,play,journey.seed,CurrentRun);
        SetTable(play);
    }
    void NextPuzzle(){
        if(breaks.Busy||videoFlow.Busy)return;
        if(sheet=="win"&&breaks.Begin(LevelInterstitial,play,Time.unscaledTime,save.ads)){
            CancelTouch();return;
        }
        AdvanceLevel();
    }
    void AdvanceLevel(){
        int next=play.mode==0?play.level+1:MapLevel;
        OpenMap();if(next<288)Gate(next);
    }
    bool CanOffer(VideoPlacement spot){
        save.Midnight();
        if(!save.ads||breaks.Busy||save.rewards>=8)return false;
        if(spot==VideoPlacement.SkillRefill&&(!SkillAvailable||save.refills>=3))return false;
        if(spot==VideoPlacement.Rescue&&(!CurrentRun||play.TimedOut))return false;
        return videoFlow.Available(RewardedVideo,play,spot);
    }
    void Watch(VideoPlacement spot){
        if(moving||videoFlow.Busy)return;
        if(!CanOffer(spot)||!videoFlow.Begin(RewardedVideo,play,spot)){
            VideoNotice(L("视频暂时不可用","Video unavailable."));return;
        }
        breaks.Rewarded(Time.unscaledTime);
        CancelTouch();dirty=true;
    }
    void CheckVideo(){
        if(videoFlow.Busy){
            if(!videoFlow.Poll(Mathf.Min(Time.unscaledDeltaTime,.25f),play,save.shards,Hero,out var spot,out var result))return;
            breaks.Rewarded(Time.unscaledTime);
            readyCheck=0;videoReady=false;dirty=true;CancelTouch();
            if(result!=VideoResult.Earned){
                VideoNotice(result==VideoResult.Closed?L("未看完视频","Video closed."):L("视频暂时不可用","Video unavailable."));
                return;
            }
            save.Midnight();save.rewards++;
            if(spot==VideoPlacement.SkillRefill){
                save.refills++;sheet="";Commit();Tone(784,.19f,.035f);
                Notice(L("技能已恢复","Skill restored"));
            }else if(spot==VideoPlacement.ExtendTime){
                sheet="";notice="";Commit();Tone(880,.21f,.05f);
            }else if(spot==VideoPlacement.ExtraShards){
                Commit();Tone(1047,.24f,.05f);
            }else if(spot==VideoPlacement.ExtraSlot||spot==VideoPlacement.Shuffle||spot==VideoPlacement.Hint||spot==VideoPlacement.Undo){
                sheet=play.Lost?"lost":"";
                if(spot==VideoPlacement.ExtraSlot){marks.Clear();selected=queued=-1;Positions();}
                Commit();Tone(880,.21f,.05f);
                notice="";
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
        taps.Clear();DimBehind();
        Panel(Box(195,422,302,168));
        Label(L("正在等待视频…","Waiting for video…"),393,17,PearlInk);
        Btn(L("取消","Cancel"),195,461,155,CancelVideo);
    }
    void ProgressCard(){
        PearlMenu(17,L("闯关进度","Journey"),360,()=>Overlay(""));
        int c=MapLevel/24,who=data.levels[MapLevel].fairy;
        MenuText(L(ChapterName(c),data.journeys[c]),303);
        MenuText(save.cleared+" / 288",344);
        MenuText("★  "+save.stars.Skip(c*24).Take(24).Sum()+" / 72",385);
        MenuText(data.people[who].name+L("  ·  钻石 ","  ·  Diamonds ")+save.shards[who],426);
        MenuButton(33,L("继续闯关","Continue"),180,500,()=>Gate(MapLevel),true);
    }
    void DrawSheet(){
        taps.Clear();
        if(sheet=="casting"){DrawSpell();return;}
        if(sheet=="companions"||sheet=="refill"){CompanionSheet();return;}
        if(sheet=="progress"){ProgressCard();return;}
        if(sheet=="daily"){DailySheet();return;}
        if(sheet=="chapters"){ChapterSheet();return;}
        if(sheet=="help"){HelpSheet();return;}
        if(sheet!="win"&&sheet!="lost"){PauseSheet();return;}
        if(sheet=="lost"){LossSheet();return;}
        DimBehind();
        Rect box=Box(195,416,354,390);Panel(box);Zone(box,()=>{});
        Btn("×",344,box.y+26,34,OpenMap,false,34);
        if(sheet=="win"){
            Label(play.mode==5?L("每日花开","Daily Bloom"):play.mode==0?data.people[Hero].name:L("挑战完成","Puzzle cleared"),264,22,PearlInk);
            Pic("paper"+Hero,Box(195,376,138,176),White,17);
            var art=Pic(data.Art(Hero,Look),Box(195,376,97,176));
            Float(art,2);
            Label(L("配对完成","All pairs cleared"),485,15,PearlInk);
            Btn(L("地图","Map"),120,550,138,OpenMap,false,50);
            Btn(L("继续闯关","Continue"),270,550,138,NextPuzzle,true,50);return;
        }
    }
}
}
