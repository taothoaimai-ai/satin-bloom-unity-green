// [INPUT]: Active gallery or win card, native pose data and per-print landmarks.
// [OUTPUT]: A modal high-resolution portrait with touch, voice and zoom.
// [POS]: Shared by all editions. Does not change the active level or reward.
// [PROTOCOL]: Changes go with the viewer and Inspect coverage.
using System;
using System.Linq;
using UnityEngine;
namespace SatinBloom {
public partial class BloomGame {
    int detailWho;
    string detailId;
    float replyEnd,reactedAt=-5;
    string answer="";
    float chestImpulse,hipImpulse;
    Vector2 chestPoint,hipPoint;
    void OpenPicture(int who,string id){
        if(bare||string.IsNullOrEmpty(id))return;
        CancelTouch();detailWho=who;detailId=id;bare=true;zoom=1;pan=Vector2.zero;
        line=0;replyEnd=0;reactedAt=-5;voice.Stop();activePose=-1;notice="";
        chestImpulse=hipImpulse=0;dirty=true;
    }
    void ClosePicture(){
        CancelTouch();bare=false;detailId=null;voice.Stop();replyEnd=0;
        chestImpulse=hipImpulse=0;zoom=1;pan=Vector2.zero;activePose=-1;dirty=true;
    }
    void RespondToTouch(){
        var center=new Vector2(195,422)+pan;
        var local=pressAt-center;
        var image=viewSize*zoom;
        if(image.x<=0||image.y<=0||Mathf.Abs(local.x)>image.x*.5f||Mathf.Abs(local.y)>image.y*.5f)return;
        var uv=new Vector2(.5f+local.x/image.x,.5f+local.y/image.y);
        float t=Time.unscaledTime;
        if(t-reactedAt<.15f)return;
        reactedAt=t;
        if(save.motion&&detailWho!=9){
            float Distance(Vector2 pt)=>Vector2.Scale(uv-pt,new Vector2(image.x/image.y,1)).magnitude;
            float c=chestPoint.x<=0?0:Mathf.Clamp01(1-Distance(chestPoint)/.19f);
            float h=Mathf.Clamp01(1-Distance(hipPoint)/.21f);
            chestImpulse=Mathf.Min(.32f,chestImpulse+.21f*c);
            hipImpulse=Mathf.Min(.29f,hipImpulse+.19f*h);
        }
        if(t<replyEnd-1.2f)return;
        var person=data.people[detailWho];
        answer=person.lines[line*2+(save.chinese?0:1)];
        replyEnd=t+2.6f;
        if(save.sound){
            voice.Stop();voice.clip=Resources.Load<AudioClip>("Voices/v"+detailWho+"_"+line);
            if(voice.clip){voice.Play();replyEnd=t+Mathf.Max(2.6f,voice.clip.length+.2f);}
        }
        line=(line+1)%3;dirty=true;
    }
    Rect ClosePortraitButton=>Box(layout.Right-38*layout.Unit,layout.Top+40*layout.Unit,50*layout.Unit,50*layout.Unit);
    void DrawPicture(){
        float u=layout.Unit;
        var p=portraits.FirstOrDefault(x=>x.id==detailId);
        Garden(detailWho,true,.09f);
        string key=Preview(detailId);
        if(p!=null)Load(p);
        var tex=p!=null&&fullRes&&fullRes.name==detailId?fullRes:Art(key);
        float ratio=p==null?(float)tex.width/tex.height:(float)p.width/p.height;
        var rect=Fit(Grow(layout.safe,-6*u),ratio);
        viewSize=rect.size;LimitPan();
        var image=Pic(null,rect);image.texture=tex;
        int style=p==null?data.people[detailWho].styles.First(s=>data.Art(detailWho,s)==detailId):0;
        AnimateOriginal(image,detailWho,style,false,false,p);
        anim.Add(t=>{
            var tr=image.rectTransform;
            tr.anchoredPosition=new Vector2(rect.center.x+pan.x,-rect.center.y-pan.y);
            tr.localScale=Vector3.one*zoom;
        });
        Zone(layout.safe,RespondToTouch,"portrait-touch");
        if(replyEnd>Time.unscaledTime){
            var bubble=Box(195,layout.Bottom-70*u,Mathf.Min(304*u,layout.content.width-50*u),65*u);
            SoftControl(bubble,22*u,PearlGlass);
            Txt(data.people[detailWho].name,Box(195,bubble.y+15*u,bubble.width-20*u,22*u),14*u,PearlAccent);
            Txt(answer,Box(195,bubble.y+41*u,bubble.width-25*u,35*u),16*u,PearlInk);
        }
        // Reset magnification without dismissing the picture.
        if(zoom>1)Btn("1×",layout.Left+39*u,layout.Top+40*u,55*u,()=>Zoom(1,Vector2.zero),false,44*u);
        var close=ClosePortraitButton;
        PearlButton(31,close.center.x,close.center.y,close.width,ClosePicture);
    }
}
}
