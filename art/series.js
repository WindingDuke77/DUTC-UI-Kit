// Shared helpers for icon.html, hero.html and card.html. Nothing to edit here:
// your script's texts, colour and screens go in data.js.
const ORDER = Object.keys(P);
const HINT_ANY = "to any LCD or cockpit name";

function hashParts() { return (location.hash || "#" + ORDER[0]).slice(1).split("/"); }
function theme(p) {
  // the accent is given once, as #rrggbb; the r,g,b form the glow needs is worked out here
  const r = document.documentElement.style, n = parseInt(p.accent.slice(1), 16);
  r.setProperty("--accent", p.accent); r.setProperty("--rgb", [n >> 16, (n >> 8) & 255, n & 255].join(","));
}

// one size for the whole series: largest px size where the widest of `strings`
// fits `target` px in the condensed headline face
function fitSize(strings, target, max) {
  const probe = document.createElement("span");
  // measured in whatever headline face this machine really has (Bahnschrift, or the fallback)
  probe.style.cssText = "position:absolute;visibility:hidden;white-space:nowrap;font-weight:700;font-stretch:75%;font-size:100px";
  probe.style.fontFamily = getComputedStyle(document.querySelector(".canvas")).fontFamily;
  document.body.appendChild(probe);
  let widest = 0;
  for (const s of strings) { probe.textContent = s; widest = Math.max(widest, probe.getBoundingClientRect().width); }
  probe.remove();
  return Math.min(max, Math.floor(100 * target / widest));
}
const allNames = () => ORDER.flatMap(k => P[k].name);
const allTags = () => ORDER.flatMap(k => P[k].screens.map(s => s.tag));

function metaHTML(right) {
  return `<div class="meta"><span class="brand">${BRAND}</span><span class="hazard"></span><span>${right}</span></div>`;
}
function nameHTML(p, px) { return `<div class="name" style="font-size:${px}px">${p.name[0]}<span class="l2">${p.name[1]}</span></div>`; }
function tagsHTML(p) {
  return `<div class="tags">${p.tags.map(t => "<span>" + t + "</span>").join("&nbsp;&nbsp;")}${p.tagNote ? "&nbsp;&nbsp;" + p.tagNote : ""}</div>`;
}
function lcdHTML(scr, x, y, size) {
  return `<div class="lcd" style="left:${x}px;top:${y}px;width:${size}px;height:${size}px">
    <div class="glow"></div><div class="plate">LCD PANEL<b>${scr.tag}</b></div>
    <div class="housing"><div class="screen"><img src="${scr.img}"></div></div></div>`;
}
const GRID = '<div class="grid"></div>';
const NOISE = `<svg class="noise"><filter id="n"><feTurbulence type="fractalNoise" baseFrequency="0.85" numOctaves="3" stitchTiles="stitch"/><feColorMatrix type="saturate" values="0"/></filter><rect width="100%" height="100%" filter="url(#n)"/></svg>`;
