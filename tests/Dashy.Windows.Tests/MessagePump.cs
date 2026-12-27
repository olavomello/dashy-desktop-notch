using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Dashy.Windows.Tests;

/// <summary>Delivers the messages waiting for the test's own thread.</summary>
internal static class MessagePump
{
    public static void RunFor(int milliseconds) => RunUntil(() => false, milliseconds);

    public static bool RunUntil(Func<bool> condition, int timeoutMilliseconds = 3000)
    {
        var elapsed = Stopwatch.StartNew();
        while (!condition())
        {
            if (elapsed.ElapsedMilliseconds > timeoutMilliseconds)
            {
                return false;
            }

            while (PeekMessageW(out var message, 0, 0, 0, 1))
            {
                _ = DispatchMessageW(message);
            }

            Thread.Sleep(5);
        }

        return true;
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PeekMessageW(out Message message, nint window, uint first, uint last, uint remove);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint DispatchMessageW(in Message message);

    [StructLayout(LayoutKind.Sequential)]
    private struct Message
    {
        public nint Window;
        public uint Id;
        public nint WParam;
        public nint LParam;
        public uint Time;
        public int X;
        public int Y;
        public uint Private;
    }
}
