using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Dashy.Windows.Interop;

namespace Dashy.Windows.Agents;

/// <summary>Finds the program of an agent and the window where it runs.</summary>
public static class AgentProcess
{
    private const uint AllProcesses = 2;
    private const uint Owner = 4;
    private const int ExtendedStyle = -20;
    private const uint ToolWindow = 0x80;
    private const int Restore = 9;
    private const int LongestTitle = 512;
    private const int MostParents = 12;

    /// <summary>Programs that only start others.</summary>
    private static readonly HashSet<string> Shells = new(StringComparer.OrdinalIgnoreCase)
    {
        "cmd.exe", "powershell.exe", "pwsh.exe", "bash.exe", "sh.exe", "conhost.exe",
    };

    /// <param name="helper">The process that an agent started to talk to Dashy.</param>
    /// <returns>Zero when it cannot be found.</returns>
    public static int Find(int helper)
    {
        var all = Snapshot();
        return Parents(helper, all).FirstOrDefault(p => !Shells.Contains(all[p].Name));
    }

    public static IReadOnlySet<int> Running() => Snapshot().Keys.ToHashSet();

    /// <summary>Whether the agent was started by a program, even through others.</summary>
    public static bool IsInside(int agent, string program)
    {
        var all = Snapshot();
        return Parents(agent, all).Exists(p => all[p].Name.Equals(program, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Shows the window where the agent runs. False when it has none.</summary>
    /// <param name="project">Tells the window apart when the program has several.</param>
    public static bool BringForward(int agent, string project)
    {
        var all = Snapshot();
        if (!all.ContainsKey(agent))
        {
            return false;
        }

        var windows = Windows();
        foreach (var process in Parents(agent, all).Prepend(agent).TakeWhile(p => !all[p].Name.Equals("explorer.exe", StringComparison.OrdinalIgnoreCase)))
        {
            var own = windows.Where(w => w.Process == process).ToList();
            if (own.Count > 0)
            {
                var chosen = own.Find(w => project.Length > 0 && w.Title.Contains(project, StringComparison.OrdinalIgnoreCase)) ?? own[0];
                if (NativeMethods.IsIconic(chosen.Handle))
                {
                    _ = NativeMethods.ShowWindow(chosen.Handle, Restore);
                }

                Raise(chosen.Handle);
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Windows refuses this to a program that did not get the last click or key, so an empty movement of the mouse is
    /// sent first when it does.
    /// </summary>
    private static void Raise(nint window)
    {
        if (!NativeMethods.SetForegroundWindow(window))
        {
            _ = NativeMethods.SendInput(1, [default], Marshal.SizeOf<MouseInput>());
            _ = NativeMethods.SetForegroundWindow(window);
        }
    }

    private static List<int> Parents(int process, Dictionary<int, (int Parent, string Name)> all)
    {
        var parents = new List<int>();
        while (parents.Count < MostParents && all.TryGetValue(process, out var entry) && all.ContainsKey(entry.Parent)
            && !parents.Contains(entry.Parent) && IsOlder(entry.Parent, process))
        {
            parents.Add(entry.Parent);
            process = entry.Parent;
        }

        return parents;
    }

    /// <summary>Windows gives the number of a closed process to new ones, so a younger "parent" is somebody else.</summary>
    private static bool IsOlder(int parent, int child)
    {
        try
        {
            using var first = Process.GetProcessById(parent);
            using var second = Process.GetProcessById(child);
            return first.StartTime <= second.StartTime;
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or Win32Exception)
        {
            return false;
        }
    }

    private static Dictionary<int, (int Parent, string Name)> Snapshot()
    {
        var all = new Dictionary<int, (int Parent, string Name)>();
        using var snapshot = NativeMethods.CreateToolhelp32Snapshot(AllProcesses, 0);
        var entry = new ProcessEntry { Size = (uint)Marshal.SizeOf<ProcessEntry>(), Name = "" };
        for (var found = !snapshot.IsInvalid && NativeMethods.Process32FirstW(snapshot, ref entry); found; found = NativeMethods.Process32NextW(snapshot, ref entry))
        {
            all[(int)entry.Id] = ((int)entry.Parent, entry.Name);
        }

        return all;
    }

    /// <summary>Windows of apps, highest first, minimized ones included.</summary>
    private static List<AppWindow> Windows()
    {
        var windows = new List<AppWindow>();
        var title = new char[LongestTitle];
        _ = NativeMethods.EnumWindows((handle, parameter) =>
        {
            if (NativeMethods.IsWindowVisible(handle)
                && NativeMethods.GetWindow(handle, Owner) == 0
                && ((uint)NativeMethods.GetWindowLongW(handle, ExtendedStyle) & ToolWindow) == 0
                && NativeMethods.GetWindowTextW(handle, title, title.Length) is var length and > 0)
            {
                _ = NativeMethods.GetWindowThreadProcessId(handle, out var process);
                windows.Add(new(handle, (int)process, new string(title, 0, length)));
            }

            return true;
        }, 0);
        return windows;
    }

    private sealed record AppWindow(nint Handle, int Process, string Title);
}
