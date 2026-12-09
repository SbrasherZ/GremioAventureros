using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AdventurersGuild.Core;
using UnityEngine;

// The pictures a crest may carry: the streamer's channel photo (Kick or Twitch) or a file of the player's own. Whatever the
// source, the game keeps its own square PNG in the folder "usadas", named after its content; a save only holds that name.
public static class CrestImages
{
    public const int Side = 512;                       // of the kept picture, at most
    public const int MaxDownloadBytes = 2 * 1024 * 1024;
    public const int MaxFileBytes = 8 * 1024 * 1024;
    public const int MaxSourceSide = 4096;             // a bigger picture is refused before it is decoded
    public const int TimeoutSeconds = 10;
    public const int MaxListed = 30;

    const string TwitchAvatarUrl = "https://decapi.me/twitch/avatar/"; // answers the photo's address as plain text, no key needed
    const string NoNetwork = "No se pudo bajar la foto. Prueba de nuevo o usa una imagen propia.";
    static readonly string[] KickHosts = { "files.kick.com" };
    static readonly string[] TwitchHosts = { "static-cdn.jtvnw.net" };
    static readonly string[] AllHosts = { "kick.com", "decapi.me", "files.kick.com", "static-cdn.jtvnw.net" };
    const string BrowserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0 Safari/537.36"; // as KickChat

    // Tests answer these instead of the network and the player's folder.
    public static Func<string, CancellationToken, Task<byte[]>> Fetch = Download;
    public static string FolderForTest;

    public static string Folder => FolderForTest ?? Path.Combine(Application.persistentDataPath, "Escudo");
    static string KeptFolder => Path.Combine(Folder, "usadas");

    public sealed class Result
    {
        public string File;  // the kept picture's name, or null
        public string Error; // what to tell the player when there is none
    }

    sealed class Failure : Exception { public Failure(string message) : base(message) { } }

    // ---------- Reading what is kept ----------

    static readonly Dictionary<string, (Color32[] pixels, int w, int h)> Loaded = new Dictionary<string, (Color32[], int, int)>();

    // False when the file is gone or is no picture: the crest then shows its drawn figure.
    public static bool TryPixels(string file, out Color32[] pixels, out int w, out int h)
    {
        pixels = null;
        w = h = 0;
        if (!CrestRules.IsImageName(file)) return false;
        string path = Path.Combine(KeptFolder, file);
        try
        {
            if (!Loaded.TryGetValue(path, out var kept))
            {
                if (!File.Exists(path) || new FileInfo(path).Length > MaxFileBytes) return false;
                kept = Decode(File.ReadAllBytes(path));
                Loaded[path] = kept;
            }
            (pixels, w, h) = kept;
            return true;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is Failure) { return false; }
    }

    public static bool Exists(string file) => TryPixels(file, out _, out _, out _);

    // Pictures the player dropped in the folder, newest first.
    public static List<string> Dropped()
    {
        try
        {
            if (!Directory.Exists(Folder)) return new List<string>();
            return new DirectoryInfo(Folder).GetFiles()
                .Where(f => f.Length <= MaxFileBytes && (f.Extension.ToLowerInvariant() is ".png" or ".jpg" or ".jpeg" or ".webp"))
                .OrderByDescending(f => f.LastWriteTimeUtc).Take(MaxListed).Select(f => f.FullName).ToList();
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return new List<string>(); }
    }

    // ---------- Taking a picture in ----------

    // A path typed, pasted or picked from the list.
    public static Result FromPath(string typed)
    {
        string path = (typed ?? "").Trim().Trim('"').Trim();
        try
        {
            if (path.Length == 0 || !File.Exists(path)) return new Result { Error = "No encontré ese archivo." };
            if (new FileInfo(path).Length > MaxFileBytes) return new Result { Error = "La imagen es muy pesada (máximo 8 MB)." };
            return new Result { File = Keep(File.ReadAllBytes(path)) };
        }
        catch (Failure f) { return new Result { Error = f.Message }; }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
        {
            return new Result { Error = "No se pudo leer ese archivo." };
        }
    }

    // The channel's photo, off the main thread; Finish turns the answer into a kept picture on it. Never throws.
    public sealed class Pending
    {
        internal Task<byte[]> Answer;
        public bool Done => Answer.IsCompleted;

        public Result Finish()
        {
            try { return new Result { File = Keep(Answer.GetAwaiter().GetResult()) }; }
            catch (Failure f) { return new Result { Error = f.Message }; }
            catch (Exception) { return new Result { Error = NoNetwork }; }
        }
    }

    public static Pending FromChannel(bool kick, string channel)
    {
        string name = kick ? KickProtocol.NormalizeChannel(channel) : TwitchIrc.NormalizeChannel(channel);
        return new Pending { Answer = Task.Run(() => FetchPhoto(kick, name)) };
    }

    static async Task<byte[]> FetchPhoto(bool kick, string name)
    {
        if (string.IsNullOrEmpty(name)) throw new Failure("Escribe el nombre del canal.");
        if (kick && KickProtocol.IsChatroomId(name, out _)) throw new Failure("Con el número de chat no se puede buscar la foto: escribe el nombre del canal de Kick.");
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(TimeoutSeconds));
        string photo;
        if (kick)
        {
            string json = Encoding.UTF8.GetString(await Fetch(KickProtocol.ChannelApiUrl + Uri.EscapeDataString(KickProtocol.ApiSlug(name)), limit.Token).ConfigureAwait(false));
            if (!KickProtocol.TryParseProfilePic(json, out photo)) throw new Failure("Ese canal de Kick no tiene foto o no existe.");
        }
        else
        {
            photo = Encoding.UTF8.GetString(await Fetch(TwitchAvatarUrl + Uri.EscapeDataString(name), limit.Token).ConfigureAwait(false)).Trim();
        }
        if (!IsHost(photo, kick ? KickHosts : TwitchHosts)) throw new Failure(kick ? NoNetwork : "Ese canal de Twitch no tiene foto o no existe.");
        return await Fetch(photo, limit.Token).ConfigureAwait(false);
    }

    public static bool IsHost(string url, string[] hosts) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps && uri.IsDefaultPort && hosts.Contains(uri.Host);

    // Only our four hosts over https, no redirects, and no more bytes than the limit whatever the server says.
    static async Task<byte[]> Download(string url, CancellationToken cancel)
    {
        if (!IsHost(url, AllHosts)) throw new Failure(NoNetwork);
        using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(TimeoutSeconds) };
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.TryAddWithoutValidation("User-Agent", BrowserAgent);
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancel).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode) throw new Failure(NoNetwork);
        using var body = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
        using var read = new MemoryStream();
        var buffer = new byte[16384];
        int n;
        while ((n = await body.ReadAsync(buffer, 0, buffer.Length, cancel).ConfigureAwait(false)) > 0)
        {
            if (read.Length + n > MaxDownloadBytes) throw new Failure("La foto es muy pesada.");
            read.Write(buffer, 0, n);
        }
        return read.ToArray();
    }

    // ---------- Decoding and keeping ----------

    // Crops to the middle square, scales down and writes our PNG. Main thread: Unity encodes it.
    public static string Keep(byte[] data)
    {
        var (pixels, w, h) = Decode(data);
        int crop = Mathf.Min(w, h), side = Mathf.Min(crop, Side), x0 = (w - crop) / 2, y0 = (h - crop) / 2;
        var square = new Color32[side * side];
        for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++)
            {
                // Average of the source pixels under this one.
                int ax = x * crop / side, bx = Mathf.Max(ax + 1, (x + 1) * crop / side), ay = y * crop / side, by = Mathf.Max(ay + 1, (y + 1) * crop / side);
                int r = 0, g = 0, b = 0, a = 0, n = 0;
                for (int sy = ay; sy < by; sy++)
                    for (int sx = ax; sx < bx; sx++)
                    {
                        var c = pixels[(y0 + sy) * w + x0 + sx];
                        r += c.r; g += c.g; b += c.b; a += c.a; n++;
                    }
                square[y * side + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), (byte)(a / n));
            }
        var t = new Texture2D(side, side, TextureFormat.RGBA32, false);
        byte[] png;
        try
        {
            t.SetPixels32(square);
            png = t.EncodeToPNG();
        }
        finally { UnityEngine.Object.DestroyImmediate(t); }
        string name;
        using (var sha = SHA256.Create())
            name = "img_" + BitConverter.ToString(sha.ComputeHash(png), 0, 8).Replace("-", "").ToLowerInvariant() + ".png";
        Directory.CreateDirectory(KeptFolder);
        string path = Path.Combine(KeptFolder, name);
        if (!File.Exists(path))
        {
            string part = path + ".tmp"; // a half-written picture never takes the name
            File.WriteAllBytes(part, png);
            File.Move(part, path);
        }
        return name;
    }

    // Rows from the bottom up, as Unity's.
    static (Color32[] pixels, int w, int h) Decode(byte[] data)
    {
        const string NotAPicture = "Ese archivo no es una imagen PNG o JPG.";
        if (IsWebP(data)) return DecodeWebP(data);
        if (!TryReadSize(data, out int w, out int h)) throw new Failure(NotAPicture);
        if (w < 1 || h < 1 || w > MaxSourceSide || h > MaxSourceSide) throw new Failure("La imagen es muy grande (máximo 4096 puntos de lado).");
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!t.LoadImage(data)) throw new Failure(NotAPicture);
            return (t.GetPixels32(), t.width, t.height);
        }
        finally { UnityEngine.Object.DestroyImmediate(t); }
    }

    static bool IsWebP(byte[] d) => d != null && d.Length > 16 && d[0] == 'R' && d[1] == 'I' && d[2] == 'F' && d[3] == 'F' && d[8] == 'W' && d[9] == 'E' && d[10] == 'B' && d[11] == 'P';

    // A PNG's or JPG's size out of its header, without decoding it.
    public static bool TryReadSize(byte[] d, out int w, out int h)
    {
        w = h = 0;
        if (d == null || d.Length < 24) return false;
        int Big(int at, int bytes)
        {
            int v = 0;
            for (int i = 0; i < bytes; i++) v = v << 8 | d[at + i];
            return v;
        }
        if (d[0] == 0x89 && d[1] == 'P' && d[2] == 'N' && d[3] == 'G')
        {
            w = Big(16, 4);
            h = Big(20, 4);
            return true;
        }
        if (d[0] != 0xFF || d[1] != 0xD8) return false;
        for (int i = 2; i + 9 < d.Length;)
        {
            if (d[i] != 0xFF) return false;
            int marker = d[i + 1];
            if (marker == 0xFF) { i++; continue; }
            if (marker >= 0xC0 && marker <= 0xCF && marker != 0xC4 && marker != 0xC8 && marker != 0xCC)
            {
                h = Big(i + 5, 2);
                w = Big(i + 7, 2);
                return true;
            }
            if (marker == 0x01 || marker >= 0xD0 && marker <= 0xD8) { i += 2; continue; }
            int length = Big(i + 2, 2);
            if (length < 2) return false;
            i += 2 + length;
        }
        return false;
    }

    // Kick only serves WebP, which Unity does not read; Windows does (WIC).
    static (Color32[] pixels, int w, int h) DecodeWebP(byte[] data)
    {
        const string NoWebP = "Esta PC no puede leer la imagen (WebP). Guardala como PNG y usala como imagen propia.";
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        string temp = Path.Combine(Path.GetTempPath(), "gremio_" + Guid.NewGuid().ToString("N") + ".webp");
        try
        {
            File.WriteAllBytes(temp, data);
            // A thread of its own: COM is set up and left there, away from Unity's.
            (Color32[], int, int)? found = null;
            var thread = new Thread(() => { try { found = Wic.Read(temp, MaxSourceSide); } catch (Exception) { } }) { IsBackground = true };
            thread.Start();
            if (thread.Join(TimeoutSeconds * 1000) && found.HasValue) return found.Value;
        }
        finally
        {
            try { File.Delete(temp); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
#endif
        throw new Failure(NoWebP);
    }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    // The Windows Imaging Component by its method tables: no package and no COM wrappers, which IL2CPP lacks.
    static class Wic
    {
        [DllImport("ole32.dll")] static extern int CoInitializeEx(IntPtr reserved, uint model);
        [DllImport("ole32.dll")] static extern void CoUninitialize();
        [DllImport("ole32.dll")] static extern int CoCreateInstance(ref Guid clsid, IntPtr outer, uint context, ref Guid iid, out IntPtr made);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate uint ReleaseFn(IntPtr self);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int DecoderFromFileFn(IntPtr self, [MarshalAs(UnmanagedType.LPWStr)] string file, IntPtr vendor, uint access, int options, out IntPtr decoder);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int MakeFn(IntPtr self, out IntPtr made);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FrameFn(IntPtr self, uint index, out IntPtr frame);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int SizeFn(IntPtr self, out uint w, out uint h);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int ConvertFn(IntPtr self, IntPtr source, ref Guid format, int dither, IntPtr palette, double alpha, int paletteType);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int PixelsFn(IntPtr self, IntPtr rect, uint stride, uint size, [Out] byte[] buffer);

        static T Method<T>(IntPtr self, int index) where T : Delegate =>
            Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(self), index * IntPtr.Size));

        static void Check(int hr) { if (hr < 0) Marshal.ThrowExceptionForHR(hr); }

        public static (Color32[], int, int) Read(string file, int maxSide)
        {
            var factoryClass = new Guid("cacaf262-9370-4615-a13b-9f5539da4c0a");
            var factoryId = new Guid("ec5ec8a9-c395-4314-9c77-54d7a935ff70");
            var rgba = new Guid("f5c7ad2d-6a8d-43dd-a7a8-a29935261ae9"); // GUID_WICPixelFormat32bppRGBA
            const uint InProcess = 1, ReadAccess = 0x80000000;
            IntPtr factory = IntPtr.Zero, decoder = IntPtr.Zero, frame = IntPtr.Zero, converter = IntPtr.Zero;
            Check(CoInitializeEx(IntPtr.Zero, 0));
            try
            {
                Check(CoCreateInstance(ref factoryClass, IntPtr.Zero, InProcess, ref factoryId, out factory));
                Check(Method<DecoderFromFileFn>(factory, 3)(factory, file, IntPtr.Zero, ReadAccess, 0, out decoder));
                Check(Method<FrameFn>(decoder, 13)(decoder, 0, out frame));
                Check(Method<SizeFn>(frame, 3)(frame, out uint uw, out uint uh));
                if (uw == 0 || uh == 0 || uw > maxSide || uh > maxSide) throw new InvalidDataException();
                Check(Method<MakeFn>(factory, 10)(factory, out converter));
                Check(Method<ConvertFn>(converter, 8)(converter, frame, ref rgba, 0, IntPtr.Zero, 0, 0));
                int w = (int)uw, h = (int)uh;
                var bytes = new byte[w * h * 4];
                Check(Method<PixelsFn>(converter, 7)(converter, IntPtr.Zero, (uint)w * 4, (uint)bytes.Length, bytes));
                var pixels = new Color32[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int from = (y * w + x) * 4;
                        pixels[(h - 1 - y) * w + x] = new Color32(bytes[from], bytes[from + 1], bytes[from + 2], bytes[from + 3]);
                    }
                return (pixels, w, h);
            }
            finally
            {
                foreach (var p in new[] { converter, frame, decoder, factory })
                    if (p != IntPtr.Zero) Method<ReleaseFn>(p, 2)(p);
                CoUninitialize();
            }
        }
    }
#endif
}
