// Zero Hour Mod Menu
// Pick a mod, press Play. Starts the updated community version (generalszh.exe) with the chosen mod,
// and copies Steam Workshop maps to where that version can find them.
//
// The window is painted by hand. The metal, glow and lettering come from art.py; text that changes is drawn live.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

[assembly: AssemblyTitle("Zero Hour Mod Menu")]
[assembly: AssemblyVersion("2.1.0.0")]
[assembly: AssemblyFileVersion("2.1.0.0")]

class Mod
{
    public string Name;
    public string Folder;      // null means no mod
    public int BigFiles;
    public int HiddenBigFiles; // .gib and similar, switched off by other launchers
    public bool HasLooseIni;
    public long Bytes;

    public string Size()
    {
        if (Folder == null) return "";
        if (Bytes >= 1L << 30) return (Bytes / (double)(1L << 30)).ToString("0.0") + " gigabytes";
        long n = Math.Max(1, Bytes >> 20); return n + (n == 1 ? " megabyte" : " megabytes");
    }
    public string Detail()
    {
        if (Folder == null) return "The normal game, with nothing added.";
        if (BigFiles == 0 && HiddenBigFiles == 0) return "No mod files found in this folder.";
        if (Name.Equals("Russia", StringComparison.OrdinalIgnoreCase)) return "Custom Russian faction expansion";
        if (Name.StartsWith("ShockWave", StringComparison.OrdinalIgnoreCase)) return "ShockWave overhaul mod";
        return "Added mod \u2022 " + Size();
    }
    public string Kind()
    {
        if (Folder == null) return "BASE GAME";
        if (Name.Equals("Russia", StringComparison.OrdinalIgnoreCase)) return "FACTION";
        return Bytes >= 100L << 20 ? "OVERHAUL" : "ADD-ON";
    }
    public bool Playable { get { return Folder == null || BigFiles + HiddenBigFiles > 0; } }
}

static class Core
{
    static readonly string[] HiddenEndings = { ".gib", ".zbig", ".big.off", ".disabled" };
    const string Marker = "Copied from Steam Workshop.txt";
    const string GameId = "2732960";

    public static string GameFolder;
    public static string DataFolder;
    public static string ModsFolder { get { return Path.Combine(DataFolder, "Mods"); } }
    public static string MapsFolder { get { return Path.Combine(DataFolder, "Maps"); } }
    public static string UpdatedGame { get { return Path.Combine(GameFolder, "generalszh.exe"); } }
    public static string OriginalGame { get { return Path.Combine(GameFolder, "Generals.exe"); } }
    static string SettingsFile { get { return Path.Combine(DataFolder, "ModMenu.txt"); } }

    public static string WorkshopFolder
    {
        get { return Path.GetFullPath(Path.Combine(GameFolder, "..", "..", "workshop", "content", GameId)); }
    }

    public static List<Mod> FindMods()
    {
        Directory.CreateDirectory(ModsFolder);
        var list = new List<Mod> { new Mod { Name = "Zero Hour, no mods" } };
        foreach (var dir in Directory.GetDirectories(ModsFolder).OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
        {
            var name = Path.GetFileName(dir);
            if (name.StartsWith(".") || name.Equals(NewMenusName, StringComparison.OrdinalIgnoreCase)) continue;
            var mod = new Mod { Name = name, Folder = dir };
            try
            {
                foreach (var file in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
                {
                    mod.Bytes += new FileInfo(file).Length;
                    if (file.EndsWith(".big", StringComparison.OrdinalIgnoreCase)) mod.BigFiles++;
                    else if (IsHidden(file)) mod.HiddenBigFiles++;
                    else if (file.EndsWith(".ini", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".scb", StringComparison.OrdinalIgnoreCase)) mod.HasLooseIni = true;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            list.Add(mod);
        }
        return list;
    }

    // The new menus are an extra that sits on top of any mod, so they get a tick box instead of a row.
    const string NewMenusName = "Fresh Menus";
    public static string NewMenusFolder { get { return Path.Combine(ModsFolder, NewMenusName); } }
    public static bool HasNewMenus()
    {
        return Directory.Exists(NewMenusFolder) && Directory.GetFiles(NewMenusFolder, "*.big", SearchOption.AllDirectories).Length > 0;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool CreateHardLink(string newName, string existing, IntPtr reserved);

    static void LinkOrCopy(string from, string to)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(to));
        bool linked = false;
        try { linked = CreateHardLink(to, from, IntPtr.Zero); } catch (Exception) { }
        if (!linked) File.Copy(from, to, true);
    }

    // The game loads one mod folder, and the last .big file by name wins.
    // Build a folder holding the mod plus the new menus, with the new menus named last.
    const string CombinedMarker = "Made by Zero Hour Mod Menu.txt";
    static string CombinedFolder { get { return Path.Combine(ModsFolder, ".mod with new menus"); } }

    public static string FolderToLoad(Mod mod, bool newMenus)
    {
        if (!newMenus || !HasNewMenus()) return mod.Folder;
        if (mod.Folder == null) return NewMenusFolder;
        var target = CombinedFolder;
        if (Directory.Exists(target))
        {
            if (!File.Exists(Path.Combine(target, CombinedMarker))) throw new ApplicationException("The folder \"" + target + "\" was not made by this program, so it was left alone.");
            Directory.Delete(target, true);
        }
        Directory.CreateDirectory(target);
        File.WriteAllText(Path.Combine(target, CombinedMarker), "This folder is rebuilt every time you press Play. Change the real mod folders instead.\r\n");
        foreach (var file in Directory.GetFiles(mod.Folder, "*", SearchOption.AllDirectories))
        {
            if (IsHidden(file)) continue;
            LinkOrCopy(file, Path.Combine(target, file.Substring(mod.Folder.Length).TrimStart('\\', '/')));
        }
        foreach (var file in Directory.GetFiles(NewMenusFolder, "*.big", SearchOption.AllDirectories))
            LinkOrCopy(file, Path.Combine(target, "zzzz new menus " + Path.GetFileName(file)));
        return target;
    }

    static bool IsHidden(string file)
    {
        return HiddenEndings.Any(e => file.EndsWith(e, StringComparison.OrdinalIgnoreCase));
    }

    // Some mods ship their files switched off. Only switch them on when the mod has nothing else to load.
    public static void Prepare(Mod mod)
    {
        if (mod.Folder == null || mod.BigFiles > 0) return;
        foreach (var file in Directory.GetFiles(mod.Folder, "*", SearchOption.AllDirectories).Where(IsHidden))
        {
            var ending = HiddenEndings.First(e => file.EndsWith(e, StringComparison.OrdinalIgnoreCase));
            var target = file.Substring(0, file.Length - ending.Length);
            if (!target.EndsWith(".big", StringComparison.OrdinalIgnoreCase)) target += ".big";
            if (!File.Exists(target)) File.Move(file, target);
        }
    }

    // Reads only the file list at the front of a .big file.
    public static bool BigHolds(string big, string folder)
    {
        try
        {
            using (var r = new BinaryReader(File.OpenRead(big)))
            {
                var start = r.ReadBytes(16);
                if (start.Length < 16 || start[0] != 'B' || start[1] != 'I' || start[2] != 'G') return false;
                int count = (start[8] << 24) | (start[9] << 16) | (start[10] << 8) | start[11];
                for (int i = 0; i < count; i++)
                {
                    r.ReadBytes(8);
                    var name = new StringBuilder();
                    for (byte b = r.ReadByte(); b != 0; b = r.ReadByte()) name.Append((char)b);
                    if (name.ToString().Replace('/', '\\').StartsWith(folder, StringComparison.OrdinalIgnoreCase)) return true;
                }
            }
        }
        catch (IOException) { }
        return false;
    }

    // The game folder has loose computer opponent scripts that always win over a mod's own.
    // When the mod brings its own, rename the loose ones while it plays, then put them back.
    const string Aside = ".set-aside-by-mod-menu";
    static string ScriptsFolder { get { return Path.Combine(GameFolder, "Data", "Scripts"); } }

    public static bool HasOwnScripts(Mod mod)
    {
        return mod.Folder != null && Directory.GetFiles(mod.Folder, "*.big", SearchOption.AllDirectories).Any(f => BigHolds(f, "Data\\Scripts\\"));
    }
    public static void SetScriptsAside()
    {
        if (!Directory.Exists(ScriptsFolder)) return;
        foreach (var name in new[] { "SkirmishScripts.scb", "MultiplayerScripts.scb", "Scripts.ini" })
        {
            var file = Path.Combine(ScriptsFolder, name);
            if (File.Exists(file) && !File.Exists(file + Aside)) File.Move(file, file + Aside);
        }
    }
    public static void PutScriptsBack()
    {
        if (!Directory.Exists(ScriptsFolder)) return;
        foreach (var file in Directory.GetFiles(ScriptsFolder, "*" + Aside))
        {
            var original = file.Substring(0, file.Length - Aside.Length);
            if (!File.Exists(original)) File.Move(file, original);
        }
    }

    // The game reads file names in the Windows language set, so swap out anything outside it.
    static string SafeName(string name)
    {
        var enc = Encoding.GetEncoding(Encoding.Default.CodePage, new EncoderReplacementFallback("_"), new DecoderReplacementFallback("_"));
        var s = enc.GetString(enc.GetBytes(name));
        foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
        return s.Trim().TrimEnd(new[] { '.' });
    }

    // Copies subscribed Workshop maps into Maps\<map name>\<map name>.map, which is the layout the updated version needs.
    // Only ever removes folders that this program made itself (they hold the marker file).
    public static int SyncWorkshop(bool wanted)
    {
        Directory.CreateDirectory(MapsFolder);
        var current = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (wanted && Directory.Exists(WorkshopFolder))
        {
            foreach (var item in Directory.GetDirectories(WorkshopFolder))
            {
                var maps = Directory.GetFiles(item, "*.map", SearchOption.AllDirectories);
                foreach (var map in maps)
                {
                    var stem = Path.GetFileNameWithoutExtension(map);
                    var safe = SafeName(stem);
                    if (safe.Length == 0) continue;
                    var target = Path.Combine(MapsFolder, safe);
                    var marker = Path.Combine(target, Marker);
                    // A map the person put there themselves always wins.
                    if (Directory.Exists(target) && !File.Exists(marker)) continue;
                    Directory.CreateDirectory(target);
                    File.WriteAllText(marker, "Zero Hour Mod Menu made this copy of Workshop item " + Path.GetFileName(item) + ".\r\nUnsubscribe on Steam to remove it.\r\n");
                    current.Add(target);
                    foreach (var file in Directory.GetFiles(Path.GetDirectoryName(map)))
                    {
                        var name = Path.GetFileName(file);
                        if (name.EndsWith(".map", StringComparison.OrdinalIgnoreCase) && file != map) continue;
                        if (name.StartsWith(stem, StringComparison.OrdinalIgnoreCase)) name = safe + name.Substring(stem.Length);
                        else name = SafeName(name);
                        var dest = Path.Combine(target, name);
                        var a = new FileInfo(file); var b = new FileInfo(dest);
                        if (b.Exists && b.Length == a.Length && b.LastWriteTimeUtc == a.LastWriteTimeUtc) continue;
                        if (b.Exists) b.IsReadOnly = false;
                        File.Copy(file, dest, true);
                        new FileInfo(dest).IsReadOnly = false;
                        File.SetLastWriteTimeUtc(dest, a.LastWriteTimeUtc);
                    }
                }
            }
        }
        foreach (var dir in Directory.GetDirectories(MapsFolder))
            if (File.Exists(Path.Combine(dir, Marker)) && !current.Contains(dir)) Directory.Delete(dir, true);
        return current.Count;
    }

    // Reads one line from the game's own settings file.
    public static string ReadOption(string key)
    {
        try { foreach (var l in File.ReadAllLines(Path.Combine(DataFolder, "Options.ini"))) { var p = l.Split(new[] { '=' }, 2); if (p.Length == 2 && p[0].Trim().Equals(key, StringComparison.OrdinalIgnoreCase)) return p[1].Trim(); } }
        catch (Exception) { }
        return null;
    }

    public static int CountWorkshop()
    {
        try { return Directory.Exists(WorkshopFolder) ? Directory.GetFiles(WorkshopFolder, "*.map", SearchOption.AllDirectories).Length : 0; }
        catch (Exception) { return 0; }
    }

    // Adds a mod from a zip, 7z, rar, single .big file or folder. Returns the mod's name.
    public static string AddMod(string source)
    {
        Directory.CreateDirectory(ModsFolder);
        var isFolder = Directory.Exists(source);
        var name = SafeName(isFolder ? Path.GetFileName(source.TrimEnd('\\', '/')) : Path.GetFileNameWithoutExtension(source));
        if (name.Length == 0) name = "New mod";
        if (isFolder && Path.GetFullPath(source).StartsWith(Path.GetFullPath(ModsFolder), StringComparison.OrdinalIgnoreCase)) return name;
        var target = Path.Combine(ModsFolder, name);
        if (Directory.Exists(target)) throw new ApplicationException("You already have a mod called \"" + name + "\". Rename or delete that folder first.");

        var temp = Path.Combine(ModsFolder, ".adding-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try
        {
            var ending = Path.GetExtension(source).ToLowerInvariant();
            if (isFolder) CopyFolder(source, temp);
            else if (ending == ".big") File.Copy(source, Path.Combine(temp, Path.GetFileName(source)));
            else if (ending == ".zip") ZipFile.ExtractToDirectory(source, temp);
            else if (ending == ".7z" || ending == ".rar") ExtractWithWindows(source, temp);
            else throw new ApplicationException("This can add zip, 7z, rar and .big files, or a folder. If the mod is an installer, run it into an empty folder and drag that folder here.");

            // Step past wrapper folders, so "MyMod\MyMod\files" becomes "MyMod\files".
            var root = temp;
            while (Directory.GetFiles(root).Length == 0 && Directory.GetDirectories(root).Length == 1
                   && !Path.GetFileName(Directory.GetDirectories(root)[0]).Equals("Data", StringComparison.OrdinalIgnoreCase))
                root = Directory.GetDirectories(root)[0];

            if (!Directory.GetFiles(root, "*", SearchOption.AllDirectories).Any(f => f.EndsWith(".big", StringComparison.OrdinalIgnoreCase) || IsHidden(f)))
                throw new ApplicationException("There are no mod files (.big) inside \"" + Path.GetFileName(source) + "\", so it can't be loaded from here.");
            Directory.Move(root, target);
            return name;
        }
        finally { if (Directory.Exists(temp)) Directory.Delete(temp, true); }
    }

    static void ExtractWithWindows(string source, string temp)
    {
        var tar = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "tar.exe");
        // A 32-bit process sees a different System32, so look through the Sysnative door too.
        if (!File.Exists(tar)) tar = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Sysnative", "tar.exe");
        var ok = false;
        if (File.Exists(tar))
        {
            var info = new ProcessStartInfo(tar, "-xf \"" + source + "\" -C \"" + temp + "\"") { UseShellExecute = false, CreateNoWindow = true };
            using (var p = Process.Start(info)) { p.WaitForExit(); ok = p.ExitCode == 0; }
        }
        if (!ok) throw new ApplicationException("Windows could not open \"" + Path.GetFileName(source) + "\". Extract it yourself, then drag the extracted folder here.");
    }

    static void CopyFolder(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var f in Directory.GetFiles(from)) File.Copy(f, Path.Combine(to, Path.GetFileName(f)));
        foreach (var d in Directory.GetDirectories(from)) CopyFolder(d, Path.Combine(to, Path.GetFileName(d)));
    }

    public static ProcessStartInfo BuildStart(string folder, bool original)
    {
        var args = folder == null ? "" : "-mod \"" + folder.TrimEnd('\\', '/') + "\"";
        return new ProcessStartInfo(original ? OriginalGame : UpdatedGame, args) { WorkingDirectory = GameFolder, UseShellExecute = false };
    }

    public static void Save(string mod, bool original, bool newMenus)
    {
        try { File.WriteAllLines(SettingsFile, new[] { "mod=" + mod, "original=" + (original ? "yes" : "no"), "newmenus=" + (newMenus ? "yes" : "no") }); } catch (Exception) { }
    }
    public static void Load(out string mod, out bool original, out bool newMenus)
    {
        mod = ""; original = false; newMenus = true;
        try
        {
            foreach (var line in File.ReadAllLines(SettingsFile))
            {
                if (line.StartsWith("mod=")) mod = line.Substring(4);
                if (line == "original=yes") original = true;
                if (line == "newmenus=no") newMenus = false;
            }
        }
        catch (Exception) { }
    }
}

static class Design
{
    public const int W = 2212, H = 1659;   // every measurement below is in this space
    public static readonly Color Text = Color.FromArgb(236, 234, 222), Quiet = Color.FromArgb(166, 176, 178), Amber = Color.FromArgb(255, 179, 71),
        Pale = Color.FromArgb(255, 219, 128), Green = Color.FromArgb(112, 208, 133), Red = Color.FromArgb(240, 110, 84), Ink = Color.FromArgb(44, 27, 6),
        Edge = Color.FromArgb(74, 88, 92), Line = Color.FromArgb(84, 102, 105);
    static readonly PrivateFontCollection fonts = new PrivateFontCollection();
    static readonly Dictionary<string, Bitmap> art = new Dictionary<string, Bitmap>();
    static readonly List<IntPtr> keep = new List<IntPtr>();
    static FontFamily body, bold;

    public static Stream Open(string name) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(name); }
    public static Bitmap Art(string name)
    {
        Bitmap b;
        if (!art.TryGetValue(name, out b)) { using (var s = Open(name)) using (var raw = new Bitmap(s)) b = new Bitmap(raw); art[name] = b; }
        return b;
    }
    static void LoadFont(string name)
    {
        using (var s = Open(name))
        {
            var data = new byte[s.Length]; int n = 0; while (n < data.Length) n += s.Read(data, n, data.Length - n);
            var p = Marshal.AllocCoTaskMem(data.Length); Marshal.Copy(data, 0, p, data.Length); keep.Add(p);
            fonts.AddMemoryFont(p, data.Length);
        }
    }
    public static Font Font(float size, bool heavy)
    {
        if (body == null)
        {
            if (Environment.OSVersion.Platform == PlatformID.Unix) { body = new FontFamily("ZHMenu Text"); bold = new FontFamily("ZHMenu Bold"); }   // testing on Linux, where the fonts are installed
            else
            {
                try { LoadFont("Barlow500.ttf"); LoadFont("Barlow600.ttf"); } catch (Exception) { }
                body = fonts.Families.FirstOrDefault(f => f.Name == "ZHMenu Text") ?? new FontFamily("Segoe UI");
                bold = fonts.Families.FirstOrDefault(f => f.Name == "ZHMenu Bold") ?? body;
            }
        }
        return new Font(heavy ? bold : body, size, FontStyle.Regular, GraphicsUnit.Pixel);
    }
}

// One painted surface. Each thing that can be clicked is listed in "spots" while it is drawn.
class Menu : Form
{
    class Spot { public RectangleF Box; public string Id; public Action Click; public bool Clip; }
    class Popup { public string Title; public List<string> Lines = new List<string>(); public List<KeyValuePair<string, Action>> Buttons = new List<KeyValuePair<string, Action>>(); }

    const int RowTop = 471, RowStep = 171, RowHeight = 149, ListTop = 455, ListBottom = 1151;
    readonly List<Spot> spots = new List<Spot>();
    readonly Dictionary<string, Bitmap> scaled = new Dictionary<string, Bitmap>();
    List<Mod> mods = new List<Mod>();
    int selected; float scroll; float k = 0.5f;
    bool newMenus = true, original, busy, large, dropping;
    string hover, pressed, focus, note;
    float dragFrom = -1, dragScroll;
    int workshop;
    Popup popup;
    Size normalSize;

    public Menu()
    {
        Text = "Zero Hour Mod Menu";
        FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.FromArgb(17, 27, 29); KeyPreview = true; AllowDrop = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        try { using (var s = Design.Open("menu.ico")) Icon = new Icon(s); } catch (Exception) { }

        float dpi = 1f; try { using (var g = Graphics.FromHwnd(IntPtr.Zero)) dpi = Math.Max(1f, g.DpiX / 96f); } catch (Exception) { }
        var area = Screen.PrimaryScreen.WorkingArea;
        normalSize = Fit((int)(1106 * dpi), (int)(area.Width * .95), (int)(area.Height * .92));
        Place(normalSize, area);

        DragEnter += (s, e) => { if (!busy && e.Data.GetDataPresent(DataFormats.FileDrop)) { e.Effect = DragDropEffects.Copy; dropping = true; Invalidate(); } };
        DragLeave += delegate { dropping = false; Invalidate(); };
        DragDrop += (s, e) => { dropping = false; var f = e.Data.GetData(DataFormats.FileDrop) as string[]; if (f != null && f.Length > 0) Add(f); };
        Activated += delegate { if (!busy) Reload(null); };

        // Tidy up if the menu was closed while a game was running last time.
        try { if (!GameRunning()) Core.PutScriptsBack(); } catch (Exception) { }
        string last; Core.Load(out last, out original, out newMenus);
        Reload(last);
    }

    static Size Fit(int w, int maxW, int maxH)
    {
        w = Math.Min(w, Math.Min(maxW, maxH * Design.W / Design.H));
        return new Size(w, (int)Math.Round(w * (double)Design.H / Design.W));
    }
    void Place(Size s, Rectangle area)
    {
        foreach (var b in scaled.Values) b.Dispose();
        scaled.Clear(); k = s.Width / (float)Design.W;
        Bounds = new Rectangle(area.X + (area.Width - s.Width) / 2, area.Y + (area.Height - s.Height) / 2, s.Width, s.Height);
        Invalidate();
    }
    void ToggleSize()
    {
        large = !large; var area = Screen.FromControl(this).WorkingArea;
        Place(large ? Fit(area.Width, area.Width, area.Height) : normalSize, area);
    }
    protected override CreateParams CreateParams
    {
        // Lets the taskbar button minimise a window that draws its own title bar, and gives it a shadow.
        get { var p = base.CreateParams; p.Style |= 0x00020000 | 0x00080000; p.ClassStyle |= 0x00020000; return p; }
    }

    // ---------------------------------------------------------------- painting
    void Put(Graphics g, string name, float x, float y)
    {
        Bitmap b; var src = Design.Art(name);
        if (!scaled.TryGetValue(name, out b))
        {
            b = new Bitmap(Math.Max(1, (int)Math.Round(src.Width * k)), Math.Max(1, (int)Math.Round(src.Height * k)), System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (var q = Graphics.FromImage(b)) { q.InterpolationMode = InterpolationMode.HighQualityBicubic; q.PixelOffsetMode = PixelOffsetMode.HighQuality; q.DrawImage(src, new Rectangle(0, 0, b.Width, b.Height), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel); }
            scaled[name] = b;
        }
        var m = g.Transform; g.ResetTransform(); g.DrawImageUnscaled(b, (int)Math.Round(x * k), (int)Math.Round(y * k)); g.Transform = m;
    }
    static GraphicsPath Round(RectangleF r, float c)
    {
        var p = new GraphicsPath(); float d = c * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p;
    }
    static GraphicsPath Poly(params float[] v)
    {
        var p = new GraphicsPath(); var a = new PointF[v.Length / 2]; for (int i = 0; i < a.Length; i++) a[i] = new PointF(v[i * 2], v[i * 2 + 1]); p.AddPolygon(a); return p;
    }
    static void Box(Graphics g, RectangleF r, float c, Color fill, Color edge, float w, bool dashed = false)
    {
        using (var p = Round(r, c))
        {
            if (fill.A > 0) using (var b = new SolidBrush(fill)) g.FillPath(b, p);
            if (w > 0) using (var n = new Pen(edge, w)) { if (dashed) n.DashPattern = new float[] { 3.2f, 2.2f }; g.DrawPath(n, p); }
        }
    }
    static readonly StringFormat Tight = new StringFormat(StringFormat.GenericTypographic) { FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces, Trimming = StringTrimming.None };
    static float Measure(Graphics g, string t, float size, bool heavy) { using (var f = Design.Font(size, heavy)) return g.MeasureString(t, f, 9999, Tight).Width; }
    // Draws text with its middle at y. Long text is cut short to fit "max".
    static float Words(Graphics g, string t, float x, float y, float size, bool heavy, Color c, float max = 0, bool centre = false)
    {
        using (var f = Design.Font(size, heavy)) using (var b = new SolidBrush(c))
        {
            var m = g.MeasureString(t, f, 9999, Tight);
            if (max > 0 && m.Width > max) { while (t.Length > 1 && g.MeasureString(t + "…", f, 9999, Tight).Width > max) t = t.Substring(0, t.Length - 1); t = t.TrimEnd(' ') + "…"; m = g.MeasureString(t, f, 9999, Tight); }
            g.DrawString(t, f, b, centre ? x - m.Width / 2 : x, y - m.Height / 2, Tight); return m.Width;
        }
    }
    bool On(string id) { return hover == id || focus == id; }
    string State(string id) { return pressed == id && hover == id ? "_down" : On(id) ? "_over" : "_normal"; }
    void Hot(string id, float x, float y, float w, float h, Action click, bool clip = false)
    {
        spots.Add(new Spot { Id = id, Box = new RectangleF(x, y, w, h), Click = click, Clip = clip });
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; spots.Clear();
        g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.ScaleTransform(k, k);
        Put(g, "back.jpg", 0, 0);

        Words(g, "Zero Hour Mod Menu - v" + Assembly.GetExecutingAssembly().GetName().Version.ToString(3), 106, 45, 36, false, Design.Text);
        WindowButton(g, "min", 1955, delegate { WindowState = FormWindowState.Minimized; });
        WindowButton(g, "max", 2051, ToggleSize);
        WindowButton(g, "close", 2146, Close);

        bool ready = File.Exists(original ? Core.OriginalGame : Core.UpdatedGame);
        float x = 138;
        x += Words(g, original ? "ORIGINAL VERSION: " : "UPDATED VERSION: ", x, 387, 30, false, Design.Quiet);
        x += Words(g, ready ? "READY" : "NOT FOUND", x, 387, 30, false, ready ? Design.Green : Design.Red);
        x += Words(g, "  |  ", x, 387, 30, false, Design.Quiet);
        Words(g, workshop == 1 ? "1 WORKSHOP MAP CONNECTED" : workshop + " WORKSHOP MAPS CONNECTED", x, 387, 30, false, Design.Quiet);

        Hot("gear", 1995, 199, 78, 78, ShowSettings); Put(g, "gear" + State("gear") + ".png", 1985, 189);
        DrawList(g);

        Hot("add", 137, 1217, 315, 93, PickMod); Put(g, "add" + State("add") + ".png", 117, 1202);
        Hot("folder", 479, 1217, 458, 93, OpenMods); Put(g, "folder" + State("folder") + ".png", 459, 1202);
        Hot("desktop", 964, 1217, 410, 93, MakeShortcut); Put(g, "desktop" + State("desktop") + ".png", 944, 1202);

        if (Core.HasNewMenus()) { Tick(g, "menus", 1379, "Use the new menus", newMenus, delegate { newMenus = !newMenus; note = null; }); Tick(g, "original", 1446, "Use the original version instead", original, delegate { original = !original; note = null; }); }
        else Tick(g, "original", 1379, "Use the original version instead", original, delegate { original = !original; note = null; });

        using (var p = Poly(164, 1522, 143, 1546, 155, 1546, 149, 1562, 170, 1537, 158, 1537)) using (var b = new SolidBrush(note != null ? Design.Amber : Design.Quiet)) g.FillPath(b, p);
        Status(g);

        bool can = CanPlay();
        if (can) Hot("play", 1451, 1214, 624, 348, StartGame);
        Put(g, "play" + (can ? State("play") : "_off") + ".png", 1391, 1154);

        if (focus != null && popup == null) { var s = spots.FirstOrDefault(q => q.Id == focus); if (s != null && !focus.StartsWith("row")) { var r = s.Box; r.Inflate(7, 7); Box(g, r, 12, Color.Empty, Design.Pale, 2.5f, true); } }
        if (dropping) { using (var b = new SolidBrush(Color.FromArgb(190, 8, 14, 15))) g.FillRectangle(b, 52, 128, 2108, 1496); Box(g, new RectangleF(400, 700, 1412, 260), 16, Color.FromArgb(240, 40, 32, 14), Design.Amber, 4, true); Words(g, "Drop the mod here to add it", Design.W / 2, 830, 60, true, Design.Pale, 0, true); }
        if (popup != null) DrawPopup(g);
    }

    void Status(Graphics g)
    {
        string t = note ?? (original ? "The original version loads Steam Workshop maps by itself."
            : workshop == 0 ? "No Steam Workshop maps found." : workshop == 1 ? "1 Steam Workshop map will be loaded." : workshop + " Steam Workshop maps will be loaded.");
        var c = note != null ? Design.Text : Design.Quiet;
        // Long messages take two lines.
        if (Measure(g, t, 35, false) <= 1180) { Words(g, t, 190, 1542, 35, false, c); return; }
        int cut = t.Length; while (cut > 0 && Measure(g, t.Substring(0, cut), 30, false) > 1180) cut = t.LastIndexOf(' ', cut - 1);
        if (cut <= 0) cut = Math.Min(60, t.Length);
        Words(g, t.Substring(0, cut), 190, 1527, 30, false, c, 1180); Words(g, t.Substring(cut).Trim(), 190, 1563, 30, false, c, 1180);
    }

    void WindowButton(Graphics g, string id, float x, Action click)
    {
        Hot(id, x - 42, 4, 84, 78, click);
        if (On(id)) using (var b = new SolidBrush(id == "close" ? Color.FromArgb(190, 176, 52, 36) : Color.FromArgb(46, 255, 255, 255))) g.FillRectangle(b, x - 42, 4, 84, 78);
        using (var p = new Pen(Color.FromArgb(204, 210, 210), 3.4f))
        {
            if (id == "min") g.DrawLine(p, x - 13, 56, x + 13, 56);
            if (id == "max") { if (large) { g.DrawRectangle(p, x - 13, 37, 19, 19); g.DrawLines(p, new[] { new PointF(x - 6, 37), new PointF(x - 6, 31), new PointF(x + 13, 31), new PointF(x + 13, 50), new PointF(x + 6, 50) }); } else g.DrawRectangle(p, x - 12, 32, 24, 24); }
            if (id == "close") { g.DrawLine(p, x - 12, 32, x + 12, 56); g.DrawLine(p, x + 12, 32, x - 12, 56); }
        }
    }

    void Tick(Graphics g, string id, float y, string label, bool on, Action click)
    {
        Hot(id, 130, y - 31, 80 + Measure(g, label, 39, false), 62, click);
        var edge = on || On(id) ? Design.Amber : Design.Quiet;
        Box(g, new RectangleF(141, y - 17, 35, 35), 5, Color.FromArgb(90, 8, 12, 12), edge, 3.2f);
        if (on) using (var p = new Pen(Design.Amber, 5f)) { p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round; g.DrawLines(p, new[] { new PointF(150, y + 1), new PointF(157, y + 9), new PointF(178, y - 17) }); }
        Words(g, label, 198, y + 1, 39, false, On(id) ? Design.Pale : Design.Text);
    }

    float MaxScroll() { return Math.Max(0, RowTop + (mods.Count + 1) * RowStep - (RowStep - RowHeight) + 16 - ListBottom - 4); }

    void DrawList(Graphics g)
    {
        scroll = Math.Max(0, Math.Min(MaxScroll(), scroll));
        var clip = g.Clip; g.SetClip(new RectangleF(70, ListTop - 12, 2074, ListBottom - ListTop + 22));
        for (int i = 0; i <= mods.Count; i++)
        {
            float y = RowTop + i * RowStep - scroll;
            if (y > ListBottom || y + RowHeight < ListTop) continue;
            if (i == mods.Count) AddRow(g, y); else Row(g, i, y);
        }
        g.Clip = clip;
        float all = MaxScroll() + (ListBottom - ListTop), view = ListBottom - ListTop, h = Math.Max(90, view * view / all);
        Box(g, new RectangleF(2050, ListTop, 13, view), 6, Color.FromArgb(120, 8, 13, 14), Color.Empty, 0);
        float top = ListTop + (MaxScroll() > 0 ? scroll / MaxScroll() * (view - h) : 0);
        if (MaxScroll() > 0) Hot("scroll", 2040, ListTop, 33, view, null);
        Box(g, new RectangleF(2050, top, 13, h), 6, On("scroll") || dragFrom >= 0 ? Color.FromArgb(120, 142, 146) : Color.FromArgb(76, 92, 96), Color.Empty, 0);
        Arrows(g);
    }

    void Row(Graphics g, int i, float y)
    {
        var m = mods[i]; bool on = i == selected; string id = "row" + i; bool lit = On(id);
        Hot(id, 170, y, 1855, RowHeight, delegate { selected = i; note = null; }, true);
        var r = new RectangleF(170.5f, y + 1.5f, 1854, RowHeight - 3);
        if (on)
        {
            for (int q = 5; q > 0; q--) { var o = r; o.Inflate(q * 4, q * 4); Box(g, o, 12 + q * 4, Color.Empty, Color.FromArgb(40 - q * 6, 255, 150, 40), 9); }
            using (var p = Round(r, 12)) using (var b = new LinearGradientBrush(r, Color.FromArgb(56, 48, 34), Color.FromArgb(82, 63, 33), 0f)) g.FillPath(b, p);
            using (var p = new Pen(Color.FromArgb(34, 0, 0, 0), 2)) for (float q = y + 8; q < y + RowHeight - 6; q += 7) g.DrawLine(p, 178, q, 2018, q);
        }
        else using (var p = Round(r, 12)) using (var b = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), lit ? Color.FromArgb(47, 60, 64) : Color.FromArgb(35, 46, 49), lit ? Color.FromArgb(37, 48, 51) : Color.FromArgb(27, 37, 40), 90f)) g.FillPath(b, p);
        // coloured strip down the left side
        using (var p = Round(r, 12)) { var c = g.Clip; g.SetClip(p, CombineMode.Intersect); using (var b = new SolidBrush(on ? Design.Amber : Color.FromArgb(96, 111, 115))) g.FillRectangle(b, r.X, r.Y, 8, r.Height); g.Clip = c; }
        Box(g, r, 12, Color.Empty, on ? Design.Amber : lit ? Color.FromArgb(128, 146, 150) : Design.Edge, on ? 4 : 3);

        // right side first, so the name knows how much room it has
        float x = 1928;
        Hot("info" + i, x, y + 46, 57, 57, delegate { ShowInfo(m); }, true);
        bool il = On("info" + i); var ic = on ? Color.FromArgb(214, 178, 110) : Color.FromArgb(178, 188, 190);
        Box(g, new RectangleF(x + 1.5f, y + 47.5f, 55, 55), 9, on ? Color.FromArgb(96, 74, 36) : Color.FromArgb(44, 55, 59), il ? Design.Amber : on ? Color.FromArgb(150, 116, 58) : Color.FromArgb(82, 97, 101), 3);
        using (var b = new SolidBrush(il ? Design.Pale : ic)) g.FillEllipse(b, x + 12, y + 58, 34, 34);
        using (var b = new SolidBrush(on ? Color.FromArgb(70, 54, 26) : Color.FromArgb(38, 49, 52))) { g.FillEllipse(b, x + 26, y + 64, 6, 6); g.FillRectangle(b, x + 26.2f, y + 73, 5.6f, 13); }
        x -= 27;
        string kind = m.Kind(); float w = Measure(g, kind, 31, true) + 34; x -= w;
        Box(g, new RectangleF(x, y + 50, w, 49), 8, on ? Color.FromArgb(60, 255, 190, 80) : Color.FromArgb(38, 49, 55), on ? Color.FromArgb(176, 134, 62) : Color.FromArgb(82, 94, 101), 2.6f);
        Words(g, kind, x + 17, y + 75.5f, 31, true, on ? Color.FromArgb(226, 184, 108) : Color.FromArgb(172, 182, 187));
        x -= 27;
        if (on && m.Folder != null)
        {
            string size = m.Size(); w = Measure(g, size, 33, false); x -= w;
            Words(g, size, x, y + 75, 33, false, Color.FromArgb(206, 198, 178));
            x -= 114; Put(g, m.Name.Equals("Russia", StringComparison.OrdinalIgnoreCase) ? "badge_star.png" : "badge_bolt.png", x - 10, y + 21); x -= 24;
        }
        else
        {
            bool ok = m.Playable; string t = ok ? "Ready" : "No mod files"; var c = ok ? Design.Green : Design.Red;
            w = Measure(g, t, 31, false) + 78; x -= w;
            Box(g, new RectangleF(x, y + 50, w, 49), 8, Color.FromArgb(44, c), Color.FromArgb(150, c), 2.6f);
            using (var p = new Pen(c, 4)) { if (ok) g.DrawLines(p, new[] { new PointF(x + 19, y + 75), new PointF(x + 27, y + 84), new PointF(x + 44, y + 65) }); else { g.DrawLine(p, x + 21, y + 65, x + 40, y + 84); g.DrawLine(p, x + 40, y + 65, x + 21, y + 84); } }
            Words(g, t, x + 58, y + 75.5f, 31, false, c); x -= 24;
        }

        float room = x - 206 - 20;
        float tag = on ? 208 : 0;
        float nw = Words(g, m.Name, 206, y + 54, 49, true, m.Playable ? Design.Text : Design.Quiet, room - tag);
        Words(g, m.Detail(), 206, y + 104, 36, false, on ? Color.FromArgb(202, 194, 174) : Design.Quiet, room);
        if (on)
        {
            var s = new RectangleF(206 + nw + 29, y + 32, 179, 44);
            for (int q = 3; q > 0; q--) { var o = s; o.Inflate(q * 3, q * 3); Box(g, o, 7 + q * 3, Color.Empty, Color.FromArgb(34 - q * 7, 255, 160, 50), 7); }
            Box(g, s, 7, Color.FromArgb(250, 176, 72), Color.Empty, 0); Words(g, "SELECTED", s.X + s.Width / 2, s.Y + 23, 31, true, Design.Ink, 0, true);
        }
    }
    // The glowing arrows on both sides of the chosen row
    void Arrows(Graphics g)
    {
        float y = RowTop + selected * RowStep - scroll; if (y < ListTop - 20 || y + RowHeight > ListBottom + 20) return;
        Put(g, "arrows.png", 86, y + 15); Put(g, "arrows_right.png", Design.W - 178, y + 15);
    }
    void AddRow(Graphics g, float y)
    {
        Hot("addrow", 170, y, 1855, RowHeight, PickMod, true); bool lit = On("addrow");
        Box(g, new RectangleF(171, y + 1.5f, 1853, RowHeight - 3), 12, lit ? Color.FromArgb(40, 52, 55) : Color.FromArgb(28, 39, 41), lit ? Design.Amber : Color.FromArgb(88, 103, 107), 3, true);
        Box(g, new RectangleF(207.5f, y + 31.5f, 85, 85), 8, Color.FromArgb(38, 50, 53), lit ? Design.Amber : Color.FromArgb(98, 113, 117), 2.6f, true);
        using (var p = new Pen(lit ? Design.Pale : Color.FromArgb(178, 188, 190), 5)) { g.DrawLine(p, 232, y + 74, 268, y + 74); g.DrawLine(p, 250, y + 56, 250, y + 92); }
        Words(g, "Add Custom Mod…", 321, y + 75, 49, true, lit ? Design.Pale : Design.Text);
    }

    void DrawPopup(Graphics g)
    {
        spots.Clear();
        using (var b = new SolidBrush(Color.FromArgb(175, 5, 9, 10))) g.FillRectangle(b, 0, 0, Design.W, Design.H);
        float w = 1340, h = 250 + popup.Lines.Count * 52 + 70, x = (Design.W - w) / 2, y = (Design.H - h) / 2;
        Hot("outside", 0, 0, Design.W, Design.H, delegate { popup = null; }); Hot("inside", x, y, w, h, null);
        Box(g, new RectangleF(x, y, w, h), 16, Color.FromArgb(25, 35, 37), Design.Line, 4);
        using (var b = new SolidBrush(Design.Amber)) g.FillRectangle(b, x + 50, y + 112, 143, 8);
        using (var p = new Pen(Color.FromArgb(150, 110, 50), 3)) g.DrawLine(p, x + 200, y + 116, x + w - 50, y + 116);
        Words(g, popup.Title, x + 50, y + 68, 56, true, Design.Pale, w - 100);
        for (int i = 0; i < popup.Lines.Count; i++) Words(g, popup.Lines[i], x + 50, y + 168 + i * 52, 36, false, Design.Text, w - 100);
        float bx = x + w - 50;
        for (int i = popup.Buttons.Count - 1; i >= 0; i--)
        {
            var b = popup.Buttons[i]; string id = "pop" + i; float bw = Measure(g, b.Key, 36, true) + 64; bx -= bw;
            Hot(id, bx, y + h - 112, bw, 72, b.Value); bool lit = On(id);
            Box(g, new RectangleF(bx, y + h - 112, bw, 72), 9, lit ? Color.FromArgb(96, 74, 36) : Color.FromArgb(46, 58, 61), lit ? Design.Amber : Color.FromArgb(92, 108, 112), 3);
            Words(g, b.Key, bx + bw / 2, y + h - 75, 36, true, lit ? Design.Pale : Design.Text, 0, true); bx -= 22;
        }
    }

    // ---------------------------------------------------------------- mouse and keyboard
    PointF Pt(MouseEventArgs e) { return new PointF(e.X / k, e.Y / k); }
    Spot At(PointF p)
    {
        for (int i = spots.Count - 1; i >= 0; i--) { var s = spots[i]; if (s.Box.Contains(p) && (!s.Clip || (p.Y >= ListTop - 8 && p.Y <= ListBottom + 8))) return s; }
        return null;
    }
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr a, IntPtr b);

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var p = Pt(e);
        if (dragFrom >= 0) { float view = ListBottom - ListTop, all = MaxScroll() + view, h = Math.Max(90, view * view / all); scroll = dragScroll + (p.Y - dragFrom) / (view - h) * MaxScroll(); Invalidate(); return; }
        var s = busy ? null : At(p); string id = s == null || s.Id == "inside" || s.Id == "outside" ? null : s.Id;
        if (id != hover) { hover = id; Cursor = id != null && id != "scroll" ? Cursors.Hand : Cursors.Default; Invalidate(); }
    }
    protected override void OnMouseLeave(EventArgs e) { hover = null; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        var p = Pt(e); var s = At(p); focus = null;
        if (s == null || (popup != null && p.Y < 84))
        {
            if (p.Y < 92 && !large) { ReleaseCapture(); SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero); }   // move the window
            Invalidate(); return;
        }
        if (busy) return;
        if (s.Id == "scroll") { dragFrom = p.Y; dragScroll = scroll; return; }
        pressed = s.Id; Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        dragFrom = -1; var was = pressed; pressed = null; var s = busy ? null : At(Pt(e));
        if (was != null && s != null && s.Id == was && s.Click != null) s.Click();
        Invalidate();
    }
    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        var s = At(Pt(e)); if (e.Button != MouseButtons.Left || busy || popup != null) return;
        if (s == null && Pt(e).Y < 84) ToggleSize(); else if (s != null && s.Id.StartsWith("row") && CanPlay()) StartGame();
    }
    protected override void OnMouseWheel(MouseEventArgs e) { if (popup == null) { scroll -= e.Delta / 120f * 90; Invalidate(); } }
    protected override bool IsInputKey(Keys key) { return true; }
    protected override bool ProcessCmdKey(ref Message m, Keys key)
    {
        if (busy) return true;
        if (key == Keys.Escape) { if (popup != null) popup = null; focus = null; Invalidate(); return true; }
        if (key == Keys.Tab || key == (Keys.Tab | Keys.Shift))
        {
            var ids = spots.Where(s => s.Click != null && s.Id != "outside" && !s.Id.StartsWith("row")).Select(s => s.Id).ToList(); if (ids.Count == 0) return true;
            int i = ids.IndexOf(focus); focus = ids[key == Keys.Tab ? (i + 1) % ids.Count : (i <= 0 ? ids.Count : i) - 1]; Invalidate(); return true;
        }
        if (key == Keys.Enter || key == Keys.Space)
        {
            var s = focus == null ? null : spots.FirstOrDefault(q => q.Id == focus);
            if (s != null && s.Click != null) s.Click(); else if (key == Keys.Enter && popup != null) popup = null; else if (key == Keys.Enter && CanPlay()) StartGame();
            Invalidate(); return true;
        }
        if (popup == null && (key == Keys.Up || key == Keys.Down)) { selected = Math.Max(0, Math.Min(mods.Count - 1, selected + (key == Keys.Up ? -1 : 1))); note = null; Reveal(); Invalidate(); return true; }
        return base.ProcessCmdKey(ref m, key);
    }
    void Reveal()
    {
        float y = RowTop + selected * RowStep; if (y - scroll < ListTop + 10) scroll = y - RowTop; if (y + RowHeight - scroll > ListBottom - 10) scroll = y + RowHeight - ListBottom + 16;
    }

    // ---------------------------------------------------------------- what the buttons do
    Mod Selected { get { return selected >= 0 && selected < mods.Count ? mods[selected] : null; } }
    bool CanPlay() { return !busy && Selected != null && Selected.Playable; }
    void Say(string text) { note = text; Invalidate(); }

    void Reload(string want)
    {
        if (want == null && Selected != null) want = Selected.Folder == null ? "" : Selected.Name;
        try { mods = Core.FindMods(); } catch (Exception ex) { Say("Could not read the mods folder: " + ex.Message); return; }
        selected = Math.Max(0, mods.FindIndex(m => m.Folder != null && m.Name.Equals(want ?? "", StringComparison.OrdinalIgnoreCase)));
        workshop = Core.CountWorkshop(); Reveal(); Invalidate();
    }
    static void OpenFolder(string path) { Directory.CreateDirectory(path); Process.Start("explorer.exe", "\"" + path + "\""); }
    void OpenMods() { OpenFolder(Core.ModsFolder); }

    void ShowInfo(Mod m)
    {
        popup = new Popup { Title = m.Name }; focus = null;
        if (m.Folder == null) { popup.Lines.Add("The normal game, with nothing added."); popup.Lines.Add("Your original game files stay as they are."); popup.Buttons.Add(new KeyValuePair<string, Action>("Open game folder", delegate { OpenFolder(Core.GameFolder); })); }
        else
        {
            popup.Lines.Add(m.Detail()); popup.Lines.Add("Size: " + m.Size());
            popup.Lines.Add("Mod files: " + (m.BigFiles > 0 ? m.BigFiles : m.HiddenBigFiles) + (m.BigFiles > 0 && m.HiddenBigFiles > 0 ? ", plus " + m.HiddenBigFiles + " optional and switched off" : ""));
            if (m.BigFiles > 0) popup.Lines.Add(Core.HasOwnScripts(m) ? "Brings its own computer opponent." : "Uses the normal game's computer opponent.");
            if (m.HasLooseIni) popup.Lines.Add("Has loose files that may not load.");
            var readme = Directory.GetFiles(m.Folder, "*.txt").FirstOrDefault(f => Path.GetFileName(f).StartsWith("readme", StringComparison.OrdinalIgnoreCase));
            if (readme != null) popup.Buttons.Add(new KeyValuePair<string, Action>("Open readme", delegate { Process.Start("notepad.exe", "\"" + readme + "\""); }));
            popup.Buttons.Add(new KeyValuePair<string, Action>("Open folder", delegate { OpenFolder(m.Folder); }));
        }
        popup.Buttons.Add(new KeyValuePair<string, Action>("Close", delegate { popup = null; }));
    }
    void ShowSettings()
    {
        popup = new Popup { Title = "Settings" }; focus = null; string res = Core.ReadOption("Resolution");
        popup.Lines.Add("Game resolution: " + (res == null ? "not set yet" : res.Replace(" ", " x ")));
        popup.Lines.Add("Updated version: " + (File.Exists(Core.UpdatedGame) ? "installed" : "not found"));
        popup.Lines.Add("Original version: " + (File.Exists(Core.OriginalGame) ? "installed" : "not found"));
        popup.Lines.Add("New menus: " + (Core.HasNewMenus() ? "installed" : "not installed"));
        popup.Buttons.Add(new KeyValuePair<string, Action>("Game folder", delegate { OpenFolder(Core.GameFolder); }));
        popup.Buttons.Add(new KeyValuePair<string, Action>("Saves and settings folder", delegate { OpenFolder(Core.DataFolder); }));
        popup.Buttons.Add(new KeyValuePair<string, Action>("Close", delegate { popup = null; }));
    }

    static bool GameRunning()
    {
        return Process.GetProcessesByName("generalszh").Length + Process.GetProcessesByName("game.dat").Length + Process.GetProcessesByName("Game").Length > 0;
    }

    void StartGame()
    {
        var mod = Selected; bool orig = original;
        if (mod == null || !mod.Playable) return;
        Core.Save(mod.Folder == null ? "" : mod.Name, orig, newMenus);
        if (GameRunning())
        { Say("Zero Hour is already running. Close it first."); return; }
        var exe = orig ? Core.OriginalGame : Core.UpdatedGame;
        if (!File.Exists(exe)) { Say("Can't find " + Path.GetFileName(exe) + ". This program needs to sit in the Zero Hour game folder."); return; }

        string mapProblem = null;
        try { Core.SyncWorkshop(!orig); } catch (Exception ex) { mapProblem = "Some Workshop maps were not copied: " + ex.Message; }
        try
        {
            Core.Prepare(mod);
            Core.PutScriptsBack();
            if (Core.HasOwnScripts(mod)) Core.SetScriptsAside();
            var folder = Core.FolderToLoad(mod, newMenus);
            var started = DateTime.UtcNow;
            var game = Process.Start(Core.BuildStart(folder, orig));
            Hide();
            var wait = new BackgroundWorker();
            int code = 0;
            wait.DoWork += delegate { game.WaitForExit(); try { code = game.ExitCode; } catch (Exception) { } };
            wait.RunWorkerCompleted += delegate
            {
                if (!GameRunning()) try { Core.PutScriptsBack(); } catch (Exception ex) { mapProblem = "Could not put the game's script files back: " + ex.Message; }
                Show(); Activate();
                if (!orig && (DateTime.UtcNow - started).TotalSeconds < 20 && code != 0)
                    Say(mod.Folder == null ? "The game closed straight away. Try the original version to compare."
                                           : "The game closed straight away. This mod may only work with the original version.");
                else Say(mapProblem);
            };
            wait.RunWorkerAsync();
        }
        catch (Exception ex)
        {
            try { Core.PutScriptsBack(); } catch (Exception) { }
            Show(); Say("The game could not start: " + ex.Message);
        }
    }

    void PickMod()
    {
        using (var d = new OpenFileDialog { Title = "Choose the mod you downloaded", Filter = "Mod downloads|*.zip;*.7z;*.rar;*.big|All files|*.*" })
        {
            var downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            if (Directory.Exists(downloads)) d.InitialDirectory = downloads;
            if (d.ShowDialog(this) == DialogResult.OK) Add(new[] { d.FileName });
        }
    }

    void Add(string[] files)
    {
        busy = true; popup = null; hover = null;
        Say("Adding " + Path.GetFileName(files[0]) + ". Big mods can take a few minutes.");
        var work = new BackgroundWorker();
        string name = null, problem = null;
        work.DoWork += delegate
        {
            foreach (var f in files)
                try { name = Core.AddMod(f); } catch (Exception ex) { problem = ex.Message; }
        };
        work.RunWorkerCompleted += delegate
        {
            busy = false; Reload(name);
            Say(problem ?? name + " is ready. Press Play.");
        };
        work.RunWorkerAsync();
    }

    void MakeShortcut()
    {
        try
        {
            var type = Type.GetTypeFromProgID("WScript.Shell");
            var shell = Activator.CreateInstance(type);
            var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Zero Hour Mod Menu.lnk");
            var link = type.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { path });
            Action<string, string> set = (k, v) => link.GetType().InvokeMember(k, BindingFlags.SetProperty, null, link, new object[] { v });
            set("TargetPath", Application.ExecutablePath);
            set("WorkingDirectory", Core.GameFolder);
            set("IconLocation", Path.Combine(Core.GameFolder, "GeneralsZH.ico"));
            link.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
            Say("Done. There's now a Zero Hour Mod Menu shortcut on your desktop.");
        }
        catch (Exception ex) { Say("The shortcut could not be made: " + ex.Message); }
    }
}

static class Program
{
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    [STAThread]
    static void Main()
    {
        try { SetProcessDPIAware(); } catch (Exception) { }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Core.GameFolder = Path.GetDirectoryName(Application.ExecutablePath);
        Core.DataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Command and Conquer Generals Zero Hour Data");
        Application.Run(new Menu());
    }
}
