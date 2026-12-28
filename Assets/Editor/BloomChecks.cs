// [INPUT]: 参考牌局、画册和存档。
// [OUTPUT]: 参考解法、素材完整性与恢复校验。
// [POS]: 编辑器中的BloomChecks。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using UnityEngine;
using System;
using System.IO;
using System.Linq;
using SatinBloom;

public static class BloomChecks {
    [Serializable] class Golden {public Board[] boards;}
    [Serializable] class Board {public uint seed; public string layout,path;}
    static void Need(bool ok,string msg){if(!ok)throw new Exception("Check failed: "+msg);}
    public static void Check(){
        var cat=Catalog.Current=JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("Bloom").text);
        var expected=JsonUtility.FromJson<Golden>(File.ReadAllText("Assets/Editor/Reference.json"));
        Need(cat.levels.Length==288&&cat.people.Length==27&&cat.people.Sum(a=>a.styles.Length)==86,"catalog");
        Need(cat.levels.Count(l=>l.style<0)==204,"memory count");
        var art=JsonUtility.FromJson<Portfolio>(Resources.Load<TextAsset>("Portraits").text).items;
        Need(art.Length>0&&art.Select(x=>x.sha256).Distinct().Count()==art.Length&&art.Select(x=>x.id).Distinct().Count()==art.Length,"unique portrait IDs and files");
        using(var digester=System.Security.Cryptography.SHA256.Create()){
            foreach(var item in art){
                Need(item.name==cat.people[item.who].name&&item.id.StartsWith(item.name+"-"),"person "+item.id);
                Need(Resources.Load<TextAsset>("Art/Thumbs/"+item.id),"preview "+item.id);
                string filename=Path.Combine(Application.streamingAssetsPath,item.Relative);
                using(var stream=File.OpenRead(filename)){
                    var digest=BitConverter.ToString(digester.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
                    Need(digest==item.sha256,"master "+item.id);
                }
            }
        }
        for(int i=0;i<cat.poses.Length;i++){
            var mask=Resources.Load<TextAsset>("Rigs/rig"+i);
            Need(mask&&mask.bytes.Length==93*169*4,"motion rig "+i);
        }
        Debug.Log("BLOOM ART PASS "+art.Length+" portraits, "+art.Select(x=>x.who).Distinct().Count()+" characters, "+cat.poses.Length+" rigs");
        var p=new Profile();
        int benches=0,total=0;
        for(int l=0;l<288;l++){
            var gold=expected.boards[l];
            var g=Deal.Create(l,gold.seed,cat);
            var layout=string.Join(";",g.t.Select(a=>$"{(int)(a.x*2)},{(int)(a.y*2)},{a.z},{a.f}"));
            Need(layout==gold.layout,"level "+(l+1)+" layout");
            Need(string.Join(",",g.path)==gold.path,"level "+(l+1)+" solution");
            Need(g.Pick(g.path[0])==-1&&g.Undo(true)&&g.cursor==0,"undo");
            foreach(int i in g.path){
                if(g.tray.Count==4){Need(g.Park(),"parking "+l);benches++;}
                Need(g.Pick(i)>=-1,"solution "+l+" #"+i);total++;
            }
            Need(g.left==0&&g.park.Count==0&&g.tray.Count==0,"finish "+l);
            p.Finish(g);p.Finish(g);
            Need(p.cleared==l+1&&p.shards.Sum()==3*(l+1),"no duplicate rewards "+l);
        }
        for(int i=0;i<27;i++){
            var a=cat.people[i];Need(a.tiles.Length>=26&&a.lines.Length==6,"fairy "+i);
            foreach(int s in a.styles){
                Need(Resources.Load<TextAsset>("Art/"+cat.Art(i,s))&&Resources.Load<TextAsset>("Art/"+cat.Art(i,s,true)),"art "+i);
                Need(p.Wear(i,s)&&p.wearing[i]==s,"wear "+i+" "+s);
            }
            for(int j=0;j<3;j++)Need(Resources.Load<AudioClip>("Voices/v"+i+"_"+j),"voice "+i);
            var g=Deal.Create(i,86941,cat);g.Pick(g.path[0]);g.Cast(i,cat);
            Need(g.left<g.t.Length&&g.used&&g.history.Count==0&&g.left%2==0,"spell "+i);
            g.Shuffle();foreach(int id in g.path)Need(g.Pick(id)>=-1,"shuffle");
            Need(g.left==0,"shuffle solver "+i);
        }
        var t=Round.Tutorial();foreach(int i in t.path)Need(t.Pick(i)>=-1,"tutorial");Need(t.left==0,"tutorial clear");
        var dir="Temp/Checks-"+Guid.NewGuid();
        var store=new ProgressStore(dir);var profile=store.Read();
        Need(profile.CheckIn()&&!profile.CheckIn(),"check in");
        profile.main=Deal.Create(0,838383,cat);profile.daily=Deal.Create(1,888,cat);profile.daily.daily=Profile.Day;
        profile.main.Pick(profile.main.path[0]);Need(store.Write(profile),"save");
        profile.main.Pick(profile.main.path[1]);Need(store.Write(profile),"save2");
        var fresh=new ProgressStore(dir).Read();Need(fresh.main.tray.Count==0&&fresh.main.history.Count==2&&fresh.daily.daily==Profile.Day,"continue");
        Need(fresh.main.Undo(true)&&fresh.main.tray.Count==1,"undo on reopen");
        File.WriteAllText(Path.Combine(dir,"save-0.json"),"{");
        var recover=new ProgressStore(dir).Read();Need(recover.main.tray.Count==1,"fallback");
        Debug.Log($"BLOOM CHECK PASS | 288 JS reference boards and solutions | {total} actions | {benches} parks | tutorial, 86 outfits, 27 skills, 81 recordings, save + fallback");
    }
}
