// [INPUT]: Unlocked portraits of one character, in gallery order.
// [OUTPUT]: Overlapping portrait cards with direct picking and swipe tracking.
// [POS]: The second page of the wardrobe, shared by both editions.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SatinBloom {
public partial class BloomGame {
    // Per-layer uniforms are reused between pages, never allocated per frame.
    readonly Dictionary<int,Material> cardPaints=new Dictionary<int,Material>();
    Material CardSurface(int slot,Rect r,float radius,float artRatio=0){
        if(!cardPaints.TryGetValue(slot,out var mat)){
            mat=new Material(shader);cardPaints.Add(slot,mat);
        }
        mat.SetVector("_Shape",new Vector4(radius/r.height,r.width/r.height,1,1));
        var fitted=artRatio>0?Fit(Grow(r,-2),artRatio):r;
        float w=r.width/fitted.width,h=r.height/fitted.height;
        mat.SetVector("_Paint",new Vector4(0,1,0,0));
        mat.SetVector("_Crop",new Vector4((1-w)*.5f,(1-h)*.5f,w,h));
        mat.SetFloat("_Focus",0);
        return mat;
    }
    void FavoriteControl(float x,float y,bool active,Action tap,bool filter=false){
        var box=Box(x,y,46,46);
        IconSurface(box,active?PearlAccent:PearlFace);
        Pearl(filter&&active?18:12,Grow(box,-6.5f),-1,filter||active);
        Zone(Grow(box,3),tap,filter?"filter":"favorite");
    }
    sealed class AlbumCard {
        public string id;
        public int offset,first,last;
        public Vector2[] local;
        public Color[] colors;
        public Material paper,figure;
        public MobileFrame.DeckPose pose;
    }
    readonly List<AlbumCard> deck=new List<AlbumCard>(5);
    float deckOffset;
    int deckFront;
    bool InDeck=>route=="Outfits"&&!bare;

    void BrowseCard(int step){
        var ids=Filtered(save.person);
        if(ids.Length<2)return;
        int current=Math.Max(0,Array.IndexOf(ids,save.portraitId));
        if(ids.Length==2)step=deck.Count==2?deck[0].offset:current==0?1:-1;
        save.portraitId=ids[MobileFrame.CardIndex(current,step,ids.Length)];
        line=0;voice.Stop();notice="";
        deckOffset=save.motion?Mathf.Clamp(deckOffset+step,-1,1):0;
        dirty=true;
    }
    void SelectCard(string id){
        if(!InDeck||!ValidId(save.person,id))return;
        save.displayed[save.person]=save.portraitId=id;
        deckOffset=0;
        Commit();
        OpenPicture(save.person,id);
    }
    // The topmost visible shape wins, including while the stack settles.
    string CardAt(Vector2 point){
        int top=-1;string id=null;
        foreach(var card in deck){
            int layer=images[card.first].rectTransform.GetSiblingIndex();
            if(layer<=top||!card.pose.Contains(layout.DeckCard,point))continue;
            top=layer;id=card.id;
        }
        return id;
    }
    void AddAlbumCard(int who,string id,int offset,Rect r){
        var card=new AlbumCard{id=id,offset=offset,first=usedImages};
        Shadow(r,22,18,9,Col(0x103047,.24f),true);
        Pic(null,r,PearlFace,22,true);
        Pic(null,Grow(r,-3),Col(0xe3c48d),19,true);
        Pic(null,Grow(r,-4.6f),PearlFace,18,true);
        var frame=Grow(r,-8);
        int slot=(offset+2)*2;
        card.paper=CardSurface(slot,frame,15);
        Pic("paper"+who,frame).material=card.paper;
        Pic("arch",Grow(frame,3),Fade(White,.85f),17,true);
        string key=Preview(id);
        var tex=Art(key);
        card.figure=CardSurface(slot+1,frame,15,tex.width/(float)tex.height);
        Pic(key,frame).material=card.figure;
        card.last=usedImages-1;
        int n=usedImages-card.first;
        card.local=new Vector2[n];card.colors=new Color[n];
        for(int j=0;j<n;j++){
            var layer=images[card.first+j];
            card.local[j]=layer.rectTransform.anchoredPosition-new Vector2(r.center.x,-r.center.y);
            card.colors[j]=layer.color;
        }
        deck.Add(card);
    }
    void MoveDeck(float time){
        if(held&&dragged&&deck.Count>1){
            var delta=pressAt-origin;
            float dx=Mathf.Abs(delta.x)>Mathf.Abs(delta.y)*1.35f?delta.x:0;
            if(deck.Count==2&&dx!=0)deck[0].offset=dx<0?1:-1;
            deckOffset=Mathf.Clamp(dx/layout.DeckPitch,-1,1);
        }else if(!save.motion||Mathf.Abs(deckOffset)<.001f)deckOffset=0;
        else deckOffset*=Mathf.Exp(-16*Time.unscaledDeltaTime);
        int front=deckOffset>.5f?-1:deckOffset<-.5f?1:0;
        if(deckFront!=front){
            deckFront=front;
            int start=images[0].rectTransform.GetSiblingIndex()+1;
            // Insert each complete card behind the previous one. The background,
            // title, touch pulse and bottom buttons stay in their own layers.
            for(int distance=0;distance<=3;distance++)foreach(var c in deck){
                if(Math.Abs(c.offset-front)!=distance)continue;
                for(int j=c.last;j>=c.first;j--)images[j].rectTransform.SetSiblingIndex(start);
            }
        }
        float age=time-since;
        float entry=save.motion&&age<.4f?Mathf.Exp(-12*age)*Mathf.Cos(21*age):0;
        foreach(var c in deck){
            float pos=c.offset+deckOffset,side=Mathf.Min(1,Mathf.Abs(pos));
            c.pose=layout.CardPose(pos,entry);
            var at=new Vector2(c.pose.x,-c.pose.y);
            var angle=Quaternion.Euler(0,0,c.pose.angle);
            float k=c.pose.size,alpha=c.pose.opacity;
            float focus=1.85f*scale*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.2f,1,side));
            c.paper.SetFloat("_Focus",focus);
            c.figure.SetFloat("_Focus",focus);
            for(int j=c.first;j<=c.last;j++){
                int index=j-c.first;
                var layer=images[j];var tr=layer.rectTransform;
                tr.anchoredPosition=at+(Vector2)(angle*(c.local[index]*k));
                tr.localScale=Vector3.one*k;tr.localRotation=angle;
                var color=c.colors[index];
                layer.color=new Color(color.r*(1-.16f*side),color.g*(1-.12f*side),color.b*(1-.08f*side),color.a*alpha);
            }
        }
    }
    void Outfits(){
        int who=save.person;var person=data.people[who];
        var ids=Filtered(who);
        if(ids.Length==0){Go("Collection");return;}
        int index=Array.IndexOf(ids,save.portraitId);
        if(index<0)index=Math.Max(0,Array.IndexOf(ids,PickCover(who)));
        string id=save.portraitId=ids[index];
        Pic("pearlWash"+Theme,layout.screen);
        deck.Clear();deckFront=99;
        var frame=layout.DeckCard;
        if(ids.Length==2){
            int side=deckOffset>.01f?-1:deckOffset<-.01f?1:index==0?1:-1;
            AddAlbumCard(who,ids[1-index],side,frame);
        }
        if(ids.Length>=3)foreach(int step in new[]{-2,2,-1,1})
            AddAlbumCard(who,ids[MobileFrame.CardIndex(index,step,ids.Length)],step,frame);
        AddAlbumCard(who,id,0,frame);
        anim.Add(MoveDeck);
        Header(person.name,person.title);
        bool favorite=save.favorites.Contains(id);
        FavoriteControl(layout.Right-38,layout.Top+47,favorite,Favorite);
        float info=frame.yMax+47,action=info+64;
        float span=Mathf.Min(153,layout.content.width*.35f);
        if(ids.Length>1){
            Btn("‹",195-span,info,49,()=>Turn(-1),false,46);
            Btn("›",195+span,info,49,()=>Turn(1),false,46);
        }
        Txt(LookLabel(who,id),Box(195,info-12,207,31),21,PearlInk);
        Txt((index+1)+"   /   "+ids.Length,Box(195,info+16,190,24),15,PearlDim,false);
        bool chosen=PickCover(who)==id;
        Btn(chosen?L("当前封面","On cover"):L("选为封面","Set cover"),195,action,174,()=>{
            save.displayed[who]=id;Commit();dirty=true;
        },!chosen,50);
    }
}
}
