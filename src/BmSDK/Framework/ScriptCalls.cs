namespace BmSDK.Framework;

/// <summary>
/// How calls from C# into the game's script functions pick their function. By default a call runs the version for
/// the object's current state, as a call from UnrealScript does (the same as BmSDK-AC). Inside
/// <see cref="ClassLevel"/> a call runs the class's own version whatever the state, as it did up to BmSDK-AO 1.3,
/// like <c>global.Func()</c> in UnrealScript.
/// </summary>
public static class ScriptCalls
{
    [ThreadStatic]
    internal static int ClassLevelDepth;

    /// <summary>
    /// Calls made until the returned value is disposed skip the object's state:
    /// <c>using (ScriptCalls.ClassLevel()) pawn.Foo();</c>
    /// </summary>
    public static Scope ClassLevel()
    {
        ClassLevelDepth++;
        return default;
    }

    /// <summary>Ends a <see cref="ClassLevel"/> block when disposed.</summary>
    public readonly struct Scope : IDisposable
    {
        public void Dispose()
        {
            if (ClassLevelDepth > 0)
            {
                ClassLevelDepth--;
            }
        }
    }
}
