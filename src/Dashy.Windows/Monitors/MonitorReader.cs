using System.Runtime.InteropServices;
using Dashy.Core.Platform;
using Dashy.Windows.Interop;

namespace Dashy.Windows.Monitors;

/// <summary>Reads the connected monitors in physical pixels.</summary>
internal static class MonitorReader
{
    private const uint PrimaryFlag = 1;
    private const uint AttachedFlag = 1;
    private const uint UseInterfaceName = 1;
    private const uint OnlyActivePaths = 2;
    private const uint TargetNameRequest = 2;
    private const double DefaultDpi = 96;

    public static IReadOnlyList<MonitorInfo> Read()
    {
        using var pixels = new PhysicalPixelScope();
        var found = new List<(MonitorDetails Details, double Scale)>();
        _ = NativeMethods.EnumDisplayMonitors(0, 0, (monitor, _, _, _) =>
        {
            var details = new MonitorDetails { Size = Marshal.SizeOf<MonitorDetails>() };
            // A monitor can disappear while it is being listed. It is then simply left out.
            if (NativeMethods.GetMonitorInfoW(monitor, ref details))
            {
                found.Add((details, ReadScale(monitor)));
            }

            return true;
        }, 0);

        var friendlyNames = ReadFriendlyNames();
        var devices = found.Select(item => ReadDevice(item.Details.DeviceName)).ToList();
        var names = MonitorNaming.MakeDistinct([.. devices.Select(device =>
            friendlyNames.TryGetValue(device.Id, out var name) ? name : device.Description)]);

        return [.. found.Select((item, index) => new MonitorInfo(
            devices[index].Id,
            names[index],
            (item.Details.Flags & PrimaryFlag) != 0,
            item.Details.Bounds.ToScreenRect(),
            item.Details.WorkArea.ToScreenRect(),
            item.Scale))];
    }

    private static double ReadScale(nint monitor) =>
        NativeMethods.GetDpiForMonitor(monitor, 0, out var dpi, out _) == 0 ? dpi / DefaultDpi : 1;

    /// <summary>The interface path survives restarts and new positions. The adapter output name does not.</summary>
    private static (string Id, string? Description) ReadDevice(string outputName)
    {
        var device = new DisplayDevice { Size = Marshal.SizeOf<DisplayDevice>() };
        for (uint index = 0; NativeMethods.EnumDisplayDevicesW(outputName, index, ref device, UseInterfaceName); index++)
        {
            if ((device.StateFlags & AttachedFlag) != 0 && !string.IsNullOrEmpty(device.DeviceId))
            {
                return (device.DeviceId, device.Description);
            }
        }

        return (outputName, null);
    }

    /// <summary>Model names by interface path. Empty when Windows cannot tell, for example in a remote session.</summary>
    private static Dictionary<string, string> ReadFriendlyNames()
    {
        var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (NativeMethods.GetDisplayConfigBufferSizes(OnlyActivePaths, out var pathCount, out var modeCount) != 0)
        {
            return names;
        }

        var paths = new DisplayPath[pathCount];
        var modes = new DisplayMode[modeCount];
        if (NativeMethods.QueryDisplayConfig(OnlyActivePaths, ref pathCount, paths, ref modeCount, modes, 0) != 0)
        {
            return names;
        }

        foreach (var path in paths.Take((int)pathCount))
        {
            var target = new DisplayTargetName
            {
                Type = TargetNameRequest,
                Size = Marshal.SizeOf<DisplayTargetName>(),
                Adapter = path.TargetAdapter,
                Id = path.TargetId,
            };
            if (NativeMethods.DisplayConfigGetDeviceInfo(ref target) == 0
                && !string.IsNullOrWhiteSpace(target.FriendlyName))
            {
                names[target.DevicePath] = target.FriendlyName;
            }
        }

        return names;
    }
}
