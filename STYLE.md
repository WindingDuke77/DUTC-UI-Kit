# The DUTC look

The rules the kit follows. Stick to them and your screens will sit next to the DUTC scripts
without looking out of place.

## Colours

Every colour has one job. Do not use a status colour for decoration.

| Name | RGB | Used for |
|---|---|---|
| `COL_BG` | 8, 10, 16 | The screen background. Always. |
| `COL_PANEL` | 18, 22, 32 | Header band, the stripe behind every other row, tiles |
| `COL_FRAME` | 95, 105, 125 | Frames around bars, thin divider lines |
| `COL_TEXT` | 210, 220, 235 | Normal text |
| `COL_DIM` | 110, 120, 140 | Labels, sub-lines, "nothing here" messages |
| `COL_GOOD` | 80, 220, 120 | Fine, full, charging, done |
| `COL_WARN` | 255, 190, 60 | Needs a look, draining, busy |
| `COL_BAD` | 255, 80, 70 | Broken, empty, switched off |
| `COL_BLUE` | 120, 160, 255 | Neutral information that is neither good nor bad |
| `COL_BRAND` | yours | Your accent: header stripes, the rule under the header, the scrollbar. Nothing else. |

Accents already in use: Power Deck amber (255,190,60), Build & Repair green (80,220,120),
Inventory Manager blue (120,160,255), Solar Tracker orange (255,138,61), kit default teal
(70,200,210). Pick your own so players can tell the scripts apart at a glance.

A value takes the colour of its state: a battery at 12% is red, and so is its bar.

## Sizes

Every draw function starts by working out three things:

```csharp
Vector2 size = s.SurfaceSize, off = (s.TextureSize - size) * 0.5f;
float W = size.X, H = size.Y, sc = Math.Min(W, H) / 512f;
```

- `off` is where the visible part of the screen starts. Add it to every position.
- Heights and positions down the screen are **fractions of `H`** (`H * 0.14f`).
- Pixel sizes are written for a 512 pixel screen and **multiplied by `sc`** (`9f * sc`).

| Part | Where |
|---|---|
| Header band | top 52 * sc, title at scale 0.95, corner label in the Monospace font at scale 0.6 |
| Accent rule | 3 * sc thick, right under the band |
| First line of content | about `H * 0.13` to `H * 0.14` |
| Divider line | `W * 0.94` wide, 2 * sc thick, in `COL_FRAME` |
| List rows | 0.058 to 0.068 of `H` apart; 0.10 to 0.115 for rows with two lines |
| End of a list | `H * 0.93`. Work out the rows per page from that: `(0.93 - y) / step` |
| Page text | `H * 0.955`, scale 0.6, `COL_DIM` |
| Left edge of row text | `W * 0.06`, or `W * 0.10` when the row starts with a status dot |
| Right edge of row values | `W * 0.93`, right-aligned |

Text scales: big number 1.5 to 2.4, headline line 0.85 to 0.95, list rows 0.62 to 0.70,
sub-lines 0.5 to 0.55. Only two fonts: `White` for everything, `Monospace` for the corner label.

To cut a long name, count about 12 * sc pixels per character at row size:
`Trunc(name, (int)(W * 0.40f / (12f * sc)))`.

## The parts

- **Header** (`Head`): four slanted hazard stripes in your accent, the title in capitals, your
  label in the corner. Every screen has one. The corner can show a short live state instead of
  the label (`Head(..., "LIGHTS ON")`).
- **Rows**: every other row gets a `Stripe`. A row reads left to right: status dot (9 * sc
  square), name, bar, value. Not every row needs all four.
- **Bar** (`Bar`): frame, dark inside, fill from the left. Frame 4 * sc for a big gauge, 2 * sc
  inside a row. The fill has the colour of the state.
- **Tile** (`Tile`): a panel with a bar in its accent on top, a small label and a big value. Use
  them in a 2 x 2 block for the four numbers that matter.
- **Footer** (`Footer`): a thin scrollbar on the right edge plus `PAGE 2/3 (30 TOTAL)`. Only
  drawn when there is more than one page.
- **Nothing to show**: one line in `COL_DIM` in the middle (`NO BATTERIES FOUND`). Never leave a
  screen blank; say why it is empty.

Words on screens are short and in capitals: `CHARGING`, `LOCKED`, `ALL CLEAR`.

## Tags

- A screen is chosen by a tag in the block's name: `LCD Panel [KIT]`.
- On blocks with several screens a number picks one, counting from 0: `Cockpit [KIT:1]`.
- Tags work in any case, anywhere in the name, and a name can carry several.
- Pick tags nobody else uses. Taken by the DUTC scripts: `[BATT]` `[POWER]` `[DRAIN]` `[H2]`
  `[O2]` `[GAS]` `[DOCKED]` `[MAIN]` `[BACKUP]` `[EMS]` `[SOLAR]` `[NIGHT]` `[BAR]` `[BAR-WELD]`
  `[BAR-GRIND]` `[BAR-MISS]` `[BAR-PROG]` `[BAR-SRC]` `[ignore]`, and the `DUTC-...` names.
- Careful with `[H2]`-style tags on Steam: `[h2]` is a heading in Workshop descriptions and
  comments. Wrap it there as `[noparse][H2][/noparse]`.
- `[ignore]` on a block means "leave this one alone". Use the same word if your script has that.

## How a script in this look behaves

- **No setup.** It runs by itself after Check Code and finds its blocks and screens by name.
- **Its own ship only.** Blocks are taken from the script's own ship or station, rotor and piston
  parts included, never from ships docked on connectors (`IsSameConstructAs(Me)`). Otherwise a
  docked ship's script takes over the base's screens.
- **Easy on the server.** Run at Update10, look for blocks every 10 seconds, draw two times a
  second (`tick % 3 == 0`).
- **Long lists turn the page by themselves** every `PAGE_SECONDS`. No buttons needed.
- **Big bases.** The game stops a script that uses more than 50,000 instructions in one run. It
  counts one for every loop pass, every `if` body that runs and every function or lambda call, so
  anything that walks every block on a big base has to be spread over several runs.
