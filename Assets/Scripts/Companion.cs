// [INPUT]: 已解锁的同行、技能与服装插画、四格牌局、激励回调。
// [OUTPUT]: 地图与牌局等比头像、同行选择、技能预览、施放和补充。
// [POS]: 地图和牌桌共用花灵界面。动画播放期间不接受牌桌输入。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace SatinBloom {
public partial class BloomGame {
    int partnerPage,actor;
    float spellEnd,spellStart;
    bool previewSpell;
    int[] targets=Array.Empty<int>();
    int Partner=>save.Has(save.partner)?save.partner:save.Has(0)?0:-1;
    bool SkillAvailable=>Partner>=0&&play!=null&&play.FourSlotRound&&!play.done;
    string SkillArt(int id)=>data.Art(id,save.wearing[id],true);
    string SkillDescription(int id){
        var power=data.people[id].power;
        string effect=id==5?L("清除同一图案的全部牌","Clear one tile type"):id==11?L("清除槽内图案的配对，空槽时消除 2 对","Match all stored types, or 2 pairs with an empty tray"):L("消除 "+power[0]+" 对牌","Clear "+power[0]+" pairs");
        if(power[1]+power[2]+power[3]>0)effect+=L("\n本局看视频额外获得","\nVideo bonus · ");
        if(power[1]>0)effect+=L(" 提示"," Hint")+" +"+power[1];
        if(power[2]>0)effect+=L(" 撤销"," Undo")+" +"+power[2];
        if(power[3]>0)effect+=L(" 洗牌"," Shuffle")+" +"+power[3];
        return effect;
    }
    readonly Dictionary<int,Material> portraitsById=new Dictionary<int,Material>();
    // The original miniatures contain full figures. Crop in source pixels
    // around the authored face position before mapping to a circular frame.
    Vector4 PortraitCrop(int id,Texture2D texture){
        var face=data.poses[id].points;
        float side=Mathf.Min(texture.width,texture.height*.245f);
        float w=side/texture.width,h=side/texture.height;
        float u=Mathf.Clamp(face[0]*.01f-w*.5f,0,1-w);
        float v=Mathf.Clamp(1-face[1]*.01f-h*.56f,0,1-h);
        return new Vector4(u,v,w,h);
    }
    void CompanionIcon(int id,float x,float y,float d,bool ready=true,bool refill=false){
        var circle=Box(x,y,d,d);
        if(route=="Table")SoftControl(Grow(circle,4),d*.5f+4,ready?PearlFace:refill?PearlAction:PearlTone);
        Fill(circle,Col(Tints[Theme]),d*.5f);
        var image=Pic("mini"+id,circle,ready?White:Col(0x88969d));
        if(!portraitsById.TryGetValue(id,out var mask)){
            mask=new Material(shader);
            mask.SetVector("_Shape",new Vector4(.5f,1,0,1));
            mask.SetVector("_Crop",PortraitCrop(id,(Texture2D)image.texture));
            portraitsById.Add(id,mask);
        }
        image.material=mask;
        if(route=="Table")MistGold(Grow(circle,3));
    }
    void SpellButton(){
        int first=usedImages,label=usedText;
        var r=layout.SpellButton;var center=r.center;
        bool ready=!play.cast;
        bool refill=!ready&&CanOffer(VideoPlacement.SkillRefill);
        CompanionIcon(Partner,center.x,center.y,52*layout.Unit,ready,refill);
        if(refill)AdBadge(center.x+20*layout.Unit,center.y-19*layout.Unit);
        if(refill)CueButton(first,label,VideoPlacement.SkillRefill);
        Zone(r,()=>{
            if(moving||sheet!=""||play.done)return;
            if(!play.cast)StartSpell(Partner,false);
            else {partnerPage=Partner;notice="";Overlay("refill");}
        },"cast");
    }
    void ShowCompanions(){
        if(moving)return;
        partnerPage=Math.Max(0,Partner);Overlay("companions");
    }
    void TurnCompanion(int delta){
        partnerPage=(partnerPage+data.people.Length+delta)%data.people.Length;dirty=true;
    }
    void SkillPainting(int who,Rect box){
        var key=SkillArt(who);var tex=Art(key);
        float aspect=tex.width/(float)tex.height;
        Shadow(box,18,10,4,Fade(Deep,.37f));
        if(aspect<1)Pic("paper"+who,box,White,18);
        Pic(key,Fit(box,aspect),White,aspect<1?0:18);
    }
    void CompanionSheet(){
        int who=partnerPage;
        var p=data.people[who];
        float u=layout.Unit;
        if(sheet=="refill"){
            save.Midnight();
            bool limit=save.refills>=3||save.rewards>=8;
            bool ready=!limit&&CanOffer(VideoPlacement.SkillRefill);
            PearlMenu(22,L("补充技能","Refill skill"),limit?374:331,()=>Overlay(""));
            CompanionIcon(who,195,MenuY(limit?317:343),76*u);
            Txt(p.name,Box(195,MenuY(limit?384:410),251*u,37*u),23*u,PearlInk);
            if(limit){
                string line=who==9?L("今天先休息，明天再来吧！","Let’s rest. See you tomorrow!"):
                    L("达到极限了，明天再来吧~","That’s all I can take…\nCome back for more tomorrow~");
                Txt(line,Box(195,MenuY(434),289*u,57*u),16*u,PearlInk,false);
            }
            MenuButton(34,L("观看视频","Watch video"),180,limit?503:479,ready?(Action)(()=>Watch(VideoPlacement.SkillRefill)):null,true);
            return;
        }
        PearlMenu(29,L("同行花灵","Companions"),422,()=>Overlay(""));
        for(int n=0;n<3;n++){
            int delta=n;
            float x=MenuX(n==0?110:n==1?191:261),y=MenuY(297);
            CompanionIcon((who+n)%data.people.Length,x,y,(n==0?76:54)*u);
            Zone(Box(x,y,(n==0?79:65)*u,80*u),()=>{if(delta==0)StartSpell(who,true);else TurnCompanion(delta);});
        }
        foreach(int n in new[]{-1,1}){
            var r=Box(MenuX(180+n*134),MenuY(297),45*u,55*u);
            Txt(n<0?"‹":"›",r,25*u,PearlDim);
            Zone(r,()=>TurnCompanion(n));
        }
        bool owned=save.Has(who),active=who==Partner;
        Txt(p.name,Box(195,MenuY(366),257*u,38*u),23*u,PearlInk);
        MenuText(L("技能预览","Preview skill"),407);
        for(int n=0;n<4;n++){
            float x=MenuX(100.5f+53*n),y=MenuY(462);
            Plate("tile",Box(x,y,45*u,59*u));
            Pic("tile"+p.tiles[(n/2)%p.tiles.Length],Box(x,y-2*u,32*u,32*u));
        }
        Zone(Box(195,MenuY(445),243*u,104*u),()=>StartSpell(who,true));
        string caption=active?L("同行中","Equipped"):owned?L("选择同行","Select companion"):
            L("第 "+(p.unlock+1)+" 关解锁","Unlock at level "+(p.unlock+1));
        MenuButton(owned?32:9,caption,180,535.5f,!owned||active?null:(Action)(()=>{save.partner=who;Commit();Overlay("");}),true);
    }
    void StartSpell(int id,bool preview){
        if(moving||videoFlow.Busy||sheet=="casting")return;
        if(!preview&&(!SkillAvailable||play.cast||play.Lost||play.Won||sheet!=""))return;
        actor=id;previewSpell=preview;
        targets=preview?Array.Empty<int>():play.SpellTargets(id,data.people[id].power[0]);
        if(!preview&&targets.Length==0)return;
        Art(SkillArt(id));
        CancelTouch();moving=true;notice="";sheet="casting";dirty=true;
        spellStart=Time.unscaledTime;
        spellEnd=spellStart+(save.motion?(preview?2.75f:1.90f):preview?2.75f:.3f);
        if(save.sound){
            voice.Stop();voice.clip=Resources.Load<AudioClip>("Voices/v"+id+"_1");
            if(voice.clip)voice.Play();
            var chime=Resources.Load<AudioClip>("Sound/impactGlass_light_003");
            if(chime)fx.PlayOneShot(chime,.48f);
        }
    }
    void FinishSpell(){
        if(sheet!="casting")return;
        CancelTouch();sheet=previewSpell?"companions":"";moving=false;dirty=true;
        if(previewSpell)return;
        int pairs=play.ApplySpell(actor,data.people[actor].power);
        if(pairs<=0)return;
        selected=queued=-1;marks.Clear();lastCombo=-10;
        Settle(pairs);Positions();
        if(play.done||play.Lost)sheet=play.done?"win":"lost";
        if(play.done&&save.sound)StartCoroutine(Award());
    }
    static readonly int[] SpellTints={
        0xfe668e,0xffd765,0xdda5ff,0xff59d7,0x82fff2,0xff4966,0xc8edff,0xffe993,0xff9a42,
        0xa6ffca,0x52eaff,0xdbeeff,0xffbd73,0xd6a2ff,0xff874a,0xb2edff,0xfabbf7,0x8affe3,
        0x8adfff,0xff9aaf,0x9edcff,0xffd978,0xbee5ff,0xd495ff,0xb4d6ff,0xff8c71,0xbffbf3};
    void DrawSpell(){
        int who=actor;
        var p=data.people[who];var accent=Col(SpellTints[who]);
        float h=layout.content.height,w=layout.content.width;
        float y=layout.Top+h*.395f,width=Mathf.Min(w-16,h*.57f);
        var box=Box(195,y,width,width*2/3);
        var shade=Fill(layout.screen,Fade(Deep,.89f));
        float Phase(float t)=>Mathf.Clamp01((t-spellStart)/(spellEnd-spellStart));
        if(save.motion){
            anim.Add(t=>shade.color=Fade(Deep,.88f*(1-Mathf.SmoothStep(0,1,(Phase(t)-.7f)/.28f))));
            for(int k=0;k<18;k++){
                int n=k;
                var petal=Pic("tile"+p.tiles[0],Box(195,y,14+n%4*2,14+n%4*2));
                anim.Add(t=>{
                    float u=Phase(t);float a=n*2.4f+u*(n%2==0?1.2f:-1.2f);
                    float radius=width*(.18f+.47f*Mathf.Sin(u*Mathf.PI*.82f)+n%5*.034f);
                    petal.rectTransform.anchoredPosition=new Vector2(195+Mathf.Cos(a)*radius,-y+Mathf.Sin(a)*radius);
                    petal.rectTransform.localRotation=Quaternion.Euler(0,0,a*81);
                    petal.color=Fade(White,.78f*Mathf.Sin(u*Mathf.PI));
                });
            }
        }
        int pictureStart=usedImages;
        SkillPainting(who,box);
        float textY=box.yMax+29;
        Label(p.name,textY,17,Gold);
        Label(p.spell,textY+36,27,Cream);
        Txt(SkillDescription(who),Box(195,textY+83,338,56),16,Cream,false);
        if(save.motion){
            void Reveal(Graphic g,bool photo){
                var initial=g.color;var rt=g.rectTransform;
                var start=rt.anchoredPosition;var baseSize=rt.localScale;
                anim.Add(t=>{
                    float u=Phase(t),enter=Mathf.SmoothStep(0,1,u/.155f);
                    float fade=Mathf.SmoothStep(0,1,(u-.68f)/.20f);
                    rt.anchoredPosition=start+new Vector2((1-enter)*(photo?-26:20),fade*17);
                    rt.localScale=baseSize*(photo?.972f+.028f*enter:1);
                    g.color=Fade(initial,initial.a*enter*(1-fade));
                });
            }
            for(int k=pictureStart;k<usedImages;k++)Reveal(images[k],true);
            for(int k=usedText-3;k<usedText;k++)Reveal(labels[k],false);
            foreach(int id in targets){
                int slot=play.board.tray.IndexOf(id);
                var target=slot<0?cells[id].center:Slot(slot).center;
                var ray=Fill(Box(195,y,14,14),accent,7);
                var mark=Pic("tile"+p.tiles[0],Box(195,y,22,22));
                anim.Add(t=>{
                    float u=Mathf.SmoothStep(0,1,(Phase(t)-.69f)/.26f);
                    var point=Vector2.Lerp(new Vector2(195,y),target,u);
                    point.x+=Mathf.Sign(target.x-195)*32*Mathf.Sin(u*Mathf.PI);
                    mark.rectTransform.anchoredPosition=ray.rectTransform.anchoredPosition=new Vector2(point.x,-point.y);
                    mark.color=Fade(White,Mathf.Clamp01(u*6));
                    ray.color=Fade(accent,.75f*Mathf.Sin(u*Mathf.PI));
                    ray.rectTransform.localScale=Vector3.one*(1+2.7f*u);
                });
            }
        }
        Btn(L("跳过","Skip"),layout.Right-49,layout.Top+32,76,FinishSpell,false,37);
    }
}
}
