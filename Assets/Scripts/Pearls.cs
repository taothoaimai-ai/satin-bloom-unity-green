// Shared rounded artwork, tool states and optional shard themes.
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace SatinBloom {
public partial class BloomGame {
    int Theme=>Mathf.Clamp(save.theme,0,3);
    static readonly int[] Faces={0xe9f9ff,0xffeddc,0xfff6dc,0xf3f2ff};
    static readonly int[] Accents={0x246880,0xa55061,0x356854,0x535886};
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
        Fill(Grow(shadow,1.5f),Col(0x0c2242,.16f),radius+1.5f);
        Fill(shadow,Col(0x12293f,.21f),radius);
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
        Backdrop();Header(L("主题","Themes"),L("碎片  ","Shards  ")+save.shards.Sum());
        float top=layout.Top+108,h=(layout.content.height-231)/4;
        for(int k=0;k<4;k++){
            int i=k;var y=top+(k+.5f)*h;
            var r=Box(195,y,340,h-12);
            SoftControl(r,23,Col(Faces[i]));
            for(int n=0;n<3;n++)Pearl(6+n,Box(73+36*n,y,32,32),k);
            Txt(ThemeName(i),Box(259,y-13,181,31),16,Ink);
            Txt(Theme==i?L("使用中","Active"):ThemeOwned(i)?L("使用","Use"):L("兑换 · 30 碎片","Unlock · 30 shards"),Box(259,y+14,175,25),13,Col(Accents[i]));
            Zone(r,()=>{
                if(ThemeOwned(i)){save.theme=i;previewTheme=-1;Commit();dirty=true;}
                else if(save.shards.Sum()<ThemePrice)Notice(L("碎片还不够","Collect more shards"));
                else {previewTheme=i;dirty=true;}
            });
        }
        Btn(L("返回","Back"),195,layout.buttons,170,Back,true);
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
