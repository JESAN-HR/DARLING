using System.IO;
using System.Runtime.InteropServices;
using Darling.Core;

namespace Darling.Windows;

public static class Diagnostics
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Memory
    {
        public uint Size, Load;
        public ulong Total, Free, PageTotal, PageFree, VirtualTotal, VirtualFree, Extended;
    }
    [DllImport("kernel32.dll")]
    private static extern bool GlobalMemoryStatusEx(ref Memory status);

    public static bool Supported => OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19045) &&
        RuntimeInformation.OSArchitecture == Architecture.X64 && Environment.Is64BitProcess;

    public static ulong FreeMemory()
    {
        var info = new Memory { Size = (uint)Marshal.SizeOf<Memory>() };
        return GlobalMemoryStatusEx(ref info) ? info.Free : 0;
    }

    public static string Report(DataPaths paths)
    {
        var info = new Memory { Size = (uint)Marshal.SizeOf<Memory>() };
        string ram = GlobalMemoryStatusEx(ref info)
            ? $"{info.Free / 1048576} MiB free of {info.Total / 1048576} MiB" : "Unavailable";
        var drive = new DriveInfo(Path.GetPathRoot(paths.Root)!);
        return $"{RuntimeInformation.OSDescription} · {RuntimeInformation.OSArchitecture} · {(Supported ? "compatible" : "unsupported")}\n" +
               $"RAM    {ram}\nData drive    {drive.AvailableFreeSpace / 1073741824} GiB free\n" +
               $".NET    {Environment.Version} · CPU only · Models on demand";
    }
}
