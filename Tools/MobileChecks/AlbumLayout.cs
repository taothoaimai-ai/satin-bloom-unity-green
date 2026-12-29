// Review fixture for the hosted runner. Uses the same card transforms, slot
// bounds and icon atlas as the player. This is a layout diagram, not a Unity capture.
using System;
using System.IO;
using System.Text;
using System.Text.Json;
using SatinBloom;
using UnityEngine;

static class AlbumLayout {
    public static void Write(){
        var frame=MobileFrame.Fit(390,844,new Rect(0,0,390,844),true);
        const string res="Assets/Resources/";
        var grid=JsonDocument.Parse(File.ReadAllText(res+"Pearls.json")).RootElement.GetProperty("grids")[0].GetProperty("cells");
        var art=new StringBuilder();
        art.Append("<!doctype html><meta charset=utf-8><style>body{margin:0}svg{display:block;text-anchor:middle;font:600 14px sans-serif;fill:#163e56}</style>");
        art.Append("<svg xmlns='http://www.w3.org/2000/svg' width='806' height='570'><defs><linearGradient id='sky' x2='.25' y2='1'><stop stop-color='#f2fcff'/><stop offset='1' stop-color='#dae5fd'/></linearGradient><clipPath id='window'><rect width='390' height='570'/></clipPath>");
        foreach(string id in new[]{"paper0","arch","hero0","lace0","look0","pearl0","mini0"}){
            string src=Convert.ToBase64String(File.ReadAllBytes(res+"Art/"+id+".bytes"));
            art.Append($"<image id='{id}' width='1' height='1' preserveAspectRatio='none' href='data:image/png;base64,{src}'/>");
        }
        art.Append("<filter id='defocus'><feGaussianBlur stdDeviation='1.3'/></filter></defs><rect width='806' height='570' fill='url(#sky)'/><g clip-path='url(#window)'><text x='195' y='36' style='font:700 23px serif'>Rosa</text>");
        void Box(float x,float y,float w,float h,float radius,string color)=>
            art.Append($"<rect x='{x}' y='{y}' width='{w}' height='{h}' rx='{radius}' fill='{color}'/>");
        void Icon(int id,float cx,float cy,float width,float height){
            int a=id*4;
            art.Append($"<svg x='{cx-width/2}' y='{cy-height/2}' width='{width}' height='{height}' viewBox='{grid[a]} {grid[a+1]} {grid[a+2]} {grid[a+3]}'><use href='#pearl0' transform='scale(1254)'/></svg>");
        }
        var rect=frame.DeckCard;float w=rect.width,h=rect.height;
        string Arch(float inset,float radius){
            float x=w*.5f-inset,y=h*.5f-inset;
            return $"M {-x} {-y+x} a {x} {x} 0 0 1 {x*2} 0 V {y-radius} q 0 {radius} {-radius} {radius} H {-x+radius} q {-radius} 0 {-radius} {-radius} Z";
        }
        foreach(var (index,id) in new[]{(-1,"look0"),(1,"lace0"),(0,"hero0")}){
            var c=frame.CardPose(index,0);float cy=c.y-rect.center.y+282;
            art.Append($"<g transform='translate({c.x} {cy}) rotate({-c.angle}) scale({c.size})'>");
            if(index!=0)art.Append("<g filter='url(#defocus)'>");
            art.Append($"<path d='{Arch(0,22)}' fill='#f2fcff'/><path d='{Arch(3,19)}' fill='#e3c48d'/><path d='{Arch(5,17)}' fill='#f2fcff'/>");
            art.Append($"<clipPath id='cover{id}'><path d='{Arch(8,15)}'/></clipPath><g clip-path='url(#cover{id})'>");
            void Image(string name,float width,float height)=>art.Append($"<use href='#{name}' transform='translate({-width/2} {-height/2}) scale({width} {height})'/>");
            Image("paper0",w-16,h-16);Image("arch",w-10,h-10);Image(id,(h-28)*552/1003,h-28);
            art.Append("</g>");
            if(index!=0)art.Append($"<path d='{Arch(0,22)}' fill='#102b4a25'/></g>");
            art.Append("</g>");
        }
        art.Append("<text x='195' y='535'>Original</text></g><text x='598' y='36'>4 / 5 / 6</text>");
        for(int count=4;count<=6;count++){
            float y=131+(count-4)*155;
            art.Append($"<g transform='translate(403 {y-frame.tray})'>");
            Box(0,frame.tray-66,390,132,20,"#193f53");
            var avatar=frame.SpellButton;
            Box(avatar.x,avatar.y,avatar.width,avatar.height,32,"#d6edf6");
            Icon(9,avatar.center.x,frame.tray,32,32);
            for(int k=0;k<Math.Min(6,count+1);k++){
                var cell=frame.RackCell(count,k);
                Box(cell.x,cell.y,cell.width,cell.height,9*frame.Unit,k<count?"#cbdde5":"#45748a");
                if(k<count)continue;
                Icon(35,cell.center.x,frame.tray,cell.width*.76f,cell.width*.76f);
                var badge=frame.ExpansionBadge(count);
                Box(badge.x,badge.y,badge.width,badge.height,badge.height/2,"#226884");
                Icon(34,badge.center.x,badge.center.y,18*frame.Unit,17*frame.Unit);
            }
            art.Append("</g>");
        }
        art.Append("</svg>");
        File.WriteAllText("AlbumLayout.html",art.ToString());
    }
}
