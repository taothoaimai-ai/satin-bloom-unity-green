// [INPUT]: 四格棋盘和测试输入。
// [OUTPUT]: 教学、技能、地图分层、侧栏点击与等比头像检查。
// [POS]: 游戏运行时中的InspectSlots。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace SatinBloom {
public partial class BloomGame {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
    // Only used by the isolated -bloomQa player. No test provider ships on Android.
    sealed class InspectBreak : ILevelInterstitial {
        public bool Ready {get;set;}
        public Action close;
        public void Show(Action finished){close=finished;}
    }
    void InspectPacing(){
        var ad=new InspectBreak{Ready=true};
        var pace=new LevelBreaks();
        var run=new SlotGame{mode=0,level=2,done=true,firstClear=true};
        void Three(){for(int i=0;i<3;i++)pace.FirstClear();}
        Three();Verify(!pace.Begin(ad,run,150,true),"protect opening levels");run.level=3;
        Verify(!pace.Begin(ad,run,119,true)&&!pace.Begin(ad,run,151,false),"break caps");
        ad.Ready=false;Verify(!pace.Begin(ad,run,152,true),"no fill continues");ad.Ready=true;
        Verify(pace.Begin(ad,run,153,true)&&pace.Busy&&!pace.Begin(ad,run,154,true),"one transition");
        var stale=ad.close;stale();stale();
        Verify(pace.Completed(.01f,155)&&!pace.Completed(.01f,156),"close once");
        pace.FirstClear();pace.FirstClear();
        Verify(!pace.Begin(ad,run,280,true),"three wins required");
        pace.Rewarded(281);Three();Verify(!pace.Begin(ad,run,400,true),"reward quiet period");
        Verify(pace.Begin(ad,run,402,true),"next eligible break");stale();
        Verify(!pace.Completed(.1f,403),"ignore previous callbacks");
        for(int i=0;i<360;i++)pace.Completed(.25f,404+i*.25f);
        Verify(!pace.Busy,"missing break callback resumes");
        Debug.Log("IAA PASS first levels, interval, no fill, decline, stale, timeout, rewarded cooldown");
    }
    sealed class InspectVideo : IRewardedVideo {
        public Action<VideoResult> result;
        public VideoPlacement last;
        public bool Ready(VideoPlacement spot)=>true;
        public void Show(VideoPlacement spot,Action<VideoResult> finished){last=spot;result=finished;}
    }
#endif
    IEnumerator InspectSlots(){
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        InspectPacing();
#endif
        var frame=new WaitForEndOfFrame();
        IEnumerator Wait(float secs){yield return new WaitForSecondsRealtime(secs);yield return frame;}
        void Fixture(int index,int fx=0,int capacity=4){
            var g=new SlotGame{mode=2,index=index,mechanic=fx,capacity=capacity,level=index<120?index/12:0};
            g.Reset(book);journey.practice=g;SetTable(g);
        }
        Vector2 Pointer(Vector2 pt){
            var px=layout.Pixel(pt);
            Verify(layout.safe.Contains(pt)&&(Point(px)-pt).sqrMagnitude<.001f,"input mapping "+pt);
            return Point(px);
        }
        void Tap(float x,float y){var p=Pointer(new Vector2(x,y));Press(p);Release(p);}
        int Hands()=>images.Take(usedImages).Count(im=>im.texture.name=="guideIcons"&&im.uvRect==Cell(0,2,2));
        void CheckAvatar(int who,Vector2 center){
            var portrait=images.Take(usedImages).Single(img=>img.texture.name=="mini"+who&&
                (img.rectTransform.anchoredPosition-new Vector2(center.x,-center.y)).sqrMagnitude<.01f);
            var crop=portrait.material.GetVector("_Crop");
            var size=portrait.rectTransform.sizeDelta;
            Verify(size.x==size.y&&portrait.uvRect==fullUV&&portrait.material.shader.isSupported&&
                Mathf.Abs(crop.z*portrait.texture.width-crop.w*portrait.texture.height)<.01f,"round portrait");
        }
        void CheckTable(){
            foreach(var i in play.all){
                var r=cells[i];
                Verify(r.yMin>layout.NameZone.yMax&&r.yMax<layout.TrayZone.yMin,"board spacing");
                Verify(layout.safe.Contains(r.min)&&layout.safe.Contains(r.max),"tile safe");
            }
            if(play.CanExpand){
                var add=ExtendButton;var last=Slot(play.capacity-1);
                var hit=layout.ExpansionHit(play.capacity);
                Verify(add.size==last.size&&hit.width>=44*layout.Unit&&hit.height>=48*layout.Unit&&add.center.y==last.center.y&&hit.Contains(layout.ExpansionBadge(play.capacity).center)&&hit.xMin>last.xMax+1&&
                       layout.safe.Contains(hit.max)&&hit.yMax<layout.ToolY-30*layout.Unit,"ad card follows tray");
            }
            for(int j=0;j<play.capacity;j++)
                Verify(layout.TrayZone.Contains(Slot(j).center)&&layout.safe.Contains(Slot(j).max),"tray safe");
        }
        void CheckAllTiles(){
            var original=play;
            int checkedTiles=0;
            for(int b=0;b<120;b++){
                for(int turn=0;turn<2;turn++){
                    play=new SlotGame{index=b,capacity=4};
                    play.Reset(book);play.board.turned=turn==1;Positions();CheckTable();
                    foreach(int id in play.puzzle.path){
                        int hit=Hit(cells[id].center);
                        Verify(hit==id,"tile center "+b+" "+id+" got "+hit);
                        play.board.present[id]=false;
                        checkedTiles++;
                    }
                }
            }
            play=original;Positions();
            Debug.Log("HIT PASS "+checkedTiles+" tiles, 120 layouts, normal and rotated");
        }
        void SwipeMap(float distance){
            var p=Pointer(new Vector2(195,422));var end=Pointer(p+Vector2.up*distance);
            Press(p);Drag(end);Release(end);
        }
        IEnumerator Take(int id){
            var pt=cells[id].center;Tap(pt.x,pt.y);yield return null;
            while(moving||dirty)yield return null;yield return frame;
            Verify(marks.Count==0&&Hands()==0,"no automatic hints after move");
        }
        IEnumerator LessonTile(int id){
            var p=Pointer(samples[id].center);Press(p);Release(p);
            while(moving||dirty)yield return null;
            yield return frame;
        }
        yield return Wait(.6f);Shot("intro");
        Verify(taps.Count==1&&taps[0].key=="enter","single title action");
        Tap(195,EnterY);
        Verify(warming,"loading starts");
        float prior=0;bool captured=false;
        while(warming){
            yield return frame;
            Verify(loaded>=prior&&loaded<=1,"real progress");
            if(!captured&&loaded>.48f&&loaded<1){
                Shot("loading");Tap(195,EnterY);Verify(warming&&route=="Title","loading guard");
                captured=true;
            }
            prior=loaded;
        }
        yield return frame;
        Verify(route=="Guide"&&FirstVisit&&loaded==1&&captured&&cache.ContainsKey("Board/tile"),"first guide");Shot("guide-open");
        Debug.Log("BOOT PASS single entry, warm assets, monotonic progress, repeated input");
        Verify(Hands()==1&&guidePieces.All(p=>p.stone.material==p.stone.defaultMaterial),"hand only, normal tile material");
        Verify(!images.Take(usedImages).Any(im=>im.texture.name=="Board/next"),"no gold tutorial slot");
        var character=rig.GetComponent<RectTransform>();
        float firstHeight=character.localScale.y*600;
        while(luin.time<1.2f)yield return frame;
        Verify(luin.Pan==1&&firstHeight<=layout.LessonHeight*1.041f,"gentle pan");Shot("guide-pan");
        while(luin.time<LuinMotion.Duration+.15f)yield return frame;
        Verify(luin.Pull==1&&character.localScale.y*600<DeskTop-layout.Top,"pull back");Shot("guide");
        var rest=character.anchoredPosition;var fixedScale=character.localScale;
        var wing=luin.wing;var initialLift=luin.lift;
        yield return Wait(.62f);Shot("guide-still");
        Verify(character.anchoredPosition.x==rest.x&&character.localScale==fixedScale&&wing!=luin.wing&&
            Mathf.Abs(character.anchoredPosition.y-rest.y-(luin.lift-initialLift)*layout.LessonHeight)<.01f,"coherent hover");
        var lag=luin.left;
        var offset=luinMaterial.GetVector("_Lag");
        save.chinese=false;dirty=true;yield return Wait(.35f);Shot("guide-en");
        var currentOffsets=luinMaterial.GetVector("_Lag");
        Verify(lag!=luin.left&&offset.x!=currentOffsets.x&&currentOffsets.z==0&&currentOffsets.w==0&&
            luinMaterial.shader.isSupported&&gardenMaterial.GetFloat("_Blur")>1,"guide rig");
        yield return LessonTile(3);
        Verify(save.lesson.tray.Count==0,"wrong tutorial tile");
        Tap(120,layout.Top+154);yield return Wait(1.1f);Verify(galleryPose==0,"view Luin");Shot("wave");
        Tap(195,layout.buttons);yield return Wait(1);Verify(galleryPose==1,"wink");Shot("wink");
        Tap(313,layout.buttons);yield return Wait(1);Verify(galleryPose==2,"kiss");Shot("kiss");
        Tap(layout.Right-35,layout.Top+36);yield return Wait(.07f);
        Verify(galleryPose<0&&GuideStep==0,"return to guide");
        yield return LessonTile(7);Shot("guide-tray");
        Verify(Hands()==1,"one matching hand after reverse pick");
        var interim=new ProgressStore(store.directory).Read();
        Verify(interim.route=="Guide"&&interim.lesson.tray.SequenceEqual(new[]{7}),"lesson saved");
        save.lesson=interim.lesson;BeginGuide(true);yield return Wait(.13f);
        yield return LessonTile(0);Verify(GuideStep==1,"reverse pair after restore");
        Tap(39,GuideTray);yield return Wait(.12f);
        Verify(GuideStep==0&&save.lesson.tray.Count==0,"reset guide");
        save.chinese=true;journey.seed=333333;
        foreach(int id in save.lesson.path){
            Verify(GuideReady(id),"tutorial free "+id);
            var cell=samples[id];
            Verify(layout.safe.Contains(cell.min)&&layout.safe.Contains(cell.max)&&cell.yMax<GuideRack.yMin,"guide spacing");
            yield return LessonTile(id);
            Verify(Hands()==(GuideStep==5?0:1),"one hand per lesson step");
            if(save.lesson.tray.Count==0){
                yield return Wait(GuideStep==5?1.2f:.45f);Shot("guide-"+GuideStep);
            }
        }
        Verify(GuideStep==5&&route=="Guide"&&FirstVisit,"wait for player");
        Tap(195,layout.Bottom-42);yield return Wait(.24f);
        Verify(route=="Table"&&play.level==0&&save.intro&&save.lesson==null&&marks.Count==0,"guide finish");
        CheckAllTiles();
        var firstDeal=journey.main;
        OpenMap();yield return Wait(.15f);
        Tap(layout.Right-40,layout.MapRow(1));yield return Wait(.14f);
        Tap(MenuX(116),MenuY(520.5f));yield return Wait(.15f);
        Verify(route=="Guide"&&!FirstVisit&&save.luinVisits==1,"replay guide");
        string greeting=WelcomeLine();yield return Wait(.92f);
        Verify(labels.Take(usedText).Any(l=>l.text==greeting),"greeting shown");Shot("welcome");
        var startTile=Pointer(samples[0].center);var matchTile=Pointer(samples[7].center);
        Press(startTile);Drag(matchTile);Release(matchTile);yield return Wait(.86f);
        Verify(GuideStep==1&&!moving&&save.lesson.tray.Count==0,"guide swipe");
        save.motion=false;dirty=true;yield return Wait(.1f);
        var still=luin.time;
        var ribbon=Pointer(samples[8].center);var trayTarget=Pointer(GuideRack.center);
        Press(ribbon);Drag(trayTarget);Release(trayTarget);yield return Wait(.12f);
        Verify(still==luin.time&&save.lesson.tray.Count==1,"guide reduced motion and drag");
        save.motion=true;
        Tap(layout.Right-48,layout.Top+31);yield return Wait(.13f);
        Verify(route=="Map"&&journey.main==firstDeal&&save.lesson==null,"skip replay");
        RevisitLuin();yield return Wait(.25f);
        Verify(WelcomeLine()!=greeting&&save.luinVisits==2,"varied replay");
        Tap(layout.Right-48,layout.Top+31);yield return Wait(.14f);
        Debug.Log("LUIN PLAYER PASS camera, pose, save, tutorial, finish, replay, drag, swipe and reduced motion");
        yield return Wait(.6f);Verify(route=="Map","map");Shot("map");
        Tap(layout.Right-40,layout.MapRow(1));yield return Wait(.14f);Verify(sheet=="help"&&veil.shader.isSupported,"help");Shot("help");
        save.chinese=false;dirty=true;yield return Wait(.14f);Shot("help-en");
        save.chinese=true;dirty=true;yield return Wait(.10f);
        Tap(MenuX(244),MenuY(520.5f));yield return Wait(.06f);Verify(sheet=="","help close");
        Tap(layout.Left+40,layout.MapRow(1));yield return Wait(.14f);Verify(sheet=="chapters","chapters");Shot("chapters");
        Tap(MenuX(180),MenuY(326));yield return Wait(.09f);
        Verify(sheet=="chapters"&&chapter==0,"chapter lock");
        Tap(MenuX(86),MenuY(326));yield return Wait(.09f);
        Verify(sheet==""&&SelectedLevel==0,"chapter selection");yield return Wait(.08f);
        Verify(homeWindow.shader.isSupported&&rig.enabled&&cloth.GetFloat("_Reveal")==0,"unearned animated home silhouette");
        var initialHome=cloth.GetVector("_Motion");yield return Wait(.25f);
        Verify(cloth.GetVector("_Motion")!=initialHome,"moving silhouette");
        float homeScroll=scroll;
        scroll=layout.maxScroll;dirty=true;yield return Wait(.22f);Shot("map-pond");
        scroll=730*layout.roadScale-layout.content.height*.54f;dirty=true;
        yield return Wait(.22f);Shot("map-river");
        float riverScroll=scroll;
        Tap(layout.Right-40,layout.MapRow(0));yield return Wait(.11f);
        Verify(route=="Settings","map settings");Shot("map-settings");
        Verify(music&&music.loop&&music.clip&&music.clip.length>50,"original soundtrack");
        Tap(MenuX(276),MenuY(276));yield return Wait(.21f);
        Verify(save.musicOff&&!music.isPlaying,"mute music");
        Tap(MenuX(276),MenuY(276));yield return Wait(.19f);
        Verify(!save.musicOff&&music.isPlaying&&!save.sound,"independent music");
        var originalMotion=save.motion;
        Tap(MenuX(276),MenuY(326));yield return Wait(.15f);
        Verify(save.motion!=originalMotion,"settings animation switch");
        Tap(MenuX(276),MenuY(326));yield return Wait(.15f);
        Verify(save.motion==originalMotion,"restore animation switch");
        int signals=hapticEvents;
        Tap(MenuX(276),MenuY(376));yield return Wait(.12f);
        Verify(save.hapticsOff&&hapticEvents==signals,"disable haptics");
        Tap(MenuX(276),MenuY(376));yield return Wait(.12f);
        Verify(!save.hapticsOff&&hapticEvents==signals+1,"enable haptics");
        Tap(195,MenuY(557));yield return Wait(.14f);
        Verify(route=="Map"&&Mathf.Abs(scroll-riverScroll)<.1f,"return from settings");
        Tap(layout.Right-40,layout.MapRow(2));yield return Wait(.15f);
        Verify(Mathf.Abs(scroll-homeScroll)<.1f&&sheet=="","compass recenter");
        Tap(layout.Left+40,layout.MapRow(0));yield return Wait(.1f);
        Verify(save.lastClaim==Profile.Day,"check-in");
        Verify(homeWindow.GetVector("_Scene").z==0&&homeWindow.GetVector("_Scene").w==0,"unframed garden");
        Verify(images.Take(usedImages).Count(im=>im.material&&im.material.shader==shader&&im.material.GetVector("_Finish").x==(int)Finish.Bubble)>=19,
            "home bubbles including the dock, stars, title, six controls and level chips");
        Debug.Log("HOME PASS mother of pearl, aligned settings, help, chapters, check-in and compass");
        SwipeMap(-166);yield return Wait(.06f);float previousScroll=scroll;
        Tap(190,layout.Bottom-43);yield return Wait(.1f);Verify(route=="Map"&&sheet=="","locked selection");
        Verify(scroll>100&&Mathf.Abs(previousScroll-scroll)<.01f,"map restore");
        SwipeMap(215);yield return Wait(.08f);
        journey.seed=333333;Tap(190,layout.Bottom-43);yield return Wait(.3f);Verify(sheet=="gate"&&cloth.GetFloat("_Reveal")==0,"gate");Shot("gate");Tap(195,PrintButtonY);
        yield return Wait(.7f);Verify(play.index==0&&play.capacity==4,"first");CheckTable();Shot("deal");
        var edge=cells[play.Advice()];var miss=new Vector2(edge.xMin-1,edge.center.y);
        if(!cells.Any(r=>r.Contains(miss)))Verify(Hit(miss)>=0,"gutter tolerance");
        var safe=simulatedSafe;
        var old=ReadSafeArea();var reduced=new Rect(old.x+3,old.y+12,old.width-8,old.height-32);
        var contact=Pointer(cells[play.Advice()].center);
        Press(contact);yield return Wait(.09f);
        Verify(stones[pressedTile].rectTransform.localScale.x<.95f,"tile press");
        Shot("press");simulatedSafe=reduced;yield return Wait(.1f);Release(contact);
        Verify(!held&&!moving&&play.board.tray.Count==0,"resize during press");
        Press(Point(new Vector2(1,1)));Verify(!held,"system inset");
        CheckTable();Shot("resized");
        var drag=Pointer(cells[play.Advice()].center);
        var dest=Pointer(layout.TrayZone.center);
        Press(drag);Drag(dest);Release(dest);
        simulatedSafe=safe;yield return Wait(.35f);
        Verify(!moving&&play.board.tray.Count==1,"resize during drag into slot");
        CheckTable();
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        var video=new InspectVideo();
        IEnumerator Claim(float x,float y,VideoPlacement spot){
            Tap(x,y);yield return Wait(.12f);
            Verify(videoFlow.Busy&&video.last==spot,"direct video "+spot);
            video.result(VideoResult.Earned);video.result(VideoResult.Earned);yield return Wait(.16f);
            Verify(!videoFlow.Busy,"reward "+spot);
        }
        Tap(layout.ToolX(2),layout.ToolY);yield return Wait(.14f);
        Verify(sheet==""&&!videoFlow.Busy&&play.freeUndos==0,"no platform no grant");yield return Wait(.15f);
        RewardedVideo=video;dirty=true;yield return Wait(.1f);
        yield return Claim(layout.ToolX(2),layout.ToolY,VideoPlacement.Undo);
        Verify(play.freeUndos==1&&play.board.tray.Count==1,"earn undo once");
#endif
        Tap(layout.ToolX(2),layout.ToolY);yield return Wait(.14f);
        Verify(play.board.tray.Count==0,"undo after resize");
        yield return Take(play.Advice());Verify(play.board.tray.Count==1,"taken");
        var first=play.board.tray[0];int before=play.Left;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        yield return Claim(layout.ToolX(0),layout.ToolY,VideoPlacement.Shuffle);
        yield return Claim(layout.ToolX(1),layout.ToolY,VideoPlacement.Hint);
        yield return Claim(layout.ToolX(2),layout.ToolY,VideoPlacement.Undo);
        Verify(play.freeHints==1&&play.freeShuffles==1&&play.freeUndos==1,"tool stock");
        RewardedVideo=null;
#endif
        Tap(layout.ToolX(0),layout.ToolY);yield return Wait(.22f);Verify(play.Left==before&&play.board.tray[0]==first,"shuffle");
        Tap(layout.ToolX(2),layout.ToolY);yield return Wait(.19f);Tap(layout.ToolX(1),layout.ToolY);yield return Wait(.2f);
        Verify(marks.Count==1&&Hands()==1&&stones[marks.First()].material==clearTile&&clearTile.shader.isSupported,"manual hand");Shot("slot");
        var slotCenter=Slot(0).center;
        Tap(slotCenter.x,slotCenter.y);yield return Wait(.12f);
        Verify(marks.Count>0&&Hands()==marks.Count,"tap slot to point at matches");
        yield return Take(play.Advice());yield return Wait(.29f);
        Verify(play.Left==before-2&&develop>0&&develop<1&&cloth.GetFloat("_Reveal")>0,"develop");
        Shot("pair");var a=cloth.GetVector("_Springs");yield return Wait(.48f);Shot("breath");
        var b=cloth.GetVector("_Springs");
        Verify(Mathf.Abs(a.x-b.x)+Mathf.Abs(a.y-b.y)>1e-6f&&Mathf.Abs(a.z-b.z)+Mathf.Abs(a.w-b.w)>1e-6f,"spring response");
        float original=2f/book.referenceCount[0];
        Verify(Mathf.Abs(targetDevelop-(.22f*(1-Mathf.Exp(-32*original))+.77f*original))<.0001f,"first match timing");
        Debug.Log("SLOTS REVEAL "+targetDevelop+" springs "+(b-a).magnitude);
        var name=Pointer(layout.NameZone.center);Press(name);yield return Wait(.53f);Verify(peeking,"focus");Shot("hold");
        Release(name);yield return Wait(.1f);
        var mem=new ProgressStore(store.directory).Read();
        Verify(mem.slots.main.Left==play.Left,"save");
        signals=hapticEvents;voice.volume=0;fx.volume=0;save.sound=true;
        int n=0;
        while(!play.done&&n++<15){
            int id=play.Advice();Verify(id>=0,"solve");yield return Take(id);
            if(play.Left==6&&play.board.tray.Count==0){yield return Wait(.45f);Shot("middle");}
            if(play.board.reasoning==3&&responseUntil>Time.unscaledTime){yield return Wait(.07f);Shot("chain");
                Verify(hapticEvents>signals&&response==data.people[Hero].lines[2*Cheers[Hero]]&&voice.clip&&voice.clip.name=="v"+Hero+"_"+Cheers[Hero],"voiced combo and haptic");}
        }
        yield return Wait(.42f);Verify(play.done&&save.cleared==1,"clear");Shot("win-turn");
        yield return Wait(.78f);Shot("win");save.sound=false;
        IEnumerator FrameSamples(string prefix){
            for(int k=0;k<4;k++){
                rewardFrame=k;dirty=true;yield return null;yield return frame;
                Verify(sealArt.shader.isSupported,"reward shader");
                Shot(prefix+"-"+k);
            }
            rewardFrame=0;dirty=true;yield return frame;
        }
        yield return FrameSamples("win");
        Tap(195,400);yield return Wait(.3f);
        Verify(bare&&sheet=="win"&&detailId=="hero0","win portrait");Shot("portrait-full");
        Tap(195,422);yield return Wait(.18f);Back();
        Verify(bare&&sheet=="win"&&replyEnd>Time.unscaledTime,"only X dismisses");
        var portraitClose=ClosePortraitButton.center;
        Tap(portraitClose.x,portraitClose.y);yield return Wait(.2f);
        Verify(!bare&&sheet=="win"&&play.done,"win preserved");
        save.chinese=false;dirty=true;yield return Wait(.18f);Shot("win-en");save.chinese=true;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        RewardedVideo=video;dirty=true;
        yield return Wait(.1f);Shot("bonus-offer");
        int shardsBefore=save.shards[Hero];
        var offerBody=taps.Single(t=>t.key=="extra-shards").rect;
        var offerFlag=taps.Single(t=>t.key=="extra-shards-badge").rect.center;
        Verify(offerFlag.x>offerBody.center.x&&offerFlag.y<offerBody.center.y&&suggested==VideoPlacement.ExtraShards&&cueParts.Count>=3,"bonus button and top-right badge");
        Verify(images.Take(usedImages).Any(im=>im.texture.name=="diamond"&&im.texture.mipmapCount>1),"filtered jewel");
        Tap(offerFlag.x,offerFlag.y);yield return Wait(.1f);
        Verify(videoFlow.Busy,"bonus request");
        video.result(VideoResult.Earned);video.result(VideoResult.Earned);
        yield return Wait(.1f);Verify(play.doubled&&save.shards[Hero]==shardsBefore+3,"single bonus");
        Verify(new ProgressStore(store.directory).Read().slots.main.doubled,"bonus persisted");
        RewardedVideo=null;
#endif
        Tap(240,PrintButtonY);yield return Wait(.25f);Verify(sheet=="gate","next gate");Tap(195,PrintButtonY);yield return Wait(.3f);Verify(play.level==1&&play.mode==0,"advance");
        Verify(Partner==0&&SkillAvailable&&!play.cast,"first companion unlocked");
        CheckAvatar(Partner,layout.SpellButton.center);
        Verify(!labels.Take(usedText).Any(t=>t.text=="大招"||t.text=="Skill"),"no skill caption");
        Shot("skill-ready");
        yield return Take(play.Advice());int leftAtCast=play.Left;
        var skill=layout.SpellButton.center;
        Tap(skill.x,skill.y);yield return Wait(.52f);
        Verify(sheet=="casting"&&moving,"start skill");Shot("cast");
        Tap(layout.Right-49,layout.Top+32);yield return Wait(.2f);
        Verify(play.cast&&!moving&&play.Left==leftAtCast-2&&play.board.tray.Count==0&&play.undo.Count==0&&play.freeHints==0&&play.bonusHints==1,"cast once");
        Verify(new ProgressStore(store.directory).Read().slots.main.cast,"save cast");
        CheckAvatar(Partner,skill);
        Verify(!labels.Take(usedText).Any(t=>t.text=="已用"||t.text=="Used"),"spent avatar only");
        Tap(skill.x,skill.y);yield return Wait(.08f);Verify(!moving&&play.Left==leftAtCast-2,"spent skill");Back();yield return Wait(.1f);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        RewardedVideo=video;dirty=true;yield return Wait(.16f);
        Tap(skill.x,skill.y);yield return Wait(.12f);Verify(sheet=="refill","refill offer");Shot("refill");
        Tap(195,MenuY(479));yield return Wait(.11f);Verify(videoFlow.Busy,"request refill");
        video.result(VideoResult.Closed);yield return Wait(.12f);Verify(play.cast&&save.refills==0,"no cancelled refill");
        Tap(195,MenuY(479));yield return Wait(.11f);video.result(VideoResult.Earned);video.result(VideoResult.Earned);
        yield return Wait(.15f);Verify(!play.cast&&save.refills==1&&sheet==""&&play.Left==leftAtCast-2,"one manual refill");
        RewardedVideo=null;
        Tap(skill.x,skill.y);yield return Wait(2.25f);
        Verify(play.cast&&play.Left==leftAtCast-4&&!moving&&sheet=="","natural cast finish");Shot("cast-done");
        save.refills=3;RewardedVideo=video;
        Tap(skill.x,skill.y);yield return Wait(.15f);Shot("refill-cap");
        Tap(195,MenuY(503));yield return Wait(.13f);
        Verify(!videoFlow.Busy&&play.cast&&save.refills==3,"no fourth refill");
        Back();save.refills=1;yield return Wait(.12f);
        yield return Claim(layout.ToolX(1),layout.ToolY,VideoPlacement.Hint);
        Verify(play.freeHints==3&&play.bonusHints==0,"hint video with two skill bonuses");RewardedVideo=null;
        int toolsBefore=play.tools;
        Tap(layout.ToolX(1),layout.ToolY);yield return Wait(.1f);
        Verify(play.freeHints==2&&play.tools==toolsBefore+1,"use bonus hint");
#endif
        Tap(layout.Right-32,layout.Top+35);yield return Wait(.15f);Verify(sheet=="options","options");Shot("options");
        Tap(195,MenuY(352));yield return Wait(.08f);Tap(layout.Left+33,layout.Top+35);yield return Wait(.1f);
        Tap(layout.Left+53.5f*layout.Unit,layout.BarY);yield return Wait(.18f);Verify(sheet=="companions","partner list");Shot("companions");
        Tap(MenuX(191),MenuY(297));yield return Wait(.1f);Verify(partnerPage==1&&!save.Has(1),"locked partner");
        Tap(195,MenuY(462));yield return Wait(.6f);Verify(previewSpell&&sheet=="casting","preview skill");Shot("preview");
        Back();yield return Wait(.12f);Verify(sheet=="companions"&&Partner==0,"preview isolated");
        Back();yield return Wait(.15f);
        Tap(195,layout.MapRow(0));yield return Wait(.2f);Verify(sheet=="progress","progress");Shot("progress");
        var unfinished=journey.main;
        Tap(195,MenuY(500));yield return Wait(.14f);Tap(195,PrintButtonY);yield return Wait(.2f);Verify(play==unfinished,"resume");
        OpenMap();yield return Wait(.1f);StartCampaign(0);yield return Wait(.1f);
        Verify(play==journey.revisit&&journey.main==unfinished&&journey.campaign.recent.Count==1,"isolated replay");
        OpenMap();yield return Wait(.1f);Tap(layout.Left+40,layout.MapRow(2));yield return Wait(.2f);
        Verify(sheet=="daily"&&save.dailyWon==Profile.Day,"daily first win");Shot("daily");
        Verify(!labels.Take(usedText).Any(t=>t.text=="今天首次通关"||t.text=="钻石已到账"),"compact reward");
        Tap(195,MenuY(459));yield return Wait(.14f);Verify(sheet=="gate","compact daily action");
        Fixture(119,1);yield return Wait(.35f);Verify(notice==""&&marks.Count==0,"no opening hint");Shot("key");
        for(int i=0;i<4;i++)yield return Take(play.all.First(j=>play.Free(j)&&!play.board.tray.Any(k=>play.Face(j)==play.Face(k))));
        yield return Wait(.16f);Verify(play.Lost&&sheet=="lost"&&images.Take(usedImages).Any(im=>im.texture.name=="storm"),"loss storm");Shot("full");
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        RewardedVideo=video;yield return Claim(MenuX(226),MenuY(404),VideoPlacement.Undo);
        Verify(play.Lost&&play.freeUndos==1,"undo after ad on loss");RewardedVideo=null;
#endif
        Tap(MenuX(226),MenuY(404));
        yield return Wait(.15f);Verify(play.board.tray.Count==3&&sheet=="","undo");
        Replay();yield return Wait(.2f);Verify(play.Left==48,"retry");
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        save.rewards=0; // New set of test placements, independent of the eight-per-day cap.
        var rescue=new SlotGame{mode=0,index=119,level=save.cleared,capacity=4,mechanic=1};
        rescue.Reset(book);journey.main=rescue;RewardedVideo=video;SetTable(rescue);yield return Wait(.5f);
        for(int i=0;i<4;i++)yield return Take(play.all.First(j=>play.Free(j)&&!play.board.tray.Any(k=>play.Face(j)==play.Face(k))));
        Verify(sheet=="lost"&&CurrentRun,"rescue offer");Shot("rescue-offer");
        Verify(suggested==VideoPlacement.Rescue&&cueParts.Count>=4,"single actionable rescue and badge");
        save.motion=false;Verify(UsefulOffer()==null,"no nudge with motion disabled");save.motion=true;
        RewardedVideo=null;Verify(UsefulOffer()==null,"no nudge without provider");RewardedVideo=video;
        play.freeUndos++;Verify(UsefulOffer()==null,"free undo takes priority");play.freeUndos--;
        float until=Time.unscaledTime+2;
        while(Mathf.Abs(cueShift)<1&&Time.unscaledTime<until)yield return frame;
        Verify(Mathf.Abs(cueShift)>=1,"rescue movement");
        Shot("rescue-nudge");
        UndoSprings();CueFrame(Mathf.Max(Mathf.Max(cueStart,pageStart),lastContact)+.65f+3.8f+.21f);
        Verify(Mathf.Abs(cueShift)>1,"second idle nudge");UndoSprings();
        if(Screen.width==390&&Screen.height==844){
            // Sample the actual player animation for the local review, keeping all layers synchronized.
            float begin=Mathf.Max(Mathf.Max(cueStart,pageStart),lastContact)+.65f;
            for(int frameId=0;frameId<=18;frameId++){
                UndoSprings();
                CueFrame(begin+frameId/30f);
                Shot("cue-"+frameId);
            }
            UndoSprings();
        }
        yield return Wait(.72f);Verify(cueShift==0&&!videoFlow.Busy,"cue settles without auto activation");
        Tap(MenuX(88),MenuY(404));yield return Wait(.1f);Verify(videoFlow.Busy,"rescue request");
        video.result(VideoResult.Closed);yield return Wait(.1f);
        Verify(!videoFlow.Busy&&play.board.tray.Count==4,"cancelled rescue");
        Tap(MenuX(88),MenuY(404));yield return Wait(.1f);video.result(VideoResult.Earned);yield return Wait(.1f);
        Verify(sheet==""&&play.rescued&&play.Left==40&&marks.Count==0,"rescue without hints");
        Shot("resumed");RewardedVideo=null;
        Replay();yield return Wait(.25f);
        Verify(CurrentRun&&play.losses==1&&marks.Count==0&&notice=="","no first retry hint");
        Shot("retry-unmarked");
        RewardedVideo=video;
        for(int j=0;j<4;j++)yield return Take(play.all.First(x=>play.Free(x)&&!play.board.tray.Any(z=>play.Face(x)==play.Face(z))));
        Verify(play.Lost&&sheet=="lost","second loss");
        yield return Wait(.18f);
        var addSlot=taps.First(t=>t.key=="loss-35").rect.center;
        Tap(addSlot.x,addSlot.y);yield return Wait(.15f);Verify(videoFlow.Busy&&video.last==VideoPlacement.ExtraSlot,"one tap expansion");
        video.result(VideoResult.Closed);yield return Wait(.15f);
        Verify(play.capacity==4&&play.Lost,"cancel expansion");
        yield return Claim(addSlot.x,addSlot.y,VideoPlacement.ExtraSlot);
        Verify(sheet==""&&!play.Lost&&play.capacity==5&&play.board.tray.Count==4&&SkillAvailable,"expand while full");CheckTable();
        Verify(images.Take(usedImages).Any(v=>v.texture.name=="Board/rack6"),"five wells plus one ad well");Shot("expanded");
        Tap(layout.Right-40*layout.Unit,layout.Top+46*layout.Unit);yield return Wait(.12f);Shot("expand-pause");
        Back();yield return Wait(.4f);
        Verify(sheet==""&&taps.Any(t=>t.key=="expand-rack"),"expand from board");Shot("expand-rack");
        var badgeCenter=layout.ExpansionBadge(play.capacity).center;
        yield return Claim(badgeCenter.x,badgeCenter.y,VideoPlacement.ExtraSlot);
        Verify(taps.All(t=>t.key!="expand-rack"),"button removed at cap");
        Verify(play.capacity==6&&play.extraSlots==2&&!play.CanExpand&&play.board.tray.Count==4,"six slots");CheckTable();Shot("six");
        Replay();yield return Wait(.2f);Verify(play.capacity==4&&play.extraSlots==0,"extra slots reset");
        RewardedVideo=null;journey.main=unfinished;
#endif
        Fixture(0,7);yield return Wait(.2f);
        foreach(int id in play.puzzle.path){
            yield return Take(id);
            if(play.board.triggered)break;
        }
        Verify(play.board.triggered&&!play.Won&&marks.Count==0,"no mystery box hint");Shot("mystery");
        Fixture(100,2);yield return Wait(.21f);
        yield return Take(play.Advice());Verify(play.board.turned,"wind");
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        RewardedVideo=video;yield return Claim(layout.ToolX(2),layout.ToolY,VideoPlacement.Undo);RewardedVideo=null;
#endif
        Tap(layout.ToolX(2),layout.ToolY);yield return Wait(.18f);Verify(!play.board.turned,"wind undo");
        Fixture(428,0,6);yield return Wait(.55f);CheckTable();Shot("mah");
        Fixture(127,0,0);yield return Wait(.52f);CheckTable();Shot("classic");
        Fixture(0);yield return Wait(.55f);
        int[] direct=play.FreePair();var from=cells[direct[0]].center;var to=cells[direct[1]].center;
        Press(from);Drag(to);Release(to);yield return Wait(.45f);
        Verify(play.Left==10&&play.board.tray.Count==0,"swipe pair");
        Press(cells[play.Advice()].center);CancelTouch();yield return Wait(.12f);Verify(play.Left==10,"touch cancel");
        SetTable(unfinished);Replay();yield return Wait(.18f);
        Verify(!play.cast&&CurrentRun&&play.freeHints==0,"fresh skill after retry");
        while(play.Left>2){
            int take=play.Advice();
            Verify(take>=0&&play.Place(take)>=0,"prepare last pair");
        }
        SetTable(play);yield return Wait(.36f);
        Tap(skill.x,skill.y);yield return Wait(.18f);Verify(sheet=="casting","cast on final pair");
        Back();yield return Wait(.2f);
        Verify(play.done&&play.Won&&sheet=="win"&&save.cleared==2&&save.Has(1),"skill victory");Shot("cast-win");
        OpenMap();yield return Wait(.14f);
        Tap(layout.Left+53.5f*layout.Unit,layout.BarY);yield return Wait(.16f);Tap(MenuX(191),MenuY(297));yield return Wait(.18f);
        Tap(195,MenuY(535.5f));yield return Wait(.18f);
        Verify(sheet==""&&Partner==1&&new ProgressStore(store.directory).Read().partner==1,"equip saved");
        CheckAvatar(Partner,new Vector2(layout.Left+53.5f*layout.Unit,layout.BarY));Shot("map-earned");
        var earned=ArcPoint(0);
        Tap(earned.x,earned.y);yield return Wait(.16f);
        Verify(SelectedLevel==0&&cloth.GetFloat("_Reveal")==2,"unlocked home portrait");
        var earnedMotion=cloth.GetVector("_Motion");yield return Wait(.25f);
        Verify(earnedMotion!=cloth.GetVector("_Motion"),"moving unlocked home portrait");Shot("map-color");
        Tap(earned.x,earned.y);yield return Wait(.13f);
        Verify(sheet=="gate"&&focusLevel==0,"replay via portrait");
        Back();yield return Wait(.1f);
        int clearedBefore=save.cleared;
        save.cleared=19;CenterMap(data.people[18].unlock);dirty=true;yield return Wait(.35f);Shot("map-marina");
        Verify(data.levels[SelectedLevel].fairy==18&&cloth.GetFloat("_Reveal")==2&&homeWindow.GetVector("_Scene").y>0,"pearl ellipse and animation");
        StartCampaign(data.people[18].unlock);yield return Wait(.6f);CheckTable();
        Shot("stage-start");int atStart=play.Left;
        for(int touch=0;touch<16&&play.Left>atStart-10&&!play.Lost;touch++){
            int move=play.Advice();if(move<0)break;
            yield return Take(move);
        }
        yield return Wait(Mathf.Max(.95f,responseUntil-Time.unscaledTime+.2f));Verify(Hero==18&&play.Left<atStart,"Marina campaign");Shot("stage-marina");

#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        // The supplied Pearl HTML depicts 19 live tiles and one held tile at
        // 60% completion. Use an isolated snapshot to compare at equal state.
        // No reference art or mock controls are rendered over the game.
        var campaignGame=play;var originalPalette=palette;int originalPartner=save.partner;
        var faces=new[]{1,6,2,0,4,3,0,1,5,7,7,6,2,4,3,0,3,0,3,5}.Concat(Enumerable.Range(0,30).Select(i=>i/2%8)).ToArray();
        var xyz=new System.Collections.Generic.List<int>();
        for(int i=0;i<16;i++)xyz.AddRange(new[]{2*(i%4),2*(i/4),0});
        xyz.AddRange(new[]{1,3,1,4,5,1,6,5,1,0,0,1});
        for(int j=0;j<30;j++)xyz.AddRange(new[]{2*(j%4),2*(j%16/4),2+j/16});
        var refPuzzle=new SlotPuzzle{id="Pearl QA",xyz=xyz.ToArray(),faces=faces,path=Enumerable.Range(0,50).Reverse().ToArray()};
        var example=new SlotGame{level=campaignGame.level,capacity=4,mode=2};
        example.Reset(new PuzzleBook{boards=new[]{refPuzzle}});
        for(int j=20;j<50;j++)example.board.present[j]=false;
        example.Place(19);
        example.freeShuffles=2;example.freeHints=3;example.freeUndos=1;
        play=example;palette=Enumerable.Range(0,8).ToArray();save.partner=17;
        Positions();BeginReveal(RevealFor(play));dirty=true;yield return Wait(.6f);CheckTable();
        Verify(play.Left==20&&play.board.tray.Count==1,"reference snapshot");
        if(Screen.width==360&&Screen.height==754)
            Verify(Mathf.Abs(cells[0].width*scale-73.4f)<.01f&&Mathf.Abs(ExtendButton.width*scale-46.8f)<.01f&&
                Mathf.Abs(layout.Pixel(ExtendButton.center).y-150.5f)<.01f,"Pearl reference dimensions");
        Verify(images.Take(usedImages).Any(v=>v.texture.name=="Board/plate"+Hero)&&
               images.Take(usedImages).Any(v=>v.texture.name=="Board/counters")&&
               images.Take(usedImages).Any(v=>v.texture.name=="Board/rack5"),"original HUD loaded");
        for(int tool=0;tool<3;tool++)
            Verify(taps.Any(t=>t.key=="stage-tool-"+tool&&t.rect.Contains(layout.ToolTarget(tool).center)),"tool target");
        Shot("pearl-layout");
        // Exercise the three-letter rarity medallion on an isolated snapshot with ad badges visible.
        example.level=data.people[9].unlock;
        save.partner=0;
        example.freeShuffles=0;
        example.freeUndos=0;
        BeginReveal(RevealFor(example));dirty=true;yield return Wait(.6f);
        Verify(Hero==9&&images.Take(usedImages).Any(v=>v.texture.name=="Board/plate9"),"Milu rank plate");
        var meter=images.Take(usedImages).Single(v=>v.texture.name=="Board/counters").rectTransform;
        Verify(Mathf.Abs(meter.anchoredPosition.x+(169f/184-.5f)*meter.sizeDelta.x-cells.Max(cell=>cell.xMax))<.1f,"meter at card edge");
        Verify(labels.Take(usedText).Any(v=>v.text==RarityName(Hero)),"rank on nameplate");
        Verify(data.people.Length==RoleTiers.Length&&RoleTiers.Distinct().Count()==4,"catalog rarity coverage");
        Shot("stage-milu");
        play=campaignGame;palette=originalPalette;save.partner=originalPartner;Positions();
#endif
        OpenMap();yield return Wait(.18f);
        save.cleared=12;CenterMap(8);dirty=true;yield return Wait(.2f);Shot("map-gallery");
        save.cleared=35;CenterMap(35);dirty=true;yield return Wait(.24f);Shot("map-36");
        save.cleared=36;CenterMap(35);dirty=true;yield return Wait(.24f);Shot("map-36-color");
        save.cleared=clearedBefore;CenterMap(MapLevel);dirty=true;yield return Wait(.1f);
        for(int id=0;id<data.people.Length;id++){
            var mini=Art("mini"+id);var crop=PortraitCrop(id,mini);
            var face=data.poses[id].points;
            Verify(crop.x>=0&&crop.y>=0&&crop.x+crop.z<=1.001f&&crop.y+crop.w<=1.001f&&
                Mathf.Abs(crop.z*mini.width-crop.w*mini.height)<.01f&&
                Mathf.Abs((face[0]*.01f-crop.x)/crop.z-.5f)<.1f&&
                Mathf.Abs((1-face[1]*.01f-crop.y)/crop.w-.5f)<.16f,"face crop "+id);
        }
        Debug.Log("AVATAR PASS 27 square crops, map replay, avatar only, hand hints");
        Debug.Log("SKILL PLAYER PASS unlock, cast, skip, tray, save, closed/earned/double refill, preview, retry, victory, equip");
        GoShelf();yield return Wait(.28f);Verify(route=="Collection","album");Shot("album");
        Verify(!labels.Take(usedText).Any(t=>t.text.Contains("位角色")||t.text.Contains("张留影")),"clean album heading");
        for(int page=1;page<3;page++){
            Page(1);yield return Wait(.35f);
            Verify(save.shelfPage==page,"album page");
            foreach(var person in Enumerable.Range(9*page,9))
                Verify(labels.Take(usedText).Any(t=>t.text==RarityName(person)),"album tier "+person);
            Shot("album-"+(page+1));
        }
        Page(1);yield return Wait(.35f);
        Verify(Gardens.Length==27&&Gardens.Distinct().Count()==27,"individual backgrounds");
        var entry=taps.First(t=>t.key==data.people[3].name).rect.center;
        Tap(entry.x,entry.y);yield return Wait(.21f);
        Verify(route=="Map"&&shelfPreview&&SelectedLevel==3&&cloth.GetFloat("_Reveal")==0,"unearned collection bookmark");
        Shot("album-locked");Back();yield return Wait(.18f);Verify(route=="Collection","return to album");
        int cleared=save.cleared;
        PreviewFromShelf(26);yield return Wait(.2f);Shot("western-cove");
        save.cleared=25;Fixture(0);play.level=24;play.mode=0;play.firstClear=true;play.done=true;sheet="win";dirty=true;
        yield return Wait(.13f);Shot("moon-back");yield return Wait(.29f);Shot("moon-turn");
        yield return Wait(.22f);Shot("moon-light");yield return Wait(.48f);Shot("moon");Verify(images.Take(usedImages).Any(im=>im.texture.name=="pearlWash"+Theme),"repeat art");
        yield return FrameSamples("moon");
        save.chinese=false;dirty=true;yield return Wait(.2f);Shot("moon-en");save.chinese=true;
        var extra=printBook.levels.First(t=>portraits.Any(p=>p.id==t.id));
        play.level=extra.level;save.cleared=extra.level+1;dirty=true;
        float started=Time.unscaledTime;
        while((!fullRes||fullRes.name!=extra.id)&&Time.unscaledTime-started<10)yield return null;
        yield return Wait(.17f);
        Verify(OwnPrint(extra.who,extra.id)&&fullRes&&fullRes.name==extra.id,"earned high resolution print");
        Shot("print");
        save.cleared=cleared;
        Fixture(0);play.timeLimit=.28f;
        yield return Wait(.55f);Verify(play.TimedOut&&sheet=="lost"&&images.Take(usedImages).Any(im=>im.texture.name=="storm"),"timeout storm");Shot("timeout");
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        RewardedVideo=video;save.rewards=0;
        Tap(195,MenuY(417));yield return Wait(.1f);Verify(videoFlow.Busy,"extend video");
        video.result(VideoResult.Closed);yield return Wait(.12f);Verify(play.TimedOut&&play.extraSeconds==0,"extend cancel");
        yield return Claim(195,MenuY(417),VideoPlacement.ExtendTime);
        Verify(!play.TimedOut&&play.SecondsLeft>29&&play.SecondsLeft<=30&&sheet=="","exact extension once");Shot("extended");
        play.duration=play.timeLimit+play.extraSeconds;yield return Wait(.15f);
#endif
        Tap(MenuX(247.5f),MenuY(517));yield return Wait(.06f);Verify(!play.TimedOut&&play.extraSeconds==0,"retry after timer");
        int rowBank=0;int[] rowIds=null;
        for(;rowBank<120;rowBank++){
            var p=book.boards[rowBank];
            var row=Enumerable.Range(0,p.faces.Length).GroupBy(i=>(p.Y(i),p.Z(i)))
                .Select(g=>g.OrderBy(p.X).ToArray()).FirstOrDefault(g=>g.Length>=4&&p.X(g[3])-p.X(g[0])==6);
            if(row!=null){rowIds=row.Take(4).ToArray();break;}
        }
        Verify(rowIds!=null,"four tile recovery fixture");
        Fixture(rowBank,0,0);
        play.undo.Add(play.board.Copy());play.board.faces=(int[])play.board.faces.Clone();
        for(int i=0;i<play.all.Length;i++)play.board.present[i]=rowIds.Contains(i);
        var kinds=play.board.faces.Distinct().Take(2).ToArray();
        for(int i=0;i<4;i++)play.board.faces[rowIds[i]]=kinds[i/2];
        Settle(0);sheet="lost";dirty=true;yield return Wait(.15f);
        Verify(play.NoMoves&&play.CanShuffle&&!play.TimedOut&&images.Take(usedImages).Any(im=>im.texture.name=="storm"),"no moves storm");Shot("no-moves");
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        yield return Claim(MenuX(233),MenuY(404),VideoPlacement.Undo);
        yield return Claim(MenuX(127),MenuY(404),VideoPlacement.Shuffle);Shot("tool-stock");
        var beforeShuffle=rowIds.Select(play.Face).OrderBy(i=>i).ToArray();
        Tap(MenuX(127),MenuY(404));yield return Wait(.15f);
        Verify(sheet==""&&!play.NoMoves&&play.freeShuffles==0&&rowIds.Select(play.Face).OrderBy(i=>i).SequenceEqual(beforeShuffle),"stuck shuffle");
        RewardedVideo=null;
#endif
        OpenMap();Go("Settings");yield return Wait(.16f);
        save.shards[0]=60;
        int shards=save.shards.Sum();
        Tap(MenuX(112.5f),MenuY(489));yield return Wait(.14f);Verify(route=="Themes","theme entry");Shot("pearl-shop");
        float themeY=layout.Y(318);
        Tap(195,themeY);yield return Wait(.18f);
        Verify(tryTheme==1&&Theme==1&&save.theme==0&&save.shards.Sum()==shards,"theme trial");Shot("theme-preview");
        Tap(layout.Right-53.5f*layout.Unit,layout.BarY);yield return Wait(.18f);
        Verify(Theme==2&&save.theme==0&&save.shards.Sum()==shards,"switch preview");Shot("theme-paper");
        Back();yield return Wait(.14f);Verify(Theme==0&&route=="Themes","exit preview");
        Tap(layout.X(273),layout.Y(289));yield return Wait(.11f);Verify(previewTheme==1&&save.shards.Sum()==shards,"confirm before exchange");
        Tap(113,483);yield return Wait(.1f);Verify(save.shards.Sum()==shards&&previewTheme<0,"exchange cancel");
        Tap(layout.X(273),layout.Y(289));yield return Wait(.12f);Tap(269,483);yield return Wait(.15f);
        Verify(Theme==1&&ThemeOwned(1)&&save.shards.Sum()==shards-ThemePrice,"exchange once");Shot("themes");
        Tap(layout.X(273),layout.Y(289));yield return Wait(.1f);Verify(save.shards.Sum()==shards-ThemePrice,"no double spend");
        OpenMap();CenterMap(0);dirty=true;yield return Wait(.45f);Shot("sea-home");
        Fixture(0);yield return Wait(.55f);Shot("sea-board");
        Verify(images.Take(usedImages).Any(im=>im.texture.name=="Board/pearlTile")&&
            images.Take(usedImages).Any(im=>im.texture.name=="pearl0"),"original Sea Pearl tile and icons");
        OpenMap();Go("Settings");Go("Themes");yield return Wait(.18f);
        Tap(layout.X(280),layout.Y(138));yield return Wait(.12f);Verify(Theme==0,"restore pearl theme");
        Tap(layout.X(31),layout.Y(720));yield return Wait(.15f);Verify(route=="Settings","shop return");
        Debug.Log("SLOTS PLAYER PASS "+Screen.width+"x"+Screen.height+" safe="+ReadSafeArea()+" reveal, motion, shuffle, undo, hint, win, loss, retry, wind, album");
        Application.Quit();
    }
}
}
