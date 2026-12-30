using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace ApexLoader
{
    /// <summary>Looks for a newer version and fetches it. The small note about it is signed: without the key that only Apex Studios has, nobody can send out an update.</summary>
    sealed class Update
    {
        public const string NoteName = "update.txt", SetupName = "Apex-Loader-Setup.exe";
        /// <summary>Where the newest release lies. Empty: the app never looks.</summary>
        const string Address = Hub.Page + "/releases/latest/download/";
        const string Key = "<RSAKeyValue><Modulus>zV8r2bm0OKfqSialsHQe9yxtya72ZTAHx144dn4fHlQQiGsiERpAZ4FCMLl+2C+YevLcO82WZq2x9RujJdwxVBiIOkIFj8l3dihHSAGBf8uwwxRavf64RpF42y8dAWT04NsG1qKTSpqthfP20EeooctDh6saP7r+TJdAKtKrVlnlF6iLQ+Xf9I6d6cJZ8E9OCv5pNG3W3TP/9z67VFx+K8Bz3z+nRlv53vx4LJDlxSi2xS8jZoNq6qstPKYzGmJtK6sd544MwNCsYPvRYBWumNKFHhgS/eUyPDFkjPeVCeuNIRosYu4DwNxFpcTenAAb5oYGZld24lcntc/oHGs+BVU0D8TtAe39Dbuq2dW6uoTC6Jw4pp+aeLAHc1nP818blWih0BIi3Ijs+tZVM7w2h86LR/wweoxOQN3bmFMdmVrhJYAhuuobn+mNGaojlMMex3rmJI5qtQ6QMZ8cSakeyE202KFAqxqLfIDj/im+mDMsegeZr79hY1dHbNsUhnjR</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";

        public Version Version; public long Size; public string Hash;
        /// <summary>1.4.0 is shown as 1.4.</summary>
        public string Short => Version.Build > 0 ? Version.ToString(3) : Version.ToString(2);

        static string Feed
        {
            get
            {
#if TEST
                var other = Environment.GetEnvironmentVariable("APEXLOADER_FEED"); if (other != null) return other;
#endif
                return Address;
            }
        }

        static WebResponse Ask(string name)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            var r = WebRequest.Create(Feed + name); r.Timeout = 15000; if (r is HttpWebRequest h) { h.UserAgent = "ApexLoader"; h.ReadWriteTimeout = 20000; h.CachePolicy = new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore); }
            return r.GetResponse();
        }

        /// <summary>The newer version, or null when there is none or nobody answers.</summary>
        public static Update Look()
        {
            if (Feed == "") return null;
            try
            {
                string text; using (var a = Ask(NoteName)) using (var r = new StreamReader(a.GetResponseStream())) { var b = new char[4096]; text = new string(b, 0, r.ReadBlock(b, 0, b.Length)); }
                var u = Read(text); return u != null && u.Version > new Version(Here.Version) ? u : null;
            }
            catch (Exception e) when (e is WebException || e is IOException || e is UnauthorizedAccessException) { Here.Log("no answer about updates: " + e.Message); return null; }
        }

        /// <summary>Four lines: version, size, hash and the signature over the first three.</summary>
        static Update Read(string text)
        {
            var l = text.Replace("\r", "").Split('\n').Select(x => x.Trim()).ToArray();
            try
            {
                if (l.Length < 4) throw new FormatException();
                using (var rsa = new RSACryptoServiceProvider { PersistKeyInCsp = false })
                {
                    rsa.FromXmlString(Key);
                    if (!rsa.VerifyData(Encoding.UTF8.GetBytes(string.Join("\n", l.Take(3))), "SHA256", Convert.FromBase64String(l[3]))) { Here.Log("the update is not signed by " + Here.Maker + ", left alone"); return null; }
                }
                return new Update { Version = new Version(l[0]), Size = long.Parse(l[1]), Hash = l[2] };
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException || e is OverflowException || e is CryptographicException) { Here.Log("the note about the update is broken"); return null; }
        }

        /// <summary>Fetches the installer and only hands it over when it is exactly the one that was signed.</summary>
        public string Fetch(Action<double> seen)
        {
            var folder = Path.Combine(Here.Data, "update"); Directory.CreateDirectory(folder); var file = Path.Combine(folder, SetupName);
            try
            {
                using (var a = Ask(SetupName)) using (var from = a.GetResponseStream()) using (var to = File.Create(file))
                {
                    var b = new byte[131072]; long now = 0; int n;
                    while ((n = from.Read(b, 0, b.Length)) > 0) { now += n; if (now > Size) break; to.Write(b, 0, n); seen((double)now / Size); }
                }
                using (var sha = SHA256.Create()) using (var f = File.OpenRead(file))
                    if (f.Length != Size || BitConverter.ToString(sha.ComputeHash(f)).Replace("-", "") != Hash) throw new Trouble("The update did not arrive in one piece. Try again.");
                return file;
            }
            catch (Exception e)
            {
                if (File.Exists(file)) File.Delete(file);
                if (e is WebException || e is IOException) { Here.Log("update not fetched: " + e.Message); throw new Trouble("The update could not be downloaded. Check your internet and try again."); }
                throw;
            }
        }

        /// <summary>The installer waits until this app is closed, puts the new version in the same folder and opens it.</summary>
        public static void Hand(string file) => Process.Start(new ProcessStartInfo(file, $"--update {Process.GetCurrentProcess().Id} \"{Here.App}\"") { UseShellExecute = false });

        /// <summary>The installer of the last update is of no use any more.</summary>
        public static void Tidy() { try { var d = Path.Combine(Here.Data, "update"); if (Directory.Exists(d)) Directory.Delete(d, true); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { } }
    }
}
