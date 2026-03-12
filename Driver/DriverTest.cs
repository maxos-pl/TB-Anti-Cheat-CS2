using System;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace TBAntiCheat.DriverTest
{
    class Program
    {
        private const uint GENERIC_READ = 0x80000000;
        private const uint GENERIC_WRITE = 0x40000000;
        private const uint OPEN_EXISTING = 3;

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
        private static extern bool CloseHandle(IntPtr hObject);

        static void Main(string[] args)
        {
            Console.WriteLine("==============================================");
            Console.WriteLine("  TB Anti-Cheat - Driver Connection Test");
            Console.WriteLine("==============================================");
            Console.WriteLine();

            Console.WriteLine("[TEST] Attempting to connect to driver...");
            Console.WriteLine("[TEST] Device: \\\\.\\TBAntiCheat");
            Console.WriteLine();

            var handle = CreateFile(
                @"\\.\TBAntiCheat",
                GENERIC_READ | GENERIC_WRITE,
                0,
                IntPtr.Zero,
                OPEN_EXISTING,
                0,
                IntPtr.Zero);

            if (handle.IsInvalid)
            {
                int error = Marshal.GetLastWin32Error();
                Console.WriteLine("[FAIL] Failed to connect to driver!");
                Console.WriteLine($"[FAIL] Error code: {error}");
                Console.WriteLine();
                Console.WriteLine("[INFO] Possible reasons:");
                Console.WriteLine("  - Driver not installed");
                Console.WriteLine("  - Driver not started");
                Console.WriteLine("  - Test signing not enabled");
                Console.WriteLine("  - Running without administrator rights");
                Console.WriteLine();
                Console.WriteLine("[INFO] To enable test signing:");
                Console.WriteLine("  bcdedit /set testsigning on");
                Console.WriteLine("  (then reboot)");
            }
            else
            {
                Console.WriteLine("[SUCCESS] Connected to driver successfully!");
                Console.WriteLine("[SUCCESS] Driver is loaded and running");
                handle.Close();
            }

            Console.WriteLine();
            Console.WriteLine("Press any key to exit...");
            Console.ReadKey();
        }
    }
}
