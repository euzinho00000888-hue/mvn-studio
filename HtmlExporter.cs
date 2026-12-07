using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.Json;

namespace MvnStudio;

public static class HtmlExporter
{
    static string Mime(string f) => Path.GetExtension(f).ToLowerInvariant() switch
    {
        ".png" => "image/png", ".jpg" or ".jpeg" => "image/jpeg", ".webp" => "image/webp", ".gif" => "image/gif",
        ".mp3" => "audio/mpeg", ".ogg" => "audio/ogg", ".wav" => "audio/wav", ".m4a" => "audio/mp4", _ => "application/octet-stream"
    };

    static string Rel(string kind) => kind == "sounds" ? "sounds/" : "assets/" + kind + "/";

    // embed=true  -> arquivo único com tudo em base64 (preview)
    // embed=false -> usa caminhos relativos (zip para site de jogos)
    public static string Build(string n, bool embed)
    {
        var g = Store.Load(n);
        var map = new Dictionary<string, string>();
        foreach (var k in new[] { "chars", "bg", "sounds" })
            foreach (var f in Store.Files(n, k))
                map[k + "/" + f] = embed
                    ? "data:" + Mime(f) + ";base64," + Convert.ToBase64String(File.ReadAllBytes(Path.Combine(Store.KindDir(n, k), f)))
                    : Rel(k) + Uri.EscapeDataString(f);
        return Template
            .Replace("__TITLE__", WebUtility.HtmlEncode(g.Title))
            .Replace("__ASSETS__", JsonSerializer.Serialize(map))
            .Replace("__DATA__", JsonSerializer.Serialize(g, Store.J));
    }

    // ZIP pronto pra subir em itch.io / Newgrounds / GameJolt (index.html na raiz)
    public static string ExportZip(string n)
    {
        var p = Path.Combine(FileSystem.CacheDirectory, n + "_html.zip");
        if (File.Exists(p)) File.Delete(p);
        using var fs = File.Create(p);
        using var z = new ZipArchive(fs, ZipArchiveMode.Create);
        var e = z.CreateEntry("index.html");
        using (var w = new StreamWriter(e.Open(), new UTF8Encoding(false))) w.Write(Build(n, false));
        foreach (var k in new[] { "chars", "bg", "sounds" })
            foreach (var f in Store.Files(n, k))
                z.CreateEntryFromFile(Path.Combine(Store.KindDir(n, k), f), Rel(k) + f);
        return p;
    }

    const string Template = """"
<!DOCTYPE html><html lang="pt"><head><meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1,user-scalable=no">
<title>__TITLE__</title>
<style>
*{box-sizing:border-box;-webkit-tap-highlight-color:transparent}
html,body{margin:0;height:100%;background:#000;overflow:hidden;font-family:system-ui,sans-serif;color:#fff;user-select:none}
#g{position:fixed;inset:0;background:#0b1b33}
#bg{position:absolute;inset:0;background-size:cover;background-position:center}
#chars{position:absolute;left:0;right:0;top:6%;bottom:22%;display:flex;pointer-events:none}
.p{flex:1;height:100%;display:flex;align-items:flex-end;justify-content:center}
.p img{max-height:100%;max-width:100%;object-fit:contain}
#box{position:absolute;left:3%;right:3%;bottom:3%;min-height:22%;background:rgba(11,27,51,.88);border:2px solid #2f80ed;border-radius:14px;padding:16px}
#name{display:none;position:absolute;top:-16px;left:14px;background:#2f80ed;padding:3px 14px;border-radius:10px;font-weight:700;font-size:15px}
#txt{font-size:clamp(14px,2.6vw,22px);line-height:1.45;white-space:pre-wrap}
#ch{position:absolute;inset:0;display:none;flex-direction:column;justify-content:center;align-items:center;gap:10px;background:rgba(0,0,0,.5);padding:20px;z-index:5}
#ch button,#start button{width:min(520px,90%);padding:14px;font-size:17px;color:#fff;background:#1a3a6b;border:2px solid #2f80ed;border-radius:12px}
#ch button:active,#start button:active{background:#2f80ed}
#menu{position:absolute;top:8px;right:8px;display:flex;gap:6px;z-index:6}
#menu button{background:rgba(11,27,51,.8);color:#8ec5ff;border:1px solid #2f80ed;border-radius:8px;padding:6px 10px}
#start{position:absolute;inset:0;background:#0b1b33;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:18px;z-index:9}
#start h1{color:#8ec5ff;margin:0;text-align:center;padding:0 12px}
@keyframes sh{0%,100%{transform:translate(0)}20%{transform:translate(-12px,6px)}40%{transform:translate(10px,-8px)}60%{transform:translate(-8px,-6px)}80%{transform:translate(8px,8px)}}
.shake{animation:sh .5s}
</style></head><body>
<div id="g"><div id="bg"></div>
<div id="chars"><div class="p" id="p_left"></div><div class="p" id="p_center"></div><div class="p" id="p_right"></div></div>
<div id="box"><div id="name"></div><div id="txt"></div></div>
<div id="ch"></div>
<div id="menu"><button id="sv">💾</button><button id="ld">📂</button></div>
<div id="start"><h1>__TITLE__</h1><button id="go">▶ Jogar</button></div></div>
<script>
const G=__DATA__,A=__ASSETS__,$=id=>document.getElementById(id);
let sc=null,i=0,vars={},music=null,typing=null,full="",waiting=false,steps=0;
const st={bg:"",left:"",center:"",right:"",music:""};
const url=(k,f)=>A[k+"/"+f]||"";
const sub=t=>(t||"").replace(/\{(\w+)\}/g,(m,v)=>v in vars?vars[v]:m);
function render(){
 $("bg").style.backgroundImage=st.bg?'url("'+url("bg",st.bg)+'")':"none";
 for(const p of["left","center","right"])$("p_"+p).innerHTML=st[p]?'<img src="'+url("chars",st[p])+'">':"";
}
function playMusic(f){
 if(music){music.pause();music=null}
 st.music=f||"";
 if(f){music=new Audio(url("sounds",f));music.loop=true;music.play().catch(()=>{})}
}
function go(n){sc=G.scenes.find(s=>s.name===n);i=0;if(!sc)return fin("Cena não encontrada: "+n);run()}
function fin(m){
 const c=$("ch");c.innerHTML="";
 const h=document.createElement("div");h.textContent=m;h.style.fontSize="22px";c.appendChild(h);
 const b=document.createElement("button");b.textContent="↺ Recomeçar";
 b.onclick=()=>{c.style.display="none";vars={};st.bg=st.left=st.center=st.right="";playMusic("");render();go(G.start)};
 c.appendChild(b);c.style.display="flex";
}
const isn=x=>x!==""&&!isNaN(x);
function cmp(a,op,b){
 if(isn(a)&&isn(b)){a=+a;b=+b}
 switch(op){case"==":return a==b;case"!=":return a!=b;case">":return a>b;case"<":return a<b;case">=":return a>=b;case"<=":return a<=b}
 return false;
}
function say(who,t){
 steps=0;full=sub(t);
 const n=$("name");n.textContent=who||"";n.style.display=who?"block":"none";
 $("txt").textContent="";let k=0;waiting=true;clearInterval(typing);
 typing=setInterval(()=>{k++;$("txt").textContent=full.slice(0,k);if(k>=full.length){clearInterval(typing);typing=null}},25);
}
function run(){
 for(;;){
  if(++steps>5000)return fin("Loop infinito detectado");
  const b=sc.blocks[i];if(!b)return fin("Fim");
  const a=b.a||{};
  switch(b.type){
   case"bg":st.bg=a.file||"";render();break;
   case"show":st[a.pos||"center"]=a.file||"";render();break;
   case"hide":if(a.pos==="all"){st.left=st.center=st.right=""}else{st[a.pos]=""}render();break;
   case"say":say(a.who,a.text);return;
   case"music":playMusic(a.file);break;
   case"stopmusic":playMusic("");break;
   case"sfx":if(a.file)new Audio(url("sounds",a.file)).play().catch(()=>{});break;
   case"wait":i++;setTimeout(run,(parseFloat(a.sec)||1)*1000);return;
   case"choice":{
    const c=$("ch");c.innerHTML="";
    for(const k of[1,2,3]){const t=a["t"+k];if(!t)continue;
     const bt=document.createElement("button");bt.textContent=sub(t);
     bt.onclick=()=>{c.style.display="none";go(a["g"+k])};c.appendChild(bt)}
    c.style.display="flex";return}
   case"goto":go(a.scene);return;
   case"set":vars[a.var]=sub(a.value);break;
   case"add":vars[a.var]=(parseFloat(vars[a.var])||0)+(parseFloat(a.value)||0);break;
   case"if":if(cmp(String(vars[a.var]??""),a.op,sub(a.value))){go(a.scene);return}break;
   case"shake":{const g=$("g");g.classList.remove("shake");void g.offsetWidth;g.classList.add("shake")}break;
   case"end":fin(sub(a.text)||"Fim");return;
  }
  i++;
 }
}
$("g").addEventListener("click",e=>{
 if(e.target.closest("button"))return;
 if(typing){clearInterval(typing);typing=null;$("txt").textContent=full;return}
 if(waiting){waiting=false;i++;run()}
});
$("go").onclick=()=>{$("start").style.display="none";go(G.start)};
$("sv").onclick=()=>{try{localStorage.setItem("mvn_"+G.title,JSON.stringify({s:sc&&sc.name,i,vars,st}));alert("Salvo!")}catch(e){alert("Sem suporte a save aqui")}};
$("ld").onclick=()=>{try{
 const d=localStorage.getItem("mvn_"+G.title);if(!d)return alert("Nenhum save");
 const o=JSON.parse(d);vars=o.vars;Object.assign(st,o.st);render();playMusic(st.music);
 sc=G.scenes.find(s=>s.name===o.s);i=o.i;$("ch").style.display="none";if(sc){waiting=false;run()}
}catch(e){alert("Erro ao carregar")}};
</script></body></html>
"""";
}
