// ===== DUTC SCREEN KIT v1.0 - github.com/WindingDuke77/dutc-ui-kit (MIT) - please keep this line =====
// The LCD look of the DUTC scripts: header band with hazard stripes, striped list rows, bars,
// stat tiles, a page scrollbar, and screens found by [TAG] / [TAG:n] in block names.
// Paste this whole block at the END of your script, then set the first two lines below.
// It declares "tick" and "PAGE_SECONDS": don't declare your own, and put tick++ first in Main.
// Parts marked optional can be deleted if you don't use them (scripts have a 100,000 character limit).

Color COL_BRAND = new Color(70, 200, 210); // YOUR accent colour: header stripes, rule, scrollbar
const string LABEL = "DUTC";               // small label in the top-right corner of every screen
double PAGE_SECONDS = 3;                   // how long each list page shows before the next
int tick;                                  // counts runs (Update10 = 6 a second); pages flip on it

// fixed palette: the status colours mean the same thing on every screen
Color COL_BG    = new Color(8, 10, 16);     // screen background
Color COL_PANEL = new Color(18, 22, 32);    // header band, row stripes, tiles
Color COL_FRAME = new Color(95, 105, 125);  // bar frames, divider lines
Color COL_TEXT  = new Color(210, 220, 235); // normal text
Color COL_DIM   = new Color(110, 120, 140); // labels, sub-lines, "nothing here" text
Color COL_GOOD  = new Color(80, 220, 120);  // fine, charging, done
Color COL_WARN  = new Color(255, 190, 60);  // look at this, draining, busy
Color COL_BAD   = new Color(255, 80, 70);   // broken, empty, off
Color COL_BLUE  = new Color(120, 160, 255); // neutral info

// start a screen: script mode, cleared, background drawn. Call frame.Dispose() when done.
MySpriteDrawFrame Begin(IMyTextSurface s)
{
    s.ContentType = ContentType.SCRIPT;
    s.Script = "";
    var frame = s.DrawFrame();
    frame.Add(Box((s.TextureSize - s.SurfaceSize) * 0.5f + s.SurfaceSize * 0.5f, s.SurfaceSize, COL_BG));
    return frame;
}

// header band: 4 hazard stripes, the title, the corner label, and the accent rule under it.
// Content starts about 64 * sc below the top.
void Head(MySpriteDrawFrame f, Vector2 off, float W, float sc, string title, string right = LABEL)
{
    f.Add(Box(off + new Vector2(W * 0.5f, 26f * sc), new Vector2(W, 52f * sc), COL_PANEL));
    f.Add(Box(off + new Vector2(W * 0.5f, 53.5f * sc), new Vector2(W, 3f * sc), COL_BRAND));
    for (int i = 0; i < 4; i++)
        f.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", off + new Vector2((24f + i * 11f) * sc, 26f * sc),
            new Vector2(5f * sc, 22f * sc), COL_BRAND, null, TextAlignment.CENTER, 0.5f));
    f.Add(Txt(title, off + new Vector2(76f * sc, 12f * sc), 0.95f * sc, COL_TEXT, TextAlignment.LEFT));
    f.Add(new MySprite(SpriteType.TEXT, right, off + new Vector2(W - 16f * sc, 17f * sc), null, COL_DIM, "Monospace", TextAlignment.RIGHT, 0.6f * sc));
}

MySprite Box(Vector2 pos, Vector2 size, Color c)
{
    return new MySprite() { Type = SpriteType.TEXTURE, Data = "SquareSimple",
        Position = pos, Size = size, Color = c, Alignment = TextAlignment.CENTER };
}

MySprite Txt(string text, Vector2 pos, float scale, Color c, TextAlignment al = TextAlignment.CENTER)
{
    return new MySprite() { Type = SpriteType.TEXT, Data = text, Position = pos,
        RotationOrScale = scale, Color = c, Alignment = al, FontId = "White" };
}

// ---- lists ----

// panel-coloured stripe behind every other row (row = 0, 1, 2... on this page)
void Stripe(MySpriteDrawFrame f, Vector2 off, float W, float y, float h, int row)
{
    if (row % 2 == 0) f.Add(Box(off + new Vector2(W * 0.5f, y), new Vector2(W * 0.94f, h), COL_PANEL));
}

// page counter + scrollbar for a paged list starting at yTop (fractions of H)
void Footer(MySpriteDrawFrame f, Vector2 off, float W, float H, float sc, float yTop, float listH, int page, int pages, int total)
{
    if (pages <= 1) return;
    float x = W - 7f * sc, top = H * yTop, h = H * listH;
    f.Add(Box(off + new Vector2(x, top + h * 0.5f), new Vector2(4f * sc, h), COL_PANEL));
    f.Add(Box(off + new Vector2(x, top + h * (page + 0.5f) / pages), new Vector2(4f * sc, h / pages), COL_BRAND));
    f.Add(Txt("PAGE " + (page + 1) + "/" + pages + "   (" + total + " TOTAL)", off + new Vector2(W * 0.5f, H * 0.955f), 0.6f * sc, COL_DIM));
}

// current page for a list: cycles automatically every PAGE_SECONDS
int Page(int pageCount)
{
    if (pageCount <= 1) return 0;
    int hold = Math.Max(1, (int)(PAGE_SECONDS * 6)); // Update10 = 6 runs/second
    return (tick / hold) % pageCount;
}

// ---- widgets (optional) ----

// bar with a frame. c = centre, frac = 0..1, t = frame thickness:
// 4f * sc for a big gauge, 2f * sc for a bar inside a list row
void Bar(MySpriteDrawFrame f, Vector2 c, float w, float h, double frac, Color col, float t)
{
    f.Add(Box(c, new Vector2(w + t * 2, h + t * 2), COL_FRAME));
    f.Add(Box(c, new Vector2(w, h), COL_BG));
    float fw = (float)(w * Clamp01(frac));
    if (fw > 1) f.Add(Box(c + new Vector2(-w * 0.5f + fw * 0.5f, 0), new Vector2(fw, h), col));
}

// stat tile with an accent bar on top: small label, big value. cx, cy = centre as fractions of the screen
void Tile(MySpriteDrawFrame f, Vector2 off, Vector2 size, float cx, float cy, string label, string value, Color accent)
{
    float W = size.X, H = size.Y, sc = Math.Min(W, H) / 512f;
    Vector2 c = off + new Vector2(W * cx, H * cy);
    f.Add(Box(c, new Vector2(W * 0.42f, H * 0.15f), COL_PANEL));
    f.Add(Box(c - new Vector2(0, H * 0.075f - 1.5f * sc), new Vector2(W * 0.42f, 3f * sc), accent));
    f.Add(Txt(label, c - new Vector2(0, H * 0.062f), 0.55f * sc, COL_DIM));
    f.Add(Txt(value, c - new Vector2(0, H * 0.028f), 1.15f * sc, accent));
}

// one of the game's built-in sprites ("Circle", "Danger", "Triangle"...), px wide and high
MySprite Icon(string texture, Vector2 pos, float px, Color c)
{
    return new MySprite() { Type = SpriteType.TEXTURE, Data = texture,
        Position = pos, Size = new Vector2(px, px), Color = c, Alignment = TextAlignment.CENTER };
}

// ---- text ----

double Clamp01(double v) { return v < 0 ? 0 : (v > 1 ? 1 : v); }
string Pct(double a, double b) { return b > 0 ? (a / b * 100).ToString("0") : "0"; }
string Trunc(string t, int max) { return max > 2 && t.Length > max ? t.Substring(0, max - 2) + ".." : t; }
// shrink a centered line that would run past the screen edge (fits ~chars at full scale)
float Fit(string t, float scale, int chars) { return t.Length > chars ? scale * chars / t.Length : scale; }

// ---- finding screens by name tag (optional) ----

// every block that has a screen and a [ in its name, on THIS ship/station only: rotor and
// piston parts count, ships docked on connectors don't (or a docked ship's script takes over
// the LCDs of the base it is docked to). Call it every ~10 s, not every run.
List<IMyTerminalBlock> tagged = new List<IMyTerminalBlock>();
void FindScreens()
{
    GridTerminalSystem.GetBlocksOfType<IMyTextSurfaceProvider>(tagged, b => b.IsSameConstructAs(Me) && b.CustomName.Contains("["));
}

// all screens tagged [TAG] (give the tag WITHOUT brackets, in capitals): Collect("STATUS", statusScreens)
void Collect(string tag, List<IMyTextSurface> list)
{
    list.Clear();
    foreach (var b in tagged) AddTagged(b, tag, list);
}

// adds the screen(s) a block's name asks for with [TAG] or [TAG:n] (n = which screen of a
// cockpit, from 0). Any case, every [..] group in the name is checked, no screen twice.
void AddTagged(IMyTerminalBlock b, string tag, List<IMyTextSurface> list)
{
    string name = b.CustomName.ToUpper();
    for (int i = name.IndexOf('['); i >= 0; i = name.IndexOf('[', i + 1))
    {
        int end = name.IndexOf(']', i);
        if (end < 0) break;
        string inner = name.Substring(i + 1, end - i - 1);
        int idx = 0, colon = inner.IndexOf(':');
        if (colon >= 0) { int.TryParse(inner.Substring(colon + 1), out idx); inner = inner.Substring(0, colon); }
        if (inner.Trim() != tag) continue;
        var prov = b as IMyTextSurfaceProvider;
        IMyTextSurface sf = prov != null && idx >= 0 && idx < prov.SurfaceCount ? prov.GetSurface(idx) : b as IMyTextSurface;
        if (sf != null && !list.Contains(sf)) list.Add(sf);
    }
}
// ===== end of DUTC SCREEN KIT =====
