param(
    [string]$Output = "E:\Application\steam\steamapps\common\Slay the Spire 2\mods\BindingOfTheSpire\BindingOfTheSpire.pck"
)

$ErrorActionPreference = "Stop"
$ProjectDir = Split-Path -Parent $PSScriptRoot
$AssetsDir = Join-Path $ProjectDir "assets"

$helperCode = @'
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

public static class StandalonePckPackerV2
{
    private static readonly byte[] PckMagic = Encoding.ASCII.GetBytes("GDPC");
    private const string UidAlphabet = "0123456789abcdefghijklmnopqrstuvwxyz";

    private static long Align16(long n)
    {
        return (n + 15L) & ~15L;
    }

    private static byte[] ComputeSha256(byte[] data)
    {
        using (var sha = SHA256.Create())
        {
            return sha.ComputeHash(data);
        }
    }

    private static byte[] ComputeMd5(byte[] data)
    {
        using (var md5 = MD5.Create())
        {
            return md5.ComputeHash(data);
        }
    }

    private static string ToHexLower(byte[] bytes)
    {
        var sb = new StringBuilder(bytes.Length * 2);
        for (int i = 0; i < bytes.Length; i++)
        {
            sb.Append(bytes[i].ToString("x2"));
        }
        return sb.ToString();
    }

    private static string DeterministicUid(string key)
    {
        byte[] digest = ComputeSha256(Encoding.UTF8.GetBytes(key));
        ulong val = BitConverter.ToUInt64(digest, 0) & ((1UL << 62) - 1UL);
        char[] chars = new char[12];
        for (int i = 11; i >= 0; i--)
        {
            chars[i] = UidAlphabet[(int)(val % 36UL)];
            val /= 36UL;
        }
        return "uid://" + new string(chars);
    }

    private static void ReadPngDimensions(byte[] pngBytes, out uint w, out uint h)
    {
        byte[] sig = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        if (pngBytes.Length < 24)
            throw new InvalidDataException("Invalid PNG (too short)");
        for (int i = 0; i < sig.Length; i++)
            if (pngBytes[i] != sig[i])
                throw new InvalidDataException("Invalid PNG signature");
        if (pngBytes[12] != (byte)'I' || pngBytes[13] != (byte)'H' || pngBytes[14] != (byte)'D' || pngBytes[15] != (byte)'R')
            throw new InvalidDataException("Invalid PNG (missing IHDR)");

        w = ((uint)pngBytes[16] << 24) | ((uint)pngBytes[17] << 16) | ((uint)pngBytes[18] << 8) | pngBytes[19];
        h = ((uint)pngBytes[20] << 24) | ((uint)pngBytes[21] << 16) | ((uint)pngBytes[22] << 8) | pngBytes[23];
    }

    private static byte[] BuildCtexFromPng(byte[] pngBytes)
    {
        uint w, h;
        ReadPngDimensions(pngBytes, out w, out h);
        byte[] payload = new byte[4 + pngBytes.Length];
        payload[0] = (byte)'P';
        payload[1] = (byte)'N';
        payload[2] = (byte)'G';
        payload[3] = (byte)' ';
        Buffer.BlockCopy(pngBytes, 0, payload, 4, pngBytes.Length);

        using (var ms = new MemoryStream(56 + payload.Length))
        using (var bw = new BinaryWriter(ms, Encoding.UTF8, true))
        {
            bw.Write(Encoding.ASCII.GetBytes("GST2"));
            bw.Write((uint)1);
            bw.Write(w);
            bw.Write(h);
            bw.Write((uint)0x0D000000);
            bw.Write((uint)0xFFFFFFFF);
            bw.Write((uint)0);
            bw.Write((uint)0);
            bw.Write((uint)0);
            bw.Write((uint)1);
            bw.Write((ushort)w);
            bw.Write((ushort)h);
            bw.Write((uint)0);
            bw.Write((uint)5);
            bw.Write((uint)payload.Length);
            bw.Write(payload);
            bw.Flush();
            return ms.ToArray();
        }
    }

    private static string GetRelativeUnixPath(string rootDir, string filePath)
    {
        string root = Path.GetFullPath(rootDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string full = Path.GetFullPath(filePath);
        if (full.StartsWith(root, StringComparison.OrdinalIgnoreCase))
        {
            return full.Substring(root.Length).Replace('\\', '/');
        }
        return Path.GetFileName(full);
    }

    private static string BuildImportText(string uid, string ctexPath)
    {
        return "[remap]\n\n"
            + "importer=\"texture\"\n"
            + "type=\"CompressedTexture2D\"\n"
            + "uid=\"" + uid + "\"\n"
            + "path=\"res://" + ctexPath + "\"\n"
            + "metadata={\n"
            + "\"vram_texture\": false\n"
            + "}\n";
    }

    private static void AddPngDirectory(string imgDir, string importPrefix, Dictionary<string, byte[]> entries, Encoding utf8NoBom)
    {
        if (!Directory.Exists(imgDir))
            return;

        string[] files = Directory.GetFiles(imgDir, "*.png", SearchOption.TopDirectoryOnly);
        Array.Sort(files, StringComparer.Ordinal);
        foreach (string pngFile in files)
        {
            string fileName = Path.GetFileName(pngFile);
            byte[] pngBytes = File.ReadAllBytes(pngFile);
            byte[] ctexBytes = BuildCtexFromPng(pngBytes);
            string md5Hex = ToHexLower(ComputeMd5(pngBytes));
            string ctexPath = ".godot/imported/" + fileName + "-" + md5Hex + ".ctex";
            string importPath = importPrefix + "/" + fileName + ".import";
            string uid = DeterministicUid(importPath);

            entries[ctexPath] = ctexBytes;
            entries[importPath] = utf8NoBom.GetBytes(BuildImportText(uid, ctexPath));

            if (importPrefix == "BindingOfTheSpire/consumables/tarot" || importPrefix == "BindingOfTheSpire/consumables/pills")
            {
                string stem = Path.GetFileNameWithoutExtension(fileName);
                string modelId = importPrefix == "BindingOfTheSpire/consumables/tarot"
                    ? "isaac_tarot_" + (stem.StartsWith("the_", StringComparison.Ordinal) ? stem.Substring(4) : stem)
                    : stem;
                string aliasImport = "images/potions/large/" + modelId + ".png.import";
                string aliasUid = DeterministicUid(aliasImport);
                entries[aliasImport] = utf8NoBom.GetBytes(BuildImportText(aliasUid, ctexPath));
            }
        }
    }

    private static Dictionary<string, byte[]> CollectStandaloneEntries(string projectDir, string assetsDir)
    {
        var entries = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        var utf8NoBom = new UTF8Encoding(false);

        string manifestPath = Path.Combine(projectDir, "BindingOfTheSpire.json");
        string modId = "BindingOfTheSpire";
        if (File.Exists(manifestPath))
        {
            byte[] rawManifest = File.ReadAllBytes(manifestPath);
            string manifestText = utf8NoBom.GetString(rawManifest);
            Match m = Regex.Match(manifestText, "\"id\"\\s*:\\s*\"([^\"]+)\"");
            if (m.Success)
                modId = m.Groups[1].Value;
            entries[modId + ".json"] = rawManifest;
            entries["mod_manifest.json"] = rawManifest;
        }

        string locDir = Path.Combine(assetsDir, "localization");
        if (Directory.Exists(locDir))
        {
            string[] locFiles = Directory.GetFiles(locDir, "*.json", SearchOption.AllDirectories);
            Array.Sort(locFiles, StringComparer.Ordinal);
            foreach (string jsonFile in locFiles)
            {
                string rel = GetRelativeUnixPath(locDir, jsonFile);
                entries[modId + "/localization/" + rel] = File.ReadAllBytes(jsonFile);
            }
        }

        string audioRoot = Path.Combine(assetsDir, "audio");
        if (Directory.Exists(audioRoot))
        {
            string[] audioFiles = Directory.GetFiles(audioRoot, "*.*", SearchOption.AllDirectories)
                .Where(f => f.EndsWith(".wav", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase))
                .OrderBy(x => x, StringComparer.Ordinal)
                .ToArray();
            foreach (string audioFile in audioFiles)
            {
                string rel = GetRelativeUnixPath(audioRoot, audioFile);
                entries["BindingOfTheSpire/audio/" + rel] = File.ReadAllBytes(audioFile);
            }
        }

        AddPngDirectory(Path.Combine(assetsDir, "images", "relics"), "images/relics", entries, utf8NoBom);
        AddPngDirectory(Path.Combine(assetsDir, "images", "events"), "images/events", entries, utf8NoBom);
        AddPngDirectory(Path.Combine(assetsDir, "images", "run_history"), "images/ui/run_history", entries, utf8NoBom);
        AddPngDirectory(Path.Combine(assetsDir, "images", "cards"), "BindingOfTheSpire/cards", entries, utf8NoBom);
        AddPngDirectory(Path.Combine(assetsDir, "images", "ui"), "BindingOfTheSpire/ui", entries, utf8NoBom);
        AddPngDirectory(Path.Combine(assetsDir, "images", "vfx"), "BindingOfTheSpire/vfx", entries, utf8NoBom);
        AddPngDirectory(Path.Combine(assetsDir, "images", "map"), "BindingOfTheSpire/map/placeholder", entries, utf8NoBom);
        AddPngDirectory(Path.Combine(assetsDir, "images", "backgrounds"), "BindingOfTheSpire/backgrounds", entries, utf8NoBom);
        AddPngDirectory(Path.Combine(assetsDir, "images", "consumables", "cards"), "BindingOfTheSpire/consumables/cards", entries, utf8NoBom);
        AddPngDirectory(Path.Combine(assetsDir, "images", "consumables", "tarot"), "BindingOfTheSpire/consumables/tarot", entries, utf8NoBom);
        AddPngDirectory(Path.Combine(assetsDir, "images", "consumables", "pills"), "BindingOfTheSpire/consumables/pills", entries, utf8NoBom);
        AddPngDirectory(Path.Combine(assetsDir, "images", "consumables", "runes"), "BindingOfTheSpire/consumables/runes", entries, utf8NoBom);
        AddPngDirectory(Path.Combine(assetsDir, "images", "consumables", "souls"), "BindingOfTheSpire/consumables/souls", entries, utf8NoBom);
        AddPngDirectory(Path.Combine(assetsDir, "images", "consumables", "special"), "BindingOfTheSpire/consumables/special", entries, utf8NoBom);

        string monstersDir = Path.Combine(assetsDir, "monsters");
        if (Directory.Exists(monstersDir))
        {
            string[] xmlFiles = Directory.GetFiles(monstersDir, "*.xml", SearchOption.TopDirectoryOnly);
            Array.Sort(xmlFiles, StringComparer.Ordinal);
            foreach (string xmlFile in xmlFiles)
                entries["BindingOfTheSpire/monsters/" + Path.GetFileName(xmlFile)] = File.ReadAllBytes(xmlFile);
            AddPngDirectory(monstersDir, "BindingOfTheSpire/monsters", entries, utf8NoBom);
        }

        AddPngDirectory(Path.Combine(assetsDir, "pets"), "BindingOfTheSpire/pets", entries, utf8NoBom);

        return entries;
    }

    private sealed class DirRecord
    {
        public byte[] PathPadded;
        public ulong Offset;
        public ulong Size;
        public byte[] Md5;
    }

    private static void WritePckV3(string outputPck, Dictionary<string, byte[]> entries)
    {
        string parentDir = Path.GetDirectoryName(outputPck);
        if (!string.IsNullOrEmpty(parentDir))
            Directory.CreateDirectory(parentDir);

        string tmpPck = Path.ChangeExtension(outputPck, ".pck.tmp");
        const ulong fileBase = 112UL;
        var sortedPaths = entries.Keys.OrderBy(k => k, StringComparer.Ordinal).ToList();
        var dirRecords = new List<DirRecord>(sortedPaths.Count);
        long relOffset = 0;

        using (var fs = File.Create(tmpPck))
        using (var bw = new BinaryWriter(fs, Encoding.UTF8, true))
        {
            bw.Write(new byte[fileBase]);
            foreach (string p in sortedPaths)
            {
                byte[] data = entries[p];
                long pad = Align16(relOffset) - relOffset;
                if (pad > 0)
                {
                    bw.Write(new byte[pad]);
                    relOffset += pad;
                }
                ulong entryOff = (ulong)relOffset;
                bw.Write(data);
                relOffset += data.Length;

                byte[] pRaw = Encoding.UTF8.GetBytes(p);
                int paddedLen = (pRaw.Length + 1 + 3) & ~3;
                byte[] pPadded = new byte[paddedLen];
                Buffer.BlockCopy(pRaw, 0, pPadded, 0, pRaw.Length);
                dirRecords.Add(new DirRecord
                {
                    PathPadded = pPadded,
                    Offset = entryOff,
                    Size = (ulong)data.Length,
                    Md5 = ComputeMd5(data)
                });
            }

            long padDir = Align16(relOffset) - relOffset;
            if (padDir > 0)
            {
                bw.Write(new byte[padDir]);
                relOffset += padDir;
            }
            ulong dirBase = fileBase + (ulong)relOffset;

            bw.Write((uint)dirRecords.Count);
            foreach (var rec in dirRecords)
            {
                bw.Write((uint)rec.PathPadded.Length);
                bw.Write(rec.PathPadded);
                bw.Write(rec.Offset);
                bw.Write(rec.Size);
                bw.Write(rec.Md5);
                bw.Write((uint)0);
            }

            fs.Seek(0, SeekOrigin.Begin);
            bw.Write(PckMagic);
            bw.Write((uint)3);
            bw.Write((uint)4);
            bw.Write((uint)5);
            bw.Write((uint)1);
            bw.Write((uint)2);
            bw.Write(fileBase);
            bw.Write(dirBase);
            bw.Write(new byte[64]);
            bw.Flush();
        }

        if (File.Exists(outputPck))
            File.Delete(outputPck);
        File.Move(tmpPck, outputPck);
    }

    public static void BuildStandalone(string projectDir, string assetsDir, string outputPck)
    {
        var entries = CollectStandaloneEntries(projectDir, assetsDir);
        WritePckV3(outputPck, entries);
        Console.WriteLine(string.Format("[build_pck] Built standalone PCK v3: {0} (Godot 4.5.1, {1} entries)", outputPck, entries.Count));
    }
}
'@

if (-not ("StandalonePckPackerV2" -as [type])) {
    Add-Type -TypeDefinition $helperCode -Language CSharp
}

[StandalonePckPackerV2]::BuildStandalone($ProjectDir, $AssetsDir, $Output)
