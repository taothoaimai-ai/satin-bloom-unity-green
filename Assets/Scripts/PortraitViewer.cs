// [INPUT]: 画册索引和 PortraitRig。
// [OUTPUT]: 安全区内的立绘查看、缩放、平移、收藏与切换。
// [POS]: 游戏运行时中的PortraitViewer。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace SatinBloom {
public partial class BloomGame {
    Vector2 gaze;
    Vector2 viewSize;
    int line;
    bool bare;
    void Show(string id){
        if(!ValidId(save.person,id))return;
        line=0;zoom=1;pan=Vector2.zero;voice.Stop();
        save.portraitId=id;lookPage=Math.Max(0,Array.IndexOf(Filtered(save.person),id)/9);Go("Viewer");
    }
    void Next(int d){
        var list=Filtered(save.person);
        if(list.Length==0){Go("Collection");return;}
        int ix=Array.IndexOf(list,save.portraitId);
        Show(list[(ix+d+list.Length)%list.Length]);
    }
    void Zoom(float amount,Vector2 at){
        float prev=zoom;zoom=Mathf.Clamp(amount,1,5);
        var offset=at-new Vector2(195,422);
        pan=zoom<=1?Vector2.zero:offset-(offset-pan)*(zoom/prev);
        if((prev>1)!=(zoom>1))dirty=true;
        LimitPan();
    }
    void LimitPan(){
        Vector2 reach=Vector2.Max(Vector2.zero,(viewSize*zoom-layout.safe.size)*.5f);
        pan=Vector2.Min(reach,Vector2.Max(-reach,pan));
    }
    void PlayVoice(){
        if(!save.sound){Notice(L("声音已关闭","Sound is off"));return;}
        int i=save.person;voice.Stop();voice.clip=Resources.Load<AudioClip>("Voices/v"+i+"_"+line);
        if(voice.clip)voice.Play();
        Notice(data.people[i].lines[line*2+(save.chinese?0:1)]);
        line=(line+1)%3;
    }
    void Favorite(){
        string id=save.portraitId;
        if(!save.favorites.Remove(id))save.favorites.Add(id);
        if(Filtered(save.person).Length==0){Go("Collection");return;}
        if(save.favoritesOnly&&!save.favorites.Contains(id)){Show(Filtered(save.person)[0]);return;}
        dirty=true;Commit();
    }
    void Glint(float x,float y,float size,float phase){
        if(!save.motion)return;
        for(int i=0;i<3;i++){
            var r=Fill(Box(x,y,i==0?size:2,i==0?2:size),Gold,1);
            if(i==2)r.rectTransform.localRotation=Quaternion.Euler(0,0,44);
            var k=i;
            anim.Add(t=>{
                float a=.04f+.96f*Mathf.Pow(.5f+.5f*Mathf.Sin(2.1f*t+phase),6);
                r.color=Fade(Cream,a);r.rectTransform.localScale=Vector3.one*((k==2?.52f:1)*(.4f+.7f*a));
            });
        }
    }
    void Viewer(){
        int i=save.person;string id=save.portraitId;
        var p=Current;var ids=Filtered(i);
        bool expand=zoom>1||bare;
        Backdrop("vale",expand?.91f:.68f);
        if(p!=null)Load(p);
        var key=Preview(id);var tex=Art(key);
        float ratio=p!=null?p.width/(float)p.height:tex.width/(float)tex.height;
        if(!expand){
            Sparkles(29);
            var size=Box(195,336,317,507);
            Pic(null,Grow(size,7.5f),Col(0x81cace,.55f),38,true);
            Pic(null,Grow(size,5),Col(0xffecb7),35,true,true);
            Pic(null,Grow(size,2.3f),Col(0x173c54),32,true);
            var paper=Pic("paper"+i,size,White,29,true);
            Pic("arch",Box(195,336,351,548),Cream);
            var frame=Pic("arch",Box(195,336,344,539));
            Glint(195,84,29,0);Glint(53,169,20,2.9f);Glint(340,571,18,4.3f);
            anim.Add(t=>{
                var dest=held?(pressAt-new Vector2(195,338))*.005f:new Vector2(Mathf.Sin(t*.83f),Mathf.Cos(t*.7f))*.63f;
                gaze=Vector2.Lerp(gaze,save.motion?dest:Vector2.zero,1-Mathf.Exp(-Time.unscaledDeltaTime*6));
                paper.rectTransform.anchoredPosition=new Vector2(195,-336)-gaze*1.45f;
                frame.rectTransform.anchoredPosition=new Vector2(195,-336)+gaze*.45f;
            });
        }
        var rect=Fit(expand?layout.safe:Box(195,338,304,p!=null?457:442),ratio);
        viewSize=rect.size;LimitPan();
        var im=Pic(key,rect);
        if(p==null&&!expand)AnimateOriginal(im,i,data.people[i].styles.First(s=>data.Art(i,s)==id));
        RawImage sharp=null;
        if(p!=null&&fullRes&&fullRes.name==p.id){
            sharp=Pic(null,rect);sharp.texture=fullRes;
        }
        void Place(RawImage a,float alpha,float elapsed,float t){
            float entry=expand||!save.motion?1:Mathf.SmoothStep(0,1,Mathf.Min(1,elapsed/.34f));
            var tr=a.rectTransform;
            var motion=expand?new Vector2(pan.x,-pan.y):new Vector2(gaze.x*4+direction*23*(1-entry),-gaze.y*2+(save.motion?Mathf.Sin(t*1.52f)*2.4f:0));
            tr.anchoredPosition=new Vector2(rect.center.x,-rect.center.y)+motion;
            tr.localScale=Vector3.one*(expand?zoom:1);
            a.color=Fade(White,alpha*entry);
        }
        anim.Add(t=>{
            var fade=sharp==null?0:save.motion?Mathf.SmoothStep(0,1,(t-loadedAt)/.14f):1;
            Place(im,1-fade,t-since,t);
            if(sharp!=null)Place(sharp,fade,t-since,t);
        });
        if(expand){
            Zone(layout.safe,()=>{bare=false;Zoom(1,Vector2.zero);dirty=true;},"fit");
            if(zoom>1)Btn("1×",layout.Right-55,layout.buttons,70,()=>{bare=false;Zoom(1,Vector2.zero);dirty=true;},false,41);
            return;
        }
        Zone(Box(195,338,348,511),()=>{bare=true;dirty=true;},"enlarge");
        Medallion("book",36,42,Back,44);
        Label(LookLabel(i,id),39,19,Gold);
        Btn(save.favorites.Contains(id)?"♥":"♡",351,42,51,Favorite,save.favorites.Contains(id),43);
        NamePlate(i,195,636,260);
        Btn("‹",35,635,46,()=>Turn(-1),false,45);
        Btn("›",355,635,46,()=>Turn(1),false,45);
        Label((Array.IndexOf(ids,id)+1)+"   /   "+ids.Length,688,14,Gold);
        Medallion("cameo",54,763,PlayVoice,50,false,L("语音","Voice"));
        bool active=Preferred(i)==id;
        Btn(active?L("当前封面","On cover"):L("设为封面","Set cover"),195,769,164,()=>{
            save.displayed[i]=id;Commit();dirty=true;
        },!active,48);
        Medallion("wand",335,763,()=>Zoom(2,new Vector2(195,422)),50,false,L("放大","Zoom"));
    }
}
}

