namespace STS2Mobile.Launcher;

/// <summary>
/// What the launcher says about the Steam sign-in when mods with code are on. A launch with code mods holds the sign-in only when the
/// player starts it with Play Online, and needs the Face ID or passcode lock on it. The labels are also what
/// <c>STS2_AUTO_TAP</c> presses.
/// </summary>
public static class ModSignIn
{
    public const string Heading = "Mods with code";
    public const string LockQuestion = "Mods with code are on. A code mod runs with the app's access, so playing with one needs the Face ID or passcode lock "
        + "on your Steam sign-in: then no mod can use the sign-in without you seeing the prompt. Turn the lock on and play?";
    public const string LockConfirm = "Turn on the lock and play";
    public const string LockCancel = "Cancel";

    public static string NoPasscodeFor(string device = "iPhone") =>
        $"This {device} has no passcode, so your Steam sign-in cannot be locked and a code mod can read it without a prompt. "
        + "Set a passcode in Settings to lock it.";

    public const string SigningIn = "Signing in to Steam for multiplayer...";
    public const string NotSignedIn = "Not signed in to Steam";
    public const string PlayWithout = " Or press Play to start without Steam multiplayer.";

    public static string Starting(bool steamMultiplayer) => steamMultiplayer ? "Starting the game with Steam multiplayer..." : "Starting the game without Steam multiplayer...";
}
