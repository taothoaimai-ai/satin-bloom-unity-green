// [INPUT]: 场景、Catalog、ProgressStore 与 uGUI。
// [OUTPUT]: 页面图层、触摸路由、教学恢复、有效游戏时间、技能过场、激励回调与立绘读取。
// [POS]: 游戏运行时中的BloomGame。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;

namespace SatinBloom {
[Serializable] public sealed class Portrait {
    public string name,id,sha256;
    public int width,height,who,rank;
    public int[] focus;
    public bool hasAlpha;
    public string Relative=>"Portraits/"+name+"/"+id+".png";
}
[Serializable] public sealed class Portfolio {public Portrait[] items;}

public partial class BloomGame : MonoBehaviour {
    bool dirty=true, held, dragged, pinched;
    Profile save;
    Catalog data;
    Portrait[] portraits;
    ProgressStore store;
    AudioSource fx,voice,music;
    string qa,route,notice="";
    public static IRewardedVideo RewardedVideo {get;set;}
    public static ILevelInterstitial LevelInterstitial {get;set;}
    readonly LevelBreaks breaks=new LevelBreaks();
    readonly RewardFlow videoFlow=new RewardFlow();
    float readyCheck;
    bool videoReady,videoNotice;
    float since,pulseAt=-10,zoom=1,noticeEnd;
    Vector2 origin,pan,dragStart,pressAt;
    Action pressed;
    Rect pressedZone;
    RawImage pulse;
    string focusId;
    Texture2D fullRes;
    Coroutine fetch;
    string requestId;
    float loadedAt;
    int direction=1;
    string L(string cn,string en)=>save.chinese?cn:en;
    Portrait[] Group(int i)=>portraits.Where(p=>p.who==i).ToArray();
    Portrait Current=>portraits.FirstOrDefault(p=>p.id==save.portraitId);
    string Preferred(int i)=>save.displayed[i];
    void Awake(){
        Application.targetFrameRate=60;QualitySettings.vSyncCount=0;
        var args=Environment.GetCommandLineArgs();
        int styleFlag=Array.IndexOf(args,"-rewardFrame");
        if(styleFlag>=0&&styleFlag+1<args.Length&&int.TryParse(args[styleFlag+1],out int style))
            rewardFrame=Mathf.Clamp(style,0,3);
        int q=Array.IndexOf(args,"-bloomQa");
        if(q>=0&&q+1<args.Length){qa=args[q+1];Application.runInBackground=true;SimulateInsets(args);}
        data=Catalog.Current=JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("Bloom").text);
        portraits=JsonUtility.FromJson<Portfolio>(Resources.Load<TextAsset>("Portraits").text).items;
        string dir=qa==null?Application.persistentDataPath:Path.Combine(qa,"testsave");
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        bool previewAlbum=qa==null&&Array.IndexOf(args,"-galleryPreview")>=0;
        if(qa==null)dir=Path.GetFullPath(Path.Combine(Application.dataPath,"..",previewAlbum?"GalleryPreview":"Saves"));
#endif
        store=new ProgressStore(dir);save=store.Read();
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        if(previewAlbum){
            save.cleared=data.levels.Length;save.intro=true;save.route="Collection";
        }
#endif
        if(save.displayed==null||save.displayed.Length!=data.people.Length)save.displayed=new string[data.people.Length];
        save.favorites=save.favorites??new List<string>();
        save.person=Mathf.Clamp(save.person,0,data.people.Length-1);
        if(qa!=null){save=new Profile{chinese=true};save.sound=false;}
        ReadPrints();
        route=save.route;
        if(route=="Outfits"&&!save.Has(save.person))route="Collection";
        if(route=="Viewer"&&!ValidId(save.person,save.portraitId))route="Collection";
        fx=gameObject.AddComponent<AudioSource>();voice=gameObject.AddComponent<AudioSource>();
        music=gameObject.AddComponent<AudioSource>();
        music.playOnAwake=false;music.loop=true;music.spatialBlend=0;
        music.clip=Resources.Load<AudioClip>("Sound/PearlTide");
        music.volume=0;music.mute=qa!=null;
        if(music.clip&&!save.musicOff)music.Play();
        CreateUI();since=Time.unscaledTime;
        InitSlots();
        if(qa==null&&route!="Title"){
            resumePage=route;
            route="Title";
        }
#if UNITY_STANDALONE_WIN
        if(qa==null&&Array.IndexOf(args,"-bloomIntro")>=0){resumePage=null;BeginGuide();}
#endif
        if(qa!=null&&Array.IndexOf(args,"-slotCheck")>=0){StartCoroutine(InspectSlots());return;}
        if(qa!=null)StartCoroutine(Inspect());
    }
    void Commit(){
        if(store==null||save==null)return;
        save.route=route=="Title"&&resumePage!=null?resumePage:route;store.Write(save);
    }
    void OnApplicationPause(bool pause){if(pause){CancelTouch();Commit();}}
    void OnApplicationFocus(bool active){if(!active){CancelTouch();Commit();}}
    void OnApplicationQuit()=>Commit();
    void OnDestroy(){
        foreach(var material in portraitsById.Values)Destroy(material);
        if(gardenDepth)Destroy(gardenDepth);
        if(sealArt)Destroy(sealArt);
        if(reverseArt)Destroy(reverseArt);
        if(sweepArt)Destroy(sweepArt);
        if(clearTile)Destroy(clearTile);
        if(mutedTile)Destroy(mutedTile);
        if(pinchedTile)Destroy(pinchedTile);
        if(homeWindow)Destroy(homeWindow);
        if(homeMist)Destroy(homeMist);
        if(homeShadow)Destroy(homeShadow);
        if(veil)Destroy(veil);
        foreach(var material in cardPaints.Values)Destroy(material);
        foreach(var material in casts.Values)Destroy(material);
        foreach(var material in paints.Values)Destroy(material);

    }
    void Tick(){
        if(!save.sound)return;
        var clip=Resources.Load<AudioClip>("Sound/impactGlass_light_003");
        if(clip)fx.PlayOneShot(clip,.34f);
    }
    void Notice(string msg){videoNotice=false;notice=msg;noticeEnd=Time.unscaledTime+1.5f;dirty=true;}
    bool settingsFromMap;
    void Go(string dst){
        if(bare)ClosePicture();
        if(dst=="Settings"&&route!="Privacy"&&route!="Themes")settingsFromMap=route=="Map";
        route=dst;since=Time.unscaledTime;held=false;notice="";dragged=false;
        if(dst=="Table")printIndex=0;
        if(dst!="Viewer"){bare=false;zoom=1;pan=Vector2.zero;voice.Stop();}
        dirty=true;Commit();
    }
    void Back(){
        if(bare||warming||breaks.Busy)return;
        if(videoFlow.Busy){CancelVideo();return;}
        if(sheet=="casting"){FinishSpell();return;}
        if(moving)return;
        if(route=="Guide"){if(galleryPose>=0)ShowLuin(-1);else LeaveGuide(false);return;}
        if(sheet!=""){if(sheet=="win"||sheet=="lost")OpenMap();else Overlay("");return;}
        if(route=="Themes"){if(previewTheme>=0){previewTheme=-1;dirty=true;}else if(tryTheme>=0){tryTheme=-1;dirty=true;}else Go("Settings");return;}
        if(route=="Map"&&shelfPreview){ReturnToShelf();return;}
        if(route=="Privacy"){Go("Settings");return;}
        if(route=="Settings"&&settingsFromMap){Go("Map");return;}
        if(route=="Table"){OpenMap();return;}
        if(route=="Viewer")Go("Outfits");
        else if(route=="Outfits")Go("Collection");
        else if(route=="Collection")Go("Map");
        else if(route!="Title")Go("Title");
    }
    Vector2 Point(Vector2 v)=>layout.Local(v);
    void Press(Vector2 pos){
        if(warming||(route=="Title"&&dirty)||((bare||InDeck)&&dirty)||(route=="Guide"&&(moving||dirty))){CancelTouch();return;}
        if(!layout.safe.Contains(pos)){CancelTouch();return;}
        lastContact=Time.unscaledTime;pointerAim=new Vector2(Mathf.Clamp(pos.x/195-1,-1,1),Mathf.Clamp((pos.y-422)*2/layout.content.height,-1,1));
        pressedTile=Hit(pos);scrollStart=scroll;
        held=true;dragged=false;pressed=null;pressAt=origin=pos;dragStart=pan;pulseAt=Time.unscaledTime;
        for(int i=taps.Count-1;i>=0;i--){
            if(!taps[i].rect.Contains(pos))continue;
            pressed=taps[i].action;pressedZone=taps[i].rect;StartPressSpring(pressedZone);return;
        }
        if(InDeck){
            string id=CardAt(pos);
            if(id!=null){pressedZone=layout.safe;pressed=()=>SelectCard(id);}
            return;
        }
        if(pressedTile>=0){
            int id=pressedTile;pressedZone=cells[id];pressed=()=>ChooseTile(id);
        }
    }
    void Drag(Vector2 pos){
        pressAt=pos;var d=pos-origin;
        lastContact=Time.unscaledTime;pointerAim=new Vector2(Mathf.Clamp(pos.x/195-1,-1,1),Mathf.Clamp((pos.y-422)*2/layout.content.height,-1,1));
        if(route=="Map"&&sheet==""&&Mathf.Abs(d.y)>10){scroll=Mathf.Clamp(scrollStart-d.y,0,layout.maxScroll);dirty=true;}
        if(d.sqrMagnitude>100)dragged=true;
        if(dragged&&bare&&zoom>1){pan=dragStart+d;LimitPan();}
    }
    void Release(Vector2 pos){
        if(!held)return;
        if(!layout.safe.Contains(pos)){CancelTouch();return;}
        Drag(pos);held=false;var d=pos-origin;
        if(peeking){peeking=false;dirty=true;pressed=null;return;}
        if(!bare&&route=="Table"&&dragged&&pressedTile>=0&&sheet==""&&!moving){
            int to=Hit(pos);
            if(to>=0&&to!=pressedTile){
                if(play.Free(pressedTile)&&play.Free(to)&&play.Face(to)==play.Face(pressedTile))StartCoroutine(Execute(pressedTile,to));
                else Notice(L("连两张相同的亮牌","Match two free tiles."));
            }else if(to==pressedTile||play.capacity>0&&layout.TrayZone.Contains(pos))ChooseTile(pressedTile);
        }
        else if(route=="Guide"&&dragged&&galleryPose<0&&GuideStep<5)GuideDrag(origin,pos);
        else if(!dragged&&pressed!=null&&Grow(pressedZone,6).Contains(pos)){if(!bare&&route!="Table"&&route!="Map")Tick();pressed.Invoke();}
        else if(zoom<=1&&Mathf.Abs(d.x)>42&&Mathf.Abs(d.x)>Mathf.Abs(d.y)*1.35f)Turn(d.x<0?1:-1);
        pressed=null;
    }
    void Turn(int step){
        direction=step;
        if(bare){
            if(route=="Outfits"&&zoom<=1&&Filtered(save.person).Length>1){
                ClosePicture();BrowseCard(step);deckOffset=0;
                OpenPicture(save.person,save.portraitId);
            }else if(route=="Viewer"&&zoom<=1){
                var ids=Filtered(save.person);
                if(ids.Length>1){Next(step);OpenPicture(save.person,save.portraitId);}
            }
            return;
        }
        if(route=="Guide"&&galleryPose>=0)ShowLuin((galleryPose+3+step)%3);
        if(route=="Themes"&&tryTheme>=0&&previewTheme<0){tryTheme=(tryTheme+4+step)%4;dirty=true;}
        else if(route=="Map"&&sheet=="")Browse(SelectedLevel+step);
        else if(route=="Viewer")Next(step);
        else if(route=="Collection")Page(step);
        else if(route=="Outfits")BrowseCard(step);
    }
    void ReadInput(){
        if(Input.GetKeyDown(KeyCode.Escape)){Back();return;}
        if(Input.GetKeyDown(KeyCode.RightArrow))Turn(1);
        if(Input.GetKeyDown(KeyCode.LeftArrow))Turn(-1);
        if(Input.touchCount>=2){
            var a=Input.GetTouch(0);var b=Input.GetTouch(1);CancelTouch();pinched=true;
            var now=a.position-b.position;
            var prev=now-a.deltaPosition+b.deltaPosition;
            if((bare||route=="Viewer")&&prev.magnitude>1)Zoom(zoom*now.magnitude/prev.magnitude,Point((a.position+b.position)/2));
            return;
        }
        if(pinched){if(Input.touchCount==0)pinched=false;return;}
        if(Input.touchCount==1){
            var a=Input.GetTouch(0);var p=Point(a.position);
            switch(a.phase){
                case TouchPhase.Began: Press(p);break;
                case TouchPhase.Canceled: CancelTouch();break;
                case TouchPhase.Ended: Release(p);break;
                default: if(held)Drag(p);break;
            }
            return;
        }
        Vector2 cursor=Point(Input.mousePosition);
        if((bare||route=="Viewer")&&Mathf.Abs(Input.mouseScrollDelta.y)>.01f)Zoom(zoom*Mathf.Pow(1.2f,Input.mouseScrollDelta.y),cursor);
        if(Input.GetMouseButtonDown(0))Press(cursor);
        if(Input.GetMouseButton(0)&&held)Drag(cursor);
        if(Input.GetMouseButtonUp(0))Release(cursor);
    }
    void CancelTouch(){springDown=-1;held=dragged=false;pulseAt=-10;pressed=null;pressedTile=-1;if(peeking){peeking=false;dirty=true;}}
    void Soundtrack(){
        if(!music||!music.clip)return;
        bool silent=save.musicOff||videoFlow.Busy||breaks.Busy;
        if(!silent&&!music.isPlaying){music.UnPause();if(!music.isPlaying)music.Play();}
        float level=silent?0:voice.isPlaying?.046f:route=="Table"?.139f:.178f;
        music.volume=Mathf.MoveTowards(music.volume,level,Time.unscaledDeltaTime*(level<music.volume?1.35f:.32f));
        if(silent&&music.volume<=0&&music.isPlaying)music.Pause();
    }
    void Update(){
        Soundtrack();
        UndoSprings();
        if(breaks.Busy){
            if(breaks.Completed(Time.unscaledDeltaTime,Time.unscaledTime)){CancelTouch();AdvanceLevel();}
            return;
        }
        bool resized=LayoutChanged;
        if(resized)Resize();
        bool waiting=videoFlow.Busy;
        if(waiting||sheet=="lost"||sheet=="win"||sheet=="refill"||
           route=="Table"&&sheet==""&&play.cast&&!moving)CheckVideo();
        bool endedSpell=sheet=="casting"&&Time.unscaledTime>=spellEnd;
        if(endedSpell)FinishSpell();
        if(route=="Table"&&sheet==""&&play!=null&&!play.done){
            if(warmArt.Count>0)warmArt.Clear();
            if(!waiting&&(play.timeLimit<=0||!moving&&!peeking)){
                int before=Mathf.CeilToInt(play.SecondsLeft);
                play.duration+=Time.unscaledDeltaTime;
                if(play.timeLimit>0&&before!=Mathf.CeilToInt(play.SecondsLeft))dirty=true;
            }
            if(!moving&&play.TimedOut){
                CancelTouch();Settle(0);sheet="lost";dirty=true;
            }
            if(!peeking&&!moving&&lastContact>=0&&Time.unscaledTime-lastContact<20f)
                play.activeSeconds+=Mathf.Min(Time.unscaledDeltaTime,.25f);
            if(!moving&&held&&!peeking&&!dragged&&Time.unscaledTime-pulseAt>=.32f&&layout.NameZone.Contains(origin)){
                peeking=true;dirty=true;
            }
        }
        if(route=="Map"&&sheet==""&&Mathf.Abs(Input.mouseScrollDelta.y)>.01f){
            scroll=Mathf.Clamp(scroll-Input.mouseScrollDelta.y*layout.maxScroll/23f,0,layout.maxScroll);dirty=true;
        }
        if(!resized&&!endedSpell&&(!waiting||videoFlow.Busy)&&qa==null)ReadInput();
        if(LayoutChanged)Resize();
        if(bare&&replyEnd>0&&Time.unscaledTime>replyEnd){replyEnd=0;dirty=true;}
        if(responseUntil>0&&Time.unscaledTime>responseUntil){responseUntil=0;dirty=true;}
        if(!string.IsNullOrEmpty(notice)&&Time.unscaledTime>noticeEnd){notice="";dirty=true;}
        if(dirty){
            if(rig)rig.enabled=false;


            StartDraw();focusId=null;
            if(bare)DrawPicture();
            else switch(route){
                case "Map": DrawMap();break;
                case "Guide": DrawGuide();break;
                case "Table": DrawTable();break;
                case "Collection": Collection();break;
                case "Outfits": Outfits();break;
                case "Viewer": Viewer();break;
                case "Settings": Settings();break;
                case "Themes": Themes();break;
                case "Privacy": Privacy();break;
                default: route="Title";Title();break;
            }
            if(focusId==null)ReleaseArt();
            if(videoFlow.Busy)WaitingForVideo();
            else if(store.Error!=null||notice!=""&&(videoNotice||sheet!="win"&&sheet!="lost")){
                float location=route=="Table"?layout.Top+Mathf.Min(121,layout.sky-116):
                               route=="Map"?layout.Bottom-151:layout.Bottom-140;
                bool narrow=route=="Table"&&location-layout.Top<87;
                var banner=sheet==""?Box(195,location,narrow?244:345,43):Box(195,layout.Top+20,345,37);
                Fill(banner,Col(0x061c30,.95f),18);
                Txt(store.Error??notice,Grow(banner,-5),14,Gold);
            }
            pulse=Fill(Box(0,0,28,28),Color.clear,14);
            EndDraw();StartPageSpring();
        }
        float time=Time.unscaledTime;
        foreach(var f in anim)f(time);
        SpringFrame(time);
        var age=Mathf.Clamp01((time-pulseAt)/.38f);
        pulse.rectTransform.anchoredPosition=new Vector2(pressAt.x,-pressAt.y);
        pulse.rectTransform.localScale=Vector3.one*(.52f+.78f*age);
        pulse.color=Fade(Gold,held?.24f:.38f*(1-age));
    }
    void ReleaseArt(){
        if(fetch!=null)StopCoroutine(fetch);fetch=null;requestId=null;
        if(fullRes)Destroy(fullRes);fullRes=null;
    }
    void Load(Portrait p){
        focusId=p.id;
        if(requestId==p.id)return;
        ReleaseArt();requestId=p.id;fetch=StartCoroutine(Receive(p));
    }
    IEnumerator Receive(Portrait p){
        string url=Application.streamingAssetsPath+"/"+p.Relative;
        if(!url.Contains("://"))url=new Uri(url).AbsoluteUri;
        var options=DownloadedTextureParams.Default;
        options.mipmapChain=true;options.readable=false;options.linearColorSpace=false;
        using(var req=UnityWebRequestTexture.GetTexture(url,options)){
            yield return req.SendWebRequest();
            if(p.id!=requestId)yield break;
            if(req.result!=UnityWebRequest.Result.Success){Debug.LogError(req.error);Notice(L("立绘加载失败","Unable to load portrait"));yield break;}
            fullRes=DownloadHandlerTexture.GetContent(req);fullRes.name=p.id;
            fullRes.filterMode=FilterMode.Trilinear;fullRes.anisoLevel=4;fullRes.mipMapBias=-.25f;fullRes.wrapMode=TextureWrapMode.Clamp;
            loadedAt=Time.unscaledTime;dirty=true;fetch=null;
        }
    }
}
}

