using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Arty.Artimation.WindowsRunner;

internal sealed class WindowsProcessJob
    : IDisposable
{
    private const uint
        JobObjectLimitActiveProcess =
            0x00000008;

    private const uint
        JobObjectLimitKillOnJobClose =
            0x00002000;

    private IntPtr _handle;

    public WindowsProcessJob()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(
                "Windows Job Objects require Windows.");
        }

        _handle =
            CreateJobObject(
                IntPtr.Zero,
                null);

        if (_handle == IntPtr.Zero)
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error(),
                "CreateJobObject failed.");
        }

        var information =
            new JobObjectExtendedLimitInformation
            {
                BasicLimitInformation =
                    new JobObjectBasicLimitInformation
                    {
                        LimitFlags =
                            JobObjectLimitActiveProcess |
                            JobObjectLimitKillOnJobClose,
                        ActiveProcessLimit =
                            1
                    }
            };

        var length =
            Marshal.SizeOf<
                JobObjectExtendedLimitInformation>();

        var pointer =
            Marshal.AllocHGlobal(
                length);

        try
        {
            Marshal.StructureToPtr(
                information,
                pointer,
                false);

            if (
                !SetInformationJobObject(
                    _handle,
                    9,
                    pointer,
                    (uint)length))
            {
                throw new Win32Exception(
                    Marshal.GetLastWin32Error(),
                    "SetInformationJobObject failed.");
            }
        }
        finally
        {
            Marshal.FreeHGlobal(
                pointer);
        }
    }

    public void Assign(
        Process process)
    {
        ArgumentNullException.ThrowIfNull(
            process);

        if (_handle == IntPtr.Zero)
        {
            throw new ObjectDisposedException(
                nameof(WindowsProcessJob));
        }

        if (
            !AssignProcessToJobObject(
                _handle,
                process.Handle))
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error(),
                "AssignProcessToJobObject failed.");
        }
    }

    public void Dispose()
    {
        var handle =
            Interlocked.Exchange(
                ref _handle,
                IntPtr.Zero);

        if (handle != IntPtr.Zero)
        {
            _ =
                CloseHandle(
                    handle);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct JobObjectBasicLimitInformation
    {
        public long PerProcessUserTimeLimit;
        public long PerJobUserTimeLimit;
        public uint LimitFlags;
        public UIntPtr MinimumWorkingSetSize;
        public UIntPtr MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public UIntPtr Affinity;
        public uint PriorityClass;
        public uint SchedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IoCounters
    {
        public ulong ReadOperationCount;
        public ulong WriteOperationCount;
        public ulong OtherOperationCount;
        public ulong ReadTransferCount;
        public ulong WriteTransferCount;
        public ulong OtherTransferCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct JobObjectExtendedLimitInformation
    {
        public JobObjectBasicLimitInformation
            BasicLimitInformation;

        public IoCounters IoInfo;

        public UIntPtr ProcessMemoryLimit;
        public UIntPtr JobMemoryLimit;
        public UIntPtr PeakProcessMemoryUsed;
        public UIntPtr PeakJobMemoryUsed;
    }

    [DllImport(
        "kernel32.dll",
        CharSet = CharSet.Unicode,
        SetLastError = true)]
    private static extern IntPtr CreateJobObject(
        IntPtr jobAttributes,
        string? name);

    [DllImport(
        "kernel32.dll",
        SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetInformationJobObject(
        IntPtr job,
        int informationClass,
        IntPtr information,
        uint informationLength);

    [DllImport(
        "kernel32.dll",
        SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AssignProcessToJobObject(
        IntPtr job,
        IntPtr process);

    [DllImport(
        "kernel32.dll",
        SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(
        IntPtr handle);
}