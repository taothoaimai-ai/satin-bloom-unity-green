// Shared rounded artwork, tool states and optional shard themes.
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace SatinBloom {
public partial class BloomGame {
    static readonly string[] ChapterNames={"晨曦","月湖","珊瑚海岸","兰花群岛","金色时光","水晶谷","星陨","冬日玫瑰","云上宫殿","四季春","天鹅绒夜空","珍珠湾"};
    string ChapterName(int n)=>ChapterNames[n];
    int Theme=>Mathf.Clamp(save.theme,0,3);
    static readonly int[] Faces={0xecfaff,0xffe9e7,0xfff4d9,0xf3edff};
    static readonly int[] Accents={0x216984,0xae395c,0x516d36,0x695680};
    static readonly int[] Buttons={0xade1f4,0xffbbbd,0xf7cc81,0xcdd2ff};
    Color PearlFace=>Col(Faces[Theme]);
    Color PearlAccent=>Col(Accents[Theme]);
    Color PearlAction=>Col(Buttons[Theme]);
    RawImage Pearl(int ix,Rect r,int theme=-1,bool on=true){
        if(theme<0)theme=Theme;
        var c=pearlGrids[theme].cells;
        int k=ix*4;
        float x=c[k],y=c[k+1],w=c[k+2],h=c[k+3];
        return Pic("pearl"+theme,Fit(r,w/h),on?White:Col(0x90a0af,.64f),uv:new Rect(x/1254,1-(y+h)/1254,w/1254,h/1254));
    }
    void SoftControl(Rect r,float radius,Color face){
        var shadow=r;shadow.y+=3.1f;
        Fill(Grow(shadow,1.5f),Col(0x143655,.074f),radius+1.5f);
        Fill(shadow,Col(0x12324c,.11f),radius);
        Fill(r,face,radius);
    }
    void PearlButton(int ix,float x,float y,float size,Action tap,bool enabled=true,int sample=-1){
        var r=Box(x,y,size,size);
        bool pressedNow=held&&!dragged&&r.Contains(origin)&&r.Contains(pressAt);
        if(pressedNow){r=Grow(r,-1.7f);r.y+=2;}
        SoftControl(r,size*.32f,pressedNow?PearlAction:enabled?PearlFace:Col(0xc3d2dc));
        Pearl(ix,Grow(r,-size*.11f),sample,enabled);
        float touch=Mathf.Max(48,size+4);
        Zone(Box(x,y,touch,touch),tap,"icon"+ix);
    }
    int previewTheme=-1;
    string ThemeName(int k)=>L(new[]{"海燕贝母","奶油软糖","原野剪纸","雪滴白瓷"}[k],
        new[]{"Sea pearl","Cream candy","Meadow paper","Snow porcelain"}[k]);
    bool ThemeOwned(int k)=>k==0||(save.themeFlags&(1<<k))!=0;
    const int ThemePrice=30;
    void Themes(){
        Pic("pearlWash"+Theme,layout.screen);
        float head=layout.Top+48;
        PearlButton(30,layout.Left+34,head,42,Back);
        Txt(L("主题工坊","Themes"),Box(157,head-10,172,37),23,Ink,true,TextAnchor.MiddleLeft);
        Txt(L("收集碎片，解锁新主题","Collect shards to unlock"),Box(167,head+17,191,21),13,Ink,false,TextAnchor.MiddleLeft);
        float wallet=layout.Right-64;
        SoftControl(Box(wallet,head,100,41),20,PearlFace);
        Pearl(13,Box(wallet-28,head,27,27));
        Txt(save.shards.Sum().ToString(),Box(wallet+15,head,57,30),17,Ink);
        float top=layout.Top+103,h=(layout.content.height-164)/4;
        for(int k=0;k<4;k++){
            int i=k;var center=top+(k+.5f)*h;
            var r=Box(195,center,layout.content.width-42,h-13);
            Color face=Col(Faces[k]),accent=Col(Accents[k]);
            if(Theme==k)Fill(Grow(r,2),accent,24);
            SoftControl(r,22,face);
            float y=r.y+r.height*.27f;
            Pearl(15,Box(r.x+31,y,31,31),i);
            Txt(ThemeName(i),Box(r.x+130,y,162,29),18,accent,true,TextAnchor.MiddleLeft);
            float tx=r.xMax-68;
            SoftControl(Box(tx,y,105,32),16,Theme==k?Col(0xdceaf0):accent);
            bool paid=ThemeOwned(k);
            if(!paid)Pearl(13,Box(tx-33,y,22,22),k);
            Txt(Theme==k?L("使用中","Active"):paid?L("使用","Use"):L("30 兑换","30 Get"),Box(tx+(paid?0:10),y,paid?94:73,25),14,Theme==k?Ink:White);
            float side=Mathf.Min(49,r.height*.40f);
            for(int n=0;n<5;n++){
                float x=r.x+41+n*(r.width-82)/4,sy=r.y+r.height*.674f;
                SoftControl(Box(x,sy,side,side),side*.31f,n==4?accent:Color.Lerp(face,White,.45f));
                Pearl(new[]{0,6,7,8,33}[n],Box(x,sy,side*.76f,side*.76f),k);
            }
            Zone(r,()=>{
                if(ThemeOwned(i)){save.theme=i;previewTheme=-1;Commit();dirty=true;}
                else if(save.shards.Sum()<ThemePrice)Notice(L("碎片还不够","Collect more shards"));
                else {previewTheme=i;dirty=true;}
            });
        }
        Label(L("主题只改变界面外观，保留当前牌局。","Themes keep your game progress."),layout.Bottom-30,13,Ink);
        if(previewTheme<0)return;
        taps.Clear();Fill(layout.screen,Col(0x10203b,.75f));Panel(Box(195,422,351,233));
        Label(ThemeName(previewTheme),362,23);
        Label(L("用 30 个角色碎片兑换此主题？","Use 30 character shards?"),412,15);
        Btn(L("取消","Cancel"),113,483,136,()=>{previewTheme=-1;dirty=true;});
        Btn(L("兑换","Unlock"),269,483,136,()=>{
            int k=previewTheme;previewTheme=-1;dirty=true;
            if(k<=0||ThemeOwned(k)||save.shards.Sum()<ThemePrice)return;
            for(int n=0;n<ThemePrice;n++)save.shards[Array.IndexOf(save.shards,save.shards.Max())]--;
            save.themeFlags|=1<<k;save.theme=k;Commit();
        },true);
    }
}
}
