# DUTC UI Kit

Make a Space Engineers programmable block script, and its Workshop art, in the look of the
DUTC scripts: dark screens, a header with hazard stripes, striped lists, clear status colours.

![Screens drawn by the starter script and by the four DUTC scripts](img/screens.png)

## What is in here

| Folder | What it is |
|---|---|
| [`kit/DutcScreenKit.cs`](kit/DutcScreenKit.cs) | The drawing code. One block you paste at the end of your script. About 8,000 of the game's 100,000 characters, less if you delete the optional parts. |
| [`starter/Script.cs`](starter/Script.cs) | A small, complete script made with the kit (a battery list with two screens). Copy it and change it. |
| [`STYLE.md`](STYLE.md) | The rules of the look: colours and what they mean, sizes, how tags work. |
| [`tools/`](tools) | Compile-check your script and draw its screens to PNG **without starting the game**. |
| [`art/`](art) | Templates for the Workshop icon, banner and gallery cards. |

## Try the starter (5 minutes, in game)

1. Open [`starter/Script.cs`](starter/Script.cs), copy everything, paste it into a Programmable Block, press **Check Code**, then **OK**.
2. Put `[KIT]` in the name of an LCD for the gauge screen, or `[KIT-LIST]` for the list. On a cockpit, `[KIT:1]` is its second screen.
3. To make it yours, change two lines near the top of the kit block:
   ```csharp
   Color COL_BRAND = new Color(70, 200, 210); // your accent colour
   const string LABEL = "DUTC";               // the small label in the top-right corner
   ```

![The starter's gauge screen](img/starter_gauge.png) ![The starter's list screen](img/starter_paged.png)

The starter compiles against the game's own files and its screens above were drawn offline by the
tool in this repo. It has not been run in game yet; if something is off, please open an issue.

## Use the kit in your own script

Paste the whole of `kit/DutcScreenKit.cs` at the end of your script. Then:

- Put `tick++;` first in `Main` and run at `UpdateFrequency.Update10`. The kit declares `tick` and
  `PAGE_SECONDS` itself, so do not declare your own.
- Find your screens every 10 seconds or so, not every run: `FindScreens(); Collect("MYTAG", myScreens);`
- Every screen function has the same shape:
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
  Positions are `off +` something, heights are fractions of `H`, and pixel sizes are multiplied by
  `sc`, so the screen looks the same on every LCD size. [`STYLE.md`](STYLE.md) has the numbers.

## Check and preview without the game

You need Windows, Space Engineers installed, the [.NET SDK](https://dotnet.microsoft.com/download)
and Python 3 with Pillow (`pip install pillow`). The tools read the game's files from your own
install; nothing from the game is stored in this repo.

```powershell
powershell -ExecutionPolicy Bypass -File verify.ps1
```

That checks this repo: it compiles the kit and the starter the way the in-game **Check Code**
button would, and draws the starter's screens into `out\png`. A Steam install is found by itself.
If yours is somewhere else, set the folder first:
`$env:SEBin = "D:\Games\SpaceEngineers\Bin64"`

For your own script:

1. Copy [`pbkit.psd1`](pbkit.psd1) next to your script and point it at your file.
2. Run `tools\check.ps1 -Config your.psd1` for the compile check. Errors show your file and line.
3. For pictures, write a scenario like [`starter/preview.cs`](starter/preview.cs): it fills your
   script's fields with sample data and calls your draw functions. Then run
   `tools\preview.ps1 -Config your.psd1`.

Good to know:

- A preview shows what your draw code draws. It is not a test of the rest of your script, and it
  does not replace trying it in game.
- Values for fake blocks must have the exact type of the game's property (`3f` for a float, not `3.0`).
- A field that is set with something only the game can do (`MyDefinitionId.Parse(...)`,
  `MyItemType.Make...`) stops every later field from being set in the preview. Keep such fields last.
- The preview screen has no hidden border, so a forgotten `off +` only shows up in game, on cockpits.
- Sprites other than the common shapes are drawn as squares, with a warning.
- The compile check does not know the game's list of allowed calls. Stick to what scripts normally use.

## Workshop art

![Icon made by the art templates](img/art_thumb.png)

1. Edit [`art/data.js`](art/data.js): your script's name, accent colour, texts and screens.
2. Run `art\render.ps1`. It draws your screens first, then writes `art\out\<key>\thumb.png` (720x450,
   the size the game uses), `hero.png` (1920x1080) and one `card_N_<tag>.png` (1280x720) per screen.

It needs Microsoft Edge to turn the HTML into PNG. The headline font is Bahnschrift, which comes
with Windows; other systems fall back to Arial Narrow.

## Credit

MIT licensed, see [`LICENSE`](LICENSE). Please keep the first line of the kit in your script:

```csharp
// ===== DUTC SCREEN KIT v1.0 - github.com/WindingDuke77/dutc-ui-kit (MIT) - please keep this line =====
```

A link to this repo in your Workshop description is appreciated.

## Made with this look

- [Dutc Power Deck](https://steamcommunity.com/sharedfiles/filedetails/?id=3789962197)
- [DUTC Solar Tracker](https://steamcommunity.com/sharedfiles/filedetails/?id=3813959643)
- [DUTC Build & Repair](https://steamcommunity.com/sharedfiles/filedetails/?id=3789968698)
- [DUTC Inventory Manager](https://steamcommunity.com/sharedfiles/filedetails/?id=3789969690)
- All their tags on one page: [windingduke77.github.io/dutc-scripts](https://windingduke77.github.io/dutc-scripts/)

---

Made by Dutchess77. Not affiliated with Keen Software House. Space Engineers is their game; no
game files are included here, and the screen images are offline renders made with the tool above.
