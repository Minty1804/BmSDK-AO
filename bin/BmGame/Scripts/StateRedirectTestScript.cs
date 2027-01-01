using BmSDK;
using BmSDK.BmGame;
using BmSDK.BmScript;

// Test for state redirects (State = "..." on Redirect), ported from BmSDK-AC #147. In game on 2027-01-01 the door
// redirects fired (state entered with GotoState); the remote batarang one was not triggered.
// The door redirects call the function on self (state-aware bindings run the state's original); the batarang one
// uses Redirects.RunOriginal(), so both ways are covered.
public static class StateRedirects
{
    // State declared in a BmScript class, which loads on demand: the redirect resolves when the class loads.
    // Test from a fresh game start (not a hot reload): aim the remote batarang and this should log.
    [Redirect(
        typeof(RBatarang_Controllable),
        nameof(RBatarang_Controllable.BeginState),
        State = "Priming"
    )]
    static void RemoteBatarangPrimingRedirect(RBatarang_Controllable self, FName previousStateName)
    {
        Debug.Log($"{self.Class?.Name}.Priming.BeginState: [previous={previousStateName}]");
        Redirects.RunOriginal();
    }

    // The two redirects the Arkham City split-screen mod's doors script needs: a level transition door entering and
    // leaving its "Entering" state. Walk through a door between two levels and both should log, in that order.
    [Redirect(
        typeof(RLevelTransitionDoorBase),
        nameof(RLevelTransitionDoorBase.BeginState),
        State = "Entering"
    )]
    static void DoorEnteringBeginRedirect(RLevelTransitionDoorBase self, FName previousStateName)
    {
        Debug.Log($"{self.Name}.Entering.BeginState: [previous={previousStateName}]");
        self.BeginState(previousStateName);
    }

    [Redirect(
        typeof(RLevelTransitionDoorBase),
        nameof(RLevelTransitionDoorBase.EndState),
        State = "Entering"
    )]
    static void DoorEnteringEndRedirect(RLevelTransitionDoorBase self, FName nextStateName)
    {
        self.EndState(nextStateName);
        Debug.Log($"{self.Name}.Entering.EndState: [next={nextStateName}]");
    }
}
