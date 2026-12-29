// Pearl sheet sizes and offsets in the HTML's 360 x 754 coordinate system.
// Each control has its own action and stays inside the phone's safe area.
using System;
using UnityEngine;
namespace SatinBloom {
public partial class BloomGame {
    Material veil;
    void DimBehind(){
        if(!veil)veil=new Material(Resources.Load<Shader>("PearlVeil"));
        var shade=Fill(layout.screen,Classic?Col(0x051e31,.57f):Col(0x211427,.53f));
        frontImage=usedImages;frontLabel=usedText;
        if(veil.shader.isSupported){
            veil.SetFloat("_Radius",4*layout.Unit*scale);
            shade.material=veil;
        }
    }
    float MenuY(float y)=>422+(y-377)*layout.Unit;
    float MenuX(float x)=>195+(x-180)*layout.Unit;
    void PearlMenu(int icon,string title,float height,Action close){
        float u=layout.Unit;
        var r=Box(195,422,318*u,height*u);
        taps.Clear();
        DimBehind();
        Zone(layout.safe,close);Zone(r,()=>{});
        Shadow(r,44*u,40*u,12*u,Col(0x251025,.25f));
        if(Classic)Enamel(r,44*u,PearlFace,Finish.Panel);
        else Pic("pearlSheet"+Theme,r,White,44*u);
        Pearl(icon,Box(195,r.y-3*u,76*u,76*u));
        Txt(title,Box(195,r.y+60.6f*u,277*u,42*u),26*u,PearlInk);
        Btn("×",MenuX(312),r.y+28*u,38*u,close,false,38*u);
    }
    void MenuText(string label,float y){
        float u=layout.Unit;
        Txt(label,Box(195,MenuY(y),277*u,27*u),16*u,PearlDim,false);
    }
    void MenuButton(int icon,string caption,float x,float y,Action tap,bool primary=false){
        float u=layout.Unit;
        int first=usedImages,label=usedText;
        float w=primary?258:123,h=primary?54:52;
        var r=Box(MenuX(x),MenuY(y),w*u,h*u);
        bool down=held&&!dragged&&r.Contains(origin)&&r.Contains(pressAt);
        if(down)r=Grow(r,-1.7f*u);
        if(primary)SoftControl(r,12*u,tap==null?Col(0xc5cdd2):down?PearlInk:PearlAccent);
        else if(Classic)Enamel(r,12*u,down?PearlAction:PearlTone);
        else Fill(r,down?PearlAction:PearlTone,12*u);
        float d=(primary?28:32)*u;
        float icx=r.x+(primary?65:23)*u;
        if(primary){
            float width=Mathf.Min(w-58,caption.Length*(save.chinese?18:10)+2);
            icx=r.center.x-(width+10)*u/2;
        }
        var mark=Pearl(icon,Box(icx,r.center.y,d,d),-1,tap!=null);
        if(Classic&&icon==33&&!primary)mark.material=GoldRelief(7);
        Rect t=primary?Box(r.center.x+19*u,r.center.y,(w-52)*u,37*u):
            new Rect(r.x+44*u,r.center.y-19*u,r.width-47*u,38*u);
        Txt(caption,t,primary?18*u:15*u,tap==null?PearlDim:primary?PrimaryInk:PearlInk,primary);
        if(icon==34&&tap!=null)CueButton(first,label,sheet=="lost"?VideoPlacement.ExtendTime:VideoPlacement.SkillRefill);
        Zone(Box(MenuX(x),MenuY(y),w*u,Mathf.Max(48,h*u)),tap,caption);
    }
    void PauseSheet(){
        float u=layout.Unit;
        PearlMenu(11,L("已暂停","Paused"),382,()=>Overlay(""));
        MenuText(L("第 "+(play.level+1)+" 关","Level "+(play.level+1)),292);
        if(play.CanExpand){
            int first=usedImages,label=usedText;
            var spot=Box(MenuX(285),MenuY(292),43*u,43*u);
            IconSurface(spot,PearlFace);MistGold(spot);
            Pearl(35,Grow(spot,-7*u));
            AdBadge(spot.xMax-2*u,spot.y+4*u);
            CueButton(first,label,VideoPlacement.ExtraSlot);
            Zone(Grow(spot,3*u),()=>Watch(VideoPlacement.ExtraSlot),"slot-ad");
        }
        MenuButton(33,L("继续游戏","Continue"),180,352,()=>Overlay(""),true);
        MenuButton(8,L("重试","Retry"),112.5f,422,Replay);
        MenuButton(29,L("同行花灵","Companion"),247.5f,422,ShowCompanions);
        MenuButton(1,L("地图","Map"),112.5f,489,OpenMap);
        MenuButton(24,save.sound?L("声音开","Sound on"):L("声音关","Sound off"),247.5f,489,()=>{save.sound=!save.sound;dirty=true;Commit();});
    }
    void ToolBadge(float x,float y,int stock,bool enabled){
        float u=layout.Unit;
        var b=Box(x+20*u,y-19*u,21*u,21*u);
        if(stock<=0){if(enabled)AdBadge(b.center.x,b.center.y);return;}
        if(Classic)Enamel(b,10.5f*u,PearlFace);
        else Fill(b,PearlAccent,10.5f*u);
        Txt(stock.ToString(),b,13*u,Classic?Cream:White);
    }
    void LossSheet(){
        float u=layout.Unit;
        bool timeout=play.TimedOut,full=play.capacity>0&&play.board.tray.Count>=play.capacity;
        var panel=Box(195,MenuY(392),318*u,364*u);
        DimBehind();Panel(panel,34*u);
        var cloud=Pic("storm",Box(195,MenuY(184),266*u,177.3f*u));
        Float(cloud,2.2f*u,1.5f);
        Btn("×",MenuX(312),MenuY(243),39*u,OpenMap,false,39*u);
        var reason=timeout?L("时间已到","Time’s up"):full?L("暂存已满","Tray full"):L("没有可用配对","No matches");
        Txt(reason,Box(195,MenuY(300),284*u,39*u),25*u,PearlInk);
        MenuText(L("第 "+(play.level+1)+" 关","Level "+(play.level+1)),335);
        void Item(int icon,float x,string name,Action tap,int stock=0){
            float cx=MenuX(x),cy=MenuY(404);
            int first=usedImages,label=usedText;
            PearlButton(icon,cx,cy,56*u,tap,tap!=null);
            MistGold(Box(cx,cy,56*u,56*u));
            ToolBadge(cx,cy,stock,tap!=null);
            Txt(name,Box(cx,MenuY(451),91*u,26*u),14*u,tap==null?PearlDim:PearlInk);
            if(stock==0&&tap!=null)CueButton(first,label,icon==11?VideoPlacement.Rescue:
                icon==35?VideoPlacement.ExtraSlot:icon==8?VideoPlacement.Undo:VideoPlacement.Shuffle);
            Zone(Box(cx,MenuY(418),86*u,94*u),tap,"loss-"+icon);
        }
        if(timeout){
            MenuButton(34,L("加时 30 秒","+30 seconds"),180,417,()=>Watch(VideoPlacement.ExtendTime),true);
        }else if(full){
            bool rescue=CurrentRun&&RewardFlow.Eligible(play,VideoPlacement.Rescue);
            int total=1+(rescue?1:0)+(play.CanExpand?1:0);
            float x=180-46*(total-1);
            if(rescue){Item(11,x,L("消 4 对","Clear 4 pairs"),()=>Watch(VideoPlacement.Rescue));x+=92;}
            if(play.CanExpand){Item(35,x,L("加一格","+1 slot"),()=>Watch(VideoPlacement.ExtraSlot));x+=92;}
            Item(8,x,L("撤销","Undo"),play.undo.Count>0?(Action)(()=>Tool(2)):null,play.freeUndos);
        }else{
            Item(6,127,L("洗牌","Shuffle"),play.CanShuffle?(Action)(()=>Tool(0)):null,play.freeShuffles);
            Item(8,233,L("撤销","Undo"),play.undo.Count>0?(Action)(()=>Tool(2)):null,play.freeUndos);
        }
        MenuButton(1,L("地图","Map"),112.5f,517,OpenMap);
        MenuButton(33,L("重试","Retry"),247.5f,517,Replay);
    }
    void ChapterSheet(){
        PearlMenu(1,L("章节选择","Chapters"),397,()=>Overlay(""));
        MenuText(save.cleared+L(" / 288 关"," / 288 levels"),281);
        float u=layout.Unit;
        for(int n=0;n<12;n++){
            int j=n;
            bool current=chapter==j,open=j<=save.cleared/24;
            var r=Box(MenuX(86+94*(n%3)),MenuY(326+45*(n/3)),85*u,37*u);
            Fill(r,current?PearlAccent:PearlTone,14*u);
            Pearl(!open?9:current?15:32,Box(r.center.x-13*u,r.center.y,21*u,21*u));
            Txt((n+1).ToString("00"),Box(r.center.x+12*u,r.center.y,33*u,24*u),16*u,current?PrimaryInk:PearlInk);
            Zone(Grow(r,3*u),()=>{
                if(open){CenterMap(j*24);Overlay("");}
                else Notice(L("通关第 "+j*24+" 关后解锁","Clear level "+j*24+" first"));
            });
        }
        MenuButton(33,L("继续闯关","Continue"),180,523.5f,()=>Gate(MapLevel),true);
    }
    void HelpSheet(){
        PearlMenu(18,L("玩法说明","How to play"),383,()=>Overlay(""));
        float u=layout.Unit;
        float y=MenuY(341),start=Time.unscaledTime;
        // Two hands indicate the order, the two cards meet, and the check
        // replaces them. No countdown or auto-navigation.
        for(int i=0;i<2;i++){
            int j=i,sign=i==0?-1:1;
            var box=Box(195+sign*52*u,y,82*u,101*u);
            var baseArt=Plate("tile",box);baseArt.material=TilePaint(false);
            var faceArt=Pic("tile1",Box(box.center.x,y-4*u,60*u,60*u));
            faceArt.material=TilePaint(false);
            if(!save.motion)continue;
            var hand=Pic("guideIcons",Box(box.center.x+19*u,y+34*u,37*u,37*u),uv:Cell(0,2,2));
            anim.Add(t=>{
                float a=(t-start)%3.2f;
                float touch=Mathf.Clamp01((a-.68f*j-.08f)/.55f);
                float pulse=Mathf.Sin(touch*Mathf.PI);
                float fly=Mathf.SmoothStep(0,1,(a-1.45f)/.39f);
                float opacity=1-Mathf.SmoothStep(0,1,(a-1.62f)/.20f)+Mathf.SmoothStep(0,1,(a-2.97f)/.23f);
                var pos=new Vector2(195+sign*52*u*(1-fly),-y+7*u*Mathf.Sin(fly*Mathf.PI));
                baseArt.rectTransform.anchoredPosition=pos;faceArt.rectTransform.anchoredPosition=pos+Vector2.up*4*u;
                baseArt.rectTransform.localScale=faceArt.rectTransform.localScale=Vector3.one*(1-.1f*pulse-.32f*fly);
                baseArt.color=faceArt.color=Fade(White,opacity);
                hand.rectTransform.anchoredPosition=new Vector2(box.center.x+19*u,-y-(39-11*pulse)*u);
                hand.color=Fade(White,pulse);
            });
        }
        if(save.motion){
            var check=Pearl(32,Box(195,y,70*u,70*u));
            anim.Add(t=>{
                float a=(t-start)%3.2f;
                float b=Mathf.SmoothStep(0,1,(a-1.72f)/.23f)*(1-Mathf.SmoothStep(0,1,(a-2.59f)/.27f));
                check.color=Fade(White,b);check.rectTransform.localScale=Vector3.one*(.6f+.4f*b);
            });
        }
        Txt(L("点两张相同的牌消除","Tap two matching tiles"),Box(195,MenuY(434),282*u,35*u),19*u,PearlInk);
        MenuText(L("暂时配不上？先放进槽里。","No match? Save it in the tray."),467);
        MenuButton(8,L("重看引导","Tutorial"),112.5f,522,RevisitLuin);
        MenuButton(32,L("知道了","Got it"),247.5f,522,()=>Overlay(""));
    }
    void DailySheet(){
        PearlMenu(19,L("每日首胜","Daily Bloom"),272,()=>Overlay(""));
        float u=layout.Unit;
        Fill(Box(195,MenuY(371),185*u,82*u),PearlTone,25*u);
        Pearl(13,Box(MenuX(151),MenuY(371),54*u,54*u));
        Txt("+3",Box(MenuX(211),MenuY(371),64*u,49*u),33*u,PearlAccent);
        MenuButton(33,L("继续闯关","Continue"),180,459,()=>Gate(MapLevel),true);
    }
}
}
