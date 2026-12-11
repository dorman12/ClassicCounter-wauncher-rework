using System;
using System.IO;
using System.IO.Compression;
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

        private static readonly object BackgroundLock = new();

        public static bool IsMenuBackgroundCustom() => IsCustom("background.swf");
        public static bool IsLoadingBackgroundCustom()
        {
            string path = GetBackgroundPath("loading.swf");
            try
            {
                return File.Exists(path) && File.Exists(path + ".original") &&
                    !ReadLoadingScreen(path).General.AsSpan().SequenceEqual(File.ReadAllBytes(path + ".original"));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                ErrorLogger.LogError(nameof(IsLoadingBackgroundCustom), ex, path);
                return false;
            }
        }

        private static bool IsCustom(string fileName)
        {
            string path = GetBackgroundPath(fileName);
            string backup = path + ".original";
            try
            {
                return File.Exists(path) && File.Exists(backup)
                    && !File.ReadAllBytes(path).AsSpan().SequenceEqual(File.ReadAllBytes(backup));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                ErrorLogger.LogError(nameof(IsCustom), ex, path);
                return false;
            }
        }

        public static (bool Success, string Message) InstallMenuBackground(string imagePath) =>
            Install(imagePath, "background.swf", (swf, jpeg) =>
                ReplaceMenuBackgrounds(swf, jpeg) ?? ReplaceLegacyMenuJpeg(swf, 13, jpeg));

        public static (bool Success, string Message) InstallLoadingBackground(string imagePath) =>
            EditLoadingScreen(null, imagePath);

        public static (bool Success, string Message) ResetMenuBackground() => Reset("background.swf");
        public static (bool Success, string Message) ResetLoadingBackground() => EditLoadingScreen(null, null);

        public static bool HasFullMapBackground(string mapName)
        {
            string path = GetBackgroundPath("loading.swf") + ".wauncher-maps.zip";
            if (!File.Exists(path))
                return false;

            using var archive = ZipFile.OpenRead(path);
            return archive.Entries.Any(entry =>
                string.Equals(entry.FullName, mapName + ".jpg", StringComparison.OrdinalIgnoreCase));
        }

        public static (bool Success, string Message) ChangeFullMapBackground(string mapName, string? imagePath) =>
            EditLoadingScreen(mapName, imagePath);

        private static (bool Success, string Message) EditLoadingScreen(string? mapName, string? imagePath)
        {
            lock (BackgroundLock)
            {
                try
                {
                    if (Game.IsRunning())
                        return (false, LocalizationService.Instance.Get("BackgroundCloseGame"));
                    if (mapName != null)
                        GetMapImagePath(mapName); // Only installed maps are editable.

                    string path = GetBackgroundPath("loading.swf");
                    string originalPath = path + ".original";
                    if (!File.Exists(path))
                        return (false, string.Format(LocalizationService.Instance.Get("BackgroundMissing"), "loading.swf"));

                    byte[] current = File.ReadAllBytes(path);
                    byte[] factory = File.Exists(originalPath) ? File.ReadAllBytes(originalPath) : current;
                    var state = ReadLoadingScreen(path, current);
                    byte[] general = state.General;
                    byte[]? jpeg = imagePath == null ? null : ProcessAndEncodeImage(imagePath, 1280, 720);
                    if (jpeg is { Length: 0 })
                        return (false, LocalizationService.Instance.Get("BackgroundInvalidImage"));

                    if (mapName != null)
                    {
                        if (jpeg == null)
                            state.Maps.Remove(mapName);
                        else
                            state.Maps[mapName] = jpeg;
                    }
                    else
                    {
                        if (jpeg == null)
                            general = factory;
                        else
                            general = ReplaceTag35LoadingJpeg(factory, 11, jpeg, 1280, 720)
                                ?? throw new InvalidDataException(LocalizationService.Instance.Get("LoadingScreenUnsupported"));
                    }

                    SaveLoadingScreen(path, current, factory, general, state.Maps);
                    return (true, string.Empty);
                }
                catch (InvalidDataException ex)
                {
                    ErrorLogger.LogError(nameof(EditLoadingScreen), ex, mapName);
                    return (false, LocalizationService.Instance.Get("LoadingScreenUnsupported"));
                }
                catch (Exception ex)
                {
                    ErrorLogger.LogError(nameof(EditLoadingScreen), ex, mapName);
                    return (false, ex.Message);
                }
            }
        }

        private static (byte[] General, Dictionary<string, byte[]> Maps) ReadLoadingScreen(string path, byte[]? current = null)
        {
            var maps = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
            string archivePath = path + ".wauncher-maps.zip";
            if (!File.Exists(archivePath))
                return (current ?? File.ReadAllBytes(path), maps);

            using var archive = ZipFile.OpenRead(archivePath);
            byte[] general = ReadEntry(archive.GetEntry("general.swf") ?? throw new InvalidDataException());
            foreach (var entry in archive.Entries.Where(entry => entry.Name.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)))
                maps.Add(Path.GetFileNameWithoutExtension(entry.Name), ReadEntry(entry));
            return (general, maps);
        }

        private static byte[] ReadEntry(ZipArchiveEntry entry)
        {
            using var stream = entry.Open();
            using var bytes = new MemoryStream();
            stream.CopyTo(bytes);
            return bytes.ToArray();
        }

        private static void SaveLoadingScreen(string path, byte[] current, byte[] factory, byte[] general,
            Dictionary<string, byte[]> maps)
        {
            byte[] updated = LoadingScreenMapLayers.Build(general, maps);
            string archivePath = path + ".wauncher-maps.zip";
            string originalPath = path + ".original";
            byte[]? previousArchive = File.Exists(archivePath) ? File.ReadAllBytes(archivePath) : null;
            byte[]? previousOriginal = File.Exists(originalPath) ? File.ReadAllBytes(originalPath) : null;
            byte[]? archiveBytes = null;
            if (maps.Count > 0)
            {
                using var buffer = new MemoryStream();
                using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
                {
                    using (var stream = zip.CreateEntry("general.swf", CompressionLevel.NoCompression).Open())
                        stream.Write(general);
                    foreach (var map in maps)
                    {
                        using var stream = zip.CreateEntry(map.Key + ".jpg", CompressionLevel.NoCompression).Open();
                        stream.Write(map.Value);
                    }
                }
                archiveBytes = buffer.ToArray();
            }

            try
            {
                if (previousOriginal == null && (maps.Count > 0 || !general.AsSpan().SequenceEqual(factory)))
                    WriteAtomically(originalPath, factory, overwrite: false);
                WriteAtomically(path, updated);
                RestoreFile(archivePath, archiveBytes);
                if (maps.Count == 0 && general.AsSpan().SequenceEqual(factory))
                    File.Delete(originalPath);
            }
            catch
            {
                RestoreFile(path, current);
                RestoreFile(archivePath, previousArchive);
                RestoreFile(originalPath, previousOriginal);
                throw;
            }
        }

        internal static void ReapplyMapBackgroundsAfterUpdate(string path)
        {
            if (!File.Exists(path + ".wauncher-maps.zip"))
                return;

            lock (BackgroundLock)
            {
                try
                {
                    byte[] factory = File.ReadAllBytes(path);
                    var state = ReadLoadingScreen(path, factory);
                    SaveLoadingScreen(path, factory, factory, factory, state.Maps);
                }
                catch (Exception ex)
                {
                    ErrorLogger.LogError(nameof(ReapplyMapBackgroundsAfterUpdate), ex, path);
                }
            }
        }

        private static void RestoreFile(string path, byte[]? bytes)
        {
            if (bytes == null)
                File.Delete(path);
            else
                WriteAtomically(path, bytes);
        }

        private static string GetMapsDirectory() =>
            Path.Combine(GamePathService.GetGameDirectory(), "csgo", "maps");

        public static string[] GetInstalledMaps()
        {
            string directory = GetMapsDirectory();
            if (!Directory.Exists(directory))
                return Array.Empty<string>();

            return Directory.EnumerateFiles(directory, "*.bsp")
                .Select(Path.GetFileNameWithoutExtension)
                .Where(name => name != null)
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToArray()!;
        }

        public static bool HasMapBackground(string mapName)
        {
            string path = GetMapImagePath(mapName);
            return File.Exists(path + ".wauncher-original");
        }

        public static (bool Success, string Message) ChangeMapBackground(string mapName, string? imagePath)
        {
            lock (BackgroundLock)
            {
                try
                {
                    if (Game.IsRunning())
                        return (false, LocalizationService.Instance.Get("BackgroundCloseGame"));

                    string path = GetMapImagePath(mapName);
                    string backup = path + ".wauncher-original";
                    if (imagePath == null)
                    {
                        if (File.Exists(backup))
                        {
                            byte[] original = File.ReadAllBytes(backup);
                            if (original.Length == 0)
                                File.Delete(path);
                            else
                                WriteAtomically(path, original);
                            File.Delete(backup);
                        }

                        return (true, string.Empty);
                    }

                    byte[] image = ProcessAndEncodeImage(imagePath, 1280, 720);
                    if (image.Length == 0)
                        return (false, LocalizationService.Instance.Get("BackgroundInvalidImage"));

                    // An empty backup records that the engine originally used its built-in fallback.
                    if (!File.Exists(backup))
                    {
                        byte[] original = File.Exists(path) ? File.ReadAllBytes(path) : Array.Empty<byte>();
                        WriteAtomically(backup, original, overwrite: false);
                    }

                    WriteAtomically(path, image);
                    return (true, string.Empty);
                }
                catch (Exception ex)
                {
                    ErrorLogger.LogError(nameof(ChangeMapBackground), ex, mapName);
                    return (false, ex.Message);
                }
            }
        }

        private static string GetMapImagePath(string mapName)
        {
            string directory = GetMapsDirectory();
            if (string.IsNullOrWhiteSpace(mapName) ||
                !string.Equals(mapName, Path.GetFileName(mapName), StringComparison.Ordinal) ||
                mapName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                !File.Exists(Path.Combine(directory, mapName + ".bsp")))
            {
                throw new FileNotFoundException(string.Format(
                    LocalizationService.Instance.Get("BackgroundMissing"), mapName + ".bsp"));
            }

            return Path.Combine(directory, mapName + "_loading.jpg");
        }

        private static string GetBackgroundPath(string fileName) => Path.Combine(GetFlashDir(), fileName);

        internal static string? GetBackupPathForPatch(string path)
        {
            string? directory = Path.GetDirectoryName(Path.GetFullPath(path));
            string fileName = Path.GetFileName(path);
            if (fileName.EndsWith("_loading.jpg", StringComparison.OrdinalIgnoreCase)
                && string.Equals(directory, Path.GetFullPath(GetMapsDirectory()), StringComparison.OrdinalIgnoreCase))
                return path + ".wauncher-original";

            if (!string.Equals(directory, Path.GetFullPath(GetFlashDir()), StringComparison.OrdinalIgnoreCase))
                return null;

            return fileName.Equals("background.swf", StringComparison.OrdinalIgnoreCase)
                || fileName.Equals("loading.swf", StringComparison.OrdinalIgnoreCase)
                ? path + ".original"
                : null;
        }

        private static (bool Success, string Message) Install(
            string imagePath, string fileName, Func<byte[], byte[], byte[]?> replace)
        {
            lock (BackgroundLock)
            {
                try
                {
                    if (Game.IsRunning())
                        return (false, LocalizationService.Instance.Get("BackgroundCloseGame"));

                    string path = GetBackgroundPath(fileName);
                    if (!File.Exists(path))
                        return (false, string.Format(LocalizationService.Instance.Get("BackgroundMissing"), fileName));

                    byte[] jpeg = ProcessAndEncodeImage(imagePath, 1280, 720);
                    if (jpeg.Length == 0)
                        return (false, LocalizationService.Instance.Get("BackgroundInvalidImage"));

                    string backup = path + ".original";
                    byte[] original = File.ReadAllBytes(File.Exists(backup) ? backup : path);
                    byte[]? updated = replace(original, jpeg);
                    if (updated == null)
                        return (false, string.Format(LocalizationService.Instance.Get("BackgroundUnsupported"), fileName));

                    if (!File.Exists(backup))
                        WriteAtomically(backup, original, overwrite: false);
                    WriteAtomically(path, updated);
                    return (true, string.Empty);
                }
                catch (Exception ex)
                {
                    ErrorLogger.LogError(nameof(Install), ex, fileName);
                    return (false, ex.Message);
                }
            }
        }

        private static (bool Success, string Message) Reset(string fileName)
        {
            lock (BackgroundLock)
            {
                try
                {
                    if (Game.IsRunning())
                        return (false, LocalizationService.Instance.Get("BackgroundCloseGame"));

                    string path = GetBackgroundPath(fileName);
                    string backup = path + ".original";
                    if (File.Exists(backup))
                    {
                        WriteAtomically(path, File.ReadAllBytes(backup));
                        File.Delete(backup);
                    }

                    return (true, string.Empty);
                }
                catch (Exception ex)
                {
                    ErrorLogger.LogError(nameof(Reset), ex, fileName);
                    return (false, ex.Message);
                }
            }
        }

        private static void WriteAtomically(string path, byte[] bytes, bool overwrite = true)
        {
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllBytes(temporary, bytes);
                File.Move(temporary, path, overwrite);
            }
            finally
            {
                File.Delete(temporary);
            }
        }


        public static byte[] ProcessAndEncodeImage(string imagePath, int targetWidth, int targetHeight, int quality = 92)
        {
            using var inputStream = File.OpenRead(imagePath);
            using var origBitmap = SKBitmap.Decode(inputStream);
            if (origBitmap == null)
                return Array.Empty<byte>();

            // Fit and crop to exact target aspect ratio
            using var resizedBitmap = new SKBitmap(targetWidth, targetHeight, SKColorType.Bgra8888, SKAlphaType.Opaque);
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

        /// <summary>
        /// Replaces the full-screen DefineBitsLossless bitmaps (the actual menu
        /// backgrounds in current game builds) with the supplied JPEG. Each
        /// lossless tag is rewritten as a DefineBitsJPEG2 tag that keeps the
        /// original character id, so shape references stay valid.
        /// </summary>
        private static byte[]? ReplaceMenuBackgrounds(byte[] swfData, byte[] newJpegBytes)
        {
            if (swfData.Length < 8) return null;

            byte version = swfData[3];
            byte[]? body = DecompressSwfBody(swfData);
            if (body == null) return null;

            int headerPrefixLen = GetSwfHeaderPrefixLength(body);
            if (headerPrefixLen <= 0 || headerPrefixLen > body.Length) return null;

            using var outMs = new MemoryStream();
            outMs.Write(body, 0, headerPrefixLen);

            int idx = headerPrefixLen;
            int replaced = 0;

            while (idx < body.Length)
            {
                if (idx + 2 > body.Length) return null;
                ushort tagAndLen = BitConverter.ToUInt16(body, idx);
                idx += 2;

                int tagType = tagAndLen >> 6;
                int tagLen = tagAndLen & 0x3F;
                if (tagLen == 0x3F)
                {
                    if (idx + 4 > body.Length) return null;
                    tagLen = BitConverter.ToInt32(body, idx);
                    idx += 4;
                }

                if (tagLen < 0 || tagLen > body.Length - idx) return null;

                bool handled = false;
                if (tagType is 20 or 36 && tagLen >= 7)
                {
                    // DefineBitsLossless: CharacterID(2), BitmapFormat(1),
                    // Width(2), Height(2), ...
                    ushort cid = BitConverter.ToUInt16(body, idx);
                    int width = BitConverter.ToUInt16(body, idx + 3);
                    int height = BitConverter.ToUInt16(body, idx + 5);

                    // Only replace full-screen backgrounds, not small UI art.
                    if (width >= 1024 && height >= 576)
                    {
                        byte[] newTagData = new byte[2 + newJpegBytes.Length];
                        BitConverter.GetBytes(cid).CopyTo(newTagData, 0);
                        Buffer.BlockCopy(newJpegBytes, 0, newTagData, 2, newJpegBytes.Length);
                        WriteSwfTag(outMs, 21, newTagData); // DefineBitsJPEG2
                        replaced++;
                        handled = true;
                        Terminal.Print($"[CustomBackground] Replaced menu bitmap id={cid} ({width}x{height})");
                    }
                }

                if (!handled)
                {
                    byte[] origTagData = new byte[tagLen];
                    Buffer.BlockCopy(body, idx, origTagData, 0, tagLen);
                    WriteSwfTag(outMs, tagType, origTagData);
                }

                idx += tagLen;
                if (tagType == 0) break;
            }

            if (replaced == 0)
            {
                Terminal.Print("[CustomBackground] No full-screen lossless menu background found; trying legacy target.");
                return null;
            }

            byte[] newBody = outMs.ToArray();
            return CompressSwfBody(version, newBody);
        }

        private static byte[]? ReplaceLegacyMenuJpeg(byte[] swfData, ushort targetCharId, byte[] newJpegBytes)
        {
            if (swfData.Length < 8) return null;

            byte version = swfData[3];
            byte[]? body = DecompressSwfBody(swfData);
            if (body == null) return null;

            int headerPrefixLen = GetSwfHeaderPrefixLength(body);
            if (headerPrefixLen <= 0 || headerPrefixLen > body.Length) return null;

            using var outMs = new MemoryStream();
            outMs.Write(body, 0, headerPrefixLen);

            int idx = headerPrefixLen;
            bool replaced = false;

            while (idx < body.Length)
            {
                if (idx + 2 > body.Length) return null;
                ushort tagAndLen = BitConverter.ToUInt16(body, idx);
                idx += 2;

                int tagType = tagAndLen >> 6;
                int tagLen = tagAndLen & 0x3F;
                if (tagLen == 0x3F)
                {
                    if (idx + 4 > body.Length) return null;
                    tagLen = BitConverter.ToInt32(body, idx);
                    idx += 4;
                }

                if (tagLen < 0 || tagLen > body.Length - idx) return null;

                if (tagType is 6 or 21 && tagLen >= 2)
                {
                    ushort cid = BitConverter.ToUInt16(body, idx);
                    if (cid == targetCharId)
                    {
                        // Replace this tag
                        byte[] newTagData = new byte[2 + newJpegBytes.Length];
                        BitConverter.GetBytes(targetCharId).CopyTo(newTagData, 0);
                        Buffer.BlockCopy(newJpegBytes, 0, newTagData, 2, newJpegBytes.Length);

                        WriteSwfTag(outMs, 21, newTagData);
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
                if (tagType == 0) break;
            }

            if (!replaced)
            {
                Terminal.Print($"[CustomBackground] Tag 6 with CharID {targetCharId} not found in SWF.");
                return null;
            }

            byte[] newBody = outMs.ToArray();
            return CompressSwfBody(version, newBody);
        }

        private static byte[]? ReplaceTag35LoadingJpeg(byte[] swfData, ushort targetCharId, byte[] newJpegBytes, int width, int height)
        {
            if (swfData.Length < 8) return null;

            byte version = swfData[3];
            byte[]? body = DecompressSwfBody(swfData);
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
                if (idx + 2 > body.Length) return null;
                ushort tagAndLen = BitConverter.ToUInt16(body, idx);
                idx += 2;

                int tagType = tagAndLen >> 6;
                int tagLen = tagAndLen & 0x3F;
                if (tagLen == 0x3F)
                {
                    if (idx + 4 > body.Length) return null;
                    tagLen = BitConverter.ToInt32(body, idx);
                    idx += 4;
                }

                if (tagLen < 0 || tagLen > body.Length - idx) return null;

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
                if (tagType == 0) break;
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

        private static byte[]? DecompressSwfBody(byte[] swfData)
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
