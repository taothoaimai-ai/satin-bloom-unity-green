// [INPUT]: 正式题库、闯关编排、激励接口与回弹曲线。
// [OUTPUT]: 逐关验解、轻运镜、全身飞行和技能、激励及局间广告测试与 288 关对照表。
// [POS]: GitHub 托管机检查，无广告 SDK 或实际广告请求。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using System.IO;
using SatinBloom;

static class CampaignChecks {
    const int Seed=333333;
    static readonly string[] Names={"普通","钥匙","风车","星牌","夹层","出牌盒","翻面","盲盒","爆竹","窗帘"};
    static void Check(bool ok,string name){
        if(!ok)throw new Exception("Campaign: "+name);
    }
    sealed class BreakAd : ILevelInterstitial {
        public bool Ready {get;set;}
        public Action close;
        public void Show(Action done)=>close=done;
    }
    static void CheckBreaks(){
        var placement=new LevelBreaks();
        var ad=new BreakAd();
        var level=new SlotGame{level=2,mode=0,done=true,firstClear=true};
        for(int i=0;i<3;i++)placement.FirstClear();
        Check(!placement.Begin(ad,level,130,true),"no fill");
        ad.Ready=true;
        Check(!placement.Begin(ad,level,130,true),"opening protection");
        level.level=3;
        Check(!placement.Begin(ad,level,119,true)&&!placement.Begin(ad,level,131,false),"cooldown and opt out");
        Check(placement.Begin(ad,level,132,true)&&placement.Busy,"level break");
        ad.close();ad.close();
        Check(placement.Completed(.01f,135)&&!placement.Completed(.01f,136),"single continuation");
        placement.Rewarded(150);
        for(int i=0;i<3;i++)placement.FirstClear();
        Check(!placement.Begin(ad,level,269,true)&&placement.Begin(ad,level,270,true),"reward spacing");
        Check(!placement.Completed(.01f,271),"ignore stale close");
        ad.close();
        Check(placement.Completed(.01f,272),"resume after close");
    }
    static T Reload<T>(T value){
        var json=new JsonSerializerOptions{IncludeFields=true,IgnoreReadOnlyProperties=true};
        return JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value,json),json);
    }
    static void Solve(SlotGame g){
        foreach(int i in g.puzzle.path)if(g.Live(i))
            Check(g.Place(i)>=0&&!g.Lost,"unsolved "+g.level+"/"+g.puzzle.id);
        Check(g.Won,"incomplete "+g.level);
        g.done=g.firstClear=true;
    }
    static string[] Journey(PuzzleBook book,int pace){
        var stats=new Campaign();
        var results=new string[288];var mechanics=new HashSet<int>();
        int last=-1;
        for(int l=0;l<results.Length;l++){
            var g=stats.Deal(book,l,Seed);int tier=g.puzzle.tier;
            Check(g.capacity==4&&g.index>=0&&g.index<120&&g.Left>=12&&g.Left<=48,"size "+l);
            Check(g.index!=last&&g.mechanic>=0&&g.mechanic<=9,"repeat or rule "+l);
            if(pace==0){
                Check(tier==book.curve[l%36],"standard curve "+l);
                Check(g.mechanic==Campaign.Rule(l),"rule mismatch "+l);
            }
            if(l>=4&&pace>0)Check(tier==Math.Min(10,book.curve[l%36]+1),"fast "+l);
            if(l>=4&&pace<0)Check(tier==Math.Max(1,book.curve[l%36]-2),"relief "+l);
            last=g.index;
            mechanics.Add(g.mechanic);
            results[l]=string.Join(",",g.puzzle.id,g.Left,Names[g.mechanic]);
            g.activeSeconds=(pace>0?3:6)*g.Left/2;
            if(pace<0)g.losses=2;
            Solve(g);
            Check(stats.Complete(g)&&!stats.Complete(g)&&stats.recent.Count<=6,"single first clear");
            var old=stats.picks.recent.ToArray();
            var replay=stats.Deal(book,l,Seed+1,true);
            Check(replay.index==g.index&&replay.mechanic==g.mechanic&&old.SequenceEqual(stats.picks.recent),"replay");
            if(l%24==23){stats=Reload(stats);stats.Restore();}
        }
        if(pace==0)Check(mechanics.Count==10,"all mechanics");
        return results;
    }
    sealed class Video : IRewardedVideo {
        public Action<VideoResult> callback;
        public bool online=true;
        public bool Ready(VideoPlacement placement)=>online;
        public void Show(VideoPlacement placement,Action<VideoResult> finished)=>callback=finished;
    }
    static void RewardChecks(PuzzleBook book){
        var game=new Campaign().Deal(book,0,Seed);
        Solve(game);
        var flow=new RewardFlow();var video=new Video();int[] shards={3};
        var bonus=VideoPlacement.ExtraShards;
        bool Poll(float dt,SlotGame current,out VideoResult result)=>flow.Poll(dt,current,shards,0,out _,out result);
        var timed=new Campaign().Deal(book,0,Seed);
        timed.timeLimit=10;
        var extend=VideoPlacement.ExtendTime;
        Check(!flow.Begin(video,timed,extend),"no early time reward");
        timed.duration=10.08f;
        Check(flow.Begin(video,timed,extend),"time extension");
        video.callback(VideoResult.Closed);
        Check(Poll(1,timed,out var closed)&&closed==VideoResult.Closed&&timed.TimedOut,"no extension on close");
        Check(flow.Begin(video,timed,extend),"retry time video");
        video.callback(VideoResult.Earned);video.callback(VideoResult.Earned);
        Check(Poll(1,timed,out var added)&&added==VideoResult.Earned&&!Poll(1,timed,out _)&&
              Reload(timed).SecondsLeft==30&&!flow.Begin(video,timed,extend),"exactly 30 seconds once");
        timed.Reset(book);
        Check(timed.extraSeconds==0&&timed.SecondsLeft==10,"normal time on retry");
        Check(!flow.Begin(null,game,bonus),"no platform");
        Check(flow.Begin(video,game,bonus),"waiting");
        flow.Cancel();video.callback(VideoResult.Earned);
        Check(!Poll(1,game,out _)&&!flow.Busy&&shards[0]==3,"cancel waiting");
        video.online=false;Check(!flow.Begin(video,game,bonus),"no fill");video.online=true;
        foreach(var status in new[]{VideoResult.Closed,VideoResult.Failed}){
            Check(flow.Begin(video,game,bonus),"begin");
            video.callback(status);
            Check(Poll(1,game,out var r)&&r==status&&!game.doubled&&shards[0]==3,"no reward");
        }
        Check(flow.Begin(video,game,bonus)&&!flow.Begin(video,game,bonus),"double tap");
        var expired=video.callback;
        Check(Poll(121,game,out var timeout)&&timeout==VideoResult.Failed,"timeout");
        Check(flow.Begin(video,game,bonus),"retry video");
        expired(VideoResult.Earned);
        Check(!Poll(1,game,out _)&&shards[0]==3,"late callback");
        video.callback(VideoResult.Earned);
        Check(Poll(1,new SlotGame(),out var wrong)&&wrong==VideoResult.Failed&&shards[0]==3,"other game");
        Check(flow.Begin(video,game,bonus),"new request");
        video.callback(VideoResult.Earned);video.callback(VideoResult.Earned);
        Check(Poll(1,game,out var earned)&&earned==VideoResult.Earned&&shards[0]==6,"three extra shards");
        Check(!Poll(1,game,out _)&&shards[0]==6&&!flow.Begin(video,Reload(game),bonus),"persistent one shot");
        int trials=0;
        for(int i=0;i<120;i++)for(int m=0;m<=9;m++){
            var g=new SlotGame{index=i,mechanic=m,capacity=4};g.Reset(book);
            for(int n=0;n<4;n++){
                int j=g.all.Where(g.Free).Where(a=>!g.board.tray.Any(k=>g.Face(k)==g.Face(a))).DefaultIfEmpty(-1).First();
                if(j<0)break;
                g.Place(j);
            }
            if(!g.Lost)continue;
            int left=g.Left;var offer=VideoPlacement.Rescue;
            Check(flow.Begin(video,g,offer),"offer rescue");
            video.callback(VideoResult.Closed);Poll(1,g,out _);
            Check(g.Left==left&&g.Lost&&!g.rescued,"cancel rescue");
            Check(flow.Begin(video,g,offer),"reopen rescue");
            video.callback(VideoResult.Earned);video.callback(VideoResult.Earned);
            Check(Poll(1,g,out var paid)&&paid==VideoResult.Earned&&g.rescued&&g.Left==left-8&&g.board.tray.Count==0,"clear four");
            Check(!Poll(1,g,out _)&&g.undo.Count==0&&!flow.Begin(video,g,offer),"no duplicate");
            if(i==119&&m==1){
                var restored=Reload(g);restored.Link(book);
                Check(restored.rescued&&restored.Left==left-8&&restored.Advice()>=0,"resume after rescue");
            }
            while(!g.Won){
                int next=g.Advice();
                Check(next>=0&&g.Place(next)>=0&&!g.Lost,"rescue path "+i+"/"+m);
            }
            trials++;
        }
        Check(trials>300,"rescue coverage");
        Console.WriteLine("REWARDS PASS "+trials+" full trays, cancellations, duplicate, failed, stale, timeout and shard grants");
    }
    static void CheckSpells(PuzzleBook book){
        using var file=JsonDocument.Parse(File.ReadAllText("Assets/Resources/Bloom.json"));
        var people=file.RootElement.GetProperty("people");
        Check(people.GetArrayLength()==27,"spell catalog");
        int trials=0;
        for(int who=0;who<27;who++){
            int[] power=people[who].GetProperty("power").EnumerateArray().Select(n=>n.GetInt32()).ToArray();
            for(int mechanic=0;mechanic<=9;mechanic++)foreach(bool stored in new[]{false,true}){
                var g=new SlotGame{mode=0,capacity=4,index=119,mechanic=mechanic};
                g.Reset(book);
                if(stored)Check(g.Place(g.puzzle.path[0])==0,"spell tray");
                var preview=g.SpellTargets(who,power[0]);
                Check(!g.cast&&preview.Length>0&&preview.Distinct().Count()==preview.Length,"dry run");
                if(stored)Check(preview.First()==g.board.tray[0],"tray priority");
                int before=g.Left;
                int pairs=g.ApplySpell(who,power);
                Check(pairs*2>=preview.Length&&before-g.Left==pairs*2&&g.cast&&g.undo.Count==0,"cost");
                Check(preview.All(i=>!g.Live(i)&&!g.board.tray.Contains(i)),"all targets cleared");
                if(g.board.prize.Length>0)
                    Check(g.board.triggered==g.board.prize.All(i=>!g.Live(i)&&!g.board.tray.Contains(i)),"prize timing");
                Check(g.bonusHints==power[1]&&g.bonusUndos==power[2]&&g.bonusShuffles==power[3]&&g.freeHints+g.freeUndos+g.freeShuffles==0,"skill tools");
                Check(g.ApplySpell(who,power)==0&&g.Left==before-pairs*2,"cast once");
                if(!g.Won)Check(g.Advice()>=0,"playable after skill "+who+"/"+mechanic);
                g.Reset(book);
                Check(!g.cast&&g.freeHints+g.freeUndos+g.freeShuffles==0,"fresh attempt");
                trials++;
            }
        }
        Console.WriteLine("SKILL PASS "+trials+" cases, 27 companions, 10 mechanics, tray priority, bonus and reset");
    }
    static void CheckIntro(){
        Check(LuinMotion.Order.SequenceEqual(new[]{1,4,2,0,6}),"intro faces");
        for(int step=0;step<=5;step++){
            Check(LuinMotion.Poses[step]>=0&&LuinMotion.Poses[step]<3,"intro atlas");
            foreach(bool zh in new[]{false,true})foreach(bool tray in new[]{false,true}){
                if(step==5&&tray)continue;
                string line=LuinMotion.Line(step,tray,zh);
                Check(line.Length>0&&!line.Contains("簪")&&!line.ToLowerInvariant().Contains("hairpin"),"intro copy");
                if(zh)Check(line.Split('\n').All(s=>s.Length<=9),"intro line length");
            }
        }
        // Landmark coordinates in the three original atlas cells.
        int[][] fixedPoints={
            new[]{300,92,256,174,347,315,172,354,463,412,281,525,423,599,323,802},
            new[]{240,112,177,365,287,334,113,362,367,324,254,542,456,531,269,790},
            new[]{210,98,156,118,231,313,77,342,437,343,234,531,389,524,213,792}
        };
        for(int pose=0;pose<3;pose++){
            var points=fixedPoints[pose];
            for(int i=0;i<points.Length;i+=2)
                Check(LuinWeights.Sample(pose,points[i],points[i+1])==(0f,0f,0f),"pinned landmark");
            float l=0,r=0,a=0,b=0;
            for(int row=0;row<=168;row++)for(int col=0;col<=92;col++){
                var v=LuinWeights.Sample(pose,col*592f/92,row*888f/168);
                float amount=v.left+v.right+Math.Abs(v.wing);
                Check(amount>=0&&amount<=1.0001f,"overlapping regions");
                if(row<21||row>60)Check(amount==0,"no local displacement on head or lower body");
                l+=v.left;r+=v.right;a+=Math.Max(0,v.wing);b+=Math.Max(0,-v.wing);
            }
            Check(Math.Min(l,r)>20&&Math.Min(a,b)>8,"two motion regions "+pose);
        }
        LuinMotion reference=null;
        foreach(int fps in new[]{120,60,30}){
            var m=new LuinMotion();
            m.Begin(true);
            Check(m.Pan==0&&m.Pull==0,"opening camera");
            float sway=0,bounce=0;
            for(int n=0;n<fps*8;n++){
                if(n==fps*2)Check(m.Pan==1&&m.Pull==1,"short camera move");
                if(n==fps*4){Check(m.Pull==1,"full pose");m.Cue(true);}
                if(n==fps*6){Check(m.Pull==1,"locked shot");m.Cue(true);}
                m.Advance(1f/fps);
                sway=Math.Max(sway,Math.Abs(m.lift));
                bounce=Math.Max(bounce,Math.Abs(m.left-m.right));
                Check(Math.Abs(m.left)<.03f&&Math.Abs(m.right)<.03f&&sway<.0231f,"bounded movement");
            }
            Check(sway>.018f&&bounce>.002f&&m.Pull==1,"fixed framing with motion");
            if(reference!=null)Check(Math.Abs(m.lift-reference.lift)+Math.Abs(m.left-reference.left)<.0001f,"frame rate");
            reference=m;
        }
        Console.WriteLine("LUIN PASS bilingual tutorial, hover, wings, fixed lower body and small camera move at 30/60/120 fps");
    }
    public static void Run(){
        CheckIntro();
        var book=UnityEngine.JsonUtility.FromJson<PuzzleBook>(File.ReadAllText("Assets/Resources/FourSlots.json"));
        CheckSpells(book);
        string[] normal=Journey(book,0),fast=Journey(book,1),slow=Journey(book,-1);
        var rows=new List<string>{"关卡,章节,轮次,轮内关卡,基础难度,标准题号,标准张数,标准机关,顺利题号,顺利张数,顺利机关,受阻题号,受阻张数,受阻机关"};
        for(int l=0;l<288;l++)
            rows.Add(string.Join(",",l+1,l/24+1,l/36+1,l%36+1,book.curve[l%36],normal[l],fast[l],slow[l]));
        File.WriteAllLines("SatinBloom-288.csv",rows,new System.Text.UTF8Encoding(true));
        var stats=new Campaign();
        var g=stats.Deal(book,35,Seed);
        int original=g.index;
        Campaign.NoteLoss(g);Campaign.NoteLoss(g);stats.Restart(book,g,Seed,true);
        Check(g.losses==1&&g.index==original&&g.Advice()>=0,"retry same");
        Campaign.NoteLoss(g);stats.Restart(book,g,Seed,true);
        Check(g.index!=original&&g.mechanic==0&&g.puzzle.tier==8,"retry easier");
        int second=g.index;
        stats.Restart(book,g,Seed,true);
        Check(g.index==second&&g.losses==2,"manual restart");
        Solve(g);
        Check(stats.Complete(g)&&stats.Adjustment(36)==-2,"carry assistance");
        Check(new ClearSample{pairs=8,tools=3,seconds=10}.Score<0,"tool use");
        Check(new ClearSample{pairs=8,seconds=95}.Score<0,"duration");
        Check(TileMotion.Press(.06f)<.95f&&TileMotion.Scale(.24f)>1.10f&&TileMotion.Scale(.88f)<1,"rebound");
        Check(Math.Abs(TileMotion.Scale(1)-1)<.001&&TileMotion.Travel(1)==1&&TileMotion.Lift(1)==0,"landing");
        Console.WriteLine("CAMPAIGN PASS 3 x 288 playable deals, 12-48 tiles, 9 mechanics, retries, save reload, replay and bounce");
        RewardChecks(book);
        CheckBreaks();
    }
}
