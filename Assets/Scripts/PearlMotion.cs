// Spring response for menu controls, cards and navigation. Leave board
// physics, moving illustrations and hit-testing in their authored spaces.
using UnityEngine;
using System.Linq;
using System.Collections.Generic;
namespace SatinBloom {
public partial class BloomGame {
    struct PoseBeforeSpring {
        public RectTransform rect;
        public Vector2 position,displayPosition;
        public Vector3 size,displaySize;
    }
    readonly List<PoseBeforeSpring> springs=new List<PoseBeforeSpring>();
    Rect springTarget;
    float springDown=-1,springUp=-1,pageStart=-1;
    string springPage;
    int frontImage,frontLabel;
    void UndoSprings(){
        // Do not undo a later coroutine update to a flying tile.
        foreach(var p in springs)if(p.rect){
            if(p.rect.anchoredPosition==p.displayPosition)p.rect.anchoredPosition=p.position;
            if(p.rect.localScale==p.displaySize)p.rect.localScale=p.size;
        }
        springs.Clear();
    }
    void StartPressSpring(Rect zone){
        if(!save.motion||pressedTile>=0||zone.height>layout.content.height*.72f)return;
        springTarget=zone;springDown=Time.unscaledTime;springUp=-1;
    }
    void StartPageSpring(){
        string page=route+"|"+detailId+"|"+sheet+"|"+tryTheme+"|"+previewTheme+"|"+galleryPose;
        if(route=="Map")page+="|"+SelectedLevel;
        if(sheet=="companions")page+="|"+partnerPage;
        if(route=="Collection")page+="|"+save.shelfPage;
        if(route=="Outfits")page+="|"+save.person;
        if(route=="Viewer")page+="|"+save.portraitId;
        if(page==springPage)return;
        springPage=page;pageStart=Time.unscaledTime;springDown=-1;
    }
    // Keep the touch target in place. Move all layers together, then restore via UndoSprings.
    readonly List<RectTransform> cueParts=new List<RectTransform>();
    VideoPlacement? suggested;
    float cueStart,cueCheck,cueShift;
    VideoPlacement? UsefulOffer(){
        if(route!="Table"||play==null||!save.motion||RewardedVideo==null||videoFlow.Busy)return null;
        if(bare||breaks.Busy)return null;
        if(sheet=="win"&&play.done&&play.firstClear&&CanOffer(VideoPlacement.ExtraShards))return VideoPlacement.ExtraShards;
        if(play.done)return null;
        if(sheet=="refill"&&CanOffer(VideoPlacement.SkillRefill))return VideoPlacement.SkillRefill;
        if(sheet=="lost"){
            if(play.TimedOut)return CanOffer(VideoPlacement.ExtendTime)?VideoPlacement.ExtendTime:(VideoPlacement?)null;
            if(play.freeUndos>0&&play.undo.Count>0)return null;
            if(play.capacity>0&&play.board.tray.Count>=play.capacity){
                if(CanOffer(VideoPlacement.Rescue))return VideoPlacement.Rescue;
                if(CanOffer(VideoPlacement.ExtraSlot))return VideoPlacement.ExtraSlot;
            }else{
                if(play.CanShuffle&&play.freeShuffles>0)return null;
                if(CanOffer(VideoPlacement.Shuffle))return VideoPlacement.Shuffle;
            }
            if(CanOffer(VideoPlacement.Undo))return VideoPlacement.Undo;
            return null;
        }
        if(sheet!=""&&sheet!="options")return null;
        // After a long pause, suggest a hint only when none is marked or available for free.
        if(sheet==""&&play.freeHints==0&&marks.Count==0&&play.capacity>0&&
           play.board.tray.Count<play.capacity-1&&Time.unscaledTime-Mathf.Max(lastContact,pageStart)>10f&&
           CanOffer(VideoPlacement.Hint))return VideoPlacement.Hint;
        // A last empty well is only a dead end if no exposed tile can clear a stored one.
        if(play.capacity<=0||play.board.tray.Count!=play.capacity-1||play.Won||play.TimedOut||
           play.all.Any(i=>play.Free(i)&&play.board.tray.Any(j=>play.Face(i)==play.Face(j))))return null;
        if(play.freeUndos>0&&play.undo.Count>0||play.freeShuffles>0&&play.CanShuffle||SkillAvailable&&!play.cast)return null;
        if(CanOffer(VideoPlacement.ExtraSlot))return VideoPlacement.ExtraSlot;
        if(sheet!="options"&&CanOffer(VideoPlacement.SkillRefill))return VideoPlacement.SkillRefill;
        if(sheet==""&&CanOffer(VideoPlacement.Undo))return VideoPlacement.Undo;
        if(sheet==""&&CanOffer(VideoPlacement.Shuffle))return VideoPlacement.Shuffle;
        return null;
    }
    void ResetCue(){
        cueParts.Clear();
        var next=UsefulOffer();
        if(next!=suggested){suggested=next;cueStart=Time.unscaledTime;}
        cueCheck=Time.unscaledTime+.5f;
    }
    void CueButton(int first,int label,VideoPlacement spot){
        if(suggested!=spot||(frontImage>0)!=(sheet!=""&&sheet!="win"))return;
        for(int i=first;i<usedImages;i++)cueParts.Add(images[i].rectTransform);
        for(int i=label;i<usedText;i++)cueParts.Add(labels[i].rectTransform);
    }
    void CueFrame(float t){
        cueShift=0;
        if(route!="Table"||held||moving||peeking||bare||videoFlow.Busy||breaks.Busy)return;
        if(t>=cueCheck){
            cueCheck=t+.5f;
            if(UsefulOffer()!=suggested){dirty=true;return;}
        }
        if(cueParts.Count==0)return;
        float age=t-Mathf.Max(Mathf.Max(pageStart,cueStart),lastContact)-.65f;
        // Repeat just one relevant invitation, with a longer pause after an optional offer.
        float gap=suggested==VideoPlacement.Hint?8f:suggested==VideoPlacement.ExtraShards?4.8f:3.8f;
        if(age>=gap)age%=gap;
        if(age<=0||age>=.6f)return;
        float phase=age*Mathf.PI/.6f;
        float envelope=Mathf.Sin(phase);
        cueShift=4.1f*layout.Unit*envelope*Mathf.Sin(phase*4);
        var pivot=cueParts[0].anchoredPosition;
        float pop=1+envelope*(.038f-.044f*Mathf.Cos(phase*3));
        var hop=new Vector2(cueShift,3.2f*layout.Unit*envelope*envelope);
        foreach(var rt in cueParts){
            var p=rt.anchoredPosition;
            var to=pivot+(p-pivot)*pop+hop;
            var size=rt.localScale*pop;
            springs.Add(new PoseBeforeSpring{rect=rt,position=p,size=rt.localScale,displayPosition=to,displaySize=size});
            rt.anchoredPosition=to;rt.localScale=size;
        }
    }
    void SpringFrame(float t){
        if(!save.motion||dragged){cueShift=0;return;}
        CueFrame(t);
        float age=t-pageStart,press=0;
        if(springDown>=0){
            if(springUp<0&&held)press=-.125f*Mathf.Sin(Mathf.Clamp01((t-springDown)/.065f)*1.57f);
            else{
                if(springUp<0)springUp=t;
                float dt=t-springUp;
                if(dt>.42f)springDown=-1;
                else press=-.123f*Mathf.Exp(-9.8f*dt)*Mathf.Cos(35*dt);
            }
        }
        bool modal=frontImage>0;
        float enter=age<.42f?-(modal?.137f:.083f)*Mathf.Exp(-10.6f*age)*Mathf.Cos(28*age):0;
        if(press==0&&enter==0)return;
        void Animate(RectTransform rt){
            var p=rt.anchoredPosition;var s=rt.localScale;
            var ext=Vector2.Scale(rt.sizeDelta,new Vector2(s.x,s.y));
            if(ext.y>layout.content.height*.77f||ext.x>layout.content.width*1.15f)return;
            var display=new Vector2(p.x,-p.y);
            bool tapped=press!=0&&springTarget.Contains(display)&&ext.x<=springTarget.width+42&&ext.y<=springTarget.height+42;
            // Keep the fixed background and portrait rig independent of controls.
            if(!modal&&ext.y>220&&!tapped)return;
            float k=tapped?press:enter;
            if(Mathf.Abs(k)<.0005f)return;
            var pivot=tapped?new Vector2(springTarget.center.x,-springTarget.center.y):
                modal?new Vector2(195,-422):p;
            // Compress vertically on contact and spring back a little higher on release.
            float kx=tapped?k*.78f:k,ky=tapped?k*1.10f:k;
            var to=p+Vector2.Scale(p-pivot,new Vector2(kx,ky));
            var scaleNow=new Vector3(s.x*(1+kx),s.y*(1+ky),s.z);
            springs.Add(new PoseBeforeSpring{rect=rt,position=p,size=s,displayPosition=to,displaySize=scaleNow});
            rt.anchoredPosition=to;rt.localScale=scaleNow;
        }
        for(int i=frontImage;i<usedImages-1;i++)Animate(images[i].rectTransform);
        for(int i=frontLabel;i<usedText;i++)Animate(labels[i].rectTransform);
    }
}
}
