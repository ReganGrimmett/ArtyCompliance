using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace Arty.Artimation.WebRunner;

internal sealed record InteractiveBrowserWindowCandidate(
    nint Handle,
    uint ProcessId,
    bool Visible,
    bool Minimized,
    string Title);

/// <summary>
/// Presents the interactive Chromium window independently of the console or
/// service-window state inherited by the runner process.
/// </summary>
internal static class InteractiveBrowserWindowPresenter
{
    private const uint ProcessSnapshot = 0x00000002;
    private const int RestoreWindow = 9;
    private const uint NoMove = 0x0002;
    private const uint NoSize = 0x0001;
    private const uint ShowWindow = 0x0040;
    private static readonly nint TopMost = new(-1);
    private static readonly nint NotTopMost = new(-2);

    internal static async Task PresentAsync(CancellationToken cancellationToken)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        for (var attempt = 0; attempt < 50; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var descendants = DescendantProcessIds((uint)Environment.ProcessId);
            var selected = SelectCandidate(CaptureWindows(), descendants);
            if (selected is not null)
            {
                ShowWindowAsync(selected.Handle, RestoreWindow);
                SetWindowPos(selected.Handle, TopMost, 0, 0, 0, 0, NoMove | NoSize | ShowWindow);
                BringWindowToTop(selected.Handle);
                SetForegroundWindow(selected.Handle);
                SetWindowPos(selected.Handle, NotTopMost, 0, 0, 0, 0, NoMove | NoSize | ShowWindow);
                return;
            }

            await Task.Delay(100, cancellationToken);
        }

        throw new InvalidOperationException(
            "The secure browser window could not be presented for interactive sign-in.");
    }

    internal static InteractiveBrowserWindowCandidate? SelectCandidate(
        IEnumerable<InteractiveBrowserWindowCandidate> candidates,
        IReadOnlySet<uint> descendantProcessIds) =>
        candidates
            .Where(candidate =>
                descendantProcessIds.Contains(candidate.ProcessId) &&
                candidate.Visible &&
                !string.IsNullOrWhiteSpace(candidate.Title))
            .OrderBy(candidate => candidate.Minimized)
            .ThenBy(candidate => candidate.ProcessId)
            .FirstOrDefault();

    private static IReadOnlySet<uint> DescendantProcessIds(uint rootProcessId)
    {
        var snapshot = CreateToolhelp32Snapshot(ProcessSnapshot, 0);
        if (snapshot == new nint(-1))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        try
        {
            var children = new Dictionary<uint, List<uint>>();
            var entry = new ProcessEntry32 { Size = (uint)Marshal.SizeOf<ProcessEntry32>() };
            if (Process32First(snapshot, ref entry))
            {
                do
                {
                    if (!children.TryGetValue(entry.ParentProcessId, out var processChildren))
                    {
                        processChildren = [];
                        children.Add(entry.ParentProcessId, processChildren);
                    }

                    processChildren.Add(entry.ProcessId);
                    entry.Size = (uint)Marshal.SizeOf<ProcessEntry32>();
                }
                while (Process32Next(snapshot, ref entry));
            }

            var result = new HashSet<uint>();
            var pending = new Queue<uint>();
            pending.Enqueue(rootProcessId);
            while (pending.TryDequeue(out var parent))
            {
                if (!children.TryGetValue(parent, out var processChildren))
                {
                    continue;
                }

                foreach (var child in processChildren.Where(result.Add))
                {
                    pending.Enqueue(child);
                }
            }

            return result;
        }
        finally
        {
            CloseHandle(snapshot);
        }
    }

    private static IReadOnlyList<InteractiveBrowserWindowCandidate> CaptureWindows()
    {
        var result = new List<InteractiveBrowserWindowCandidate>();
        EnumWindows(
            (handle, _) =>
            {
                GetWindowThreadProcessId(handle, out var processId);
                var title = new StringBuilder(512);
                GetWindowText(handle, title, title.Capacity);
                result.Add(new(
                    handle,
                    processId,
                    IsWindowVisible(handle),
                    IsIconic(handle),
                    title.ToString()));
                return true;
            },
            nint.Zero);
        return result;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ProcessEntry32
    {
        public uint Size;
        public uint Usage;
        public uint ProcessId;
        public nint DefaultHeapId;
        public uint ModuleId;
        public uint ThreadCount;
        public uint ParentProcessId;
        public int BasePriority;
        public uint Flags;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string FileName;
    }

    private delegate bool EnumWindowsCallback(nint handle, nint state);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern nint CreateToolhelp32Snapshot(uint flags, uint processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool Process32First(nint snapshot, ref ProcessEntry32 entry);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool Process32Next(nint snapshot, ref ProcessEntry32 entry);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(nint handle);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(EnumWindowsCallback callback, nint state);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint handle, out uint processId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(nint handle);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(nint handle);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(nint handle, StringBuilder text, int count);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindowAsync(nint handle, int command);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(
        nint handle,
        nint insertAfter,
        int x,
        int y,
        int width,
        int height,
        uint flags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool BringWindowToTop(nint handle);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(nint handle);
}
