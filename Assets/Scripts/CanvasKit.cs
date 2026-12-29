// [INPUT]: uGUI、Lora 和 Art 图集。
// [OUTPUT]: 全屏背景、按主题独立缓存的瓷牌、青金控件复用与按钮触摸区域。
// [POS]: 游戏运行时中的CanvasKit。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace SatinBloom {
public partial class BloomGame : MonoBehaviour {
    const float W=390,H=844;
    static readonly Color White=Color.white, Cream=Col(0xfff4d8), Gold=Col(0xffd98b), Deep=Col(0x0d334a), Ink=Col(0x113849), Sea=Col(0x24536a);
    static Color Col(int c,float a=1)=>new Color(((c>>16)&255)/255f,((c>>8)&255)/255f,(c&255)/255f,a);
    static Color Fade(Color c,float alpha)=>new Color(c.r,c.g,c.b,alpha);
    RectTransform root;
    Font face,alt,regular;
    Shader shader;
    int usedImages,usedText;
    float scale;
    Rect prevSafe;
    readonly List<RawImage> images=new List<RawImage>();
    readonly List<Text> labels=new List<Text>();
    readonly Dictionary<string,Texture2D> cache=new Dictionary<string,Texture2D>();
    readonly HashSet<string> shown=new HashSet<string>();
    readonly Dictionary<Vector4,Material> paints=new Dictionary<Vector4,Material>();
    readonly List<Action<float>> anim=new List<Action<float>>();
    readonly List<(Rect rect,Action action,string key)> taps=new List<(Rect,Action,string)>();
    readonly Rect fullUV=new Rect(0,0,1,1);
    Material reveal;
    void CreateUI(){
        face=Resources.Load<Font>("Lora");
        regular=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        alt=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","Noto Sans CJK SC","Droid Sans Fallback","Arial Unicode MS","Arial"},40);
        shader=Resources.Load<Shader>("BloomUI");
        var c=new GameObject("Garden",typeof(Canvas)).GetComponent<Canvas>();
        c.renderMode=RenderMode.ScreenSpaceOverlay;
        root=new GameObject("Safe design area",typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(c.transform,false);root.anchorMin=root.anchorMax=root.pivot=Vector2.zero;root.sizeDelta=new Vector2(W,H);
        Resize();
    }
    Texture2D Wash(string key){
        if(key.StartsWith("pearl")){
            int i=key[key.Length-1]-'0';
            bool page=key.StartsWith("pearlWash"),card=key.StartsWith("pearlCard");
            var wash=new Texture2D(80,144,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,name=key};
            var hi=Col(Faces[i]);var mid=Col(Pales[i]);var lo=Col(Tints[i]);
            // Project along the 155° page / 135° row gradient from the CSS.
            float weight=page?.182f:card?.725f:.34f;
            for(int y=0;y<144;y++)for(int x=0;x<80;x++){
                float v=weight*x/79f+(1-weight)*(1-y/143f);
                if(i==0&&page){
                    float px=x/79f-.47f,py=y/143f-.77f;
                    float light=Mathf.Exp(-3.4f*px*px-5.4f*py*py);
                    wash.SetPixel(x,y,Color.Lerp(mid,lo,light*.93f));
                }else wash.SetPixel(x,y,page&&v>.7f?Color.Lerp(mid,lo,(v-.7f)/.3f):Color.Lerp(hi,mid,v/(page?.7f:1f)));
            }
            wash.Apply(false,true);cache.Add(key,wash);return wash;
        }
        var tex=new Texture2D(1,128,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,name=key};
        for(int i=0;i<128;i++){
            float y=1-i/127f;
            var c=key=="moonWash"?Color.Lerp(Col(0xfffdf8),Col(0xede7dc),y):
                  key=="dusk"?Col(0x101c34,.46f*(1-Mathf.SmoothStep(0,1,y/.33f))+.96f*Mathf.SmoothStep(0,1,(y-.39f)/.51f)):
                  Color.Lerp(Col(0x131e3d,0),Col(0x133950,.99f),Mathf.SmoothStep(0,1,y*1.45f));
            tex.SetPixel(0,i,c);
        }
        tex.Apply(false,true);cache.Add(key,tex);return tex;
    }
    Texture2D Art(string key){
        if(key==null)return Texture2D.whiteTexture;
        if(key=="porcelain")key="Board/tile";
        if(Theme==1&&key=="Board/tile")key="Board/pearlTile";
        shown.Add(key);if(cache.TryGetValue(key,out var value))return value;
        if(key=="dusk"||key=="frost"||key=="moonWash"||key.StartsWith("pearlWash")||key.StartsWith("pearlCard")||key.StartsWith("pearlSheet"))return Wash(key);
        // Cache both tile paintings separately so theme changes cannot reuse the other rim.
        var raw=Resources.Load<TextAsset>("Art/"+(key=="Board/tile"?"porcelain":key=="Board/pearlTile"?"Board/tile":key));if(!raw)throw new Exception("Missing art "+key);
        var tex=new Texture2D(2,2,TextureFormat.RGBA32,true);
        tex.name=key;tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Trilinear;tex.anisoLevel=4;tex.mipMapBias=key=="diamond"?0f:key.StartsWith("tile")||key=="Board/tile"?-.58f:-.26f;
        if(!tex.LoadImage(raw.bytes,true))throw new Exception("Texture decode "+key);
        Resources.UnloadAsset(raw);
        cache.Add(key,tex);return tex;
    }
    void StartDraw(){frontImage=frontLabel=0;usedImages=usedText=0;shown.Clear();taps.Clear();anim.Clear();dirty=false;ResetCue();}
    void EndDraw(){
        for(int i=usedImages;i<images.Count;i++)if(images[i].gameObject.activeSelf)images[i].gameObject.SetActive(false);
        for(int i=usedText;i<labels.Count;i++)if(labels[i].gameObject.activeSelf)labels[i].gameObject.SetActive(false);
        foreach(var key in cache.Keys.Where(k=>!shown.Contains(k)&&!warmArt.Contains(k)&&(cache.Count>44||k.EndsWith("Garden")||k.StartsWith("pearl")||k.StartsWith("Thumbs/")||k.StartsWith("hero")||k.StartsWith("silk")||k.StartsWith("lace")||k.StartsWith("paper")||k.StartsWith("stage"))).ToArray()){
            Destroy(cache[key]);cache.Remove(key);
        }
    }
    T Element<T>(List<T> pool,int id,Rect r) where T:Graphic {
        if(id==pool.Count){
            var obj=new GameObject(typeof(T).Name,typeof(RectTransform),typeof(CanvasRenderer),typeof(T));
            var newItem=obj.GetComponent<T>();newItem.raycastTarget=false;
            var rt=newItem.rectTransform;rt.SetParent(root,false);rt.anchorMin=rt.anchorMax=new Vector2(0,1);
            pool.Add(newItem);
        }
        var g=pool[id];g.gameObject.SetActive(true);
        var tr=g.rectTransform;tr.SetAsLastSibling();tr.sizeDelta=r.size;
        tr.anchoredPosition=new Vector2(r.center.x,-r.center.y);tr.localScale=Vector3.one;tr.localRotation=Quaternion.identity;
        return g;
    }
    static Rect Box(float cx,float cy,float w,float h)=>new Rect(cx-w/2,cy-h/2,w,h);
    static Rect Grow(Rect r,float px)=>new Rect(r.x-px,r.y-px,r.width+px*2,r.height+px*2);
    static Rect Fit(Rect r,float ratio){
        float h=Mathf.Min(r.height,r.width/ratio);return Box(r.center.x,r.center.y,h*ratio,h);
    }
    Material Surface(Rect r,float radius,bool arch,bool shine,float edge){
        if(edge<1){
            if(!reveal)reveal=new Material(shader);
            reveal.SetVector("_Shape",new Vector4(0,r.width/r.height,0,edge));return reveal;
        }
        if(radius==0&&!arch&&!shine)return null;
        var key=new Vector4(radius/r.height,r.width/r.height,arch?1:0,shine?1:0);
        if(!paints.TryGetValue(key,out var mat)){
            mat=new Material(shader);paints[key]=mat;
            mat.SetVector("_Shape",new Vector4(key.x,key.y,key.z,1));mat.SetVector("_Paint",new Vector4(key.w,0,0,0));
        }
        return mat;
    }
    RawImage Pic(string key,Rect r,Color? tint=null,float radius=0,bool arch=false,bool shine=false,float edge=1,Rect? uv=null){
        var im=Element(images,usedImages++,r);im.texture=Art(key);im.color=tint??White;
        im.material=Surface(r,radius,arch,shine,edge);im.uvRect=uv??fullUV;return im;
    }
    RawImage Fill(Rect r,Color c,float rad=0,bool shine=false)=>Pic(null,r,c,rad,false,shine);
    void Backdrop(string k="vale",float shadow=.62f){
        Scenery(k);if(shadow>0)Fill(layout.screen,Fade(Deep,shadow));
    }
    Text Txt(string s,Rect r,float size,Color? tint=null,bool bold=true,TextAnchor align=TextAnchor.MiddleCenter){
        var a=Element(labels,usedText++,r);
        bool foreign=s.Any(c=>c>=0x2e80);
        a.font=foreign&&alt?alt:s.Any(c=>!face.HasCharacter(c)&&c!='\n')?regular:face;
        a.lineSpacing=1;a.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;a.text=s;a.color=tint??Cream;
        a.fontSize=(int)(size*2);a.alignment=align;a.horizontalOverflow=HorizontalWrapMode.Wrap;
        a.verticalOverflow=VerticalWrapMode.Truncate;a.resizeTextForBestFit=true;
        a.resizeTextMaxSize=(int)(size*2);a.resizeTextMinSize=(int)Math.Max(16,size*1.25f);
        a.rectTransform.sizeDelta=r.size*2;a.rectTransform.localScale=Vector3.one*.5f;
        if(foreign&&align!=TextAnchor.UpperLeft)
            a.rectTransform.anchoredPosition+=Vector2.up*(size*.098f);
        return a;
    }
    void Label(string s,float y,float size=18,Color? c=null)=>Txt(s,Box(195,y,360,size*1.55f),size,c);
    void Float(Graphic a,float dy=4,float speed=1.6f,float phase=0){
        if(!save.motion)return;
        var rt=a.rectTransform;var origin=rt.anchoredPosition;
        anim.Add(t=>rt.anchoredPosition=origin+Vector2.up*(dy*Mathf.Sin(t*speed+phase)));
    }
    void Shimmer(Graphic a,float speed=3){
        if(!save.motion)return;var baseColor=a.color;
        anim.Add(t=>a.color=Fade(baseColor,.68f+.3f*Mathf.Sin(t*speed)));
    }
    void Zone(Rect rect,Action tap,string key=""){if(tap!=null)taps.Add((rect,tap,key));}
    void Panel(Rect r,float radius=20){
        Shadow(r,radius+6,32,12,Col(0x251025,.23f));
        if(Classic)Enamel(r,radius+6,PearlFace,Finish.Panel);
        else Pic("pearlSheet"+Theme,r,White,radius+6);
    }
    void Btn(string text,float x,float y,float w,Action action,bool gold=false,float h=44,bool result=false){
        var r=Box(x,y,w,h);
        bool down=held&&!dragged&&r.Contains(origin)&&r.Contains(pressAt);
        if(down){r=Grow(r,-1.5f);r.y+=2;}
        if(text=="×"){
            if(Classic)RoundButton(31,Box(x,y,down?29:32,down?29:32));
            else Pearl(31,Box(x,y,down?22:26,down?22:26));
        }else{
            var color=action==null?PearlTone:gold?PearlAccent:PearlFace;
            var ink=action==null?PearlDim:gold?PrimaryInk:PearlInk;
            if(result&&Classic){
                color=gold?Col(0x216b84):Col(0xf2fcff);
                ink=gold?White:Col(0x103f58);
            }
            if(down)color=Color.Lerp(color,ink,.095f);
            SoftControl(r,Mathf.Min(13,h*.32f),color);
            Txt(text,Grow(r,-3),Mathf.Min(17,h*.37f),ink);
        }
        Zone(Box(x,y,Mathf.Max(w,48),Mathf.Max(h,48)),action,text);
    }
    static Rect Cell(int k,int cols,int rows)=>new Rect((k%cols)/(float)cols,1-(1+k/cols)/(float)rows,1f/cols,1f/rows);
    RawImage Icon(string name,Rect r){
        int k=Array.IndexOf(data.kit,name);if(k>=0)return Pic("icons",r,uv:Cell(k,4,4));
        k=Array.IndexOf(new[]{"confirm","garden","opened","atlasMap"},name);if(k>=0)return Pic("charms",r,uv:Cell(k,2,2));
        k=Array.IndexOf(new[]{"dress","lace","spell"},name);if(k>=0)return Pic("atelier",r,uv:Cell(k,3,1));
        return Pic(name,r);
    }
    void Medallion(string icon,float x,float y,Action tap,float d=46,bool dot=false,string title=null){
        var r=Box(x,y,d,d);
        int cell=icon=="book"?18:icon=="crown"?16:icon=="atlasMap"?30:icon=="settings"?3:icon=="cameo"?24:icon=="scroll"?23:icon=="wand"?7:15;
        if(Classic&&cell==30)RoundButton(30,r);
        else{
            if(Classic)IconSurface(r,PearlFace);else SoftControl(r,d*.32f,PearlFace);
            Pearl(cell,Grow(r,-d*.135f));
        }
        if(dot)Fill(Box(r.xMax-2,r.y+5,10,10),Col(0xff5868),5);
        if(title!=null){Fill(Box(x,r.yMax,Mathf.Max(45,title.Length*7+10),18),Deep,9);Txt(title,Box(x,r.yMax,82,18),11);}
        float hit=Mathf.Max(48,d+6);Zone(Box(x,y,hit,hit),tap,icon);
    }
    void NamePlate(int i,float x,float y,float w=245){
        var p=data.people[i];float h=w*.25f;
        Pic("ribbon",Box(x,y,w,h));
        RaritySeal(i,x-w*.35f,y,h*.88f);
        if(w>200){
            Txt(p.name,Box(x+5,y-7,w*.49f,24),19);
            Txt(p.title,Box(x+5,y+10,w*.51f,17),11);
        }else Txt(p.name,Box(x+5,y,w*.51f,25),15);
    }
    void Sparkles(int count){
        if(!save.motion)return;
        for(int i=0;i<count;i++){
            var a=Fill(Box((i*79+8)%380,(i*137+36)%820,3,3),Gold,1.5f);
            Float(a,9+i%7,.9f,i);Shimmer(a,1.5f+i*.1f);
        }
    }
}
}
