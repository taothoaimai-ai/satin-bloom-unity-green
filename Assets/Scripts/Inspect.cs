// [INPUT]: 测试存档和画册手势。
// [OUTPUT]: 画册自适应热区、双语政策、收藏和读档验证。
// [POS]: 游戏运行时中的Inspect。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;
namespace SatinBloom {
public partial class BloomGame {
    void Verify(bool ok,string test){if(!ok)throw new Exception("BLOOM QA FAIL "+test);}
    void Shot(string name){
        // Windows can suppress presentation in hidden players. Render this same canvas
        // to a native camera target so QA also sees actual GPU output when minimized.
        var camera=FindFirstObjectByType<Camera>();
        var canvas=root.GetComponentInParent<Canvas>();
        int w=Screen.width,h=Screen.height;
        var source=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
        var previous=RenderTexture.active;
        int mask=camera.cullingMask;
        camera.targetTexture=source;camera.cullingMask=1;
        canvas.worldCamera=camera;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.planeDistance=5;
        Canvas.ForceUpdateCanvases();camera.Render();
        RenderTexture.active=source;
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;
        camera.cullingMask=mask;camera.targetTexture=null;
        RenderTexture.active=previous;RenderTexture.ReleaseTemporary(source);
        File.WriteAllBytes(Path.Combine(qa,"unity-"+name+".png"),tex.EncodeToPNG());Destroy(tex);
    }
    IEnumerator Inspect(){
        var endFrame=new WaitForEndOfFrame();
        yield return new WaitForSecondsRealtime(.8f);yield return endFrame;
        Shot("title");
        foreach(bool chinese in new[]{false,true}){
            save.chinese=chinese;Go("Settings");yield return null;yield return endFrame;
            var button=taps.Single(x=>x.key==L("隐私政策","Privacy Policy")).rect.center;
            Verify(layout.safe.Contains(button),"privacy button");
            Press(button);Release(button);yield return null;yield return endFrame;
            Verify(route=="Privacy"&&labels.Take(usedText).Any(t=>t.text.Contains("@gmail.com")),"privacy");
            Verify(taps.All(t=>layout.safe.Contains(t.rect.min)&&layout.safe.Contains(t.rect.max)),"privacy controls");
            Shot(chinese?"privacy-zh":"privacy-en");
            Back();yield return null;yield return endFrame;
            Verify(route=="Settings","privacy back");
        }
        Back();yield return null;yield return endFrame;
        var migration=JsonUtility.FromJson<PrintBook>(Resources.Load<TextAsset>("AlbumRewards").text);
        var earned=migration.Ownership().Where(pair=>pair.Value<150).ToArray();
        migration.RankUnopened(portraits,150);
        var after=migration.Ownership();
        Verify(earned.All(pair=>after[pair.Key]==pair.Value),"keep existing rewards");
        foreach(var group in portraits.Where(p=>p.who!=9).GroupBy(p=>p.who)){
            var order=printBook.levels.SelectMany(r=>new[]{r.id}.Concat(r.bonus))
                .Where(id=>group.Any(p=>p.id==id)).Select(PrintRank).ToArray();
            Verify(order.SequenceEqual(order.OrderBy(x=>x))&&order.Length==group.Count(),"photo order");
        }
        save.cleared=288;
        foreach(int who in Characters()){
            var ranks=Filtered(who).Select(PrintRank).ToArray();
            Verify(ranks.SequenceEqual(ranks.OrderBy(r=>r)),"mixed gallery sort "+who);
        }
        Verify(taps.Count==1&&taps[0].key=="enter","only Come Closer");
        Press(new Vector2(195,EnterY));Release(new Vector2(195,EnterY));
        while(warming||dirty)yield return null;
        yield return endFrame;Verify(route=="Map","return to map");
        Verify(taps.Any(z=>z.key=="icon18"),"map book button after load");
        var bookButton=taps.Last(z=>z.key=="icon18").rect.center;
        Press(bookButton);Release(bookButton);
        yield return new WaitForSecondsRealtime(.76f);yield return endFrame;
        Verify(route=="Collection","enter");Shot("index");
        var cover=taps.First(x=>x.key==data.people[0].name).rect.center;Press(cover);Release(cover);yield return new WaitForSecondsRealtime(.75f);yield return endFrame;
        Verify(route=="Outfits","role");Shot("outfits");
        Verify(deck.Count>=3&&deck.All(c=>c.paper.shader.isSupported&&
            (c.offset==0?c.figure.GetFloat("_Focus")==0:c.figure.GetFloat("_Focus")>0)),"focused front");
        Verify(!taps.Any(z=>z.key=="cameo"||z.key=="wand")&&taps.Any(z=>z.key=="favorite"),"pearl controls");
        var heart=taps.Single(z=>z.key=="favorite").rect.center;
        Press(heart);Release(heart);yield return null;yield return endFrame;
        Verify(save.favorites.Contains(save.portraitId),"favorite on");Shot("favorite");
        Press(heart);Release(heart);yield return null;yield return endFrame;
        Verify(!save.favorites.Contains(save.portraitId),"favorite off");
        var point=layout.DeckCard.center;
        var ordered=Filtered(0);
        int from=Array.IndexOf(ordered,save.portraitId);
        string originalCover=PickCover(0),nextCard=ordered[MobileFrame.CardIndex(from,1,ordered.Length)];
        Verify(CardAt(point)==originalCover&&CardAt(point+Vector2.right*layout.DeckPitch)==nextCard,"distinct card edges");
        Press(point);Drag(point-Vector2.right*90);yield return null;yield return endFrame;
        Verify(deckOffset<-.3f&&!bare,"tracked finger");Shot("deck-drag");
        Release(point-Vector2.right*90);yield return new WaitForSecondsRealtime(.5f);yield return endFrame;
        Verify(InDeck&&CardAt(point)==nextCard&&save.person==0&&PickCover(0)==originalCover,"browse within role");
        Press(point);Release(point+Vector2.right*90);yield return new WaitForSecondsRealtime(.5f);yield return endFrame;
        Verify(CardAt(point)==originalCover,"reverse swipe");
        Press(point);Drag(point+Vector2.right*61);yield return null;CancelTouch();
        yield return new WaitForSecondsRealtime(.5f);yield return endFrame;
        Verify(CardAt(point)==originalCover&&!held&&!bare,"cancel swipe");
        var side=point+Vector2.right*layout.DeckPitch;
        Press(side);Release(side);yield return null;yield return endFrame;
        Verify(bare&&detailId==nextCard&&new ProgressStore(store.directory).Read().displayed[0]==nextCard,"pick exposed side");
        Back();Verify(bare,"detail stays open");
        var xButton=ClosePortraitButton.center;
        Press(xButton);Release(xButton);yield return new WaitForSecondsRealtime(.4f);yield return endFrame;
        Verify(InDeck&&CardAt(point)==nextCard&&PickCover(0)==nextCard,"back to selected card");Shot("deck-picked");
        Back();yield return null;yield return endFrame;Verify(route=="Collection","back to character grid");
        PersonAt(0);yield return null;yield return endFrame;
        Verify(CardAt(point)==nextCard,"restore card choice");
        save.favorites.Add(nextCard);save.favoritesOnly=true;PersonAt(0);yield return null;yield return endFrame;
        Turn(1);Verify(deck.Count==1&&CardAt(point)==nextCard,"single card");
        save.favorites.Add(originalCover);PersonAt(0);yield return null;yield return endFrame;
        Turn(1);yield return new WaitForSecondsRealtime(.45f);yield return endFrame;
        Verify(deck.Count==2&&CardAt(point)==originalCover&&save.person==0,"pair of cards");
        save.favorites.Clear();save.favoritesOnly=false;save.displayed[0]=originalCover;
        Debug.Log("DECK PASS drag, cancel, reverse, direct pick, cover, close, one or two favorites");
        Show("hero0");yield return new WaitForSecondsRealtime(.65f);yield return endFrame;Shot("original");yield return new WaitForSecondsRealtime(.45f);yield return endFrame;Shot("original2");
        foreach(var p in portraits){
            PersonAt(p.who);save.portraitId=p.id;yield return null;yield return endFrame;
            if(p.id=="Selene-Pick02"){yield return new WaitForSecondsRealtime(.64f);yield return endFrame;Shot("selene-group");}
            var hit=layout.DeckCard.center;
            Verify(CardAt(hit)==p.id,p.id+" absent");
            Press(hit);Release(hit);
            float start=Time.unscaledTime;
            while((!fullRes||fullRes.name!=p.id)&&Time.unscaledTime-start<13)yield return null;
            yield return endFrame;
            Verify(fullRes&&fullRes.width==p.width&&fullRes.height==p.height&&fullRes.mipmapCount>1&&fullRes.filterMode==FilterMode.Trilinear,p.id+" image");
            Verify(images.Take(usedImages).Any(im=>im.texture==fullRes),p.id+" on screen");
            Verify(bare&&detailId==p.id,"opens full "+p.id);
            if(p.id=="Selene-Pick02"){
                voice.volume=0;fx.volume=0;save.sound=true;
                var contact=new Vector2(195,422)+Vector2.Scale(chestPoint-Vector2.one*.5f,viewSize);
                Press(contact);Release(contact);
                Verify(chestImpulse>.15f&&hipImpulse<.04f,"localized tap");
                yield return new WaitForSecondsRealtime(.16f);yield return endFrame;
                Verify(bare&&replyEnd>Time.unscaledTime&&voice.clip&&voice.clip.name=="v"+p.who+"_0"&&answer==data.people[p.who].lines[0],"portrait reply");
                Shot("portrait-response");Back();Verify(bare,"back stays on picture");
                contact=new Vector2(195,422)+Vector2.Scale(hipPoint-Vector2.one*.5f,viewSize);
                Press(contact);Release(contact);Verify(hipImpulse>.14f,"second region");
                save.sound=false;
            }
            Debug.Log("BLOOM PORTRAIT "+p.id+" mips="+fullRes.mipmapCount+" px="+fullRes.width+"x"+fullRes.height);
            if(p.id=="Milu-Pick07" || p.id=="Shanti-Pick03" || p.id=="Ruby-Pick11" || p.id=="Selene-Pick02" || p.id=="Lila-Pick01"){
                yield return new WaitForSecondsRealtime(.52f);yield return endFrame;Shot(p.name);
            }
        }
        var sample=portraits.FirstOrDefault(p=>p.id=="Milu-Pick07") ?? portraits.First();
        save.person=sample.who;Show(sample.id);
        yield return new WaitForSecondsRealtime(.6f);Zoom(2,new Vector2(195,333));yield return null;
        Press(new Vector2(180,400));Drag(new Vector2(380,685));Release(new Vector2(380,685));
        yield return endFrame;Verify(zoom==2&&pan.sqrMagnitude>0,"pan");Shot("zoom");Back();
        yield return null;yield return endFrame;
        Verify(bare,"back kept zoom");
        var close=ClosePortraitButton.center;Press(close);Release(close);
        yield return null;yield return endFrame;
        Verify(!bare&&route=="Viewer"&&zoom==1,"close returns to viewer");
        var former=save.portraitId;Favorite();var snapshot=new ProgressStore(store.directory).Read();
        Verify(snapshot.favorites.Contains(former)&&snapshot.portraitId==former&&snapshot.route=="Viewer","restore");
        Press(new Vector2(311,310));Release(new Vector2(102,312));Verify(save.portraitId!=former,"swipe");
        Debug.Log("BLOOM QA PASS "+portraits.Length+" photos, "+portraits.Select(p=>p.who).Distinct().Count()+" people, tap, swipe, zoom, drag, favorite and resume");
        Application.Quit();
    }
}
}

