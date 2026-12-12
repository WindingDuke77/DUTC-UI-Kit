# Instructions for AI assistants

You are helping someone write or change a Space Engineers programmable block script in the DUTC
look, using the DUTC Screen Kit (github.com/WindingDuke77/dutc-ui-kit). Follow this file.
If you are a person: give this file and your script to your AI, or use the "Copy AI prompt"
button in `designer/index.html`, which packs both.

## What you are writing

- One file of C# that the player pastes into a Programmable Block. The game puts it inside
  `class Program : MyGridProgram`, so the file holds fields and methods only: no `using` lines,
  no `namespace`, no `class Program`.
- C# 6. Not available: tuples, `out var`, pattern matching (`is Type x`, `switch` expressions),
  local functions, `async`. Available: lambdas, `?.`, `$"..."`, `nameof`, LINQ (slow: keep it out of `Main`).
- At most 100,000 characters. The kit takes about 8,400.
- Only what the game lets scripts call. No files, network, threads, reflection or `System.IO`.
  If you are not sure a call is allowed, say so: only the in-game Check Code button knows the full list.
- The game calls `public Program()` once, then `public void Main(string argument, UpdateType updateSource)`
  on every run. `Runtime.UpdateFrequency = UpdateFrequency.Update10;` in `Program()` makes the
  script run by itself 6 times a second.

## Rules

1. **The kit block stays as it is**, at the end of the script, first line (the credit) included.
   Change only its `COL_BRAND` and `LABEL` lines. Parts it marks optional may be deleted when unused.
2. **Do not declare what the kit declares**: `tick`, `PAGE_SECONDS`, `tagged`, `LABEL`, the
   `COL_...` colours and its function names. Put `tick++;` first in `Main`.
3. **Every draw function has this shape**, and calls `frame.Dispose()` on every way out, early
   returns included:
   ```csharp
   void DrawMine(IMyTextSurface s)
   {
       var frame = Begin(s);
       Vector2 size = s.SurfaceSize, off = (s.TextureSize - size) * 0.5f;
       float W = size.X, H = size.Y, sc = Math.Min(W, H) / 512f;

       Head(frame, off, W, sc, "MY TITLE");
       frame.Add(Txt("HELLO", off + new Vector2(W * 0.5f, H * 0.3f), 1.2f * sc, COL_TEXT));
       frame.Dispose();
   }
   ```
4. **No fixed pixels.** Every position is `off +` something. Down the screen use fractions of
   `H`. Sizes in pixels are written for a 512 pixel screen and multiplied by `sc`.
5. **Colours mean things.** `COL_GOOD` fine, `COL_WARN` needs a look, `COL_BAD` broken or empty,
   `COL_BLUE` neutral, `COL_TEXT` normal text, `COL_DIM` labels. A value and its bar take the
   colour of their state. `COL_BRAND` is the script's accent: only the kit draws with it.
6. **This ship only.** Every block search filters with `b.IsSameConstructAs(Me)`. Without it a
   ship docked on a connector takes over the base's blocks and screens. `FindScreens()` already does it.
7. **Be cheap.** Look for blocks every 10 seconds or so (a countdown, as in `starter/Script.cs`),
   not on every run. Draw when `tick % 3 == 0`. Before reading, drop blocks that are gone:
   `list.RemoveAll(b => b.Closed);`
8. **The 50,000 instruction limit.** The game stops a script that goes over it in one run. It
   counts one per loop pass, per `if` or `else` body entered and per function or lambda call.
   Work that walks every block of a big base has to be spread over several runs
   (`Runtime.CurrentInstructionCount`, `Runtime.MaxInstructionCount`). Sorting with a comparer
   lambda is a common way to hit it: the error then reads "Failed to compare two elements in the array".
9. **Never a blank screen.** Nothing to show = one `COL_DIM` line in the middle that says why
   (`NO TANKS FOUND`).
10. **Words on screens are short and in capitals.** Cut long block names with `Trunc`.
11. **Tags.** A screen is picked by `[TAG]` in a block's name, in any case. `[TAG:1]` is the
    second screen of a cockpit. Give `Collect` the tag in capitals without brackets. These are
    taken by the DUTC scripts, pick others: BATT, POWER, DRAIN, H2, O2, GAS, DOCKED, BAY, BAYS, MAIN, BACKUP,
    EMS, SOLAR, NIGHT, BAR, BAR-WELD, BAR-GRIND, BAR-MISS, BAR-PROG, BAR-SRC, REFUEL, ON-DOCK,
    ON-UNDOCK, ON-FULL, DOCK-OFF, KEEP, KIT, KIT-LIST.
    `[ignore]` on a block means "leave this one alone". In Steam text write
    `[noparse][H2][/noparse]`: tags like `[h2]` are formatting there.

## The kit, in short

| Call | What it does |
|---|---|
| `Begin(s)` | Puts the surface in script mode, draws the background, returns the frame |
| `Head(frame, off, W, sc, title, right = LABEL)` | Header band, hazard stripes, title, corner text |
| `Box(centre, size, colour)` | A filled rectangle, for `frame.Add` |
| `Txt(text, pos, scale, colour, align = CENTER)` | Text, for `frame.Add`. `pos.Y` is the TOP of the line |
| `Bar(frame, centre, w, h, frac, colour, t)` | Framed bar, `frac` 0..1. Frame `4f * sc` for a big gauge, `2f * sc` in a row |
| `Tile(frame, off, size, cx, cy, label, value, colour)` | Stat tile. `cx`, `cy` = its centre as fractions of the screen |
| `Stripe(frame, off, W, y, h, row)` | Stripe behind every other list row |
| `Page(pageCount)` | The page a long list shows right now (it turns by itself) |
| `Footer(frame, off, W, H, sc, yTop, listH, page, pages, total)` | Scrollbar and `PAGE 2/3` |
| `Icon(texture, pos, px, colour)` | A built-in sprite: "Circle", "Danger", "Triangle"... |
| `Trunc(text, max)` `Fit(text, scale, chars)` `Pct(a, b)` `Clamp01(v)` | Text and number helpers |
| `FindScreens()` then `Collect("TAG", list)` | The tagged screens of this ship |

Where things go: the first line of content sits near `H * 0.13`, list rows are `0.068` of `H`
apart and a list ends at `H * 0.93`. `starter/Script.cs` has a full gauge screen and a paged
list. Copy its list loop instead of writing a new one. `STYLE.md` has every number.

## Mistakes that keep happening

- `Vector2`, sizes and scales are `float`. Write `0.5f`, and cast a `double`: `(float)frac`.
- A text's position is the top of its line. A box's position is its centre.
- A forgotten `off +` looks right on a plain LCD and wrong on a cockpit screen.
- A second `tick`, `Page` or `Box` next to the kit's: the script no longer compiles.
- `GridTerminalSystem.GetBlocksOfType` on every run: slow on a big base.
- Dividing by a capacity or a count that is zero when nothing was found.
- An early `return` in a draw function without `frame.Dispose()`: the screen keeps its old picture.

## Checking

- With this repo on Windows and the game installed,
  `powershell -ExecutionPolicy Bypass -File verify.ps1` compiles the kit, the starter and the
  designer's output the way Check Code does. For another script use
  `tools\check.ps1 -Config your.psd1`, and `tools\preview.ps1` draws its screens to PNG
  (README.md says how). Look at the PNG before you say a screen looks right.
- If you cannot run them, say plainly that the script was not compiled. The person then presses
  Check Code in game and pastes any error back to you.
- Never say a script was tested in game unless a person did that.
- Reply with the whole script in one code block, kit included, ready to paste.

## Changing this repo

- `kit/DutcScreenKit.cs` is the one true copy. `starter/Script.cs` and `designer/index.html`
  carry it unchanged: after a kit change paste it into the starter and run `designer\sync.ps1`
  (it also copies this file into the page). `verify.ps1` has to pass before a commit.
- LF line endings. No game files (DLLs, fonts, textures), no personal paths or account names.
- The designer is one HTML file with no dependencies and no build step. Keep it that way.
