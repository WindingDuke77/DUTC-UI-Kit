using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Remoting.Messaging;
using System.Runtime.Remoting.Proxies;
using Sandbox.ModAPI.Ingame;
using VRage.Game.GUI.TextPanel;
using VRageMath;

namespace PBRender
{
    // Stand-in for any game interface: properties come from Props (or a harmless
    // default), selected methods are answered by OnCall.
    public class Fake : RealProxy
    {
        public readonly Dictionary<string, object> Props = new Dictionary<string, object>();
        public Func<string, object[], object> OnCall;
        // OnCall returns this for a void method it answered itself (it filled a list argument)
        public static readonly object Handled = new object();
        readonly Dictionary<string, object> children = new Dictionary<string, object>();

        public Fake(Type t) : base(t) { }

        public override IMessage Invoke(IMessage msg)
        {
            var mc = (IMethodCallMessage)msg;
            var mi = mc.MethodBase as MethodInfo;
            Type rt = mi != null ? mi.ReturnType : typeof(void);
            string name = mc.MethodName;
            object ret = null, v;

            if (name == "GetHashCode") ret = RuntimeHelpers.GetHashCode(this);
            else if (name == "Equals") ret = ReferenceEquals(mc.Args[0], GetTransparentProxy());
            else if (name == "ToString") ret = Props.ContainsKey("CustomName") ? (string)Props["CustomName"] : "Fake";
            else if (name == "GetType") ret = typeof(object);
            else if (name.StartsWith("get_") && Props.TryGetValue(name.Substring(4), out v)) ret = v;
            else if (name.StartsWith("set_") && mc.ArgCount == 1) Props[name.Substring(4)] = mc.Args[0];
            else
            {
                if (OnCall != null) ret = OnCall(name, mc.Args);
                if (ret == Handled) ret = null;
                else if (ret == null)
                {
                    // collection out-params (GetBlocksOfType etc.) come back empty
                    foreach (var a in mc.Args) { var l = a as IList; if (l != null && !l.IsReadOnly) l.Clear(); }
                    ret = Default(rt, name);
                }
            }
            return new ReturnMessage(ret, null, 0, mc.LogicalCallContext, mc);
        }

        object Default(Type t, string key)
        {
            if (t == typeof(void)) return null;
            if (t == typeof(string)) return "";
            if (t.IsValueType) return Activator.CreateInstance(t);
            if (t.IsInterface && !typeof(IEnumerable).IsAssignableFrom(t))
            {
                object c;
                if (!children.TryGetValue(key, out c)) { c = new Fake(t).GetTransparentProxy(); children[key] = c; }
                return c;
            }
            return null;
        }

        public static T Make<T>(params object[] kv) { return MakeWith<T>(null, kv); }

        public static T MakeWith<T>(Func<string, object[], object> onCall, params object[] kv)
        {
            var f = new Fake(typeof(T));
            for (int i = 0; i + 1 < kv.Length; i += 2) f.Props[(string)kv[i]] = kv[i + 1];
            if (!f.Props.ContainsKey("Closed")) f.Props["Closed"] = false;
            f.OnCall = onCall;
            return (T)f.GetTransparentProxy();
        }
    }

    public static class Surface
    {
        // An LCD surface that records every sprite drawn on it.
        public static IMyTextSurface Make(float w, float h, List<MySprite> sink)
        {
            var f = new Fake(typeof(IMyTextSurface));
            f.Props["SurfaceSize"] = new Vector2(w, h);
            f.Props["TextureSize"] = new Vector2(w, h);
            f.Props["ContentType"] = ContentType.SCRIPT;
            f.OnCall = (name, args) =>
            {
                if (name == "DrawFrame")
                    return new MySpriteDrawFrame(frame => { sink.Clear(); frame.AddToList(sink); });
                return null;
            };
            return (IMyTextSurface)f.GetTransparentProxy();
        }
    }
}
