using EfsTools.Utils;
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace EfsTools.Qualcomm
{
    internal class DevDiagPort : IDisposable
    {
        private const int Closed = -1;

        private int _fd = Closed;

        public DevDiagPort()
        {
        }

        public bool IsOpen => _fd >= 0;
        public string PortName => "/dev/diag";

        public void Open()
        {
            _fd = Libc.open(PortName, Libc.O_RDWR);
            if (_fd < 0)
            {
                throw new Win32Exception(Marshal.GetLastPInvokeError());
            }

            // TODO: Call ioctl
        }

        public void Close()
        {
            int result = Libc.close(_fd);
            if (result < 0)
            {
                throw new Win32Exception(Marshal.GetLastPInvokeError());
            }

            _fd = Closed;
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
            // TODO
            throw new NotImplementedException();
        }

        public int Write(byte[] buffer, int offset, int count)
        {
            // TODO
            throw new NotImplementedException();
        }
    }
}