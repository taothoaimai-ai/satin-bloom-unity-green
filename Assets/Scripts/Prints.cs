// Per-level art ownership is derived from first clears. Replaying a round
// never mints another print or turns a repeat win into a character debut.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace SatinBloom {
[Serializable] public class PrintDrop {
    public int level,who;
    public string id;
    public string[] bonus;
}
[Serializable] public class PrintBook {
    public bool full;
    public PrintDrop[] levels;
    public Dictionary<string,int> Ownership(){
        var table=new Dictionary<string,int>();
        foreach(var drop in levels){
            if(!table.ContainsKey(drop.id))table[drop.id]=drop.level;
            foreach(var id in drop.bonus)table.Add(id,drop.level);
        }
        return table;
    }
}
[Serializable] public class PearlGrid {public int[] cells;}
[Serializable] public class PearlAtlas {public PearlGrid[] grids;}
public partial class BloomGame {
    PrintBook printBook;
    Dictionary<string,int> unlockedAfter;
    PearlGrid[] pearlGrids;
    int printIndex,lookPage;
    void ReadPrints(){
        printBook=JsonUtility.FromJson<PrintBook>(Resources.Load<TextAsset>("AlbumRewards").text);
        unlockedAfter=printBook.Ownership();
        pearlGrids=JsonUtility.FromJson<PearlAtlas>(Resources.Load<TextAsset>("Pearls").text).grids;
    }
    bool OwnPrint(int i,string id){
        if(string.IsNullOrEmpty(id))return false;
        if(unlockedAfter.TryGetValue(id,out int level))return save.cleared>level;
        return data.people[i].styles.Any(s=>data.Art(i,s)==id&&save.Available(i,s));
    }
    // The first 12 cells are the original night/day paintings. The next
    // 18 are individually illustrated locations in two more sheets.
    static readonly int[] Gardens={6,7,2,0,3,12,13,14,15,16,17,18,19,20,1,21,22,9,4,23,24,25,26,5,27,28,29};
    // Use separate character papers as the backdrop, overlaid with the
    // matching painted scenery. Only the visible paper lives in memory.
    Material gardenDepth;
    string SceneCell(int who,bool day,out Rect cell){
        int index=Gardens[who];
        if(day){if(who==2)index=8;if(who==18)index=10;if(who==23)index=11;}
        if(route=="Table"&&sheet=="win"&&who==0)index=0;
        int rows=index<12?2:3;
        string key=index<6?"nightGarden":index<12?"dayGarden":index<21?"eastGarden":"westGarden";
        cell=Grow(Cell(index<12?index%6:(index-12)%9,3,rows),-.004f);
        return key;
    }
    void Garden(int who,bool day=false,float shade=.17f){
        var area=layout.screen;
        string key=SceneCell(who,day,out var cell);
        var tex=Art(key);
        float aspect=tex.width*cell.width/(tex.height*cell.height);
        float height=Mathf.Max(area.height,area.width/aspect);
        var skyLayer=Pic(key,Box(area.center.x,area.center.y,height*aspect,height),uv:cell);
        bool onBoard=route=="Table"&&sheet!="win";
        if(onBoard){
            if(!peeking){
                if(!gardenDepth)gardenDepth=new Material(Resources.Load<Shader>("LuinStage"));
                gardenDepth.SetFloat("_Depth",(layout.board.yMin-area.y)/area.height);
                float visible=cell.height*area.height/height;
                gardenDepth.SetVector("_VisibleUV",new Vector4(cell.center.y+visible*.5f,visible,0,0));
                gardenDepth.SetFloat("_Blur",0);
                skyLayer.material=gardenDepth;
            }
            return;
        }
        var paper=Art("paper"+who);float ratio=paper.width/(float)paper.height;
        height=Mathf.Max(area.height,area.width/ratio);
        var paperLayer=Pic("paper"+who,Box(area.center.x,area.center.y,height*ratio,height),Fade(White,.32f));
        if(!peeking){
            if(!gardenDepth)gardenDepth=new Material(Resources.Load<Shader>("LuinStage"));
            gardenDepth.SetFloat("_Depth",0);gardenDepth.SetFloat("_Blur",2.05f);
            skyLayer.material=paperLayer.material=gardenDepth;
        }
        Fill(area,Fade(Deep,shade));
    }
    void PrintFigure(string id,int who,Rect bounds,bool locked){
        var p=portraits.FirstOrDefault(t=>t.id==id);
        if(p==null){
            var person=data.people[who];
            int style=person.styles.First(s=>data.Art(who,s)==id);
            var raw=Art(id);
            var figure=Pic(id,Fit(bounds,raw.width/(float)raw.height));
            AnimateOriginal(figure,who,style,false,locked);
            if(save.motion)anim.Add(t=>gaze=Vector2.Lerp(gaze,t-lastContact<1.8f?pointerAim:
                new Vector2(.58f*Mathf.Sin(t*.91f),.5f*Mathf.Cos(t*.87f)),.13f));
        }else{
            var r=Fit(bounds,p.width/(float)p.height);
            var image=Pic(Preview(id),r,locked?Deep:White);
            if(!locked){Load(p);if(fullRes&&fullRes.name==id)image.texture=fullRes;}
            Float(image,2.1f,1.12f);
        }
    }
    float PrintButtonY=>Mathf.Min(725-layout.RewardLift,layout.Bottom-48);
    void DrawPortraitCard(bool reward){
        taps.Clear();
        int level=reward?play.level:focusLevel;
        var cfg=data.levels[level];var drop=printBook.levels[level];
        bool debut=reward&&play.firstClear&&data.people[cfg.fairy].unlock==level;
        bool moon=reward&&!debut;
        int count=reward?1+drop.bonus.Length:1;
        printIndex=reward?Mathf.Clamp(printIndex,0,count-1):0;
        string id=reward?(printIndex==0?drop.id:drop.bonus[printIndex-1]):
            data.Art(cfg.fairy,cfg.style<0?save.wearing[cfg.fairy]:cfg.style);
        int who=portraits.FirstOrDefault(p=>p.id==id)?.who??cfg.fairy;
        var person=data.people[who];
        float top=layout.Top,bottom=layout.Bottom;
        float action=PrintButtonY;
        float gift=action-55;
        float stageTop=top+(debut?108:70),stageBottom=gift-(moon?72:28);
        float height=stageBottom-stageTop;
        var rect=Box(195,(stageTop+stageBottom)*.5f,Mathf.Min(layout.content.width-56,height*.69f),height);
        if(moon){
            Fill(layout.screen,Col(0xfffaf0));
            Pic("moonWash",layout.screen);
            bool fresh=play.firstClear&&unlockedAfter.TryGetValue(id,out int at)&&at==level;
            Label(fresh?L("新留影","New portrait"):L("留影","Portrait"),top+34,17,Ink);
            Pic(null,Grow(rect,7),Col(0x8fabc4,.23f),21,true);
            Pic(null,Grow(rect,5),White,20,true);
            Pic("paper"+who,rect,White,18,true);
            Pic("arch",Grow(rect,6),Fade(White,.75f));
            PrintFigure(id,who,Grow(rect,-9),false);
            Label(person.name,stageBottom+35,31,Ink);
        }else{
            Garden(who);
            Pic("dusk",layout.screen);
            Sparkles(16);
            if(debut){
                Label(L("初次相遇","New companion"),top+27,14,Gold);
                Txt(person.name,Box(195,top+70,350,62),44,Cream).fontStyle=FontStyle.BoldAndItalic;
            }else Label(person.name,top+36,29);
            PrintFigure(id,who,Box(195,rect.center.y,layout.content.width-28,rect.height),!reward&&level>=save.cleared);
        }
        if(!reward){
            PearlButton(31,layout.Right-36,top+36,46,()=>Overlay(""));
            Label(L("第 "+Number(level)+" 关","Level "+Number(level)),gift-2,16);
            Btn(ResumeAt(level)!=null?L("继续","Resume"):L("开始","Play"),195,action,176,()=>StartCampaign(level),true,51);
            return;
        }
        Zone(rect,()=>{if(save.sound){voice.clip=Resources.Load<AudioClip>("Voices/v"+who+"_"+line);voice.Play();line=(line+1)%3;}});
        if(count>1){
            Btn("‹",layout.Left+33,rect.center.y,46,()=>{printIndex=(printIndex+count-1)%count;dirty=true;});
            Btn("›",layout.Right-33,rect.center.y,46,()=>{printIndex=(printIndex+1)%count;dirty=true;});
            Txt((printIndex+1)+" / "+count,Box(layout.Right-52,top+34,78,23),14,Ink);
        }
        bool offer=play.firstClear&&CanOffer(VideoPlacement.ExtraShards);
        var ink=moon?Ink:Cream;
        if(play.firstClear){
            float sx=offer?74:195;
            Pearl(13,Box(sx-22,gift,29,29));
            Txt(play.doubled?"+6":"+3",Box(sx+13,gift,45,29),17,ink);
            if(offer)Btn(L("看视频再领 3 碎片","Watch video · +3 shards"),235,gift,208,()=>Watch(VideoPlacement.ExtraShards),true,38);
        }else Label(new string('★',Math.Max(1,save.stars[level])),gift,17,ink);
        Btn(L("地图","Map"),119,action,111,OpenMap);
        Btn(level==287?L("返回地图","Return"):L("下一关","Next"),252,action,138,NextPuzzle,true,48);
        if(play.dailyBonus)Label(L("每日首胜  +3 碎片","Daily Bloom  +3 shards"),action+37,12,ink);
    }
}
}
