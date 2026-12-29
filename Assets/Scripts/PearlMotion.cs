// Spring response for menu controls, cards and navigation. Leave board
// physics, moving illustrations and hit-testing in their authored spaces.
using UnityEngine;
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
    void SpringFrame(float t){
        if(!save.motion||dragged)return;
        float age=t-pageStart,press=0;
        if(springDown>=0){
            if(springUp<0&&held)press=-.085f*Mathf.Sin(Mathf.Clamp01((t-springDown)/.075f)*1.57f);
            else{
                if(springUp<0)springUp=t;
                float dt=t-springUp;
                if(dt>.32f)springDown=-1;
                else press=-.082f*Mathf.Exp(-12*dt)*Mathf.Cos(32*dt);
            }
        }
        bool modal=frontImage>0;
        float enter=age<.32f?-(modal?.09f:.052f)*Mathf.Exp(-13*age)*Mathf.Cos(26*age):0;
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
            var to=p+(p-pivot)*k;
            var scaleNow=s*(1+k);
            springs.Add(new PoseBeforeSpring{rect=rt,position=p,size=s,displayPosition=to,displaySize=scaleNow});
            rt.anchoredPosition=to;rt.localScale=scaleNow;
        }
        for(int i=frontImage;i<usedImages-1;i++)Animate(images[i].rectTransform);
        for(int i=frontLabel;i<usedText;i++)Animate(labels[i].rectTransform);
    }
}
}
