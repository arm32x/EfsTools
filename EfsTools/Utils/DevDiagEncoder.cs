using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace EfsTools.Utils
{
    internal class DevDiagEncoderException : Exception
    {
        public DevDiagEncoderException(string message)
            : base(message)
        {
        }
    }

    // https://github.com/P1sec/QCSuper/blob/master/docs/The%20Diag%20protocol.md
    internal static class DevDiagEncoder
    {
        public const int UserSpaceDataType = 32;

        private const int MdmDeviceType = -1;

        public static byte[] EncodeRequest(byte[] data, bool isRemoteDevice)
        {
            using var buffer = new MemoryStream(data.Length + 8);

            using (var writer = new BinaryWriter(buffer, Encoding.UTF8, false))
            {
                writer.Write(UserSpaceDataType);
                if (isRemoteDevice)
                {
                    writer.Write(MdmDeviceType);
                }

                writer.Write(data);
            }

            return buffer.ToArray();
        }

        public static (int DataType, List<Packet> Packets) DecodeResponse(byte[] data, int size)
        {
            List<Packet> packets = new();

            using var stream = new MemoryStream(data, 0, size);
            using var reader = new BinaryReader(stream, Encoding.UTF8, false);

            int dataType = reader.ReadInt32();
            if (dataType != UserSpaceDataType)
            {
                // We can only parse USER_SPACE_DATA_TYPE messages at the moment
                return (dataType, null);
            }

            int bufferCount = reader.ReadInt32();
            for (int i = 0; i < bufferCount; i++)
            {
                // If a remote token is present, it is always negative and is placed before the data size
                int packetSize = reader.ReadInt32();
                int remoteToken = 0;
                if (packetSize < 0)
                {
                    remoteToken = packetSize;
                    packetSize = reader.ReadInt32();
                }
                byte[] packetData = reader.ReadBytes(packetSize);
                packets.Add(new(remoteToken, packetData));
            }

            return (dataType, packets);
        }

        public record Packet(int RemoteToken, byte[] Data);
    }
}