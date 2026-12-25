using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace BlinkNote
{
    internal static class InlineImageHelper
    {
        private static readonly object SyncLock = new object();
        private static readonly Dictionary<int, string> TokenToFile = new Dictionary<int, string>();
        private static int _nextToken = 1;

        // 16-bit magic header (0xB4E1) + 16-bit tokenId = 32 bits stored in LSB of first 32 pixels' Blue channel
        private const uint MagicMask = 0xB4E10000u;

        public static readonly Regex InlineImageTagRegex = new Regex(
            @"!\[img\]\(images/([^\)\r\n]+?\.png)\)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static string FormatImageTag(string fileName)
        {
            return "![img](images/" + fileName + ")";
        }

        private static int RegisterToken(string fileName)
        {
            lock (SyncLock)
            {
                int id = _nextToken++;
                if (_nextToken > 65000) _nextToken = 1;
                TokenToFile[id] = fileName;
                return id;
            }
        }

        private static string ResolveToken(int tokenId)
        {
            lock (SyncLock)
            {
                string fn;
                return TokenToFile.TryGetValue(tokenId, out fn) ? fn : null;
            }
        }

        public static byte[] BuildTaggedPreviewPng(string fullImagePath, string fileName, int maxWidthPx, int maxHeightPx, out int dispW, out int dispH)
        {
            dispW = 0;
            dispH = 0;
            if (string.IsNullOrEmpty(fullImagePath) || !File.Exists(fullImagePath)) return null;

            byte[] rawFile = File.ReadAllBytes(fullImagePath);
            using (MemoryStream inMs = new MemoryStream(rawFile))
            using (Image src = Image.FromStream(inMs))
            {
                double scale = Math.Min(1.0, Math.Min((double)maxWidthPx / Math.Max(1, src.Width), (double)maxHeightPx / Math.Max(1, src.Height)));
                dispW = Math.Max(32, (int)Math.Round(src.Width * scale));
                dispH = Math.Max(16, (int)Math.Round(src.Height * scale));

                using (Bitmap resized = new Bitmap(dispW, dispH, PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(resized))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        // Fill opaque background first so WIC/RichEdit never premultiplies away RGB bits on transparent pixels
                        g.Clear(Color.FromArgb(255, 255, 255, 255));
                        g.DrawImage(src, 0, 0, dispW, dispH);
                    }

                    int tokenId = RegisterToken(fileName);
                    EmbedTokenLsb(resized, tokenId);

                    using (MemoryStream outMs = new MemoryStream())
                    {
                        resized.Save(outMs, ImageFormat.Png);
                        return outMs.ToArray();
                    }
                }
            }
        }

        private static void EmbedTokenLsb(Bitmap bmp, int tokenId)
        {
            uint payload = MagicMask | ((uint)tokenId & 0xFFFFu);
            int w = bmp.Width;
            int h = bmp.Height;
            int bit = 0;

            for (int y = 0; y < h && bit < 32; y++)
            {
                for (int x = 0; x < w && bit < 32; x++)
                {
                    Color c = bmp.GetPixel(x, y);
                    int bVal = (c.B & 0xFE) | (int)((payload >> (31 - bit)) & 1u);
                    bmp.SetPixel(x, y, Color.FromArgb(255, c.R, c.G, bVal));
                    bit++;
                }
            }
        }

        private static int ExtractTokenLsb(byte[] pngBytes)
        {
            if (pngBytes == null || pngBytes.Length < 24) return -1;
            try
            {
                using (MemoryStream ms = new MemoryStream(pngBytes))
                using (Bitmap bmp = new Bitmap(ms))
                {
                    int w = bmp.Width;
                    int h = bmp.Height;
                    if (w * h < 32) return -1;

                    uint payload = 0;
                    int bit = 0;
                    for (int y = 0; y < h && bit < 32; y++)
                    {
                        for (int x = 0; x < w && bit < 32; x++)
                        {
                            Color c = bmp.GetPixel(x, y);
                            payload = (payload << 1) | (uint)(c.B & 1);
                            bit++;
                        }
                    }

                    if ((payload & 0xFFFF0000u) == MagicMask)
                    {
                        return (int)(payload & 0xFFFFu);
                    }
                }
            }
            catch
            {
            }
            return -1;
        }

        public static string BuildInlinePngRtf(byte[] pngBytes, int dispW, int dispH)
        {
            int wTwips = dispW * 15;
            int hTwips = dispH * 15;
            int wHimetric = (int)Math.Round(dispW * 26.4583);
            int hHimetric = (int)Math.Round(dispH * 26.4583);

            StringBuilder sb = new StringBuilder(pngBytes.Length * 2 + 128);
            sb.Append(@"{\rtf1\ansi{\pict\pngblip");
            sb.Append(@"\picw").Append(wHimetric);
            sb.Append(@"\pich").Append(hHimetric);
            sb.Append(@"\picwgoal").Append(wTwips);
            sb.Append(@"\pichgoal").Append(hTwips);
            sb.Append(' ');

            const string hexChars = "0123456789abcdef";
            for (int i = 0; i < pngBytes.Length; i++)
            {
                byte b = pngBytes[i];
                sb.Append(hexChars[b >> 4]);
                sb.Append(hexChars[b & 0x0F]);
            }
            sb.Append(@"}}");
            return sb.ToString();
        }

        public static string ExtractFileNameFromObjectRtf(string objectRtf)
        {
            if (string.IsNullOrEmpty(objectRtf)) return null;
            int pngIdx = objectRtf.IndexOf(@"\pngblip", StringComparison.OrdinalIgnoreCase);
            if (pngIdx < 0) return null;

            StringBuilder hexBuf = new StringBuilder(4096);
            int i = pngIdx + 8;
            while (i < objectRtf.Length)
            {
                char c = objectRtf[i];
                if (c == '\\')
                {
                    i++;
                    while (i < objectRtf.Length && (char.IsLetterOrDigit(objectRtf[i]) || objectRtf[i] == '-')) i++;
                    if (i < objectRtf.Length && objectRtf[i] == ' ') i++;
                }
                else if (c == ' ' || c == '\r' || c == '\n' || c == '\t')
                {
                    i++;
                }
                else
                {
                    break;
                }
            }

            for (; i < objectRtf.Length; i++)
            {
                char c = objectRtf[i];
                if (c == '}') break;
                if ((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F'))
                {
                    hexBuf.Append(c);
                }
            }

            int byteCount = hexBuf.Length / 2;
            if (byteCount < 24) return null;

            byte[] pngBytes = new byte[byteCount];
            for (int b = 0; b < byteCount; b++)
            {
                pngBytes[b] = (byte)((HexVal(hexBuf[b * 2]) << 4) | HexVal(hexBuf[b * 2 + 1]));
            }

            int tokenId = ExtractTokenLsb(pngBytes);
            if (tokenId <= 0) return null;
            return ResolveToken(tokenId);
        }

        private static int HexVal(char c)
        {
            if (c >= '0' && c <= '9') return c - '0';
            if (c >= 'a' && c <= 'f') return c - 'a' + 10;
            if (c >= 'A' && c <= 'F') return c - 'A' + 10;
            return 0;
        }
    }
}
