using System;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace TBAntiCheat.Driver
{
    /// <summary>
    /// Kernel driver client for TB Anti-Cheat
    /// Communicates with tbac_driver.sys kernel mode driver
    /// </summary>
    public class KernelDriverClient : IDisposable
    {
        private const uint GENERIC_READ = 0x80000000;
        private const uint GENERIC_WRITE = 0x40000000;
        private const uint OPEN_EXISTING = 3;
        private const uint FILE_DEVICE_UNKNOWN = 0x00000022;
        private const uint METHOD_BUFFERED = 0;
        private const uint FILE_ANY_ACCESS = 0;

        private const uint IOCTL_PROTECT_PROCESS = 0x0022A000; // CTL_CODE(FILE_DEVICE_UNKNOWN, 0x800, METHOD_BUFFERED, FILE_ANY_ACCESS)
        private const uint IOCTL_SCAN_PROCESS = 0x0022A004;    // CTL_CODE(FILE_DEVICE_UNKNOWN, 0x801, METHOD_BUFFERED, FILE_ANY_ACCESS)

        private readonly SafeFileHandle? _driverHandle;
        private readonly bool _isConnected;

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern SafeFileHandle CreateFile(
            string lpFileName,
            uint dwDesiredAccess,
            uint dwShareMode,
            IntPtr lpSecurityAttributes,
            uint dwCreationDisposition,
            uint dwFlagsAndAttributes,
            IntPtr hTemplateFile);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DeviceIoControl(
            SafeFileHandle hDevice,
            uint dwIoControlCode,
            IntPtr lpInBuffer,
            uint nInBufferSize,
            IntPtr lpOutBuffer,
            uint nOutBufferSize,
            out uint lpBytesReturned,
            IntPtr lpOverlapped);

        [StructLayout(LayoutKind.Sequential)]
        public struct ProcessProtectionInfo
        {
            public IntPtr ProcessId;
            [MarshalAs(UnmanagedType.Bool)]
            public bool IsProtected;
            public uint ScanCount;
        }

        public KernelDriverClient()
        {
            try
            {
                _driverHandle = CreateFile(
                    @"\\.\TBAntiCheat",
                    GENERIC_READ | GENERIC_WRITE,
                    0,
                    IntPtr.Zero,
                    OPEN_EXISTING,
                    0,
                    IntPtr.Zero);

                _isConnected = !_driverHandle.IsInvalid;

                if (_isConnected)
                {
                    Console.WriteLine("[DRIVER] Connected to kernel driver");
                }
                else
                {
                    int error = Marshal.GetLastWin32Error();
                    Console.WriteLine($"[DRIVER] Failed to connect: Error {error}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DRIVER] Exception: {ex.Message}");
                _isConnected = false;
            }
        }

        public bool IsConnected => _isConnected;

        public bool ProtectProcess(int processId)
        {
            if (!_isConnected || _driverHandle == null)
                return false;

            var info = new ProcessProtectionInfo
            {
                ProcessId = new IntPtr(processId),
                IsProtected = false,
                ScanCount = 0
            };

            int size = Marshal.SizeOf<ProcessProtectionInfo>();
            IntPtr buffer = Marshal.AllocHGlobal(size);

            try
            {
                Marshal.StructureToPtr(info, buffer, false);

                bool result = DeviceIoControl(
                    _driverHandle,
                    IOCTL_PROTECT_PROCESS,
                    buffer,
                    (uint)size,
                    buffer,
                    (uint)size,
                    out _,
                    IntPtr.Zero);

                if (result)
                {
                    info = Marshal.PtrToStructure<ProcessProtectionInfo>(buffer);
                    Console.WriteLine($"[DRIVER] Process {processId} protected: {info.IsProtected}");
                    return info.IsProtected;
                }

                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DRIVER] ProtectProcess error: {ex.Message}");
                return false;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        public bool ScanProcess(int processId)
        {
            if (!_isConnected || _driverHandle == null)
                return false;

            var info = new ProcessProtectionInfo
            {
                ProcessId = new IntPtr(processId),
                IsProtected = false,
                ScanCount = 0
            };

            int size = Marshal.SizeOf<ProcessProtectionInfo>();
            IntPtr buffer = Marshal.AllocHGlobal(size);

            try
            {
                Marshal.StructureToPtr(info, buffer, false);

                bool result = DeviceIoControl(
                    _driverHandle,
                    IOCTL_SCAN_PROCESS,
                    buffer,
                    (uint)size,
                    buffer,
                    (uint)size,
                    out _,
                    IntPtr.Zero);

                if (result)
                {
                    info = Marshal.PtrToStructure<ProcessProtectionInfo>(buffer);
                    Console.WriteLine($"[DRIVER] Process {processId} scanned. Scan count: {info.ScanCount}");
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DRIVER] ScanProcess error: {ex.Message}");
                return false;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        public void Dispose()
        {
            _driverHandle?.Dispose();
            Console.WriteLine("[DRIVER] Disconnected");
        }
    }

    /// <summary>
    /// Kernel memory utilities (advanced)
    /// </summary>
    public static class KernelMemory
    {
        [DllImport("kernel32.dll")]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool ReadProcessMemory(
            IntPtr hProcess,
            IntPtr lpBaseAddress,
            [Out] byte[] lpBuffer,
            int dwSize,
            out IntPtr lpNumberOfBytesRead);

        private const uint PROCESS_VM_READ = 0x0010;
        private const uint PROCESS_VM_OPERATION = 0x0008;

        /// <summary>
        /// Read memory from process (user mode)
        /// For kernel memory reading, driver support is required
        /// </summary>
        public static byte[] ReadProcessMemory(int processId, long address, int size)
        {
            IntPtr handle = OpenProcess(PROCESS_VM_READ | PROCESS_VM_OPERATION, false, processId);
            
            if (handle == IntPtr.Zero)
            {
                Console.WriteLine($"[MEMORY] Failed to open process {processId}");
                return Array.Empty<byte>();
            }

            try
            {
                byte[] buffer = new byte[size];
                bool result = ReadProcessMemory(handle, new IntPtr(address), buffer, size, out _);

                if (!result)
                {
                    Console.WriteLine($"[MEMORY] Failed to read memory at 0x{address:X}");
                    return Array.Empty<byte>();
                }

                return buffer;
            }
            finally
            {
                handle.Close();
            }
        }
    }
}
