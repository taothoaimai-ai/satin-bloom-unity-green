// Four stable theme slots. The second uses the original Sea Pearl atlas and colors.
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace SatinBloom {
public partial class BloomGame {
    static readonly string[] ChapterNames={"晨曦","月湖","珊瑚海岸","兰花群岛","金色时光","水晶谷","星陨","冬日玫瑰","云上宫殿","四季春","天鹅绒夜空","珍珠湾"};
    string ChapterName(int n)=>ChapterNames[n];
    int Theme=>route=="Themes"&&tryTheme>=0?tryTheme:Mathf.Clamp(save.theme,0,3);
    // Keep the paid slot and its ownership bit. Atlas zero contains the original pearl set.
    static int AtlasIndex(int theme)=>theme==1?0:theme;
    static readonly int[] Faces={0x1d5063,0xf2fcff,0xfff8e3,0xfdfaff};
    static readonly int[] Pales={0x103348,0xd6edf6,0xece1bf,0xeee7fb};
    static readonly int[] Tints={0x327382,0xdae0ff,0xd4e0ac,0xd7c9ee};
    static readonly int[] Accents={0xffe6aa,0x226884,0x4f6b3b,0x675084};
    static readonly int[] Inks={0xfff3ce,0x163e56,0x473830,0x3b3055};
    bool Classic=>Theme==0;
    Color PrimaryInk=>Classic?Walnut:White;
    Color PearlFace=>Col(Faces[Theme]);
    Color PearlGlass=>Fade(PearlFace,.89f);
    Color PearlAccent=>Col(Accents[Theme]);
    Color PearlInk=>Col(Inks[Theme]);
    Color PearlTone=>Classic?Col(0x286175):Color.Lerp(PearlFace,PearlInk,.10f);
    Color PearlDim=>Classic?Col(0xbad7db):Color.Lerp(PearlFace,PearlInk,.72f);
    Color PearlAction=>Col(Pales[Theme]);
    readonly System.Collections.Generic.Dictionary<Vector4,Material> casts=new System.Collections.Generic.Dictionary<Vector4,Material>();
    void Shadow(Rect r,float radius,float blur,float offset,Color shade,bool arch=false){
        float pad=blur*1.06f;
        var key=new Vector4((arch?-1:1)*r.width/r.height,radius/r.height,blur/r.height,pad/r.height);
        if(!casts.TryGetValue(key,out var cast)){
            cast=new Material(shader);cast.SetVector("_Cast",key);casts.Add(key,cast);
        }
        r.y+=offset;Pic(null,Grow(r,pad),shade).material=cast;
    }
    void IconSurface(Rect r,Color color,int sample=-1){
        bool classic=(sample<0?Theme:sample)==0;
        float u=layout.Unit,rad=classic?r.height*.5f:Mathf.Min(r.height*.34f,16*u);
        Shadow(r,rad,classic?6*u:10*u,classic?3*u:5*u,classic?Fade(Deep,.44f):Col(0x491020,.118f));
        if(classic)Enamel(r,rad,color,color==Col(Accents[0])?Finish.Ivory:Finish.Lens);
        else Fill(r,color,rad);
    }
    RawImage Pearl(int ix,Rect r,int theme=-1,bool on=true)=>Illustration(ix,r,theme<0?Theme:theme,on);
    void SoftControl(Rect r,float radius,Color face){
        float u=layout.Unit;
        Shadow(r,radius,(Classic?8:14)*u,(Classic?4:6)*u,Classic?Col(0x061f32,.38f):Col(0x37203a,.141f));
        if(Classic)Enamel(r,radius,face,face.r>.8f?Finish.Ivory:Finish.Enamel);
        else Fill(r,face,radius);
    }
    void PearlButton(int ix,float x,float y,float size,Action tap,bool enabled=true,int sample=-1,bool bubble=false){
        var r=Box(x,y,size,size);
        bool pressedNow=held&&!dragged&&r.Contains(origin)&&r.Contains(pressAt);
        if(pressedNow){r=Grow(r,-1.7f);r.y+=2;}
        bool art=(sample<0?Theme:sample)==0;
        if(!bubble&&art&&enabled&&(ix==30||ix==31||ix==3))RoundButton(ix,r);
        else{
            if(bubble&&art)HomeBubble(r,r.width*.5f,pressedNow?PearlAction:PearlFace);
            else IconSurface(r,pressedNow?PearlAction:enabled?PearlFace:PearlTone,sample);
            float margin=art?(ix==8?.044f:.069f):.135f;
            Pearl(ix,Grow(r,-size*margin),sample,enabled);
        }
        float touch=Mathf.Max(48,size+4);
        Zone(Box(x,y,touch,touch),tap,"icon"+ix);
    }
    int previewTheme=-1;
    string ThemeName(int k)=>L(new[]{"碧海鎏金","海盐贝母","原野剪纸","雪滴白瓷"}[k],
        new[]{"Gilded Tide","Sea Pearl","Meadow paper","Snow porcelain"}[k]);
    bool ThemeOwned(int k)=>k==0||(save.themeFlags&(1<<k))!=0;
    const int ThemePrice=30;
    int tryTheme=-1;
    void ChooseTheme(int i){
        if(ThemeOwned(i)){save.theme=i;tryTheme=-1;Commit();}
        else if(save.shards.Sum()<ThemePrice)Notice(L("钻石不足","Not enough diamonds"));
        else previewTheme=i;
        dirty=true;
    }
    void Themes(){
        float u=layout.Unit,head=layout.Y(50.5f),left=layout.X(19);
        if(tryTheme>=0){
            // Render the live home with a temporary palette. Do not allow
            // the sample controls to start a game or change player data.
            DrawMap();taps.Clear();
            float y=layout.BarY;
            SoftControl(Box(195,y,layout.content.width-36*u,75*u),26*u,PearlFace);
            Btn("‹",layout.Left+53.5f*u,y,49*u,()=>{tryTheme=(tryTheme+3)%4;dirty=true;},false,48*u);
            Btn("›",layout.Right-53.5f*u,y,49*u,()=>{tryTheme=(tryTheme+1)%4;dirty=true;},false,48*u);
            string action=ThemeOwned(tryTheme)?(tryTheme==save.theme?L("使用中","Active"):L("使用","Apply")):L("30 兑换","Unlock · 30");
            Txt(ThemeName(tryTheme),Box(195,y-19*u,178*u,29*u),17*u,PearlInk);
            Btn(action,195,y+13*u,162*u,()=>ChooseTheme(tryTheme),true,36*u);
            PearlButton(30,layout.Left+41*u,layout.MapRow(0),48*u,Back);
            if(previewTheme>=0)ConfirmTheme();
            return;
        }
        Pic("pearlWash"+Theme,layout.screen);
        Txt(L("主题工坊","Themes"),new Rect(left,head-19*u,201*u,38*u),24*u,PearlInk,true,TextAnchor.MiddleLeft);
        Zone(new Rect(left,head-27*u,192*u,54*u),Back);
        float wallet=layout.X(341)-42*u;
        SoftControl(Box(wallet,head,84*u,42*u),18*u,PearlFace);
        Pearl(13,Box(wallet-16*u,head,26*u,26*u));
        Txt(save.shards.Sum().ToString(),Box(wallet+16*u,head,44*u,30*u),19*u,PearlInk);
        for(int k=0;k<4;k++){
            int i=k;
            float center=layout.Y(166+152*k);
            float height=Mathf.Min(122*u,layout.content.height*132/754);
            var r=Box(195,center,layout.content.width*322/360,height);
            Color face=Col(Faces[k]),accent=Col(Accents[k]),ink=Col(Inks[k]);
            Shadow(r,23*u,16*u,6*u,Col(0x112e4b,.08f));
            if(Theme==k)Fill(Grow(r,2*u),accent,25*u);
            if(k==0)Enamel(r,23*u,face,Finish.Panel);
            else Pic("pearlCard"+k,r,White,23*u);
            float y=r.y+r.height*(32.5f/122),x0=r.x+17*u;
            Pearl(15,Box(x0+15*u,y,30*u,30*u),i);
            bool paid=ThemeOwned(k);
            float tw=(paid?84:100)*u,tx=r.xMax-17*u-tw*.5f;
            var name=new Rect(x0+38*u,y-15*u,tx-tw*.5f-x0-41*u,30*u);
            Txt(ThemeName(i),name,18*u,ink,true,TextAnchor.MiddleLeft);
            Fill(Box(tx,y,tw,35*u),Theme==k?PearlTone:accent,17.5f*u);
            if(!paid)Pearl(13,Box(tx-27*u,y,21*u,21*u),k);
            Txt(Theme==k?L("使用中","Active"):paid?L("使用","Use"):L("30 兑换","30 Get"),Box(tx+(paid?0:14*u),y,(paid?78:63)*u,25*u),14*u,Theme==k?ink:k==0?Walnut:White);
            float side=Mathf.Min(46*u,r.height*.39f);
            for(int n=0;n<5;n++){
                float x=x0+side/2+n*(r.width-34*u-side)/4,sy=r.y+r.height*(83f/122);
                IconSurface(Box(x,sy,side,side),n==4?accent:face,k);
                Pearl(new[]{0,6,7,8,33}[n],Box(x,sy,side*.73f,side*.73f),k);
            }
            Zone(r,()=>{tryTheme=i;dirty=true;},"theme-preview-"+i);
            Zone(Box(tx,y,tw+6*u,47*u),()=>ChooseTheme(i),"theme-action-"+i);
        }
        float foot=layout.Y(720);
        Pearl(30,Box(layout.X(31),foot,22*u,22*u));
        Zone(Box(layout.X(31),foot,50*u,46*u),Back);
        if(previewTheme>=0)ConfirmTheme();
    }
    void ConfirmTheme(){
        taps.Clear();DimBehind();Panel(Box(195,422,351,233));
        Label(ThemeName(previewTheme),362,23,PearlInk);
        Label(L("用 30 颗钻石兑换此主题？","Use 30 diamonds?"),412,15,PearlInk);
        Btn(L("取消","Cancel"),113,483,136,()=>{previewTheme=-1;dirty=true;});
        Btn(L("兑换","Unlock"),269,483,136,()=>{
            int k=previewTheme;previewTheme=-1;dirty=true;
            if(k<=0||ThemeOwned(k)||save.shards.Sum()<ThemePrice)return;
            for(int n=0;n<ThemePrice;n++)save.shards[Array.IndexOf(save.shards,save.shards.Max())]--;
            save.themeFlags|=1<<k;save.theme=k;tryTheme=-1;Commit();
        },true);
    }
}
}
