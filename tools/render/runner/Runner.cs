using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text;
using Sandbox.ModAPI.Ingame;
using VRage.Game.GUI.TextPanel;
using VRageMath;

namespace PBRender
{
    // For every compiled script that has a preview scenario (a partial Program with
    // PreviewScreens + Preview), builds the program the way the game does, lets the
    // scenario fill in sample state, runs the real draw code on a recording surface
    // and writes the sprites to <out>\<key>_<screen>.json.
    public static class Runner
    {
        // the game's Bin64 folder, set by preview.ps1; the game's DLLs are loaded from there, never copied
        static readonly string SEBin = Environment.GetEnvironmentVariable("SEBin");

        public static int Main(string[] args)
        {
            AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
            {
                string p = Path.Combine(SEBin, new AssemblyName(e.Name).Name + ".dll");
                return File.Exists(p) ? Assembly.LoadFrom(p) : null;
            };
            return Run(args);
        }

        static int Run(string[] args)
        {
            string outDir = args.Length > 0 ? args[0] : "out";
            Directory.CreateDirectory(outDir);
            int fails = 0;
            var programs = typeof(Runner).Assembly.GetTypes()
                .Where(t => t.Name == "Program" && t.Namespace != null && t.Namespace.StartsWith("PB_")
                    && t.GetField("PreviewScreens", BindingFlags.Public | BindingFlags.Static) != null);
            foreach (var t in programs)
            {
                string key = t.Namespace.Substring(3);
                var screens = (string[])t.GetField("PreviewScreens").GetValue(null);
                foreach (var screen in screens)
                {
                    try
                    {
                        var sprites = new List<MySprite>();
                        var prog = Create(t);
                        var size = new Vector2(512, 512);
                        var sizeField = t.GetField("PreviewSize", BindingFlags.Public | BindingFlags.Static);
                        if (sizeField != null) size = (Vector2)sizeField.GetValue(null);
                        var surf = Surface.Make(size.X, size.Y, sprites);
                        t.GetMethod("Preview").Invoke(prog, new object[] { screen, surf });
                        File.WriteAllText(Path.Combine(outDir, key + "_" + screen + ".json"), Json(size, sprites));
                        Console.WriteLine("{0}_{1}: {2} sprites", key, screen, sprites.Count);
                    }
                    catch (Exception ex)
                    {
                        var inner = ex is TargetInvocationException && ex.InnerException != null ? ex.InnerException : ex;
                        Console.WriteLine("{0}_{1}: FAILED {2}", key, screen, inner);
                        fails++;
                    }
                }
            }
            return fails;
        }

        // Same order as the game: uninitialized object, grid program properties, then the constructor.
        static object Create(Type t)
        {
            var prog = FormatterServices.GetUninitializedObject(t);
            var me = Fake.Make<IMyProgrammableBlock>("CustomName", "Programmable block", "CustomData", "");
            var meFake = (Fake)System.Runtime.Remoting.RemotingServices.GetRealProxy(me);
            var pbScreen = Surface.Make(512, 320, new List<MySprite>());
            meFake.OnCall = (n, a) => n == "GetSurface" ? pbScreen : (n == "IsSameConstructAs" ? (object)true : null);
            meFake.Props["SurfaceCount"] = 2;
            var values = new Dictionary<string, object>
            {
                { "GridTerminalSystem", Fake.Make<IMyGridTerminalSystem>() },
                { "Me", me },
                { "Runtime", Fake.Make<IMyGridProgramRuntimeInfo>() },
                { "Storage", "" },
                { "Echo", (Action<string>)(s => { }) },
            };
            foreach (var p in typeof(Sandbox.ModAPI.IMyGridProgram).GetProperties())
            {
                object v;
                if (p.CanWrite && values.TryGetValue(p.Name, out v)) p.SetValue(prog, v);
            }
            try { t.GetConstructor(Type.EmptyTypes).Invoke(prog, null); }
            // The constructor may throw against the empty fake grid; that is fine, the scenario sets
            // the state it needs. Note for scenario authors: a FIELD INITIALIZER that throws outside
            // the game (MyDefinitionId.Parse, MyItemType.Make...) silently skips every later field
            // and the whole constructor body, so keep such fields last or assign them in the constructor.
            catch (TargetInvocationException) { }
            return prog;
        }

        static string Json(Vector2 size, List<MySprite> sprites)
        {
            var sb = new StringBuilder();
            sb.Append("{\"size\":[").Append(F(size.X)).Append(',').Append(F(size.Y)).Append("],\"sprites\":[");
            for (int i = 0; i < sprites.Count; i++)
            {
                var s = sprites[i];
                if (i > 0) sb.Append(",\n");
                sb.Append("{\"type\":").Append((int)s.Type);
                sb.Append(",\"data\":").Append(Str(s.Data));
                if (s.Position.HasValue) sb.Append(",\"pos\":[").Append(F(s.Position.Value.X)).Append(',').Append(F(s.Position.Value.Y)).Append(']');
                if (s.Size.HasValue) sb.Append(",\"size\":[").Append(F(s.Size.Value.X)).Append(',').Append(F(s.Size.Value.Y)).Append(']');
                if (s.Color.HasValue) { var c = s.Color.Value; sb.Append(",\"color\":[").Append(c.R).Append(',').Append(c.G).Append(',').Append(c.B).Append(',').Append(c.A).Append(']'); }
                sb.Append(",\"font\":").Append(Str(s.FontId));
                sb.Append(",\"align\":").Append((int)s.Alignment);
                sb.Append(",\"rot\":").Append(F(s.RotationOrScale)).Append('}');
            }
            return sb.Append("]}").ToString();
        }

        static string F(float v) { return v.ToString("0.###", CultureInfo.InvariantCulture); }

        static string Str(string s)
        {
            if (s == null) return "null";
            var sb = new StringBuilder("\"");
            foreach (char c in s)
            {
                if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                else if (c == '\n') sb.Append("\\n");
                else if (c < 32 || c > 126) sb.Append("\\u").Append(((int)c).ToString("x4"));
                else sb.Append(c);
            }
            return sb.Append('"').ToString();
        }
    }
}
