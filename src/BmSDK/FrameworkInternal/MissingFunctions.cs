namespace BmSDK.Framework;

/// <summary>
/// Functions the cooker stripped: they are still declared but have no implementation, and running one closes the
/// game. A call to one is shown as an error on screen and in the log (once per function), then skipped, so the mod
/// that made it carries on. BmSDK-AC leaves these out of its bindings instead (#150).
/// </summary>
internal static unsafe class MissingFunctions
{
    private static readonly HashSet<IntPtr> s_reported = [];

    /// <summary>True when <paramref name="function"/> has no code and must not be run.</summary>
    public static bool Report(IntPtr function)
    {
        // Every call from C# comes through here, so the flag is read straight from the function
        var flags = *(Function.EFunctionFlags*)(function + Function.FunctionFlagsOffset);
        if ((flags & Function.EFunctionFlags.FUNC_Unreferenced) == 0)
        {
            return false;
        }

        if (s_reported.Add(function))
        {
            var func = MarshalUtil.ToManaged<Function>(&function);
            Debug.LogError(
                $"{func.GetPathName()} has no implementation in this game: the call was skipped."
            );
        }

        return true;
    }
}
