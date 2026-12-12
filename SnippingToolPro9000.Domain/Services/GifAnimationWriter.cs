namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Assembles an infinitely looping animated GIF from single-frame GIF files.
    /// </summary>
    /// <remarks>
    /// NOTE: WPF's GifBitmapEncoder cannot write frame delays or the NETSCAPE2.0 loop extension, so each frame is
    /// encoded on its own and stitched here. Each frame keeps its own palette as a local color table.
    /// </remarks>
    public static class GifAnimationWriter
    {
        public static byte[] Combine(IReadOnlyList<byte[]> singleFrameGifs, int delayCentiseconds)
        {
            ArgumentNullException.ThrowIfNull(singleFrameGifs);
            if (singleFrameGifs.Count == 0)
            {
                throw new ArgumentException("At least one frame is required.", nameof(singleFrameGifs));
            }

            var frames = singleFrameGifs.Select(Parse).ToList();
            var width = frames.Max(f => f.Width);
            var height = frames.Max(f => f.Height);
            using var output = new MemoryStream();
            output.Write("GIF89a"u8);
            WriteUInt16(output, width);
            WriteUInt16(output, height);
            output.WriteByte(0x00); // no global color table
            output.WriteByte(0x00); // background color index
            output.WriteByte(0x00); // pixel aspect ratio

            // NETSCAPE2.0 application extension: loop forever.
            output.Write(new byte[] { 0x21, 0xFF, 0x0B });
            output.Write("NETSCAPE2.0"u8);
            output.Write(new byte[] { 0x03, 0x01, 0x00, 0x00, 0x00 });

            var delay = Math.Clamp(delayCentiseconds, 2, 65535);
            foreach (var frame in frames)
            {
                // Graphic control extension: disposal "do not dispose", no transparency.
                output.Write(new byte[] { 0x21, 0xF9, 0x04, 0x04 });
                WriteUInt16(output, delay);
                output.Write(new byte[] { 0x00, 0x00 });

                output.WriteByte(0x2C);
                WriteUInt16(output, frame.Left);
                WriteUInt16(output, frame.Top);
                WriteUInt16(output, frame.Width);
                WriteUInt16(output, frame.Height);
                output.WriteByte(frame.ImagePacked);
                output.Write(frame.ColorTable);
                output.Write(frame.ImageData);
            }

            output.WriteByte(0x3B);
            return output.ToArray();
        }

        private static GifFrame Parse(byte[] gif)
        {
            if (gif.Length < 13 || gif[0] != 'G' || gif[1] != 'I' || gif[2] != 'F')
            {
                throw new FormatException("Frame is not a GIF file.");
            }

            var lsdPacked = gif[10];
            var pos = 13;
            byte[] globalTable = Array.Empty<byte>();
            if ((lsdPacked & 0x80) != 0)
            {
                var size = 3 * (1 << ((lsdPacked & 0x07) + 1));
                globalTable = gif.AsSpan(pos, size).ToArray();
                pos += size;
            }

            while (pos < gif.Length)
            {
                var block = gif[pos];
                if (block == 0x21)
                {
                    pos = SkipSubBlocks(gif, pos + 2);
                }
                else if (block == 0x2C)
                {
                    return ParseImage(gif, pos, lsdPacked, globalTable);
                }
                else
                {
                    break;
                }
            }

            throw new FormatException("GIF frame has no image descriptor.");
        }

        private static GifFrame ParseImage(byte[] gif, int pos, byte lsdPacked, byte[] globalTable)
        {
            var left = ReadUInt16(gif, pos + 1);
            var top = ReadUInt16(gif, pos + 3);
            var width = ReadUInt16(gif, pos + 5);
            var height = ReadUInt16(gif, pos + 7);
            var packed = gif[pos + 9];
            pos += 10;
            byte[] table;
            if ((packed & 0x80) != 0)
            {
                var size = 3 * (1 << ((packed & 0x07) + 1));
                table = gif.AsSpan(pos, size).ToArray();
                pos += size;
            }
            else
            {
                if (globalTable.Length == 0)
                {
                    throw new FormatException("GIF frame has no color table.");
                }

                // Promote the global table to a local one, keeping the interlace bit.
                table = globalTable;
                packed = (byte)(0x80 | (packed & 0x40) | (lsdPacked & 0x07));
            }

            var dataStart = pos;
            pos = SkipSubBlocks(gif, pos + 1); // LZW minimum code size byte, then data sub-blocks
            return new GifFrame(left, top, width, height, packed, table, gif.AsSpan(dataStart, pos - dataStart).ToArray());
        }

        private static int SkipSubBlocks(byte[] gif, int pos)
        {
            while (pos < gif.Length)
            {
                var len = gif[pos];
                pos += 1 + len;
                if (len == 0)
                {
                    return pos;
                }
            }

            throw new FormatException("Truncated GIF data.");
        }

        private static int ReadUInt16(byte[] data, int pos) => data[pos] | (data[pos + 1] << 8);

        private static void WriteUInt16(Stream s, int value)
        {
            s.WriteByte((byte)(value & 0xFF));
            s.WriteByte((byte)((value >> 8) & 0xFF));
        }
    }
}
