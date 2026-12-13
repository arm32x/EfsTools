using System;
using EfsTools.Utils;
using RJCP.IO.Ports;

namespace EfsTools.Qualcomm
{
    internal class HdlcSerial : IDisposable
    {
        private readonly DevDiagPort _port;
        private readonly Logger _logger;

        private readonly byte[] _readBuffer = new byte[1048576];

        private readonly bool _sendControlChar;

        public HdlcSerial(string port, int baudrate, int timeout, bool sendControlChar, Logger logger)
        {
            // /dev/diag protocol is different than normal serial, and I don't want to support both
            if (port != "/dev/diag")
            {
                throw new ArgumentException("Port not supported", paramName: nameof(port));
            }

            _port = new DevDiagPort(logger);
            _logger = logger;
            _sendControlChar = sendControlChar;
        }

        public bool IsOpen => _port.IsOpen;
        public string PortName => _port.PortName;

        public bool SendControlChar => _sendControlChar;

        public void Dispose()
        {
            _port?.Dispose();
        }

        public void Open()
        {
            _port.Open();
        }

        public void Close()
        {
            _port.Close();
        }

        private void WriteRaw(byte[] data)
        {
            _port.Write(data, 0, data.Length);
        }

        public void Write(byte[] data)
        {
            var encodedInner = HdlcEncoder.Encode(data, _sendControlChar);
            var encodedOuter = DevDiagEncoder.EncodeRequest(encodedInner, _port.IsRemoteDevice);
            WriteRaw(encodedOuter);
        }

        private int ReadRaw(byte[] buffer)
        {
            return _port.Read(buffer, 0, buffer.Length);
        }

        public byte[] Read()
        {
            // Loop until we receive a USER_SPACE_DATA_TYPE message
            byte[] decodedOuter;
            while (true)
            {
                var read = ReadRaw(_readBuffer);
                var (dataType, data) = DevDiagEncoder.DecodeResponse(_readBuffer, read, _port.IsRemoteDevice);

                if (dataType == DevDiagEncoder.UserSpaceDataType)
                {
                    decodedOuter = data;
                    break;
                }
                else
                {
                    _logger.LogDebug("Got data type 0x{0:X}, waiting for USER_SPACE_DATA_TYPE", dataType);
                }
            }

            var decodedInner = HdlcEncoder.Decode(decodedOuter, decodedOuter.Length);
            return decodedInner;
        }
    }
}