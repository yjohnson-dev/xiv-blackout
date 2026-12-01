using System;
using System.Runtime.InteropServices;

namespace Blackout;

internal static class Win32
{
    public const int VkReturn = 0x0D;
    public const int VkShift = 0x10;
    public const int VkControl = 0x11;
    public const int VkMenu = 0x12;

    private static readonly uint LastInputInfoSize = (uint)Marshal.SizeOf<LastInputInfo>();

    /// <summary>32-bit tick count of the last keyboard or mouse input in this session.</summary>
    public static uint LastInputTick()
    {
        var info = new LastInputInfo { Size = LastInputInfoSize };
        return GetLastInputInfo(ref info) ? info.Time : (uint)Environment.TickCount;
    }

    public static bool IsKeyDown(int virtualKey) => (GetAsyncKeyState(virtualKey) & 0x8000) != 0;

    [StructLayout(LayoutKind.Sequential)]
    private struct LastInputInfo
    {
        public uint Size;
        public uint Time;
    }

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetLastInputInfo(ref LastInputInfo info);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern short GetAsyncKeyState(int virtualKey);
}
