using EfsTools.Utils;
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace EfsTools.Qualcomm
{
    internal class DevDiagPort : IDisposable
    {
        // https://android.googlesource.com/kernel/msm/+/refs/heads/android-msm-bramble-4.19-android11-d1/include/linux/diagchar.h#37
        private const int DiagIoctlSwitchLogging = 7;
        private const int DiagIoctlRemoteDev = 32;
        private const int DiagIoctlQueryConAll = 40;

        private const int MemoryDeviceMode = 2;

        // https://android.googlesource.com/kernel/msm/+/8054e6880642f7886176cccf088d6f1121a8af57/drivers/char/diag/diagchar.h#292
        private const int DiagMsmMask = 0x01; // Device mask bit for local modem
        private const int DiagMdmMask = 0x02; // Device mask bit for first remote modem

        private readonly Logger _logger;

        private int _fd = -1;
        private bool _isRemoteDevice = false;

        public DevDiagPort(Logger logger)
        {
            _logger = logger;
        }

        public string PortName => "/dev/diag";

        public bool IsOpen => _fd >= 0;
        public bool IsRemoteDevice => _isRemoteDevice;

        public void Open()
        {
            _fd = Libc.open(PortName, Libc.O_RDWR);
            if (_fd < 0) throw new Win32Exception(Marshal.GetLastPInvokeError());

            // Send the magic ioctls to enable the diag interface
            // https://github.com/catxeon/qcom-efs-browser/blob/2cb426f655a525776726bcd360c30451c6e92c89/daemon/src/diag.c#L543
            _isRemoteDevice = GetIsRemoteDevice();
            SwitchLoggingToMemoryDeviceMode();
        }

        // Call ioctl to get whether we have a remote device. This influences
        // the mask we use when switching the logging mode and whether packets
        // have a "device type" field.
        private bool GetIsRemoteDevice()
        {
            ushort remoteDeviceMask = 0;
            int result2;
            unsafe
            {
                result2 = Libc.ioctl(_fd, DiagIoctlRemoteDev, (nint)(&remoteDeviceMask));
            }
            if (result2 < 0) throw new Win32Exception(Marshal.GetLastPInvokeError());

            return remoteDeviceMask != 0;
        }

        // Switch logging to "memory device" mode. Supposedly, this tells the
        // modem to send responses back to /dev/diag instead of USB.
        private void SwitchLoggingToMemoryDeviceMode()
        {
            uint peripheralMask = GetPeripheralMask();

            int deviceMask = DiagMsmMask;
            if (_isRemoteDevice) deviceMask |= DiagMdmMask;

            // Try mode_param 1, then 0 if that fails
            // Not sure what those do, but that's how qcom-efs-browser does it
            DiagLoggingModeParam loggingMode = new()
            {
                ReqMode = MemoryDeviceMode,
                PeripheralMask = peripheralMask,
                ModeParam = 1,
                DeviceMask = deviceMask,
            };

            int result;
            unsafe
            {
                result = Libc.ioctl(_fd, DiagIoctlSwitchLogging, (nint)(&loggingMode));
            }
            if (result < 0)
            {
                _logger.LogDebug("DIAG_IOCTL_SWITCH_LOGGING with mode_param 1 failed with error {0}, trying again with mode_param 0", Marshal.GetLastPInvokeError());

                loggingMode.ModeParam = 0;
                unsafe
                {
                    result = Libc.ioctl(_fd, DiagIoctlSwitchLogging, (nint)(&loggingMode));
                }
            }
            if (result < 0) throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        private uint GetPeripheralMask()
        {
            DiagConAllParam conAll = default;
            int conAllResult;
            unsafe
            {
                conAllResult = Libc.ioctl(_fd, DiagIoctlQueryConAll, (nint)(&conAll));
            }
            if (conAllResult < 0)
            {
                _logger.LogDebug("DIAG_IOCTL_QUERY_CON_ALL failed with error {0}, using default mask", Marshal.GetLastPInvokeError());
                return 0x1F;
            }
            if (conAll.DiagConAll == 0)
            {
                _logger.LogDebug("DIAG_IOCTL_QUERY_CON_ALL returned a mask of 0, using default mask");
                return 0x1F;
            }
            return conAll.DiagConAll;
        }

        public void Close()
        {
            int result = Libc.close(_fd);
            if (result < 0) throw new Win32Exception(Marshal.GetLastPInvokeError());

            _fd = -1;
            _isRemoteDevice = false;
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
            if (offset + count > buffer.Length) throw new ArgumentException("offset + count was outside the bounds of the array");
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

            _logger.LogDebug("<< Read: {0} ({1} bytes)", Convert.ToHexString(buffer.AsSpan<byte>(offset, (int)nread)), nread);

            return (int)nread;
        }

        public int Write(byte[] buffer, int offset, int count)
        {
            if (offset < 0) throw new ArgumentOutOfRangeException(nameof(offset), offset, "offset cannot be negative");
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), count, "count cannot be negative");
            if (offset + count > buffer.Length) throw new ArgumentException("offset + count was outside the bounds of the array");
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

            _logger.LogDebug(">> Write: {0} ({1} of {2} bytes)", Convert.ToHexString(buffer.AsSpan<byte>(offset, (int)nwritten)), nwritten, count);

            return (int)nwritten;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct DiagConAllParam
        {
            public uint DiagConAll;
            public uint NumPeripherals;
            public uint UpdMapSupported;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct DiagLoggingModeParam
        {
            public uint ReqMode;
            public uint PeripheralMask;
            public uint PdMask;
            public byte ModeParam;
            public byte DiagId;
            public byte PdVal;
            public byte Reserved;
            public int Peripheral;
            public int DeviceMask;
        }
    }
}