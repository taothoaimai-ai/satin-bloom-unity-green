// [INPUT]: FourSlots 和 SlotReference。
// [OUTPUT]: 竖屏布局、地图侧栏、悬浮净空、技能按钮、坐标换算和题库校验。
// [POS]: 编辑器中的SlotChecks。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using UnityEngine;
using System;
using System.Linq;
using System.IO;
using SatinBloom;

public static class SlotChecks {
    [Serializable] class Trace {public string[] ids; public int[] mechanics;}
    static void CheckFrames(){
        int count=0;
        foreach(var size in new[]{(320,568),(360,640),(390,844),(360,800),(393,873),(412,915),
                                  (1080,2400),(1440,3200),(1080,2520),(768,1024),(1536,2048),(640,640)})
        foreach(var trim in new[]{(0,0,0,0),(0,24,0,44),(12,36,3,28),(0,48,0,0)})
        foreach(bool flexible in new[]{false,true}){
            var (w,h)=size;var (left,bottom,right,top)=trim;
            Rect safe=Rect.MinMaxRect(left,bottom,w-right,h-top);
            var f=MobileFrame.Fit(w,h,safe,flexible);
            void Check(bool ok){if(!ok)throw new Exception("Invalid mobile layout "+size+" "+trim+" "+flexible);}
            for(int capacity=4;capacity<=6;capacity++){
                var first=f.RackCell(capacity,0);var last=f.RackCell(capacity,capacity-1);
                Check(first.xMin>f.Left&&last.yMax<f.SpellButton.yMin&&first.yMin>f.board.yMax&&last.xMax<f.Right);
                if(capacity==6)continue;
                var plus=f.RackCell(capacity,capacity);var hit=f.ExpansionHit(capacity);
                var badge=f.ExpansionBadge(capacity);
                Check(badge.center.x>plus.center.x&&badge.center.y<plus.center.y&&badge.width==badge.height&&
                      badge.xMax<hit.xMax&&badge.yMin>hit.yMin&&badge.yMax<hit.yMax);
                Check(plus.size==last.size&&hit.width>=44*f.Unit&&hit.height>=48*f.Unit&&plus.center.y==last.center.y);
                Check(Mathf.Abs(plus.center.x+first.center.x-390)<.01f);
                Check(Mathf.Abs(plus.center.x-last.center.x-f.RackPitch(capacity+1))<.01f);
                Check(hit.xMin>last.xMax+1&&hit.xMax<f.Right&&hit.yMax<f.ToolY-30*f.Unit);
            }
            var card=f.DeckCard;
            Check(card.yMin>f.Top+87&&card.yMax<f.Bottom-138&&card.xMin>f.Left+48);
            Check(card.center.x+f.DeckPitch>card.xMax&&card.center.x+f.DeckPitch<f.Right);
            var middle=f.CardPose(0,0);
            Check(!middle.Contains(card,new Vector2(card.xMin+25,card.yMin+8)));
            Check(middle.Contains(card,new Vector2(card.center.x,card.yMin+5)));
            foreach(int side in new[]{-1,1}){
                var peek=f.CardPose(side,0);
                var touch=new Vector2(peek.x,card.center.y);
                Check(middle.Contains(card,card.center)&&!middle.Contains(card,touch)&&peek.Contains(card,touch));
                Check(!f.CardPose(side*2,0).Contains(card,card.center));
                Check(f.CardPose(side*.5f,0).size>peek.size&&peek.size<middle.size);
            }
            for(int n=1;n<=40;n++){
                Check(MobileFrame.CardIndex(0,-1,n)==n-1&&MobileFrame.CardIndex(n-1,1,n)==0);
                for(int i=0;i<n;i++)Check(MobileFrame.CardIndex(MobileFrame.CardIndex(i,1,n),-1,n)==i);
            }
            var a=f.Pixel(f.content.min);var b=f.Pixel(f.content.max);
            Check(a.x>=left-.01f&&a.y<=h-top+.01f&&b.x<=w-right+.01f&&b.y>=bottom-.01f);
            Check(f.board.yMin>f.NameZone.yMax&&f.board.yMax<f.TrayZone.yMin);
            for(int row=0;row<3;row++){
                var l=f.MapButton(false,row);var r=f.MapButton(true,row);
                Check(l.center.y==r.center.y&&Math.Abs(l.center.x+r.center.x-390)<.01f);
                Check(l.xMin>=f.Left&&r.xMax<=f.Right&&l.yMin>=f.Top&&r.yMax<f.Bottom-117);
                if(row>0)Check(f.MapButton(false,row-1).yMax<l.yMin);
            }
            Check(f.MapProgress.xMin>f.MapButton(false,0).xMax&&f.MapProgress.xMax<f.MapButton(true,0).xMin);
            Check(f.LessonHeight*1.04f*.523f+(f.LessonTop-f.Top)*.008f<(f.LessonTop-f.Top)*.5f);
            Check(f.LessonPitch*.95f>48&&f.LessonTop+61+2.12f*f.LessonPitch<f.Bottom-96);
            Check(f.SpellButton.xMin>f.Left&&f.SpellButton.xMin>195&&f.SpellButton.xMax<f.Right&&f.SpellButton.yMin>f.board.yMax);
            Check(f.NameZone.yMin>f.Top+65&&f.TrayZone.yMax<f.buttons-32&&f.buttons+32<f.Bottom);
            Check(f.X(17)>f.Left&&f.X(343)<f.Right&&f.Y(23)>f.Top&&f.Y(731)<f.Bottom);
            Check(f.BarY+37*f.Unit<f.Bottom&&f.Y(595.5f)+23*f.Unit<f.BarY-37*f.Unit);
            Check(f.ToolY+34*f.Unit<f.Bottom&&f.TrayZone.yMax<f.ToolY-34*f.Unit);
            for(int t=0;t<4;t++){
                var tool=f.ToolTarget(t);
                Check(tool.xMin>f.Left&&tool.xMax<f.Right&&tool.yMin>f.TrayZone.yMax&&tool.yMax<f.Bottom);
                if(t>0)Check(f.ToolTarget(t-1).xMax<tool.xMin);
            }
            Check(f.PrivacyPane.yMin>f.Top+92&&f.PrivacyPane.yMax<f.PrivacyActions-24&&f.PrivacyActions+24<f.Bottom);
            Check(f.SettingsPane.yMin>f.Top+92&&f.SettingsPane.yMax<f.SettingsBack-24&&f.VersionLabel+12<f.Bottom);
            Check(332-267*f.RewardScale>f.Top&&721-f.RewardLift+31<f.Bottom);
            foreach(var target in new[]{f.NameZone.center,f.TrayZone.center,f.board.center,f.SpellButton.center,
                                        new Vector2(195,f.buttons),new Vector2(282,f.PrivacyActions)}){
                var px=f.Pixel(target);
                Check(px.x>=left&&px.x<=w-right&&px.y>=bottom&&px.y<=h-top);
                Check((f.Local(px)-target).sqrMagnitude<.001f);
            }
            Check((f.Local(a)-f.content.min).sqrMagnitude<.001f);
            Check((f.Pixel(f.screen.min)-new Vector2(0,h)).sqrMagnitude<.001f&&(f.Pixel(f.screen.max)-new Vector2(w,0)).sqrMagnitude<.001f);
            if(flexible)Check(f.content.height>=639.99f&&f.content.width>=389.99f);
            else Check(f.content==new Rect(0,0,390,844));
            count++;
        }
        Debug.Log("BLOOM MOBILE PASS "+count+" safe area layouts, deck overlap and picking, index wrap, expansion slots and badges");
    }
    public static void Verify(){
        CheckFrames();
        var feedback=new SlotFrame();int marks=0;
        if(feedback.MatchFeedback(false,1,ref marks)||feedback.MatchFeedback(false,1,ref marks)||
            !feedback.MatchFeedback(false,1,ref marks)||feedback.quick!=1||feedback.best!=3)
            throw new Exception("Untimed match feedback");
        feedback.reasoning=2;
        if(feedback.MatchFeedback(true,1,ref marks)||feedback.quick!=2)throw new Exception("Repeat praise after undo");
        if(feedback.MatchFeedback(true,0,ref marks)||feedback.reasoning!=3)throw new Exception("Parking cannot award praise");
        var book=JsonUtility.FromJson<PuzzleBook>(Resources.Load<TextAsset>("FourSlots").text);
        var trace=JsonUtility.FromJson<Trace>(File.ReadAllText("Assets/Editor/SlotReference.json"));
        var s=new SlotGame();int moves=0,shuffle=0,sessions=0;
        void Check(bool value,string why){if(!value)throw new Exception("Four slots "+s.index+" "+s.mechanic+" "+why);}
        Check(book.boards.Length==504,"count");
        for(int n=0;n<504;n++)for(int fx=0;fx<(n<120?10:1);fx++){
            s.index=n;s.capacity=4;s.mechanic=fx;s.Reset(book);sessions++;
            int first=s.puzzle.path[0];
            Check(s.Advice()==first,"advice");s.Place(first);
            var old=s.board;int[] bag=old.faces.OrderBy(i=>i).ToArray();
            if(n<420&&s.Shuffle()){
                Check(bag.SequenceEqual(s.board.faces.OrderBy(i=>i))&&s.board.tray.Single()==first,"shuffle");
                Check(s.Undo(),"undo shuffle");shuffle++;
            }
            s.Undo();
            foreach(int i in s.puzzle.path)if(s.Live(i)){
                Check(s.Place(i)>=0&&!s.Lost,"route "+i);moves++;
            }
            Check(s.Won,"win");
            if(n>=120){
                s.capacity=0;s.Reset(book);int[] path=s.puzzle.path;
                for(int k=0;k<path.Length;k+=2)Check(s.Place(path[k],path[k+1])==1,"direct");
                Check(s.Won,"classic");
            }
        }
        for(int group=0;group<3;group++){
            var seq=new Sequence();
            for(int l=0;l<288;l++){
                int n=book.Choose(seq,l,group,333333+group,true,true,false,out int fx);
                if(l<36)Check(trace.ids[group*36+l]==book.boards[n].id&&fx==trace.mechanics[group*36+l],"course "+group+" "+l+" got "+book.boards[n].id);
                seq.streak++;
            }
        }
        Debug.Log("SLOTS PASS sessions="+sessions+" taps="+moves+" shuffles="+shuffle+" map=864 paired=384");
    }
}
