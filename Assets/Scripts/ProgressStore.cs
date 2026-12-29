// [INPUT]: 本机目录和 JsonUtility。
// [OUTPUT]: Profile 与双代存档校验恢复。
// [POS]: 游戏运行时中的ProgressStore。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using System;
using System.Linq;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEngine;

namespace SatinBloom {
[Serializable] public class Profile {
    public int theme,themeFlags,luinVisits;
    public int schema=1,cleared,partner=-1,tickets,lastClaim,streak,dailyWon,giftDay,adDay,rewards,refills,tailorDay,choiceDay,chapters,visits,opens;
    public long lastSeen,lastAd,lastOpen;
    public bool hapticsOff;
    public bool musicOff,orderedAlbum;
    public int legacyPrintCount;
    public bool sound=true,ads=true,motion=true,auto=true,dim=true,intro,seenPair,adChest,chinese;
    public int[] stars=new int[288],retries=new int[288],shards=new int[27],wearing=new int[27],scenes=new int[27];
    public bool[] bought=new bool[27],sky=new bool[27],fresh=new bool[27];
    public float[] bestTime=new float[288];
    public Round main,daily,lesson;
    public Journey slots;
    public string route="Title", portraitId=""; public int person, shelfPage; public bool favoritesOnly; public List<string> favorites=new List<string>(); public string[] displayed=new string[27];
    public List<string> events=new List<string>();
    public static int Day=>(DateTime.Today-new DateTime(1970,1,1)).Days;
    public static long Now=>DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    public bool Has(int i)=>i>=0&&i<27&&cleared>Catalog.Current.people[i].unlock;
    public int Current=>main!=null&&!main.done?main.level:Math.Min(287,cleared);
    public bool Available(int i,int style){
        if(!Has(i))return false;
        var p=Catalog.Current.people[i];if(!p.styles.Contains(style))return false;
        int required=p.Required(style);return required<0?bought[i]:cleared>required;
    }
    public bool Wear(int i,int style){
        if(!Has(i)||!Catalog.Current.people[i].styles.Contains(style))return false;
        if(!Available(i,style)){
            if(style!=3+i||i>1||shards[i]<9)return false;
            shards[i]-=9;bought[i]=true;
        }
        wearing[i]=style;return true;
    }
    public bool ToggleStar(int i){
        if(!Has(i))return false;
        if(!sky[i]){if(shards[i]<12)return false;shards[i]-=12;sky[i]=true;}
        scenes[i]=scenes[i]==12?0:12;return true;
    }
    public void Midnight(){
        if(adDay==Day)return;
        adDay=Day;rewards=refills=opens=0;adChest=false;
    }
    public bool CheckIn(){
        if(lastClaim>=Day)return false;
        streak=lastClaim==Day-1?streak+1:1;lastClaim=Day;
        tickets+=streak%7==0?3:1;shards[Math.Max(0,partner)]+=streak%7==0?5:1;
        return true;
    }
    public void Finish(Round r){
        if(r.done||r.left!=0)return;
        r.done=true;
        if(r.daily>0){
            if(r.daily==Day&&dailyWon<Day){dailyWon=Day;shards[r.beneficiary]+=3;r.claimed=true;}
            return;
        }
        int l=r.level;var cfg=Catalog.Current.levels[l];int i=cfg.fairy;
        r.first=l==cleared;
        if(r.first){cleared++;shards[i]+=3;if(l==0)partner=0;if(cfg.style>=0)fresh[i]=true;}
        r.grade=1+(r.best>=3?1:0)+(r.best>=6?1:0);
        stars[l]=Math.Max(stars[l],r.grade);retries[l]=0;
        if(bestTime[l]<=0||bestTime[l]>r.elapsed){bestTime[l]=r.elapsed;r.record=true;}
    }
    public void Track(string eventName){
        events.Add(Now+"|"+eventName);
        if(events.Count>300)events.RemoveRange(0,events.Count-300);
    }
    public void Restore(){
        if(schema!=1||cleared<0||cleared>288||stars.Length!=288||wearing.Length!=27)throw new InvalidDataException("Profile version");
        foreach(var g in new[]{main,daily,lesson}){
            if(g==null)continue;
            if(g.t==null||g.t.Length==0||g.path==null||g.path.Length==0)continue;
            if(g.tray.Count>4||g.left!=g.t.Count(a=>!a.gone)+g.park.Count+g.tray.Count)throw new InvalidDataException("Inconsistent tray");
            g.Link();
        }
        if(main?.t==null||main.t.Length==0)main=null;
        if(daily?.t==null||daily.t.Length==0)daily=null;
        if(lesson?.t==null||lesson.t.Length==0)lesson=null;
    }
}

// Two independent generations. A torn write leaves the previous snapshot readable.
// A checksum-valid pending file can be recovered after a power loss before rename.
public sealed class ProgressStore {
    [Serializable] class Snapshot {public long sequence;public string data,checksum;}
    public readonly string directory;
    public long Revision {get;private set;}
    public string Error {get;private set;}
    bool readOnly;
    public ProgressStore(string directory){this.directory=directory;}
    string FileAt(long generation)=>Path.Combine(directory,"save-"+(generation%2)+".json");
    static string Check(string json){
        using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(json)));
    }
    public Profile Read(){
        Profile chosen=null;bool any=false;Revision=0;
        foreach(var name in new[]{FileAt(0),FileAt(1),FileAt(0)+".tmp",FileAt(1)+".tmp"}){
            if(!File.Exists(name))continue;
            any=true;
            try{
                var snap=JsonUtility.FromJson<Snapshot>(File.ReadAllText(name));
                if(snap.sequence<=Revision||snap.checksum!=Check(snap.data))continue;
                var p=JsonUtility.FromJson<Profile>(snap.data);p.Restore();
                chosen=p;Revision=snap.sequence;
            }catch(Exception e){Debug.LogWarning("Skipped unreadable snapshot: "+e.Message);}
        }
        readOnly=chosen==null&&any;
        if(readOnly)Error="Save damaged. Originals protected.";
        return chosen??new Profile{chinese=Application.systemLanguage.ToString().StartsWith("Chinese")};
    }
    public bool Write(Profile p){
        if(readOnly)return false;
        try{
            Directory.CreateDirectory(directory);
            p.lastSeen=Profile.Now;
            var snap=new Snapshot{sequence=Revision+1,data=JsonUtility.ToJson(p)};
            snap.checksum=Check(snap.data);
            string dest=FileAt(snap.sequence),tmp=dest+".tmp";
            byte[] bytes=Encoding.UTF8.GetBytes(JsonUtility.ToJson(snap));
            using(var file=new FileStream(tmp,FileMode.Create,FileAccess.Write,FileShare.None)){
                file.Write(bytes,0,bytes.Length);file.Flush(true);
            }
            if(File.Exists(dest))File.Delete(dest);
            File.Move(tmp,dest);Revision=snap.sequence;Error=null;return true;
        }catch(Exception e){Error="Save failed: "+e.Message;Debug.LogError(Error);return false;}
    }
}
}
