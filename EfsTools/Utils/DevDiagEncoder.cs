using System;
using System.IO;
using System.Text;

namespace EfsTools.Utils
{
    // https://github.com/P1sec/QCSuper/blob/master/docs/The%20Diag%20protocol.md
    internal static class DevDiagEncoder
    {
        private const int UserSpaceDataType = 32;
        private const int MdmDeviceType = -1;

        public static byte[] EncodeRequest(byte[] data, bool useMdm)
        {
            using var buffer = new MemoryStream(data.Length + 8);
            using var writer = new BinaryWriter(buffer, Encoding.UTF8, false);

            writer.Write(UserSpaceDataType);
            if (useMdm)
            {
                writer.Write(MdmDeviceType);
            }

            writer.Write(data);

            return buffer.ToArray();
        }

        public static byte[] DecodeResponse(byte[] data, int size, bool useMdm)
        {
            using var buffer = new MemoryStream();

            using var stream = new MemoryStream(data);
            using var reader = new BinaryReader(stream, Encoding.UTF8, false);

            int dataType = reader.ReadInt32();
            if (dataType != UserSpaceDataType)
            {
                // Apparently this is how some other programs handle this?
                // https://www.mobileinsight.net/diag-revealer.html
                return Array.Empty<byte>();
            }
            if (useMdm)
            {
                reader.ReadInt32(); // Device type, ignore
            }

            int bufferCount = reader.ReadInt32();
            for (int i = 0; i < bufferCount; i++)
            {
                int bufferSize = reader.ReadInt32();
                buffer.Write(reader.ReadBytes(bufferSize));
            }

            return buffer.ToArray();
        }
    }
}