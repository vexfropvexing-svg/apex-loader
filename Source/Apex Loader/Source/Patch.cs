using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace ApexLoader
{
    /// <summary>
    /// The differences between two files. A patch holds only what is new, everything else is copied from the file the user already has.
    /// Plain C# 5, because build scripts load this file on its own to make patches.
    /// </summary>
    public static class Patch
    {
        const string Mark = "APEXPATCH1";
        const int Block = 24;

        public static string Hash(string file) { using (var s = SHA256.Create()) using (var f = File.OpenRead(file)) return BitConverter.ToString(s.ComputeHash(f)).Replace("-", ""); }

        /// <summary>Returns the hashes of the file it needs and of the file it makes.</summary>
        public static string[] Read(string patch) { using (var r = new BinaryReader(File.OpenRead(patch))) return Head(r); }

        static string[] Head(BinaryReader r)
        {
            if (Encoding.ASCII.GetString(r.ReadBytes(Mark.Length)) != Mark) throw new InvalidDataException("not a patch");
            return new[] { r.ReadString(), r.ReadString() };
        }

        public static void Apply(string old, string patch, string result)
        {
            var have = File.ReadAllBytes(old);
            using (var r = new BinaryReader(File.OpenRead(patch)))
            {
                Head(r); int size = r.ReadInt32();
                using (var ops = new BinaryReader(new DeflateStream(r.BaseStream, CompressionMode.Decompress)))
                using (var o = File.Create(result))
                    while (o.Position < size)
                    {
                        int copy = ops.ReadInt32();
                        if (copy > 0) { int at = ops.ReadInt32(); if (at < 0 || at > have.Length - copy) throw new InvalidDataException("bad patch"); o.Write(have, at, copy); }
                        int fresh = ops.ReadInt32();
                        if (fresh < 0 || fresh > size - o.Position) throw new InvalidDataException("bad patch");
                        if (fresh > 0) { var b = ops.ReadBytes(fresh); if (b.Length != fresh) throw new InvalidDataException("short patch"); o.Write(b, 0, fresh); }
                        if (copy <= 0 && fresh == 0) throw new InvalidDataException("bad patch");
                    }
            }
        }

        /// <summary>Returns how many bytes of the new file are not in the old one.</summary>
        public static long Make(string old, string now, string patch)
        {
            byte[] a = File.ReadAllBytes(old), b = File.ReadAllBytes(now);
            var index = new Dictionary<ulong, int>(a.Length / Block);
            for (int i = 0; i + Block <= a.Length; i += Block) { var k = Key(a, i); if (!index.ContainsKey(k)) index[k] = i; }
            long news = 0;
            using (var f = File.Create(patch))
            {
                var w = new BinaryWriter(f); w.Write(Encoding.ASCII.GetBytes(Mark)); w.Write(Hash(old)); w.Write(Hash(now)); w.Write(b.Length); w.Flush();
                using (var z = new BinaryWriter(new DeflateStream(f, CompressionLevel.Optimal)))
                {
                    int copyAt = 0, copy = 0, start = 0, p = 0, shift = 0;      // [start, p) is new so far, shift is where the last copy lined up
                    Action flush = () => { z.Write(copy); if (copy > 0) z.Write(copyAt); z.Write(p - start); z.Write(b, start, p - start); news += p - start; };
                    while (p < b.Length)
                    {
                        int at = -1, hit;
                        // Right after a small change the old line-up usually still fits
                        if (p + shift >= 0 && p + shift + 8 <= a.Length && p + 8 <= b.Length && Same(a, p + shift, b, p, 8)) at = p + shift;
                        else if (p + Block <= b.Length && index.TryGetValue(Key(b, p), out hit) && Same(a, hit, b, p, Block)) at = hit;
                        if (at < 0) { p++; continue; }
                        int q = p; while (q > start && at > 0 && a[at - 1] == b[q - 1]) { q--; at--; }
                        int len = p - q; while (at + len < a.Length && q + len < b.Length && a[at + len] == b[q + len]) len++;
                        p = q; flush();
                        copyAt = at; copy = len; shift = at - q; p = q + len; start = p;
                    }
                    flush();
                }
            }
            return news;
        }

        static bool Same(byte[] a, int i, byte[] b, int j, int n) { for (int k = 0; k < n; k++) if (a[i + k] != b[j + k]) return false; return true; }
        static ulong Key(byte[] a, int i) { return BitConverter.ToUInt64(a, i) * 0x9E3779B97F4A7C15UL ^ BitConverter.ToUInt64(a, i + 8) * 0xC2B2AE3D27D4EB4FUL ^ BitConverter.ToUInt64(a, i + 16) * 0x165667B19E3779F9UL; }
    }
}
