using EfsTools.Utils;
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace EfsTools.Qualcomm
{
    internal class DevDiagPort : IDisposable
    {
        private const int DiagIoctlSwitchLogging = 7;
        private const int DiagIoctlRemoteDev = 32;
        private const int MemoryDeviceMode = 2;

        private int _fd = -1;

        public DevDiagPort()
        {
        }

        public bool IsOpen => _fd >= 0;
        public string PortName => "/dev/diag";

        public void Open()
        {
            _fd = Libc.open(PortName, Libc.O_RDWR);
            if (_fd < 0) throw new Win32Exception(Marshal.GetLastPInvokeError());

            // Send the magic ioctls to enable the diag interface
            // https://github.com/P1sec/QCSuper/blob/master/docs/The%20Diag%20protocol.md
            int result = Libc.ioctl(_fd, DiagIoctlSwitchLogging, (nint)MemoryDeviceMode);
            if (result < 0)
            {
                // First method failed, try the second
                unsafe
                {
                    int* modeParam = stackalloc int[] { MemoryDeviceMode, -1, 0 };
                    result = Libc.ioctl(_fd, DiagIoctlSwitchLogging, (nint)modeParam);
                }
            }
            if (result < 0) throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        public void Close()
        {
            int result = Libc.close(_fd);
            if (result < 0) throw new Win32Exception(Marshal.GetLastPInvokeError());

            _fd = -1;
        }

        public void Dispose()
        {
            if (IsOpen)
            {
                Close();
            }
        }

        public int Read(byte[] buffer, int offset, int count)
        {
            if (offset < 0) throw new ArgumentOutOfRangeException(nameof(offset), offset, "offset cannot be negative");
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), count, "count cannot be negative");
            if (offset + count >= buffer.Length) throw new ArgumentException("offset + count was outside the bounds of the array");
            if (!IsOpen) throw new InvalidOperationException("Port is not open");

            // TODO: Timeout
            nint nread;
            unsafe
            {
                fixed (byte* buf = buffer)
                {
                    nread = Libc.read(_fd, buf + offset, (nuint)count);
                }
            }
            if (nread < 0) throw new Win32Exception(Marshal.GetLastPInvokeError());

            return (int)nread;
        }

        public int Write(byte[] buffer, int offset, int count)
        {
            if (offset < 0) throw new ArgumentOutOfRangeException(nameof(offset), offset, "offset cannot be negative");
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), count, "count cannot be negative");
            if (offset + count >= buffer.Length) throw new ArgumentException("offset + count was outside the bounds of the array");
            if (!IsOpen) throw new InvalidOperationException("Port is not open");

            nint nwritten;
            unsafe
            {
                fixed (byte* buf = buffer)
                {
                    nwritten = Libc.write(_fd, buf + offset, (nuint)count);
                }
            }
            if (nwritten < 0) throw new Win32Exception(Marshal.GetLastPInvokeError());

            return (int)nwritten;
        }
    }
}