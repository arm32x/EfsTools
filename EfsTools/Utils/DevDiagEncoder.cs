using System;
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

        public static byte[] EncodeRequest(byte[] data, bool useMdm)
        {
            using var buffer = new MemoryStream(data.Length + 8);

            using (var writer = new BinaryWriter(buffer, Encoding.UTF8, false))
            {
                writer.Write(UserSpaceDataType);
                if (useMdm)
                {
                    writer.Write(MdmDeviceType);
                }

                writer.Write(data);
            }

            return buffer.ToArray();
        }

        public static (int DataType, byte[]? Data) DecodeResponse(byte[] data, int size, bool useMdm)
        {
            using var buffer = new MemoryStream();

            using var stream = new MemoryStream(data, 0, size);
            using var reader = new BinaryReader(stream, Encoding.UTF8, false);

            int dataType = reader.ReadInt32();
            if (dataType != UserSpaceDataType)
            {
                // We can only parse USER_SPACE_DATA_TYPE messages at the moment
                return (dataType, null);
            }

            if (useMdm)
            {
                int deviceType = reader.ReadInt32();
                if (deviceType != -1)
                {
                    throw new DevDiagEncoderException($"Got device_type {deviceType}, expected -1");
                }
            }

            int bufferCount = reader.ReadInt32();
            for (int i = 0; i < bufferCount; i++)
            {
                int bufferSize = reader.ReadInt32();
                buffer.Write(reader.ReadBytes(bufferSize));
            }

            return (dataType, buffer.ToArray());
        }
    }
}