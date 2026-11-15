using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using SkiaSharp;
using Wauncher.Utils;

namespace Wauncher.Services
{
    public static class CustomBackgroundService
    {
        public static string GetFlashDir()
        {
            string gameDir = GamePathService.GetGameDirectory();
            return Path.Combine(gameDir, "csgo", "resource", "flash");
        }

        public static string GetMenuBackgroundPath() => Path.Combine(GetFlashDir(), "background.swf");
        public static string GetMenuBackgroundBackupPath() => Path.Combine(GetFlashDir(), "background.swf.original");
        public static string GetLoadingBackgroundPath() => Path.Combine(GetFlashDir(), "loading.swf");
        public static string GetLoadingBackgroundBackupPath() => Path.Combine(GetFlashDir(), "loading.swf.original");

        public static bool IsMenuBackgroundCustom() => File.Exists(GetMenuBackgroundBackupPath());
        public static bool IsLoadingBackgroundCustom() => File.Exists(GetLoadingBackgroundBackupPath());

        public static void EnsureMenuBackup()
        {
            try
            {
                string path = GetMenuBackgroundPath();
                string backup = GetMenuBackgroundBackupPath();
                if (File.Exists(path) && !File.Exists(backup))
                {
                    File.Copy(path, backup, true);
                    Terminal.Print("[CustomBackground] Created backup: background.swf.original");
                }
            }
            catch (Exception ex)
            {
                Terminal.Error($"[CustomBackground] Error backing up menu background: {ex.Message}");
            }
        }

        public static void EnsureLoadingBackup()
        {
            try
            {
                string path = GetLoadingBackgroundPath();
                string backup = GetLoadingBackgroundBackupPath();
                if (File.Exists(path) && !File.Exists(backup))
                {
                    File.Copy(path, backup, true);
                    Terminal.Print("[CustomBackground] Created backup: loading.swf.original");
                }
            }
            catch (Exception ex)
            {
                Terminal.Error($"[CustomBackground] Error backing up loading background: {ex.Message}");
            }
        }

        public static (bool Success, string Message) InstallMenuBackground(string imagePath)
        {
            try
            {
                if (!File.Exists(imagePath))
                    return (false, "Файл изображения не найден.");

                string swfPath = GetMenuBackgroundPath();
                if (!File.Exists(swfPath))
                    return (false, "Файл background.swf не найден в папке игры.");

                EnsureMenuBackup();

                byte[] jpegBytes = ProcessAndEncodeImage(imagePath, 1280, 720, 92);
                if (jpegBytes == null || jpegBytes.Length == 0)
                    return (false, "Не удалось обработать изображение.");

                string backupPath = GetMenuBackgroundBackupPath();
                string sourceSwf = File.Exists(backupPath) ? backupPath : swfPath;
                byte[] swfData = File.ReadAllBytes(sourceSwf);

                byte[] updatedSwf = ReplaceTag6Jpeg(swfData, 13, jpegBytes);
                if (updatedSwf == null)
                    return (false, "Не удалось встроить изображение в background.swf.");

                File.WriteAllBytes(swfPath, updatedSwf);
                Terminal.Print($"[CustomBackground] Successfully installed custom menu background from {imagePath}");
                return (true, "Фон главного меню успешно установлен!");
            }
            catch (Exception ex)
            {
                Terminal.Error($"[CustomBackground] InstallMenuBackground error: {ex.Message}");
                return (false, $"Ошибка: {ex.Message}");
            }
        }

        public static (bool Success, string Message) ResetMenuBackground()
        {
            try
            {
                string swfPath = GetMenuBackgroundPath();
                string backup = GetMenuBackgroundBackupPath();

                if (!File.Exists(backup))
                    return (true, "Уже используется стандартный фон меню.");

                File.Copy(backup, swfPath, true);
                File.Delete(backup);
                Terminal.Print("[CustomBackground] Restored original background.swf");
                return (true, "Стандартный фон меню успешно восстановлен!");
            }
            catch (Exception ex)
            {
                Terminal.Error($"[CustomBackground] ResetMenuBackground error: {ex.Message}");
                return (false, $"Ошибка сброса: {ex.Message}");
            }
        }

        public static (bool Success, string Message) InstallLoadingBackground(string imagePath)
        {
            try
            {
                if (!File.Exists(imagePath))
                    return (false, "Файл изображения не найден.");

                string swfPath = GetLoadingBackgroundPath();
                if (!File.Exists(swfPath))
                    return (false, "Файл loading.swf не найден в папке игры.");

                EnsureLoadingBackup();

                byte[] jpegBytes = ProcessAndEncodeImage(imagePath, 1280, 720, 92);
                if (jpegBytes == null || jpegBytes.Length == 0)
                    return (false, "Не удалось обработать изображение.");

                string backupPath = GetLoadingBackgroundBackupPath();
                string sourceSwf = File.Exists(backupPath) ? backupPath : swfPath;
                byte[] swfData = File.ReadAllBytes(sourceSwf);

                byte[] updatedSwf = ReplaceTag35LoadingJpeg(swfData, 11, jpegBytes, 1280, 720);
                if (updatedSwf == null)
                    return (false, "Не удалось встроить изображение в loading.swf.");

                File.WriteAllBytes(swfPath, updatedSwf);
                Terminal.Print($"[CustomBackground] Successfully installed custom loading screen from {imagePath}");
                return (true, "Фон экрана загрузки успешно установлен!");
            }
            catch (Exception ex)
            {
                Terminal.Error($"[CustomBackground] InstallLoadingBackground error: {ex.Message}");
                return (false, $"Ошибка: {ex.Message}");
            }
        }

        public static (bool Success, string Message) ResetLoadingBackground()
        {
            try
            {
                string swfPath = GetLoadingBackgroundPath();
                string backup = GetLoadingBackgroundBackupPath();

                if (!File.Exists(backup))
                    return (true, "Уже используется стандартный фон загрузки.");

                File.Copy(backup, swfPath, true);
                File.Delete(backup);
                Terminal.Print("[CustomBackground] Restored original loading.swf");
                return (true, "Стандартный фон загрузки успешно восстановлен!");
            }
            catch (Exception ex)
            {
                Terminal.Error($"[CustomBackground] ResetLoadingBackground error: {ex.Message}");
                return (false, $"Ошибка сброса: {ex.Message}");
            }
        }

        public static byte[] ProcessAndEncodeImage(string imagePath, int targetWidth, int targetHeight, int quality = 92)
        {
            using var inputStream = File.OpenRead(imagePath);
            using var origBitmap = SKBitmap.Decode(inputStream);
            if (origBitmap == null)
                return Array.Empty<byte>();

            // Fit and crop to exact target aspect ratio
            using var resizedBitmap = new SKBitmap(targetWidth, targetHeight, origBitmap.ColorType, SKAlphaType.Opaque);
            using (var canvas = new SKCanvas(resizedBitmap))
            {
                canvas.Clear(SKColors.Black);

                float srcW = origBitmap.Width;
                float srcH = origBitmap.Height;
                float targetAspect = (float)targetWidth / targetHeight;
                float srcAspect = srcW / srcH;

                SKRect destRect = new SKRect(0, 0, targetWidth, targetHeight);
                SKRect srcRect;

                if (srcAspect > targetAspect)
                {
                    // Source is wider: crop sides
                    float cropWidth = srcH * targetAspect;
                    float left = (srcW - cropWidth) / 2f;
                    srcRect = new SKRect(left, 0, left + cropWidth, srcH);
                }
                else
                {
                    // Source is taller: crop top/bottom
                    float cropHeight = srcW / targetAspect;
                    float top = (srcH - cropHeight) / 2f;
                    srcRect = new SKRect(0, top, srcW, top + cropHeight);
                }

                using var paint = new SKPaint
                {
                    FilterQuality = SKFilterQuality.High,
                    IsAntialias = true
                };

                canvas.DrawBitmap(origBitmap, srcRect, destRect, paint);
            }

            using var image = SKImage.FromBitmap(resizedBitmap);
            using var data = image.Encode(SKEncodedImageFormat.Jpeg, quality);
            return data.ToArray();
        }

        private static byte[] ReplaceTag6Jpeg(byte[] swfData, ushort targetCharId, byte[] newJpegBytes)
        {
            if (swfData.Length < 8) return null;

            byte version = swfData[3];
            byte[] body = DecompressSwfBody(swfData);
            if (body == null) return null;

            int headerPrefixLen = GetSwfHeaderPrefixLength(body);
            if (headerPrefixLen <= 0 || headerPrefixLen > body.Length) return null;

            using var outMs = new MemoryStream();
            outMs.Write(body, 0, headerPrefixLen);

            int idx = headerPrefixLen;
            bool replaced = false;

            while (idx < body.Length)
            {
                if (idx + 2 > body.Length) break;
                ushort tagAndLen = BitConverter.ToUInt16(body, idx);
                idx += 2;

                int tagType = tagAndLen >> 6;
                int tagLen = tagAndLen & 0x3F;
                if (tagLen == 0x3F)
                {
                    if (idx + 4 > body.Length) break;
                    tagLen = BitConverter.ToInt32(body, idx);
                    idx += 4;
                }

                if (idx + tagLen > body.Length) break;

                if (tagType == 6 && tagLen >= 2)
                {
                    ushort cid = BitConverter.ToUInt16(body, idx);
                    if (cid == targetCharId)
                    {
                        // Replace this tag
                        byte[] newTagData = new byte[2 + newJpegBytes.Length];
                        BitConverter.GetBytes(targetCharId).CopyTo(newTagData, 0);
                        Buffer.BlockCopy(newJpegBytes, 0, newTagData, 2, newJpegBytes.Length);

                        WriteSwfTag(outMs, 6, newTagData);
                        replaced = true;
                        idx += tagLen;
                        continue;
                    }
                }

                // Copy original tag
                byte[] origTagData = new byte[tagLen];
                Buffer.BlockCopy(body, idx, origTagData, 0, tagLen);
                WriteSwfTag(outMs, tagType, origTagData);
                idx += tagLen;
            }

            if (!replaced)
            {
                Terminal.Print($"[CustomBackground] Tag 6 with CharID {targetCharId} not found in SWF.");
                return null;
            }

            byte[] newBody = outMs.ToArray();
            return CompressSwfBody(version, newBody);
        }

        private static byte[] ReplaceTag35LoadingJpeg(byte[] swfData, ushort targetCharId, byte[] newJpegBytes, int width, int height)
        {
            if (swfData.Length < 8) return null;

            byte version = swfData[3];
            byte[] body = DecompressSwfBody(swfData);
            if (body == null) return null;

            int headerPrefixLen = GetSwfHeaderPrefixLength(body);
            if (headerPrefixLen <= 0 || headerPrefixLen > body.Length) return null;

            using var outMs = new MemoryStream();
            outMs.Write(body, 0, headerPrefixLen);

            int idx = headerPrefixLen;
            bool replaced = false;

            // Generate full-opacity alpha plane (0xFF)
            byte[] alphaPlane = new byte[width * height];
            Array.Fill(alphaPlane, (byte)0xFF);
            byte[] compressedAlpha = CompressZlibRaw(alphaPlane);

            while (idx < body.Length)
            {
                if (idx + 2 > body.Length) break;
                ushort tagAndLen = BitConverter.ToUInt16(body, idx);
                idx += 2;

                int tagType = tagAndLen >> 6;
                int tagLen = tagAndLen & 0x3F;
                if (tagLen == 0x3F)
                {
                    if (idx + 4 > body.Length) break;
                    tagLen = BitConverter.ToInt32(body, idx);
                    idx += 4;
                }

                if (idx + tagLen > body.Length) break;

                if (tagType == 35 && tagLen >= 6)
                {
                    ushort cid = BitConverter.ToUInt16(body, idx);
                    if (cid == targetCharId)
                    {
                        // Tag 35 (DefineBitsJPEG3):
                        // UI16 CharacterID (2)
                        // UI32 AlphaDataOffset = jpegBytes.Length (4)
                        // JPEGData
                        // BitmapAlphaData (zlib compressed)
                        int newLen = 2 + 4 + newJpegBytes.Length + compressedAlpha.Length;
                        byte[] newTagData = new byte[newLen];

                        BitConverter.GetBytes(targetCharId).CopyTo(newTagData, 0);
                        BitConverter.GetBytes((uint)newJpegBytes.Length).CopyTo(newTagData, 2);
                        Buffer.BlockCopy(newJpegBytes, 0, newTagData, 6, newJpegBytes.Length);
                        Buffer.BlockCopy(compressedAlpha, 0, newTagData, 6 + newJpegBytes.Length, compressedAlpha.Length);

                        WriteSwfTag(outMs, 35, newTagData);
                        replaced = true;
                        idx += tagLen;
                        continue;
                    }
                }

                // Copy original tag
                byte[] origTagData = new byte[tagLen];
                Buffer.BlockCopy(body, idx, origTagData, 0, tagLen);
                WriteSwfTag(outMs, tagType, origTagData);
                idx += tagLen;
            }

            if (!replaced)
            {
                Terminal.Print($"[CustomBackground] Tag 35 with CharID {targetCharId} not found in SWF.");
                return null;
            }

            byte[] newBody = outMs.ToArray();
            return CompressSwfBody(version, newBody);
        }

        private static int GetSwfHeaderPrefixLength(byte[] body)
        {
            if (body == null || body.Length < 1) return 0;
            byte firstByte = body[0];
            int nbits = firstByte >> 3;
            int rectBits = 5 + 4 * nbits;
            int rectBytes = (rectBits + 7) / 8;
            return rectBytes + 4; // rect + frame rate (2) + frame count (2)
        }

        private static void WriteSwfTag(Stream stream, int tagType, byte[] tagData)
        {
            int len = tagData.Length;
            if (len >= 0x3F)
            {
                ushort tagHeader = (ushort)((tagType << 6) | 0x3F);
                stream.Write(BitConverter.GetBytes(tagHeader), 0, 2);
                stream.Write(BitConverter.GetBytes(len), 0, 4);
            }
            else
            {
                ushort tagHeader = (ushort)((tagType << 6) | len);
                stream.Write(BitConverter.GetBytes(tagHeader), 0, 2);
            }
            stream.Write(tagData, 0, tagData.Length);
        }

        private static byte[] DecompressSwfBody(byte[] swfData)
        {
            string sig = System.Text.Encoding.ASCII.GetString(swfData, 0, 3);
            if (sig == "FWS")
            {
                byte[] body = new byte[swfData.Length - 8];
                Buffer.BlockCopy(swfData, 8, body, 0, body.Length);
                return body;
            }
            else if (sig == "CWS")
            {
                using var inMs = new MemoryStream(swfData, 8, swfData.Length - 8);
                using var zs = new ZLibStream(inMs, CompressionMode.Decompress);
                using var outMs = new MemoryStream();
                zs.CopyTo(outMs);
                return outMs.ToArray();
            }
            return null;
        }

        private static byte[] CompressSwfBody(byte version, byte[] body)
        {
            using var compressedMs = new MemoryStream();
            using (var zs = new ZLibStream(compressedMs, CompressionLevel.Optimal, leaveOpen: true))
            {
                zs.Write(body, 0, body.Length);
            }

            byte[] compressedData = compressedMs.ToArray();
            uint totalUncompressedLen = (uint)(body.Length + 8);

            byte[] finalSwf = new byte[8 + compressedData.Length];
            finalSwf[0] = (byte)'C';
            finalSwf[1] = (byte)'W';
            finalSwf[2] = (byte)'S';
            finalSwf[3] = version;
            BitConverter.GetBytes(totalUncompressedLen).CopyTo(finalSwf, 4);
            Buffer.BlockCopy(compressedData, 0, finalSwf, 8, compressedData.Length);
            return finalSwf;
        }

        private static byte[] CompressZlibRaw(byte[] rawData)
        {
            using var ms = new MemoryStream();
            using (var zs = new ZLibStream(ms, CompressionLevel.Optimal, leaveOpen: true))
            {
                zs.Write(rawData, 0, rawData.Length);
            }
            return ms.ToArray();
        }
    }
}
