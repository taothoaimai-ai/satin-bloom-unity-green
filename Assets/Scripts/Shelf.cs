// [INPUT]: CanvasKit、Profile 与双语政策。
// [OUTPUT]: 随安全区排布的青金标题、首次引导入口、设置、隐私政策与无计数的画册索引。
// [POS]: 游戏运行时中的Shelf。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SatinBloom {
public partial class BloomGame {
    bool warming;
    float loaded;
    string resumePage;
    readonly HashSet<string> warmArt=new HashSet<string>();
    float EnterY=>layout.Bottom-Mathf.Min(133,layout.content.height*.16f);
    void Title(){
        Pic("pearlWash"+Theme,layout.screen);
        // The illustration is decorative. The single primary control owns the tap.
        float ht=layout.content.height;
        float logo=layout.Top+ht*.146f,enter=EnterY;
        float fanY=(logo+enter)*.5f,fanH=Mathf.Min(ht*.544f,layout.content.width*1.13f);
        var fanBox=Box(195,fanY,fanH*390/450,fanH);
        Txt("Satin Bloom",Box(195,logo,layout.content.width-28,80),48,PearlInk).fontStyle=FontStyle.BoldAndItalic;
        var fan=Pic("fan",fanBox);
        Float(fan,4,1.35f);
        if(!warming){
            var button=Box(195,enter,230,58);
            SoftControl(button,29,PearlAccent);
            Txt("Come Closer",button,22,PrimaryInk);
            Zone(button,StartLoading,"enter");
            return;
        }
        var track=Box(195,enter,250,18);
        SoftControl(track,9,PearlFace);
        Fill(Grow(track,-3),PearlTone,6);
        var fill=Fill(Grow(track,-3),PearlAccent,6);
        var amount=Txt("0%",Box(195,enter+33,130,32),16,PearlInk);
        int last=-1;
        anim.Add(t=>{
            int percent=Mathf.FloorToInt(loaded*100);
            if(last==percent)return;
            last=percent;amount.text=percent+"%";
            float length=Mathf.Max(12,244*loaded);
            fill.rectTransform.sizeDelta=new Vector2(length,12);
            fill.rectTransform.anchoredPosition=new Vector2(195-122+length*.5f,-enter);
            fill.enabled=percent>0;
        });
    }
    void StartLoading(){
        if(warming||route!="Title")return;
        CancelTouch();warming=true;loaded=0;dirty=true;
        StartCoroutine(PrepareGarden());
    }
    System.Collections.IEnumerator PrepareGarden(){
        yield return null;
        var cfg=data.levels[MapLevel];
        int who=cfg.fairy,style=cfg.style;
        if(style<0||!save.Available(who,style))style=save.wearing[who];
        var keys=new List<string>{"pearl"+AtlasIndex(Theme),"Board/tile","diamond","guideIcons",SceneCell(who,true,out _),
            data.Art(who,style),"mini"+who,"Board/key","frost"};
        if(Classic)keys.AddRange(new[]{"icons","charms","undo","Board/empty","Board/deck","Board/counters","Board/plate"+who,"Board/rack5","Board/rack6","Board/back","Board/cog"});
        if(FirstVisit||resumePage=="Guide")keys.AddRange(new[]{"vale","guide","Board/sprigs","porcelain"});
        foreach(int face in LuinMotion.Order.Concat(data.people[who].tiles).Distinct().Take(16))
            keys.Add("tile"+face);
        if(resumePage=="Collection"||resumePage=="Outfits"){
            foreach(int index in Characters().Skip(save.shelfPage*9).Take(9)){
                keys.Add("paper"+index);keys.Add(Preview(PickCover(index)));
            }
        }
        keys=keys.Distinct().ToList();
        warmArt.Clear();
        // Decode one asset at a time, keeping the first board hot across tutorial redraws.
        // Streaming portraits are requested only when a player opens one.
        int done=0;
        foreach(string key in keys){
            warmArt.Add(key);
            Art(key);loaded=++done/(float)(keys.Count+1);
            yield return null;
        }
        InitCardArt();
        loaded=1;
        yield return null;
        warmArt.RemoveWhere(k=>k.StartsWith("paper")||k.StartsWith("Thumbs/"));
        warming=false;
        var dst=resumePage;resumePage=null;
        if(dst=="Guide")BeginGuide(true);
        else if(dst=="Table"&&play!=null)Go("Table");
        else if(dst=="Collection"||dst=="Outfits")Go(dst);
        else EnterGarden();
    }
    void Header(string heading,string sub=null){
        Medallion("atlasMap",layout.Left+36,layout.Top+47,Back,43);
        Txt(heading,Box(195,layout.Top+(sub==null?47:38),250,36),25,PearlInk);
        if(sub!=null)Txt(sub,Box(195,layout.Top+67,244,23),13,PearlDim,false);

    }
    void Settings(){
        if(settingsFromMap)DrawMap();else Title();
        PearlMenu(3,L("设置","Settings"),500,Back);
        float u=layout.Unit;
        for(int i=0;i<5;i++){
            int row=i;
            float y=MenuY(226+50*i);
            Pearl(i==0?24:i==1?25:i==2?15:i==3?26:18,Box(MenuX(68),y,33*u,33*u));
            Txt(i==0?L("音效","Sound"):i==1?L("音乐","Music"):i==2?L("动效","Animation"):i==3?L("震动","Haptics"):L("语言","Language"),
                Box(MenuX(150),y,114*u,29*u),16*u,PearlInk,false,TextAnchor.MiddleLeft);
            if(i<4){
                bool on=i==0?save.sound:i==1?!save.musicOff:i==2?save.motion:!save.hapticsOff;
                Fill(Box(MenuX(281.5f),y,55*u,29*u),on?PearlAccent:Color.Lerp(PearlFace,PearlInk,.24f),14.5f*u);
                var knob=Box(MenuX(on?294.5f:268.5f),y,21*u,21*u);
                Shadow(knob,10.5f*u,3*u,u,Col(0x512231,.18f));Fill(knob,Classic&&on?Deep:White,10.5f*u);
            }else Txt(L("简体中文　›","English   ›"),Box(MenuX(255),y,108*u,28*u),16*u,PearlInk,false,TextAnchor.MiddleRight);
            Zone(Box(195,y,258*u,51*u),()=>{
                if(row==0)save.sound=!save.sound;
                else if(row==1)save.musicOff=!save.musicOff;
                else if(row==2)save.motion=!save.motion;
                else if(row==3){save.hapticsOff=!save.hapticsOff;ComboHaptic();}
                else save.chinese=!save.chinese;
                Commit();dirty=true;
            },"setting-"+row);
        }
        MenuButton(15,L("主题","Themes"),112.5f,489,()=>{previewTheme=-1;Go("Themes");});
        MenuButton(23,L("隐私政策","Privacy Policy"),247.5f,489,()=>Go("Privacy"));
        MenuButton(32,L("完成","Done"),180,557,Back,true);
    }
    void Privacy(){
        Pic("pearlWash"+Theme,layout.screen);
        Header(L("隐私政策","Privacy Policy"),"Satin Bloom  ·  DugaXazy Gamez");
        var pane=layout.PrivacyPane;
        Panel(pane);
        var policy=Resources.Load<TextAsset>("Legal/privacy-"+L("zh","en"));
        Txt(policy.text.Trim(),Box(195,pane.center.y-26,324,pane.height-92),16,PearlInk,false,TextAnchor.MiddleLeft);
        Label("muradziczac112@gmail.com",pane.yMax-42,16,PearlAccent);
        float actions=layout.PrivacyActions;
        Btn(L("在线政策","View online"),108,actions,158,()=>Application.OpenURL(
            "https://dugaxazy-gamez.pages.dev/satin-bloom/privacy/"+L("?lang=zh","")));
        Btn(L("返回","Back"),282,actions,138,Back,true);
    }
    bool ValidId(int i,string id)=>!string.IsNullOrEmpty(id)&&LookIds(i).Contains(id)&&OwnPrint(i,id);
    string[] LookIds(int i)=>Group(i).Select(t=>t.id).Concat(data.people[i].styles.Select(s=>data.Art(i,s))).ToArray();
    // Original, Lace and Silk are different cuts on each character.
    // Match them to the same scale as the individual album photos.
    static readonly int[,] Wardrobe={
        {2,2,3},{3,2,2},{3,4,3},{2,3,3},{4,4,2},{2,2,3},{2,1,3},
        {2,2,2},{2,2,3},{0,0,0},{3,2,2},{2,2,2},{3,2,4},{1,2,4},
        {3,2,3},{3,3,4},{3,2,3},{3,2,3},{2,2,3},{4,2,3},{3,2,4},
        {2,2,3},{4,2,3},{3,2,3},{2,2,3},{3,2,3},{3,2,3}
    };
    Dictionary<string,int> printRanks;
    void IndexPrints(){
        printRanks=portraits.ToDictionary(p=>p.id,p=>p.rank);
        for(int i=0;i<data.people.Length;i++){
            printRanks["hero"+i]=Wardrobe[i,0];
            printRanks["lace"+i]=Wardrobe[i,1];
            printRanks["silk"+i]=Wardrobe[i,2];
        }
        printRanks["look0"]=1;printRanks["look1"]=2;
        printRanks["gala0"]=2;printRanks["gala1"]=2;printRanks["gala11"]=3;
    }
    int PrintRank(string id)=>printRanks[id];
    string[] Filtered(int i){
        var ids=LookIds(i).Where(id=>OwnPrint(i,id)&&(!save.favoritesOnly||save.favorites.Contains(id)));
        return i==9?ids.ToArray():ids.OrderBy(PrintRank).ToArray();
    }
    int[] Characters()=>Enumerable.Range(0,data.people.Length).Where(i=>!save.favoritesOnly||Filtered(i).Length>0).ToArray();
    string Preview(string id)=>portraits.Any(t=>t.id==id)?"Thumbs/"+id:id;
    string PickCover(int i){
        var items=Filtered(i);
        if(items.Contains(Preferred(i)))return Preferred(i);
        var original=data.Art(i,0);
        return items.Contains(original)?original:items.FirstOrDefault()??original;
    }
    void PersonAt(int i){
        var chars=Characters();
        if(save.favoritesOnly&&!chars.Contains(i)){if(chars.Length==0){Go("Collection");return;}i=chars[direction>0?0:chars.Length-1];}
        if(!save.Has(i)){PreviewFromShelf(i);return;}
        save.person=i;save.portraitId=PickCover(i);deckOffset=0;line=0;save.shelfPage=Math.Max(0,Array.IndexOf(chars,i)/9);Go("Outfits");
    }
    void Page(int d){
        int n=Math.Max(1,(Characters().Length+8)/9);
        save.shelfPage=(save.shelfPage+d+n)%n;Go("Collection");
    }
    void Pager(Action older,Action newer,string info){
        Btn("‹",61,layout.buttons,74,older,false,44);
        Label(info,layout.buttons,16,PearlInk);
        Btn("›",329,layout.buttons,74,newer,false,44);
    }
    void Rise(Graphic g,int order){
        if(!save.motion)return;
        var tr=g.rectTransform;var pos=tr.anchoredPosition;
        float start=since+order*.022f;
        anim.Add(t=>{float x=Mathf.Clamp01((t-start)/.36f);var d=(1-x)*(1-x)*(1-x);
            tr.anchoredPosition=pos+new Vector2(direction*36,-19)*d;});
    }
    void SmallCard(int i,string id,Rect r,string caption,bool chosen,int order,int count=0){
        var a=usedImages;var b=usedText;
        Shadow(r,16,chosen?15:11,chosen?7:5,Fade(Deep,Classic?.47f:.26f),true);
        if(chosen)Pic(null,Grow(r,2.2f),PearlAccent,18.2f,true);
        var baseTone=Classic?(chosen?Col(0x246b78):Col(0x103347)):PearlFace;
        Pic(null,r,baseTone,16,true);
        var paper=new Rect(r.x,r.y,r.width,r.height-30);
        Pic("paper"+i,paper,White,10,true);
        var key=Preview(id);var tex=Art(key);
        bool locked=!save.Has(i);
        Pic(key,paper,locked?Col(0x101c34):White).material=CardSurface(order+10,paper,10,tex.width/(float)tex.height);
        Txt(caption,Box(r.center.x,r.yMax-15,r.width-5,25),14,chosen?PearlAccent:PearlInk);
        float tagY=paper.yMax-13;
        RaritySeal(i,paper.x+20,paper.yMax-19,36);
        if(locked)Pearl(9,Box(paper.xMax-14,tagY-1,23,23));
        else if(count>0){
            float width=count>9?32:26;
            var tag=Box(paper.xMax-3-width/2,tagY,width,20);
            Fill(tag,Fade(Classic?Deep:PearlInk,.94f),10);
            Txt("+"+count,tag,11,White);
        }
        if(!locked&&save.favorites.Contains(id))Pearl(12,Box(paper.x+18,tagY-35,23,23));
        for(int n=a;n<usedImages;n++)Rise(images[n],order);
        for(int n=b;n<usedText;n++)Rise(labels[n],order);
    }
    void Collection(){
        Pic("pearlWash"+Theme,layout.screen);
        var chars=Characters();int pages=Math.Max(1,(chars.Length+8)/9);
        save.shelfPage=Mathf.Clamp(save.shelfPage,0,pages-1);
        Header(save.favoritesOnly?L("我的收藏","Favorites"):L("角色画册","Fairy Wardrobe"));
        FavoriteControl(layout.Right-38,layout.Top+47,save.favoritesOnly,()=>{
            save.favoritesOnly=!save.favoritesOnly;save.shelfPage=0;Go("Collection");
        },true);
        int n=0;
        foreach(int i in chars.Skip(9*save.shelfPage).Take(9)){
            float step=(layout.content.height-205)/3;
            float width=Mathf.Min(136,(layout.content.width-60)/3);
            var r=Box(195+(width+11)*(n%3-1),layout.Top+110.5f+step*(n/3+.5f),width,step-14);
            SmallCard(i,PickCover(i),r,data.people[i].name,i==save.person,n,Math.Max(0,Filtered(i).Length-1));
            int who=i;Zone(Grow(r,3),()=>PersonAt(who),data.people[i].name);n++;
        }
        if(chars.Length==0){
            NamePlate(0,195,315);
            Label(L("还没有收藏的立绘","No favorites yet"),406,20,PearlInk);
            Btn(L("浏览全部角色","Browse all"),195,488,192,()=>{save.favoritesOnly=false;Go("Collection");},true);return;
        }
        Pager(()=>Page(-1),()=>Page(1),(save.shelfPage+1)+"  /  "+pages);
    }
    string LookLabel(int i,string id){
        int idx=Array.IndexOf(LookIds(i),id);
        if(idx<Group(i).Length)return L("自选 ","Portrait ")+(idx+1).ToString("00");
        return data.people[i].OutfitName(data.people[i].styles[idx-Group(i).Length]);
    }

}
}

