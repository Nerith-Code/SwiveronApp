namespace Swiveron.Platform.Windows;

public static class WindowsStartupEntry
{
    public static byte[] EnabledMarker => new byte[12] { 0x02, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };

    public static string BuildRunCommand(string executablePath) => $"\"{executablePath}\" --tray";

    public static bool IsApproved(byte[]? data) =>
        data is null || data.Length == 0 || data[0] is 0x02 or 0x06;
}