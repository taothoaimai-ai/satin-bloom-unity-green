// [INPUT]: SlotGame 和 CanvasKit。
// [OUTPUT]: 牌局恢复、同行头像、触控判定、道具奖励与小手指引。
// [POS]: 游戏运行时中的SlotTable。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace SatinBloom {
[Serializable] public class Journey {
    public int seed=-1;
    public Campaign campaign=new Campaign();
    public SlotGame main,practice,daily,revisit;
    public int active;
}
public partial class BloomGame {
    PuzzleBook book;
    Journey journey;
    SlotGame play;
    int[] palette,depthOrder;
    Rect[] cells;
    readonly Dictionary<int,RawImage> stones=new Dictionary<int,RawImage>();
    readonly HashSet<int> marks=new HashSet<int>();
    int selected=-1,queued=-1,pressedTile=-1;
    bool moving,peeking;
    float lastCombo=-10,boardOpened,unit;
    string sheet="";
    int chapter,focusLevel;
    float scroll,scrollStart;
    readonly Dictionary<int,(int first,int end,int firstText,int endText)> tileParts=new Dictionary<int,(int,int,int,int)>();
    static readonly string[] mechanicHelp={"","Pair the two keys to open the lock.","The board turns after each move.","Match the stars for an extra pair.","Uncover the wrapped tiles.","Take the numbered tiles in order.","Free a hidden tile to see its face.","Pair the mystery boxes.","Match the firecrackers to clear up to 3 pairs.","Match the keys to open the curtain."};
    static readonly string[] mechanicZh={"","配对两把钥匙，打开锁住的牌","每次取牌后，棋盘会转动","配对星星，额外消除一对牌","移开上层牌，露出下方图案","请按数字顺序取牌","移开遮挡，查看隐藏的牌面","配对两个盲盒","配对爆竹，最多额外消除三对","配对钥匙，拉开帘幕"};
    string MechanicTip=>L(mechanicZh[play.mechanic],mechanicHelp[play.mechanic]);
    RawImage Plate(string name,Rect r)=>Pic("Board/"+name,r);
    int Hero=>data.levels[play.level].fairy;
    int Look=>data.levels[play.level].style<0||play.mode==5?save.wearing[Hero]:data.levels[play.level].style;
    int MapLevel=>Math.Min(save.cleared,287);
    void InitSlots(){
        book=JsonUtility.FromJson<PuzzleBook>(Resources.Load<TextAsset>("FourSlots").text);
        journey=save.slots??(save.slots=new Journey());
        if(journey.main?.board?.faces==null||journey.main.board.faces.Length==0)journey.main=null;
        if(journey.practice?.board?.faces==null||journey.practice.board.faces.Length==0)journey.practice=null;
        if(journey.daily?.board?.faces==null||journey.daily.board.faces.Length==0)journey.daily=null;
        if(journey.revisit?.board?.faces==null||journey.revisit.board.faces.Length==0)journey.revisit=null;
        if(journey.campaign==null)journey.campaign=new Campaign();
        journey.campaign.Restore();
        if(journey.seed<0)journey.seed=UnityEngine.Random.Range(0,1000000);
        if(journey.main!=null&&journey.main.level<save.cleared&&!journey.main.done){
            journey.revisit=journey.main;journey.main=null;
            if(journey.active==0)journey.active=6;
        }
        if(route=="Table"){
            var game=journey.active==0?journey.main:journey.active==6?journey.revisit:journey.active==5?journey.daily:journey.practice;
            if(game?.board!=null&&game.board.faces!=null&&game.board.faces.Length>0)SetTable(game,false);else route="Map";
        }
        CenterMap(MapLevel);
    }
    bool CurrentRun=>play!=null&&play.mode==0&&play.level==save.cleared&&play==journey.main;
    SlotGame ResumeAt(int level){
        var g=level<save.cleared?journey.revisit:journey.main;
        return g!=null&&g.level==level&&!g.done?g:null;
    }
    void StartCampaign(int level){
        if(moving||level<0||level>=288||level>save.cleared)return;
        var active=ResumeAt(level);
        if(active!=null){SetTable(active);return;}
        bool replay=level<save.cleared;
        var game=journey.campaign.Deal(book,level,journey.seed,replay);
        if(replay)journey.revisit=game;
        else journey.main=game;
        SetTable(game);
    }
    float RevealFor(SlotGame g){
        int count=g.board.faces.Length;
        float f=1-g.Left/(float)count;
        // Match the opening of the original level. Short boards have fewer
        // chances to reveal the art, so gradually return to actual progress.
        int reference=book.referenceCount[g.level];
        if(count<reference&&count>2){
            float afterFirst=Mathf.Clamp01((count-g.Left-2f)/(count-2f));
            f*=Mathf.Lerp(count/(float)reference,1,afterFirst);
        }
        return f<=0?0:f>=1?1:Mathf.Min(.97f,.22f*(1-Mathf.Exp(-32*f))+.77f*f);
    }
    void SetTable(SlotGame game,bool enter=true){
        responseUntil=0;printIndex=0;
        play=game;journey.active=game==journey.revisit?6:play.mode;
        game.Link(book);
        if(!game.done&&(game.Won||game.Lost&&!game.failed))Settle(0);
        var order=play.puzzle.faces.Distinct().OrderBy(f=>f).ToArray();
        var table=data.people[Hero].tiles.Concat(Enumerable.Range(0,48)).Distinct().ToArray();
        palette=new int[34];for(int n=0;n<order.Length;n++)palette[order[n]]=table[n];
        selected=queued=pressedTile=-1;sheet=game.done?"win":game.Lost?"lost":"";
        marks.Clear();lastCombo=-10;peeking=false;boardOpened=Time.unscaledTime;
        BeginReveal(RevealFor(game));Positions();
        if(enter)Go("Table");
    }
    void Positions(){
        var p=play.puzzle;var all=play.all;
        int minX=all.Min(p.X),minY=all.Min(p.Y),maxX=all.Max(p.X),maxY=all.Max(p.Y),z=all.Max(p.Z);
        float width=(maxX-minX)*.5f+1+.105f*z,height=(maxY-minY)*.5f+1+.10f*z;
        unit=Mathf.Min(layout.board.width/width,layout.board.height/(height*1.17f+.14f));
        float ox=layout.board.center.x-width*unit*.5f,oy=layout.board.center.y-unit*(1.17f*height+.1f)*.5f;
        int X(int i)=>play.board.turned?maxX-p.X(i):p.X(i)-minX;
        int Y(int i)=>play.board.turned?maxY-p.Y(i):p.Y(i)-minY;
        cells=all.Select(i=>new Rect(ox+unit*(X(i)*.5f+(z-p.Z(i))*.105f),oy+unit*1.17f*(Y(i)*.5f+(z-p.Z(i))*.1f),unit*.968f,unit*1.11852f)).ToArray();
        depthOrder=all.OrderBy(i=>p.Z(i)*250+Y(i)*2+X(i)).ToArray();
    }
    Material shellDock;
    Rect Slot(int k){
        int wells=play.capacity+(play.FourSlotRound&&play.capacity<6?1:0);
        float stride=Mathf.Min(56*layout.Unit,(SkillAvailable?280:342)/wells);
        float side=stride-6;
        return Box((SkillAvailable?224:195)+(k-(wells-1)*.5f)*stride,layout.tray,side,side*1.22f);
    }
    void ShellBase(){
        var area=layout.screen;float start=layout.tray-45*layout.Unit;
        var body=new Rect(area.x,start,area.width,area.yMax-start);
        if(!shellDock)shellDock=new Material(Resources.Load<Shader>("ShellDock"));
        shellDock.SetVector("_Size",new Vector4(body.width,body.height,0,0));
        Pic(null,body,Theme==0?Col(0x23556b):PearlAccent).material=shellDock;
        if(play.FourSlotRound&&play.capacity<6){
            var extra=Slot(play.capacity);
            Fill(extra,Col(0xc9eef9,.22f),10);
            Pearl(35,Fit(Grow(extra,-6),1));
            AdBadge(extra.xMax-3,extra.yMax-5);
            Zone(Grow(extra,2),()=>OfferSupply(VideoPlacement.ExtraSlot),"slot-ad");
        }
    }
    void AdBadge(float x,float y){
        Fill(Box(x,y,25,20),Col(0x153e57),9);
        Pearl(34,Box(x,y,19,16));
    }
    int Hit(Vector2 pos){
        if(route!="Table"||sheet!=""||peeking)return -1;
        // Exact frontmost hits always win. Only use the closest edge in a
        // gutter, and never redirect a press through a blocked tile.
        float reach=Mathf.Min(4,unit*.15f),best=reach*reach;
        int found=-1;
        for(int k=depthOrder.Length-1;k>=0;k--){
            int i=depthOrder[k];if(!play.Live(i))continue;
            var r=cells[i];if(r.Contains(pos))return i;
            var edge=new Vector2(Mathf.Clamp(pos.x,r.xMin,r.xMax),Mathf.Clamp(pos.y,r.yMin,r.yMax));
            float distance=(pos-edge).sqrMagnitude;
            if(distance<best){best=distance;found=i;}
        }
        return found;
    }
    RawImage BoardStone(Rect r)=>Plate("tile",new Rect(r.x-r.width*.058f,r.y-r.width*.10f,r.width*1.116f,r.width*1.488f));
    // Draw above the board, outside the selectable tile groups. No hit zone.
    void PointAtTile(Rect focus,bool lesson){
        float size=Mathf.Clamp(focus.width*.57f,22,36);
        float inset=size*.31f;
        float x=Mathf.Min(focus.xMax-inset,layout.Right-size*.62f);
        var hand=Pic("guideIcons",Box(x,focus.yMax-inset,size,size),uv:Cell(0,2,2));
        var rt=hand.rectTransform;
        rt.localRotation=Quaternion.Euler(0,0,20);
        var anchor=rt.anchoredPosition;
        anim.Add(t=>{
            hand.color=moving||held||sheet!=""?Color.clear:White;
            rt.localScale=Vector3.one*(lesson&&t-guideHint<1.3f?1.26f:1);
            if(save.motion)rt.anchoredPosition=anchor+new Vector2(-3,6)*(size/36)*Mathf.Sin(t*4.33f);
        });
    }
    RawImage Stone(int id,Rect r,bool onBoard,bool dim=false){
        Color tint=dim?Col(0xbdbdbd):White;
        var tile=onBoard?BoardStone(r):Pic("porcelain",r);
        tile.color=tint;
        if(onBoard&&play.Covered(id)){
            Fill(r,Col(0x1f334c),r.width*.1f);
            if(play.mechanic==1)Icon("lock",Fit(Grow(r,-r.width*.2f),1));
            else Txt(play.mechanic==6?"?":play.mechanic==4?"♦":"◆",r,r.width*.52f,Gold);
        }else{
            var img=Pic("tile"+palette[play.Face(id)],Fit(Grow(r,-r.width*.062f),1),tint);
            if(dim)img.material=Dimmed();
        }
        if(onBoard){
            int m=play.mechanic;var s=play.board;int number=Array.IndexOf(play.queue,id);
            string badge=m==5&&number>=0?(number+1).ToString():(m==1||m==9)&&s.key.Contains(id)?"K":
                !s.triggered&&s.prize.Contains(id)?(m==3?"★":m==8?"✹":"✦"):"";
            if(badge!=""){
                float d=r.width*.4f;Rect tag=Box(r.xMax-d*.37f,r.y+d*.37f,d,d);
                if(badge=="K"){Plate("key",Grow(tag,d*.12f));return tile;}
                Fill(Grow(tag,1),Gold,d*.5f);Fill(tag,m==1||m==9?Deep:Col(0x92374a),d*.5f);
                Txt(badge,tag,Mathf.Min(18,d*.7f),Cream);
            }
        }
        return tile;
    }
    Material mutedTile;
    Material Dimmed(){
        if(!mutedTile)mutedTile=new Material(Resources.Load<Shader>("BlockedTile"));
        return mutedTile;
    }
    void DrawTable(){
        if(play==null)return;
        if(sheet=="win"&&play.mode==0){DrawPortraitCard(true);return;}
        Garden(Hero,true,0);
        int who=Hero,style=Look,pose=data.people[who].Pose(style);
        var points=data.poses[pose].points;
        float sky=layout.sky;
        float h=Mathf.Min(layout.content.width*1.93f,layout.content.height*.89f,(sky-38)*.64f/(points[1]/100));
        float y=layout.Top+Mathf.Clamp(sky*(who==10?.39f:.434f)-h*points[1]/100,-h*.061f,sky*.09f);
        Rect hero=Box(195+(50-points[0])*h*.0055f,y+h*.5f,h*.55f,h);
        if(peeking){
            Fill(layout.screen,Fade(Deep,.75f));
            hero=Fit(Box(195,422,layout.content.width*.93f,Mathf.Min(layout.content.height*.92f,layout.content.width*1.69f)),.55f);
        }
        if(peeking&&data.levels[play.level].style<0&&play.level/24>0)Scenery("stage"+(play.level/24));
        var figure=Pic(data.Art(who,style),hero);
        AnimateOriginal(figure,who,style,true);
        if(peeking)return;
        float left=layout.Left,right=layout.Right,top=layout.Top,u=layout.Unit;
        float bar=layout.board.yMin-28*u;
        var full=layout.screen;
        float lower=layout.board.yMin-9;
        Pic("frost",new Rect(full.x,lower,full.width,full.yMax-lower));
        PearlButton(30,left+40*u,top+46*u,48*u,OpenMap);
        PearlButton(3,right-40*u,top+46*u,48*u,()=>Overlay("options"));
        var s=play.board;
        float bond=1-play.Left/(float)s.faces.Length;
        string name=data.people[who].name;
        float nameW=Mathf.Clamp(30+name.Length*14.2f,81,150)*u;
        float nx=left+20*u+nameW/2,ix=right-91.5f*u;
        SoftControl(Box(nx,bar,nameW,42*u),14*u,PearlGlass);
        Txt(name,Box(nx,bar,nameW-9*u,39*u),25*u,PearlInk);
        SoftControl(Box(ix,bar,143*u,40*u),13*u,PearlGlass);
        Txt("IQ",Box(ix-49*u,bar,31*u,29*u),17*u,PearlInk);
        Fill(Box(ix-8*u,bar,48*u,8*u),PearlTone,4*u);
        if(bond>0)Fill(new Rect(ix-32*u,bar-4*u,48*u*bond,8*u),PearlAccent,Mathf.Min(4,24*bond)*u);
        Txt(Mathf.RoundToInt(bond*100)+"%",Box(ix+41*u,bar,45*u,28*u),17*u,PearlInk);
        if(responseUntil>Time.unscaledTime&&sheet==""){
            float yy=top+46*u;
            float w=Mathf.Min(322,layout.content.width-142);
            SoftControl(Box(195,yy,w,49),20,Col(0x172e4d,.88f));
            Txt(response,Box(195,yy,w-14,47),13,White);
        }
        stones.Clear();tileParts.Clear();
        int dealt=0;
        foreach(int i in depthOrder){
            if(!play.Live(i))continue;
            int id=i,start=usedImages,startText=usedText;
            stones[i]=Stone(i,cells[i],true,save.dim&&!play.Free(i));
            tileParts[i]=(start,usedImages,startText,usedText);
            if(save.motion&&!moving&&Time.unscaledTime-boardOpened<.49f&&play.Free(i)){
                float delay=(dealt++%12)*.015f;
                for(int item=start;item<usedImages;item++){
                    var element=images[item];var pos=element.rectTransform.anchoredPosition;
                    Color normal=element.color;
                    anim.Add(t=>{
                        if(!play.Live(id))return;
                        float amount=Mathf.SmoothStep(0,1,(t-boardOpened-delay)/.3f);
                        if(amount>=1){element.rectTransform.anchoredPosition=pos;element.rectTransform.localScale=Vector3.one;element.color=normal;return;}
                        element.rectTransform.anchoredPosition=pos+Vector2.up*(45*(1-amount));
                        element.rectTransform.localScale=Vector3.one*(.84f+.16f*amount);
                        element.color=Fade(normal,normal.a*(.1f+.9f*amount));
                    });
                }
            }
            if(save.motion&&play.Free(id)){
                bool squeezed=false;
                anim.Add(t=>{
                    bool down=held&&!dragged&&pressedTile==id&&!moving&&sheet==""&&play.Live(id);
                    if(!down&&!squeezed)return;
                    squeezed=down;
                    var scale=Vector3.one*(down?TileMotion.Press(t-pulseAt):1);
                    var parts=tileParts[id];
                    for(int j=parts.first;j<parts.end;j++)images[j].rectTransform.localScale=scale;
                    for(int j=parts.firstText;j<parts.endText;j++)labels[j].rectTransform.localScale=scale*.5f;
                });
            }
            Zone(cells[i],()=>ChooseTile(id));
        }
        if(sheet==""){
            foreach(int id in marks)if(play.Free(id))PointAtTile(cells[id],false);
            if(selected>=0&&play.Free(selected)){
                var r=cells[selected];float d=Mathf.Min(23,r.width*.43f);
                Icon("confirm",Box(r.x+d*.55f,r.y+d*.56f,d,d));
            }
        }
        ShellBase();
        if(play.capacity>0){
            for(int n=0;n<play.capacity;n++){
                var well=Grow(Slot(n),.9f);
                Fill(well,Fade(PearlTone,.91f),10*u);
            }
            for(int k=0;k<s.tray.Count;k++){
                int id=s.tray[k];var r=Slot(k);
                Stone(id,r,false);Zone(Grow(r,1),()=>LocateSlot(id));
            }
            for(int k=s.tray.Count;k<play.capacity;k++){
                var r=Slot(k);
                if(s.tray.Count==play.capacity-1)Fill(r,Col(0xe68aa2,.55f),9);

            }
        }else Label("Match two free tiles",layout.tray,15);

        if(SkillAvailable)SpellButton();
        for(int i=0;i<3;i++){
            int id=i;float x=layout.X(69.33f+i*110.67f);
            bool enabled=i!=2||play.undo.Count>0;
            PearlButton(6+i,x,layout.ToolY,54*u,()=>Tool(id),enabled);
            Txt(i==0?L("洗牌","Shuffle"):i==1?L("提示","Hint"):L("撤销","Undo"),Box(x,layout.ToolY+42.5f*u,96,25*u),14*u,White);
            int bonus=i==0?play.freeShuffles:i==1?play.freeHints:play.freeUndos;
            if(bonus>0){
                var badge=Box(x+20.5f*u,layout.ToolY-18.5f*u,21*u,21*u);
                Fill(badge,PearlAccent,10.5f*u);
                Txt(bonus.ToString(),badge,13*u,White);
            }else if(enabled)AdBadge(x+20*u,layout.ToolY-19*u);
            Zone(Box(x,layout.ToolY+12*u,78*u,85*u),()=>Tool(id));
        }
        if(sheet!="")DrawSheet();
    }
    void LocateSlot(int id){
        if(moving)return;
        marks.Clear();foreach(int i in play.all)if(play.Free(i)&&play.Face(i)==play.Face(id))marks.Add(i);
        if(marks.Count==0)Notice("Free its matching tile first.");
        dirty=true;
    }
    void ChooseTile(int i){
        if(moving){if(play.Free(i))queued=i;return;}
        boardOpened=-1;
        if(!play.Free(i)){
            int why=play.Blocked(i,play.board.present);
            Tone(180,.1f,.045f);
            Notice(why==1?L("先移开上面的牌","Remove the tile above first."):why==2?L("先让左侧或右侧空出来","Free the left or right side."):MechanicTip);return;
        }
        if(play.capacity==0){
            if(selected<0||play.Face(selected)!=play.Face(i)||selected==i){marks.Clear();selected=selected==i?-1:i;dirty=true;return;}
            StartCoroutine(Execute(selected,i));
        }else StartCoroutine(Execute(i));
    }
    void Overlay(string page){if(!moving){sheet=page;dirty=true;}}
    void Tool(int tool){
        if(moving||play.done||videoFlow.Busy)return;
        if(tool==2&&play.undo.Count==0){Notice(L("暂无可撤销的操作","Nothing to undo."));return;}
        if(tool==0&&play.freeShuffles==0){OfferSupply(VideoPlacement.Shuffle);return;}
        if(tool==1&&play.freeHints==0){OfferSupply(VideoPlacement.Hint);return;}
        if(tool==2&&play.freeUndos==0){OfferSupply(VideoPlacement.Undo);return;}
        selected=-1;marks.Clear();
        if(tool==0){
            if(!play.Shuffle()){Notice(L("当前没有可用的新配牌","No different arrangement available."));return;}
            play.freeShuffles--;
        }else if(tool==1){
            if(play.capacity==0)foreach(int i in play.FreePair())marks.Add(i);
            else{int i=play.Advice();if(i>=0)marks.Add(i);}
            if(marks.Count==0){Notice(L("试试撤销或洗牌","Try undo or shuffle."));return;}
            play.freeHints--;play.tools++;
        }else if(tool==2){
            if(!play.Undo())return;
            play.freeUndos--;responseUntil=0;sheet=play.Lost?"lost":"";Positions();targetDevelop=RevealFor(play);lastCombo=-10;
        }else return;
        Tone(778,.24f,.046f);dirty=true;Commit();
    }
}
}
