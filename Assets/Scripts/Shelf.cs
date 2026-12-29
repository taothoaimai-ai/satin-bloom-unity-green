// [INPUT]: CanvasKit、Profile 与双语政策。
// [OUTPUT]: 随安全区排布的标题、首次引导入口、设置、隐私政策与画册索引。
// [POS]: 游戏运行时中的Shelf。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SatinBloom {
public partial class BloomGame {
    void Title(){
        Backdrop("introSky",0);
        Sparkles(24);
        float ht=layout.content.height;
        float logo=layout.Top+Mathf.Min(117,ht*.139f),enter=layout.Bottom-133;
        float fanY=(logo+enter)*.5f+9,fanH=Mathf.Min(ht-286,450);
        var fanBox=Box(195,fanY,fanH*390/450,fanH);
        Pic("wordmark",Box(195,logo,380,126.67f));
        var fan=Pic("fan",fanBox);Float(fan,5,1.35f);
        Zone(Box(195,fanY+8,fanBox.width*.93f,fanH*.827f),GoShelf,"fan");
        Pic("enter",Box(195,enter,390,200));Zone(Box(195,enter,332,90),EnterGarden,"enter");
        Medallion("settings",346,layout.buttons,()=>Go("Settings"),42);
        Btn(L("画册","Album"),77,layout.buttons+2,88,GoShelf,false,37);
        Btn(L("我的收藏","Favorites"),195,layout.buttons+3,144,()=>{
            save.favoritesOnly=true;save.shelfPage=0;Go("Collection");
        },false,37);
    }
    void Header(string heading,string sub){
        Medallion("atlasMap",layout.Left+36,layout.Top+47,Back,43);
        Txt(heading,Box(195,layout.Top+38,250,36),25,PearlInk);
        Txt(sub,Box(195,layout.Top+67,244,23),13,PearlDim,false);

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
                Shadow(knob,10.5f*u,3*u,u,Col(0x512231,.18f));Fill(knob,White,10.5f*u);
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
        lookPage=0;save.person=i;save.shelfPage=Math.Max(0,Array.IndexOf(chars,i)/9);Go("Outfits");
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
        Shadow(r,16,14,6,Col(0x37203a,.14f));
        if(chosen)Fill(Grow(r,1.6f),PearlAccent,17.6f);
        Fill(r,PearlFace,16);
        var paper=new Rect(r.x+2,r.y+2,r.width-4,r.height-32);
        Pic("paper"+i,paper,Fade(White,.88f),9);
        var key=Preview(id);var tex=Art(key);
        bool locked=!save.Has(i);
        Pic(key,Fit(Grow(paper,-2),tex.width/(float)tex.height),locked?Col(0x070a1a):White);
        if(locked)Pearl(9,Box(paper.xMax-15,paper.y+15,23,23));
        Txt(caption,Box(r.center.x,r.yMax-15,r.width-5,25),14,chosen?PearlAccent:PearlInk);
        if(count>0){
            Fill(Box(r.xMax-14,r.y+14,24,20),Col(0x102e43,.88f),10);
            Txt("+"+count,Box(r.xMax-14,r.y+14,24,20),11,Gold);
        }
        if(!locked&&save.favorites.Contains(id)){Fill(Box(r.x+14,r.y+14,19,19),Deep,9.5f);Txt("♥",Box(r.x+14,r.y+14,19,19),13,Col(0xff8992));}
        for(int n=a;n<usedImages;n++)Rise(images[n],order);
        for(int n=b;n<usedText;n++)Rise(labels[n],order);
    }
    void Collection(){
        Pic("pearlWash"+Theme,layout.screen);
        var chars=Characters();int pages=Math.Max(1,(chars.Length+8)/9);
        save.shelfPage=Mathf.Clamp(save.shelfPage,0,pages-1);
        Header(save.favoritesOnly?L("我的收藏","Favorites"):L("角色画册","Fairy Wardrobe"),
            save.favoritesOnly?Enumerable.Range(0,data.people.Length).Sum(i=>Filtered(i).Length)+L(" 张收藏"," saved"):
            chars.Count(i=>save.Has(i))+" / "+data.people.Length+L(" 位角色   ·   "," fairies   ·   ")+chars.Sum(i=>Filtered(i).Length)+L(" 张留影"," portraits"));
        Medallion(save.favoritesOnly?"book":"crown",layout.Right-38,layout.Top+47,()=>{
            save.favoritesOnly=!save.favoritesOnly;save.shelfPage=0;Go("Collection");
        },42,false,save.favoritesOnly?L("全部","All"):L("收藏","Saved"));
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
    void Outfits(){
        int i=save.person;var p=data.people[i];
        Pic("pearlWash"+Theme,layout.screen);
        Header(p.name,p.title);Medallion("book",layout.Right-39,layout.Top+47,()=>Go("Collection"),43);
        var inventory=Filtered(i);int n=0;
        int pages=Math.Max(1,(inventory.Length+8)/9);lookPage=Mathf.Clamp(lookPage,0,pages-1);
        var ids=inventory.Skip(9*lookPage).Take(9).ToArray();
        int cols=ids.Length<=6?2:3;
        float w=(cols==2?155:107)*Mathf.Min(1.2f,layout.content.width/390),h=cols==2?194:195;
        int rows=(ids.Length+cols-1)/cols;
        h=Mathf.Min(h,(layout.content.height-219)/rows-12);
        foreach(string id in ids){
            int row=n/cols;int rowItems=Math.Min(cols,ids.Length-row*cols);
            var r=Box(195+(n%cols-(rowItems-1)*.5f)*(w+13),424+(row-(rows-1)*.5f)*(h+12),w,h);
            SmallCard(i,id,r,LookLabel(i,id),PickCover(i)==id,n);
            string current=id;Zone(Grow(r,3),()=>{Show(current);OpenPicture(i,current);},id);n++;
        }
        if(pages>1)Pager(()=>{lookPage=(lookPage+pages-1)%pages;dirty=true;},()=>{lookPage=(lookPage+1)%pages;dirty=true;},(lookPage+1)+" / "+pages+"  ·  "+inventory.Length+L(" 张"," prints"));
        else Pager(()=>Turn(-1),()=>Turn(1),ids.Length+L(" 张立绘"," portraits"));
    }
}
}

