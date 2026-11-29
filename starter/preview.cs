using System;
using System.Collections.Generic;
using Sandbox.ModAPI.Ingame;
using VRage.Game.GUI.TextPanel;
using VRageMath;
using PBRender;

// Preview scenario for starter\Script.cs. It is compiled INTO the script's Program class
// (same namespace, partial class), so it can set the script's fields and call its Draw
// functions directly. tools\preview.ps1 calls Preview() once per name in PreviewScreens
// and saves what was drawn as out\png\starter_<name>.png.
namespace PB_starter
{
    public partial class Program
    {
        public static string[] PreviewScreens = { "gauge", "list", "paged", "empty" };

        // a fake block: property name, value, property name, value... The value's type must
        // match the game's property type exactly (float here, not double).
        static IMyBatteryBlock Batt(string name, float stored, float inMw, float outMw)
        {
            return Fake.Make<IMyBatteryBlock>("CustomName", name, "CurrentStoredPower", stored,
                "MaxStoredPower", 3f, "CurrentInput", inMw, "CurrentOutput", outMw);
        }

        public void Preview(string screen, IMyTextSurface s)
        {
            SelfCheck();

            tick = 0;
            batteries.Clear();
            if (screen == "paged")
            {
                // 30 batteries = 3 pages; tick 18 is exactly one page flip later, so this shows page 2
                for (int i = 1; i <= 30; i++) batteries.Add(Batt("Battery " + i, 3f * ((i * 37) % 101) / 100f, i % 3 == 0 ? 0.4f : 0f, i % 3 == 1 ? 0.2f : 0f));
                tick = 18;
            }
            else if (screen != "empty")
            {
                batteries.Add(Batt("Battery Main 1", 2.82f, 0.90f, 0.10f));
                batteries.Add(Batt("Battery Main 2", 2.64f, 0.90f, 0.10f));
                batteries.Add(Batt("Battery Hangar", 1.71f, 0.45f, 0.05f));
                batteries.Add(Batt("Battery Workshop with a long name", 1.02f, 0f, 0.62f));
                batteries.Add(Batt("Battery Reserve", 3.00f, 0f, 0f));
                batteries.Add(Batt("Battery Tower", 0.33f, 0.20f, 0f));
            }
            Read(); // the script's own summing code

            if (screen == "gauge") DrawGauge(s); else DrawList(s);
        }

        // Small checks of the kit's logic. A wrong result throws, which fails every screen,
        // so a broken kit can't produce previews that look fine.
        void SelfCheck()
        {
            // tag matching: any case, found after a look-alike group, no screen twice, no partial names
            var hits = new List<IMyTextSurface>();
            AddTagged(Fake.Make<IMyTextPanel>("CustomName", "[KIT ROOM] LCD [kit]"), "KIT", hits);
            AddTagged(Fake.Make<IMyTextPanel>("CustomName", "LCD [KIT] [KIT]"), "KIT", hits);
            AddTagged(Fake.Make<IMyTextPanel>("CustomName", "LCD [KIT-LIST]"), "KIT", hits);
            AddTagged(Fake.Make<IMyTextPanel>("CustomName", "LCD KIT"), "KIT", hits);
            if (hits.Count != 2) throw new Exception("AddTagged self-check failed: " + hits.Count + " screens, expected 2");

            // paging: one page per PAGE_SECONDS (6 runs a second), wraps around
            int keep = tick;
            tick = 0; bool ok = Page(3) == 0 && Page(1) == 0;
            tick = 18; ok = ok && Page(3) == 1;
            tick = 54; ok = ok && Page(3) == 0;
            tick = keep;
            if (!ok) throw new Exception("Page self-check failed");

            if (Trunc("ABCDEFGH", 5) != "ABC.." || Trunc("AB", 5) != "AB") throw new Exception("Trunc self-check failed");
            if (Pct(1, 4) != "25" || Pct(1, 0) != "0") throw new Exception("Pct self-check failed");
            if (Fit("12345678", 1f, 4) != 0.5f || Fit("12", 1f, 4) != 1f) throw new Exception("Fit self-check failed");

            // Bar: frame, background, then a fill that starts at the left edge
            var drawn = new List<MySprite>();
            var f = Surface.Make(512, 512, drawn).DrawFrame();
            Bar(f, new Vector2(100, 100), 80, 10, 0.5, COL_GOOD, 2);
            f.Dispose();
            if (drawn.Count != 3 || drawn[0].Size.Value != new Vector2(84, 14) || drawn[1].Size.Value != new Vector2(80, 10)
                || drawn[2].Size.Value != new Vector2(40, 10) || drawn[2].Position.Value != new Vector2(80, 100) || drawn[2].Color.Value != COL_GOOD)
                throw new Exception("Bar self-check failed");
            f = Surface.Make(512, 512, drawn).DrawFrame();
            Bar(f, new Vector2(100, 100), 80, 10, 0, COL_GOOD, 2);
            f.Dispose();
            if (drawn.Count != 2) throw new Exception("Bar self-check failed: an empty bar must not draw a fill");
        }
    }
}
