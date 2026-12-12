using System;
using System.Runtime.InteropServices;

namespace EfsTools.Utils
{
    internal static partial class Libc
    {
        public const int O_RDONLY = 0;
        public const int O_WRONLY = 1;
        public const int O_RDWR = 2;

        [LibraryImport("libc", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
        public static unsafe partial int open(string path, int flags);

        [LibraryImport("libc", SetLastError = true)]
        public static unsafe partial int close(int fd);

        [LibraryImport("libc", SetLastError = true)]
        public static unsafe partial nint read(int fd, byte* buf, nuint count);

        [LibraryImport("libc", SetLastError = true)]
        public static unsafe partial nint write(int fd, byte* buf, nuint count);

        // ioctl is a variadic function, so whether this works or explodes depends on the system ABI
        // This particular version works for aarch64 on Android
        [LibraryImport("libc", SetLastError = true)]
        public static unsafe partial int ioctl(int fd, int request, nint arg);
    }
}