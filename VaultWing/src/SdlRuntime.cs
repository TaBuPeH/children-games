using System;
using System.ComponentModel;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

// .NET Framework needs a file on disk for native code. Load the exact copy
// shipped in the executable, even if an older game is running at the same time.
static class SdlRuntime {
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
    static extern IntPtr LoadLibraryEx(string path, IntPtr file, uint flags);
    static IntPtr module;

    public static void Load() {
        if (module != IntPtr.Zero) return;
        string resource = Environment.Is64BitProcess ? "SDL3-x64.zip" : "SDL3-x86.zip";
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
        using (var archive = new ZipArchive(stream,ZipArchiveMode.Read))
        using (var hash = SHA256.Create()) {
            var dll = archive.GetEntry("SDL3.dll");
            string digest;
            using (var input = dll.Open()) digest = Convert.ToBase64String(hash.ComputeHash(input));
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                         "VaultWing","SDL3",digest.Replace('/','_').Replace('+','-'));
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder,"SDL3.dll");
            if (!File.Exists(path)) {
                string temp = Path.Combine(folder,Path.GetRandomFileName());
                try {
                    using (var input = dll.Open())
                    using (var output = File.Create(temp)) input.CopyTo(output);
                    try { File.Move(temp,path); }
                    catch (IOException) { if (!File.Exists(path)) throw; }
                } finally { File.Delete(temp); }
            }
            using (var file = File.OpenRead(path)) {
                if (Convert.ToBase64String(hash.ComputeHash(file)) != digest)
                    throw new InvalidDataException("SDL3 checksum mismatch in "+folder);
                const uint SearchSystem32 = 0x800;
                module = LoadLibraryEx(path,IntPtr.Zero,SearchSystem32);
                if (module == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
            }
        }
    }
}
