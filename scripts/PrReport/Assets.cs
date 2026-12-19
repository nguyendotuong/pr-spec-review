namespace PrReport;

public static class Assets
{
    public const string MermaidCdn = "https://cdn.jsdelivr.net/npm/mermaid@11/dist/mermaid.min.js";

    public const string Css = """
:root{--bg:#f7f7f5;--card:#fff;--ink:#1f2328;--muted:#656d76;--line:#d8dee4;
--ok:#1a7f37;--ok-bg:#dafbe1;--warn:#9a6700;--warn-bg:#fff8c5;--bad:#cf222e;--bad-bg:#ffebe9;
--na:#656d76;--na-bg:#eaeef2;--accent:#0969da}
@media (prefers-color-scheme:dark){:root{--bg:#0d1117;--card:#161b22;--ink:#e6edf3;--muted:#8d96a0;
--line:#30363d;--ok:#3fb950;--ok-bg:#12261e;--warn:#d29922;--warn-bg:#272115;--bad:#f85149;
--bad-bg:#2d1517;--na:#8d96a0;--na-bg:#21262d;--accent:#4493f8}}
*{box-sizing:border-box}
body{margin:0;background:var(--bg);color:var(--ink);
font:15px/1.55 -apple-system,BlinkMacSystemFont,"Segoe UI",Roboto,"Helvetica Neue",Arial,sans-serif}
main{max-width:1100px;margin:0 auto;padding:24px 16px 64px}
h1{font-size:22px;margin:0 0 4px}h2{font-size:18px;margin:0 0 12px}h3{font-size:15px;margin:16px 0 8px}
a{color:var(--accent)}a code{color:var(--accent)}
.meta{color:var(--muted);font-size:13px}
.card{background:var(--card);border:1px solid var(--line);border-radius:10px;padding:18px 20px;margin:16px 0}
.badges{display:flex;flex-wrap:wrap;gap:8px;margin:12px 0}
.badge{display:inline-block;padding:2px 10px;border-radius:999px;font-size:13px;font-weight:600;white-space:nowrap}
.ok{color:var(--ok);background:var(--ok-bg)}.warn{color:var(--warn);background:var(--warn-bg)}
.bad{color:var(--bad);background:var(--bad-bg)}.na{color:var(--na);background:var(--na-bg)}
table{width:100%;border-collapse:collapse;font-size:14px}
th,td{text-align:left;vertical-align:top;padding:8px 10px;border-bottom:1px solid var(--line)}
th{color:var(--muted);font-weight:600;font-size:13px}
td>b:first-child{white-space:nowrap}
td code,li code,p code,div code{font-size:12.5px;background:var(--na-bg);padding:1px 5px;border-radius:4px;overflow-wrap:anywhere}
.wrap{overflow-x:auto}
ul{margin:6px 0;padding-left:20px}
.summary-grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(140px,1fr));gap:10px}
.stat{border:1px solid var(--line);border-radius:8px;padding:10px 12px}
.stat b{display:block;font-size:20px}
.stat span{color:var(--muted);font-size:12px}
.stat.bad{border-color:var(--bad)}.stat.warn{border-color:var(--warn)}.stat.ok{border-color:var(--ok)}
pre.mermaid{background:var(--card);text-align:center;margin:8px 0;overflow-x:auto}
pre.src{white-space:pre-wrap;font-size:12.5px;background:var(--na-bg);padding:10px;border-radius:6px;margin:6px 0}
details summary{cursor:pointer;color:var(--muted);font-size:13px}
.note{white-space:pre-wrap;background:var(--na-bg);border-radius:8px;padding:12px 14px}
.empty{color:var(--muted);font-style:italic}
nav.toc{font-size:13px;color:var(--muted)}nav.toc a{margin-right:12px}
.rr{display:grid;grid-template-columns:repeat(auto-fit,minmax(200px,1fr));gap:10px}
.rr div{border:1px solid var(--line);border-radius:8px;padding:10px 12px}
.rr h3{margin:0 0 6px}
.copy{font:inherit;font-size:12px;padding:2px 10px;border-radius:6px;border:1px solid var(--line);
background:var(--card);color:var(--ink);cursor:pointer}
.ev a{margin-right:10px;font-size:13px}
@media print{body{background:#fff}.card{break-inside:avoid}.copy{display:none}}
""";

    public const string CopyJs = """
document.querySelectorAll('button.copy').forEach(function(b){
  b.addEventListener('click', function(){
    var text = b.parentNode.querySelector('pre').textContent;
    navigator.clipboard.writeText(text).then(function(){ b.textContent = b.getAttribute('data-done'); });
  });
});
""";

    public const string MermaidInit =
        "if(window.mermaid){mermaid.initialize({startOnLoad:true,securityLevel:'strict'," +
        "theme:window.matchMedia('(prefers-color-scheme: dark)').matches?'dark':'default'});}";

    public const string AnalogyCss = """
.an-wrap{display:grid;grid-template-columns:1fr 1fr;gap:14px}
@media (max-width:760px){.an-wrap{grid-template-columns:1fr}}
.an-panel{border:1px solid var(--line);border-radius:10px;padding:10px 12px 12px;overflow:hidden}
.an-panel h4{margin:0 0 2px;font-size:14px}
.an-panel .cap{color:var(--muted);font-size:13px;min-height:2.6em}
.an-scene{height:440px;perspective:1100px;perspective-origin:50% 20%;cursor:grab;touch-action:none;
 position:relative;user-select:none}
.an-scene:active{cursor:grabbing}
.an-stack{position:absolute;left:44%;top:76%;width:0;height:0;transform-style:preserve-3d;
 transform:rotateX(var(--rx)) rotateZ(var(--rz));transition:transform .08s linear}
.an-floor{position:absolute;transform-style:preserve-3d}
.an-slab{position:absolute;left:-110px;top:-70px;width:220px;height:140px;transform-style:preserve-3d;
 background:linear-gradient(135deg,rgba(9,105,218,.16),rgba(9,105,218,.06));
 border:1.5px solid rgba(9,105,218,.55);border-radius:4px}
.an-slab.ground{background:linear-gradient(135deg,rgba(101,109,118,.22),rgba(101,109,118,.08));
 border-color:rgba(101,109,118,.6)}
.an-slab .edge-f{position:absolute;left:0;bottom:0;width:100%;height:10px;transform-origin:bottom;
 transform:rotateX(90deg);background:rgba(9,105,218,.35)}
.an-slab .edge-r{position:absolute;right:0;top:0;width:10px;height:100%;transform-origin:right;
 transform:rotateY(-90deg);background:rgba(9,105,218,.22)}
.an-slab .room{position:absolute;top:12px;height:52px;border:1px dashed rgba(9,105,218,.5);border-radius:3px}
.an-gate{position:absolute;width:34px;height:46px;transform-origin:bottom center;transform-style:preserve-3d}
.an-gate .door{position:absolute;inset:0;transform-origin:bottom center;transform:rotateX(-90deg);
 border:3px solid currentColor;border-bottom:none;border-radius:6px 6px 0 0;background:rgba(255,255,255,.08)}
.g-existing{color:#57606a}.g-new{color:#1a7f37}.g-changed{color:#9a6700}.g-removed{color:#cf222e}
.g-new .door{box-shadow:0 0 14px rgba(26,127,55,.75);background:rgba(26,127,55,.15)}
.g-removed .door{border-style:dashed;opacity:.7}
.an-gate.flash .door{animation:gflash .9s ease}
@keyframes gflash{0%,100%{filter:none}50%{filter:brightness(1.8) drop-shadow(0 0 10px currentColor)}}
.an-bb{position:absolute;transform-style:preserve-3d;
 transform:translateZ(var(--lz,0px)) rotateZ(calc(var(--rz) * -1)) rotateX(calc(var(--rx) * -1))}
.an-bb span{position:absolute;transform:translate(-50%,-100%);white-space:nowrap;font-size:11.5px;
 line-height:1.25;padding:2px 7px;border-radius:6px;background:var(--card);border:1px solid var(--line);
 box-shadow:0 1px 3px rgba(0,0,0,.12)}
.an-bb.fl span{font-weight:600;color:var(--ink)}
.an-bb.gl span{border-color:currentColor}
.an-visitor{position:absolute;transform-style:preserve-3d;transition:transform .7s ease;opacity:0}
.an-visitor.on{opacity:1}
.an-visitor i{position:absolute;left:-8px;top:-8px;width:16px;height:16px;border-radius:50%;
 background:#bf3989;box-shadow:0 0 10px #bf3989;transform:translateZ(9px)}
.an-tools{display:flex;flex-wrap:wrap;gap:8px;align-items:center;margin:10px 0 4px}
.an-tools button{font:inherit;font-size:13px;padding:5px 12px;border-radius:8px;border:1px solid var(--line);
 background:var(--card);color:var(--ink);cursor:pointer}
.an-tools button:hover{border-color:var(--accent)}
.an-legend{display:flex;flex-wrap:wrap;gap:12px;font-size:12px;color:var(--muted)}
.an-legend b{display:inline-block;width:10px;height:10px;border-radius:2px;margin-right:4px;vertical-align:-1px}
.an-status{font-size:13px;color:var(--muted);min-height:1.4em}
@media print{.an-tools{display:none}}
""";

    public const string AnalogyJs = """
(function(){
  document.querySelectorAll('.an-root').forEach(function(root){
    var stacks = root.querySelectorAll('.an-stack');
    var rx = 58, rz = -38;
    function apply(){ stacks.forEach(function(s){ s.style.setProperty('--rx', rx+'deg'); s.style.setProperty('--rz', rz+'deg'); }); }
    apply();
    root.querySelectorAll('.an-scene').forEach(function(sc){
      var drag = null;
      sc.addEventListener('pointerdown', function(ev){ drag = {x: ev.clientX, y: ev.clientY, rz: rz, rx: rx}; sc.setPointerCapture(ev.pointerId); });
      sc.addEventListener('pointermove', function(ev){ if(!drag) return;
        rz = drag.rz + (ev.clientX - drag.x) * 0.4;
        rx = Math.max(25, Math.min(75, drag.rx - (ev.clientY - drag.y) * 0.25)); apply(); });
      ['pointerup','pointercancel'].forEach(function(t){ sc.addEventListener(t, function(){ drag = null; }); });
    });
    root.querySelector('[data-act=reset]').onclick = function(){ rx = 58; rz = -38; apply(); };
    var timers = [];
    function play(){
      timers.forEach(clearTimeout); timers = [];
      root.querySelectorAll('.an-scene').forEach(function(sc){
        var v = sc.querySelector('.an-visitor'), status = sc.parentNode.querySelector('.an-status');
        var steps = JSON.parse(sc.getAttribute('data-steps'));
        var t = 0;
        v.classList.add('on');
        steps.forEach(function(st){
          timers.push(setTimeout(function(){
            v.style.transform = 'translate3d(' + st.x + 'px,' + st.y + 'px,' + st.z + 'px)';
            if (st.gate) { var g = sc.querySelector('[data-gate="' + st.gate + '"]');
              if (g) { g.classList.remove('flash'); void g.offsetWidth; g.classList.add('flash'); } }
            status.textContent = st.text || '';
          }, t));
          t += st.gate ? 1300 : 800;
        });
      });
    }
    root.querySelector('[data-act=play]').onclick = play;
  });
})();
""";
}
