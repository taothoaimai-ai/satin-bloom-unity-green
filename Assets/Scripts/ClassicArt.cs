// [INPUT]: Original icon, charm, undo and porcelain textures. The caller owns all geometry and input.
// [OUTPUT]: Reuse the original counter heart and plate enamel on the character cards.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SatinBloom {
public partial class BloomGame {
    enum Finish { Enamel=1, Ivory, Lens, Well, Panel, Dial, Socket, Bubble=10, Champagne }
    // Indexed by the same stable character ID as the save and plate textures.
    // Character rarity is cosmetic and independent of outfit PrintRank.
    enum Tier { R, SR, SSR, SP }
    static readonly Tier[] RoleTiers={
        Tier.R,  Tier.R,   Tier.SR, Tier.R,   Tier.R,   Tier.SR,  Tier.SR, Tier.R,   Tier.SSR,
        Tier.SSR,Tier.R,   Tier.SR, Tier.SR,  Tier.R,   Tier.SR,  Tier.SSR,Tier.SR,  Tier.SR,
        Tier.SSR,Tier.SR,  Tier.SSR,Tier.SSR, Tier.SSR, Tier.SSR, Tier.SP, Tier.SP,  Tier.SP
    };
    static readonly int[] TierColors={0x1a8790,0x7351a0,0xb46a23,0xb34161};
    static string RarityName(int who)=>RoleTiers[who].ToString();
    static Color TierColor(int who)=>Col(TierColors[(int)RoleTiers[who]]);
    void RaritySeal(int who,float x,float y,float size){
        var rect=Box(x,y,size,size);
        Shadow(Grow(rect,-size*.095f),size*.405f,size*.12f,size*.04f,Fade(Deep,.46f));
        // Original plate metalwork. Repaint just its inset and type, leaving the gold intact.
        Pic("Board/plate0",rect,TierColor(who),uv:new Rect(20/360f,14/128f,100/360f,100/128f)).material=GoldRelief(13);
        var rank=RarityName(who);
        var label=Box(x,y,size*.73f,size*.5f);
        Txt(rank,label,size*(rank.Length==3?.285f:rank.Length==2?.316f:.36f),Cream).fontStyle=FontStyle.BoldAndItalic;
    }
    // This glow has its own quad so it can fade on either side of a round button.
    void MistGold(Rect circle){
        if(Classic)Pic(null,Grow(circle,circle.width*.15f)).material=GoldRelief(17);
    }
    static readonly Color Walnut=Col(0x694224);
    static readonly Color Celadon=Col(0x91ede0);
    readonly Dictionary<Vector4,Material> finishes=new Dictionary<Vector4,Material>();
    readonly Dictionary<int,Material> metalIcons=new Dictionary<int,Material>();

    // Color comes from the vertex, so the material is shared across themes.
    RawImage Enamel(Rect box,float radius,Color color,Finish style=Finish.Enamel,bool arch=false){
        var key=new Vector4(box.width/box.height,radius/box.height,layout.Unit/box.height,(int)style*(arch?-1:1));
        if(!finishes.TryGetValue(key,out var material)){
            material=new Material(shader);
            material.SetVector("_Shape",new Vector4(key.y,key.x,arch?1:0,1));
            material.SetVector("_Finish",new Vector4((int)style,key.z,0,0));
            finishes.Add(key,material);
        }
        var art=Pic(null,box,color);
        art.material=material;
        return art;
    }
    Material GoldRelief(int tone){
        if(!metalIcons.TryGetValue(tone,out var material)){
            material=new Material(shader);
            material.SetVector("_Finish",new Vector4(0,0,tone,0));
            metalIcons.Add(tone,material);
        }
        return material;
    }
    void Inlay(float x,float y,float d,Color color){
        var shape=Fill(Box(x,y,d,d),color,0,true);
        shape.rectTransform.localRotation=Quaternion.Euler(0,0,45);
    }
    // The sprite number is a stable UI identifier; leave actions and their state to the caller.
    static readonly string[] ClassicSymbols={
        "chest","scroll","wand","settings","bag","compass",
        "shuffle","hint","undo","lock","Board/key",null,
        null,null,null,"bloom","crown",null,
        "book","opened",null,null,null,null,
        null,null,null,null,"dress","cameo",
        null,null,"confirm",null,null,null
    };
    RawImage PlaySeal(Rect r,bool enabled){
        var disk=Pic(null,Fit(r,1),enabled?White:Fade(White,.54f));
        disk.material=GoldRelief(8);
        return disk;
    }
    static readonly Rect DiamondUV=new Rect(2/1254f,134/1254f,1250/1254f,934/1254f);
    RawImage Illustration(int ix,Rect r,int theme,bool on){
        if(ix==34)return PlaySeal(r,on);
        if(ix==12){
            var heart=Pic("Board/counters",Fit(r,1),on?White:Col(0x98bdc8),
                uv:new Rect(25/184f,23/162f,50/184f,50/162f));
            heart.material=GoldRelief(12);
            return heart;
        }
        // Use one faceted diamond across the wallet, all theme prices and the reward seals.
        if(ix==13)return Pic("diamond",Fit(r,1.34f),on?White:Col(0x98bdc8),uv:DiamondUV);
        var tint=on?White:Col(0x8a9eab,.6f);
        // Retain the alternate sets in their own selectable themes.
        if(theme==0&&ix==33){
            // Use the original open arrow on primary actions; keep its original proportions.
            var triangle=Pic("Board/play",Fit(Grow(r,-r.width*.103f),.84f),tint,uv:new Rect(139/304f,41/128f,33/304f,40/128f));
            triangle.material=GoldRelief(3);
            return triangle;
        }
        if(theme==0 && ClassicSymbols[ix]!=null){
            var sprite=Icon(ClassicSymbols[ix],Fit(r,1));
            sprite.color=tint;
            return sprite;
        }
        int atlas=AtlasIndex(theme);
        var cells=pearlGrids[atlas].cells;
        int k=ix*4;
        float x=cells[k],y=cells[k+1],w=cells[k+2],h=cells[k+3];
        var icon=Pic("pearl"+atlas,Fit(r,w/h),tint,uv:new Rect(x/1254,1-(y+h)/1254,w/1254,h/1254));
        if(theme==0){
            // Settings and video symbols added after the original atlas use its metal finish.
            int tone=ix==30||ix==31?4:ix==17?5:1;
            icon.material=GoldRelief(tone);
        }
        return icon;
    }
    RawImage RoundButton(int ix,Rect r){
        // Keep the painted symbols and trim the old metallic perimeter.
        float d=r.width;
        Shadow(Grow(r,-d*.035f),d*.465f,7*layout.Unit,3.5f*layout.Unit,Fade(Deep,.47f));
        var image=ix==31?
            Pic("Board/close",Box(r.center.x+.025f*d,r.center.y-.01f*d,d*1.56f,d*1.585f)):
            Pic(ix==30?"Board/back":"Board/cog",Box(r.center.x+.012f*d,r.center.y,d*1.45f,d*1.45f));
        image.material=GoldRelief(ix==31?15:14);
        return image;
    }
    void EmptyWell(Rect box){
        Enamel(box,9*layout.Unit,Color.Lerp(PearlFace,Deep,.55f),Finish.Well);
        var d=box.width*.32f;
        Pic("Board/empty",Box(box.center.x,box.center.y,d,d),Fade(White,.84f),uv:new Rect(39/112f,39/118f,34/112f,36/118f));
    }
    void Rail(Rect box){
        float u=layout.Unit;
        Enamel(box,14*u,PearlFace,Finish.Panel);
        foreach(float y in new[]{box.y+u,box.yMax-u}){
            Inlay(box.center.x,y,7*u,Gold);
            Inlay(box.center.x,y,4.2f*u,Celadon);
        }
    }
    // Sample only the clear gutter around the original 256 x 256 jade-edged tile.
    // Both the large board quad and the tray have the exact old touch footprint.
    static readonly Rect IvoryUV=new Rect(9/304f,34/332f,286/304f,293/332f);
    RawImage Ivory(Rect outer)=>Theme==1?Pic("Board/tile",outer):Pic("Board/tile",outer,uv:IvoryUV);
}
}
