// [INPUT]: SlotGame 和牌面控件。
// [OUTPUT]: 按主题选取瓷牌飞行动画、碎片、连消与撤销。
// [POS]: 游戏运行时中的SlotActions。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SatinBloom {
public partial class BloomGame {
    readonly Dictionary<string,AudioClip> cues=new Dictionary<string,AudioClip>();
    // Same three oscillators and exponential gain ramps as effects.js.
    void Tone(float freq,float length,float peak){
        if(!save.sound)return;
        string key=freq+"/"+length+"/"+peak;
        if(!cues.TryGetValue(key,out var clip)){
            const int hz=48000;
            float[] samples=new float[(int)((length+.01f)*hz)];
            foreach(float mult in new[]{1,2,3.01f}){
                float gain=peak/(mult*mult);
                for(int n=0;n<samples.Length;n++){
                    float t=n/(float)hz;
                    float a=t<.008f?t/.008f:Mathf.Clamp01((length-t)/(length-.008f));
                    samples[n]+=.0001f*Mathf.Pow(gain/.0001f,a)*Mathf.Sin(2*Mathf.PI*freq*mult*t);
                }
            }
            clip=AudioClip.Create("Porcelain "+freq,samples.Length,1,hz,false);
            clip.SetData(samples,0);cues[key]=clip;
        }
        fx.PlayOneShot(clip);
    }
    float responseUntil,voiceReady;
    string response;
    // The voiced portion is verbatim from each character's localized script.
    static readonly int[] Cheers={0,1,1,2,2,1,2,2,0,2,2,2,1,2,2,2,2,2,2,0,0,2,2,2,1,1,1};
    void Encourage(){
        int who=Hero,n=Cheers[who];
        string lineText=data.people[who].lines[2*n+(save.chinese?0:1)];
        response=lineText;
        ComboHaptic();
        responseUntil=Time.unscaledTime+2.65f;
        if(save.sound&&!voice.isPlaying&&Time.unscaledTime>=voiceReady){
            var clip=Resources.Load<AudioClip>("Voices/v"+who+"_"+n);
            if(clip){voice.clip=clip;voice.Play();voiceReady=Time.unscaledTime+Mathf.Max(2.5f,clip.length+.4f);}
        }
    }
    int hapticEvents;
    void ComboHaptic(){
        if(save.hapticsOff)return;
        hapticEvents++;
#if UNITY_ANDROID && !UNITY_EDITOR
        // Short system key-tap feedback respects the device haptics switch.
        try{
            using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer")){
                var activity=player.GetStatic<AndroidJavaObject>("currentActivity");
                if(activity==null)return;
                activity.Call("runOnUiThread",new AndroidJavaRunnable(()=>{
                    try{
                        using(var window=activity.Call<AndroidJavaObject>("getWindow"))
                        using(var view=window.Call<AndroidJavaObject>("getDecorView"))
                            view.Call<bool>("performHapticFeedback",3);
                    }catch(AndroidJavaException){}finally{activity.Dispose();}
                }));
            }
        }catch(AndroidJavaException){}
#endif
    }
    void Settle(int pairs,bool manual=false){
        targetDevelop=RevealFor(play);
        if(pairs>0){
            var s=play.board;beat=.016f;
            s.combo=(Time.unscaledTime-lastCombo<4.6f?s.combo:0)+pairs;
            if(manual&&s.MatchFeedback(Time.unscaledTime-lastCombo<=2.35f,pairs,ref play.praised))Encourage();
            else if(manual&&s.quick>=2)ComboHaptic();
            lastCombo=manual?Time.unscaledTime:-10;s.best=Math.Max(s.combo,s.best);
            Tone(new[]{523,587,659,784,880,1047}[Math.Min(5,s.combo-1)],.18f,.017f);
        }else if(play.board.tray.Count>=2)play.board.combo=0;
        if(play.Won){
            play.done=true;
            if(play.mode==0||play.mode==5){
                play.firstClear=CurrentRun;
                if(play.firstClear){journey.campaign.Complete(play);breaks.FirstClear();}
                save.Finish(new Round{level=play.level,best=play.board.best,elapsed=play.duration,daily=play.day,beneficiary=play.partner});
                if(play.mode==0&&(play.firstClear||save.cleared>=288)&&save.dailyWon<Profile.Day){
                    save.dailyWon=Profile.Day;save.shards[Hero]+=3;play.dailyBonus=true;
                }
            }
        }else if(play.Lost&&!play.failed){
            Campaign.NoteLoss(play);
        }
        Commit();
    }
    IEnumerator Ease(float length,Action<float> paint){
        int revision=layoutRevision;
        if(save.motion){
            float start=Time.unscaledTime;
            while(revision==layoutRevision&&Time.unscaledTime-start<length){
                paint(Mathf.Clamp01((Time.unscaledTime-start)/length));yield return null;
            }
        }
        if(revision==layoutRevision)paint(1);
    }
    // Move a real pair of images; lift only the tile that was actually chosen.
    IEnumerator Fly(int id,Rect from,Rect to)=>FlyArtwork(palette[play.Face(id)],from,to);
    IEnumerator FlyArtwork(int face,Rect from,Rect to){
        if(!save.motion)yield break;
        int revision=layoutRevision;
        bool boardFly=route=="Table";
        var ghost=Ivory(from);
        var symbol=Pic("tile"+face,Fit(Grow(from,-from.width*.06f),1));
        if(boardFly)ghost.material=symbol.material=TilePaint(false);
        float arc=Mathf.Clamp(from.width*.4f,12,30);
        yield return Ease(TileMotion.Flight,t=>{
            float f=TileMotion.Travel(t);
            var p=Vector2.Lerp(from.center,to.center,f);var size=Vector2.Lerp(from.size,to.size,f);
            p.y-=arc*TileMotion.Lift(t);
            size*=TileMotion.Scale(t);
            ghost.rectTransform.anchoredPosition=new Vector2(p.x,-p.y);
            if(boardFly){
                float w=size.x*1.12f,h=size.y*1.145f;
                ghost.rectTransform.sizeDelta=new Vector2(w,h);
                symbol.rectTransform.anchoredPosition=new Vector2(p.x,-p.y+.04f*h);
                symbol.rectTransform.sizeDelta=Vector2.one*Mathf.Min(w*.74f,h*.64f);
            }else{
                symbol.rectTransform.anchoredPosition=ghost.rectTransform.anchoredPosition;
                ghost.rectTransform.sizeDelta=new Vector2(size.x*1.116f,size.y*1.145f);symbol.rectTransform.sizeDelta=Vector2.one*size.x*.88f;
            }
        });
        if(revision==layoutRevision)ghost.color=symbol.color=Color.clear;
    }
    IEnumerator Execute(int id,int other=-1){
        if(moving||sheet!=""||!play.Free(id))yield break;
        var s=play.board;int target=s.tray.FindIndex(i=>play.Face(i)==play.Face(id));
        int k=target<0?s.tray.Count:target+1;
        int pairs=play.Place(id,other);if(pairs<0)yield break;
        int revision=layoutRevision;
        moving=true;marks.Clear();selected=-1;
        foreach(int i in new[]{id,other}){
            if(!tileParts.TryGetValue(i,out var parts))continue;
            for(int j=parts.first;j<parts.end;j++)images[j].color=Color.clear;
            for(int j=parts.firstText;j<parts.endText;j++)labels[j].color=Color.clear;
        }
        var impact=other>=0?(cells[id].center+cells[other].center)*.5f:Slot(Math.Max(0,k)).center;
        if(other>=0){
            StartCoroutine(Fly(id,cells[id],Box(impact.x-15,impact.y,42,46)));
            yield return Fly(other,cells[other],Box(impact.x+15,impact.y,42,46));
        }else{
            yield return Fly(id,cells[id],Slot(k));
            if(target>=0&&revision==layoutRevision){
                var at=Slot(target).center;impact=(at+impact)*.5f;
                if(save.motion){
                    int start=usedImages;
                    Stone(id,Slot(k),false);Stone(id,Slot(target),false);
                    var pair=images.Skip(start).Take(4).Select(i=>i.rectTransform).ToArray();
                    var centers=pair.Select(rt=>rt.anchoredPosition).ToArray();
                    yield return Ease(.082f,t=>{
                        float d=t<.37f?-2*t/.37f:-2+(t-.37f)*7;
                        for(int i=0;i<pair.Length;i++)pair[i].anchoredPosition=centers[i]+Vector2.right*(i<2?-d:d);
                    });
                }
            }
        }
        var previous=cells;
        Positions();Settle(pairs,true);dirty=true;
        yield return null;
        if(revision==layoutRevision&&save.motion&&pairs>0&&route=="Table")StartCoroutine(SparkPair(impact,palette[play.Face(id)]));
        if(revision==layoutRevision&&play.mechanic==2&&save.motion){
            var elements=images.Take(usedImages).Select(r=>(r,pos:r.rectTransform.anchoredPosition)).ToArray();
            var rotations=stones.Select(p=>(at:images.IndexOf(p.Value),delta:previous[p.Key].center-cells[p.Key].center)).ToArray();
            yield return Ease(.225f,t=>{
                float u=.5f-.5f*Mathf.Cos(t*Mathf.PI);
                foreach(var a in rotations){
                    var d=a.delta*(1-u)+new Vector2(-a.delta.y,a.delta.x)*(.24f*Mathf.Sin(Mathf.PI*u));
                    for(int m=a.at-1;m<a.at+2&&m<elements.Length;m++)elements[m].r.rectTransform.anchoredPosition=elements[m].pos+new Vector2(d.x,-d.y);
                }
            });
        }
        if(play.done||play.Lost){
            if(play.done&&save.motion)yield return new WaitForSecondsRealtime(.41f);
            sheet=play.done?"win":"lost";dirty=true;
            if(!play.done)Tone(230,.24f,.046f);
            else if(play.mode==0&&save.sound)StartCoroutine(Award());
        }
        moving=false;int next=queued;queued=-1;
        if(sheet==""&&next>=0&&play.Free(next))ChooseTile(next);
    }
    IEnumerator Award(){
        yield return new WaitForSecondsRealtime(.18f);
        foreach(float pitch in new[]{392f,493.88f,587.33f,784f,988f,1174f,1568f}){
            if(route!="Table"||sheet!="win")yield break;
            Tone(pitch,.75f,.056f);yield return new WaitForSecondsRealtime(.084f);
        }
    }
    IEnumerator SparkPair(Vector2 p,int face,bool lesson=false){
        // Independent fragments use the actual matched tile artwork.
        var group=new GameObject("Porcelain burst",typeof(RectTransform)).GetComponent<RectTransform>();
        group.SetParent(root,false);group.anchorMin=group.anchorMax=group.pivot=new Vector2(0,1);
        int chain=lesson?0:play.board.quick;
        int extra=chain<2?0:Math.Min(14,4+chain*2);
        var pieces=new RawImage[(lesson?16:18)+extra];
        for(int i=0;i<pieces.Length;i++){
            var part=new GameObject("Shard",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage)).GetComponent<RawImage>();
            part.raycastTarget=false;part.rectTransform.SetParent(group,false);
            part.rectTransform.anchorMin=part.rectTransform.anchorMax=new Vector2(0,1);
            bool trail=i>=16;
            part.texture=trail&&Classic?Art("icons"):trail?Art("pearl"+AtlasIndex(Theme)):Art(i%3==0?"tile"+face:"porcelain");
            var c=pearlGrids[AtlasIndex(Theme)].cells;int k=4*(i%3==0?13:17);
            part.uvRect=trail&&Classic?Cell(i%3==0?13:15,4,4):trail?new Rect(c[k]/1254f,1-(c[k+1]+c[k+3])/1254f,c[k+2]/1254f,c[k+3]/1254f):Cell(i%16,4,4);
            if(trail&&i%3==0){part.texture=Art("diamond");part.uvRect=DiamondUV;}
            part.rectTransform.sizeDelta=Vector2.one*(trail?14+i%4*2:9);
            pieces[i]=part;
        }
        yield return Ease(.51f,u=>{
            if(lesson&&(route!="Guide"||galleryPose>=0)){group.gameObject.SetActive(false);return;}
            for(int i=0;i<pieces.Length;i++){
                var a=pieces[i];float sign=i%2==0?-1:1;
                Vector2 pos=i>=16?Vector2.Lerp(p,layout.NameZone.center,u)+Vector2.right*(sign*154*Mathf.Sin(Mathf.PI*u)):
                  p+new Vector2(sign*(11+u*(38+i*4)),u*(216*u-100-(i%5)*24));
                if(i>=18){
                    float angle=(i-18)*6.283185f/extra+u*.72f;
                    pos=p+new Vector2(Mathf.Cos(angle),.8f*Mathf.Sin(angle))*(1-(1-u)*(1-u))*(54+extra*3)-Vector2.up*(u*47);
                }
                a.rectTransform.anchoredPosition=new Vector2(pos.x,-pos.y);
                a.rectTransform.localRotation=Quaternion.Euler(0,0,sign*(32+i*7+u*240));
                a.color=Fade(White,1-u*u);
            }
        });
        Destroy(group.gameObject);
    }

}
}
