namespace BmSDK.Framework;

/// <summary>
/// BmSDK-AO addition: path names of the UFunctions that run through UObject::ProcessInternal, cached per function
/// object. Building a path name walks the outer chain and allocates a string; ProcessInternal runs for every script
/// call, so it was done thousands of times a frame. Each entry also keeps the paths of the functions it overrides
/// (its super functions), for redirects with <see cref="RedirectAttribute.IncludeOverrides"/>.
/// An entry is checked against the object's name and outer on every use, so a function freed and replaced by
/// another one at the same address is recomputed.
/// </summary>
internal static unsafe class FunctionCache
{
    public sealed class Entry
    {
        public int NameIndex;
        public int NameNumber;
        public IntPtr Outer;

        /// <summary>Path of the function itself ("BmGame.RPlayerController:ShowHealthBar").</summary>
        public string Path = "";

        /// <summary>Paths of the functions it overrides, nearest first (empty for most).</summary>
        public string[] Supers = [];

        private IntPtr _label;

        /// <summary>The path as UTF-8, made on first use and never freed (the crash log reads it).</summary>
        public IntPtr Label => _label != IntPtr.Zero ? _label : _label = Marshal.StringToCoTaskMemUTF8(Path);
    }

    private static readonly Dictionary<IntPtr, Entry> s_entries = [];

    /// <summary>
    /// The UFunction a generated function wrapper calls, kept in that wrapper's own static field (ported from
    /// XeTrinityz/BmSDK-AK). Every generated call used to run StaticFindObject on its function's path string. A
    /// wrapper is invalidated (Ptr set to zero) when its object is destroyed, so a stale entry is looked up again.
    /// </summary>
    public static Function Get(ref Function? slot, string path)
    {
        // The object this call is for: every non-static generated wrapper runs Guard.NotDestroyed(this) right
        // before it comes here. Taken once, so a static wrapper (which has no such line) never sees a stale one.
        var caller = Caller;
        Caller = null;

        var func = slot;
        if (func is null || func.Ptr == IntPtr.Zero)
        {
            func = slot = GameObject.StaticFindObjectChecked<Function>(Function.StaticClass(), null, path, true);
        }

        // A static function has no state. Its wrapper has no Guard line either, so a caller seen here would be left
        // over from a Guard.NotDestroyed() call made elsewhere, not the object of this call.
        if (caller is null || caller.Ptr == IntPtr.Zero || func.IsStatic || ScriptCalls.ClassLevelDepth > 0)
        {
            return func;
        }

        return ForState(caller, func);
    }

    /// <summary>The object the next generated call is made on (see <see cref="Guard.NotDestroyed"/>).</summary>
    [ThreadStatic]
    internal static GameObject? Caller;

    /// <summary>
    /// State-aware calls (BmSDK-AC #147), done here instead of in every generated wrapper: when the object's
    /// current state (or one of its super states) has its own version of the function, that version is the one a
    /// script call would run, so it is returned in place of the class's. Anything else keeps the exact function
    /// the wrapper names, as before.
    /// </summary>
    private static Function ForState(GameObject caller, Function func)
    {
        var name = *(FName*)(func.Ptr + GameDefine.MemberOffsets.Object__Name);

        // The game's own lookup by name, which asks the object's state first
        var found = GameFunctions.FindFunction(caller.Ptr, name, 0);
        if (found == IntPtr.Zero || found == func.Ptr)
        {
            return func;
        }

        // A class is also a state in this engine; only a function that sits in a real state replaces the call.
        var stateFunc = MarshalUtil.ToManaged<Function>(&found);
        return stateFunc?.Outer is State and not Class ? stateFunc : func;
    }

    public static Entry Get(Function func)
    {
        var ptr = func.Ptr;
        var nameIndex = *(int*)(ptr + GameDefine.MemberOffsets.Object__Name);
        var nameNumber = *(int*)(ptr + GameDefine.MemberOffsets.Object__Name + 4);
        var outer = *(IntPtr*)(ptr + GameDefine.MemberOffsets.Object__Outer);
        if (
            s_entries.TryGetValue(ptr, out var e)
            && e.NameIndex == nameIndex
            && e.NameNumber == nameNumber
            && e.Outer == outer
        )
        {
            return e;
        }

        e = new Entry
        {
            NameIndex = nameIndex,
            NameNumber = nameNumber,
            Outer = outer,
            Path = func.GetPathName(),
        };
        var supers = new List<string>();
        var depth = 0;
        for (var super = func.SuperStruct; super != null && depth < 32; super = super.SuperStruct, depth++)
        {
            supers.Add(super.GetPathName());
        }
        e.Supers = [.. supers];
        s_entries[ptr] = e;
        return e;
    }
}
