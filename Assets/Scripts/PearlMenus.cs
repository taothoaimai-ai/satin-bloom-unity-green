// Pearl sheet sizes and offsets in the HTML's 360 x 754 coordinate system.
// Each control has its own action and stays inside the phone's safe area.
using System;
using UnityEngine;
namespace SatinBloom {
public partial class BloomGame {
    Material veil;
    void DimBehind(){
        if(!veil)veil=new Material(Resources.Load<Shader>("PearlVeil"));
        var shade=Fill(layout.screen,Col(0x211427,.53f));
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
        Pic("pearlSheet"+Theme,r,White,44*u);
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
        float w=primary?243:116,h=primary?53:43;
        var r=Box(MenuX(x),MenuY(y),w*u,h*u);
        bool down=held&&!dragged&&r.Contains(origin)&&r.Contains(pressAt);
        if(down)r=Grow(r,-1.7f*u);
        if(primary)SoftControl(r,12*u,tap==null?PearlTone:down?PearlInk:PearlAccent);
        else Fill(r,down?PearlAction:PearlTone,12*u);
        var size=primary?18:15;
        float width=Mathf.Min(w-39,caption.Length*(save.chinese?size:size*.57f)+2);
        float center=r.center.x+u*(primary?18:15);
        var d=u*(primary?27:22);
        Pearl(icon,Box(r.center.x-(width+9)*u*.5f,r.center.y,d,d));
        Txt(caption,Box(center,r.center.y,(width+6)*u,32*u),size*u,primary&&tap!=null?White:PearlInk,primary);
        Zone(Box(MenuX(x),MenuY(y),w*u,Mathf.Max(48,h*u)),tap,caption);
    }
    void PauseSheet(){
        PearlMenu(11,L("已暂停","Paused"),328,()=>Overlay(""));
        MenuText(L("第 "+(play.level+1)+" 关","Level "+(play.level+1)),315.5f);
        MenuButton(33,L("继续游戏","Continue"),180,368.5f,()=>Overlay(""),true);
        MenuButton(8,L("重试","Retry"),SkillAvailable?116:180,433.5f,Replay);
        if(SkillAvailable)MenuButton(29,L("同行花灵","Companion"),244,433.5f,ShowCompanions);
        MenuButton(1,L("地图","Map"),116,493.5f,OpenMap);
        MenuButton(24,save.sound?L("声音开","Sound on"):L("声音关","Sound off"),244,493.5f,()=>{save.sound=!save.sound;dirty=true;Commit();});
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
            Txt((n+1).ToString("00"),Box(r.center.x+12*u,r.center.y,33*u,24*u),16*u,current?White:PearlInk);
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
        foreach(int x in new[]{132,185}){
            var slot=Box(MenuX(x),MenuY(308),45*u,59*u);
            Plate("tile",slot);
            Pic("tile1",Box(slot.center.x,slot.center.y-2*u,32*u,32*u));
        }
        Pearl(32,Box(MenuX(233),MenuY(308),36*u,36*u));
        // Explicit lines avoid best-fit reducing the entire paragraph on a
        // compact phone. Both languages keep the same two teaching points.
        string[] lines=save.chinese?new[]{
            "选上方没有遮挡、左右至少一侧空着的",
            "牌。点两张相同的牌，或在它们之间",
            "滑动，就能消除。",
            "记得留一个空槽。点槽里的牌能找到",
            "另一张。洗牌只打乱棋盘上的剩余牌。"
        }:new[]{
            "Pick uncovered tiles with a free side.",
            "Tap two matching tiles or slide",
            "from one to the other to clear them.",
            "Keep one slot free. Tap a stored tile",
            "to find its match. Shuffle only",
            "changes the board."
        };
        for(int j=0;j<lines.Length;j++){
            float y=save.chinese?361+24*j+(j>=3?11:0):356+20*j+(j>=3?12:0);
            Txt(lines[j],Box(195,MenuY(y),279*u,26*u),(save.chinese?15:14)*u,PearlInk,false,TextAnchor.MiddleLeft);
        }
        MenuButton(8,L("重看引导","Tutorial"),116,520.5f,()=>BeginGuide());
        MenuButton(32,L("知道了","Got it"),244,520.5f,()=>Overlay(""));
    }
    void DailySheet(){
        PearlMenu(19,L("每日首胜","Daily Bloom"),346,()=>Overlay(""));
        float u=layout.Unit;
        MenuText(L("今天首次通关","First clear today"),306);
        Fill(Box(195,MenuY(376),185*u,84*u),PearlTone,25*u);
        Pearl(13,Box(MenuX(151),MenuY(376),56*u,56*u));
        Txt("+3",Box(MenuX(211),MenuY(376),64*u,49*u),33*u,PearlAccent);
        MenuText(save.dailyWon>=Profile.Day?L("角色碎片已到账","Shards collected"):L("通关后自动获得角色碎片","Shards granted on clear"),444.5f);
        MenuButton(33,L("继续闯关","Continue"),180,497.5f,()=>Gate(MapLevel),true);
    }
}
}
