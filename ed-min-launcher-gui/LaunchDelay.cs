namespace ed_min_launcher_gui;

/// <summary>Countdown lengths around a launch (v0.8).</summary>
internal static class LaunchDelay
{
    /// <summary>The shortest auto-launch countdown, so there is always time to cancel before the game starts.</summary>
    public const int MinAutoLaunchSeconds = 5;

    /// <summary>The auto-launch countdown for the "Auto launch/close delay" setting: at least <see cref="MinAutoLaunchSeconds"/>.</summary>
    public static int AutoLaunch(int setting) => Math.Max(MinAutoLaunchSeconds, setting);
}
