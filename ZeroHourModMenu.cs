// Zero Hour Mod Menu
// Pick a mod, press Play. Starts the updated community version (generalszh.exe) with the chosen mod,
// and copies Steam Workshop maps to where that version can find them.
//
// Look: a vehicle dispatch board. Dark olive board, off-white lettering, hard corners,
// thin rules, and one hazard-amber key: Play.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

[assembly: AssemblyTitle("Zero Hour Mod Menu")]
[assembly: AssemblyVersion("1.0.0.0")]

static class Look
{
    public static readonly Color Board = Color.FromArgb(31, 34, 25);
    public static readonly Color Row = Color.FromArgb(43, 47, 35);
    public static readonly Color Rule = Color.FromArgb(78, 84, 64);
    public static readonly Color Text = Color.FromArgb(234, 230, 214);
    public static readonly Color Quiet = Color.FromArgb(172, 172, 150);
    public static readonly Color Amber = Color.FromArgb(240, 168, 48);
    public static readonly Color AmberDown = Color.FromArgb(206, 140, 30);
    public static float Scale = 1f;

    public static int S(int v) { return (int)Math.Round(v * Scale); }

    static string headingFamily;
    public static Font Heading(float px, FontStyle style = FontStyle.Bold)
    {
        if (headingFamily == null)
        {
            headingFamily = "Arial Narrow";
            using (var fonts = new InstalledFontCollection())
            {
                var names = new HashSet<string>(fonts.Families.Select(f => f.Name), StringComparer.OrdinalIgnoreCase);
                foreach (var n in new[] { "Bahnschrift SemiBold Condensed", "Bahnschrift Condensed", "Bahnschrift", "Arial Narrow", "Liberation Sans Narrow", "Arial" })
                    if (names.Contains(n)) { headingFamily = n; break; }
            }
        }
        return new Font(headingFamily, px * Scale, style, GraphicsUnit.Pixel);
    }
    public static Font Body(float px, FontStyle style = FontStyle.Regular)
    {
        return new Font("Segoe UI", px * Scale, style, GraphicsUnit.Pixel);
    }
}

class Mod
{
    public string Name;
    public string Folder;      // null means no mod
    public int BigFiles;
    public int HiddenBigFiles; // .gib and similar, switched off by other launchers
    public bool HasLooseIni;
    public long Bytes;

    public string Detail()
    {
        if (Folder == null) return "The normal game, with nothing added.";
        if (BigFiles == 0 && HiddenBigFiles == 0) return "No mod files found in this folder.";
        var size = Bytes >= 1L << 30 ? (Bytes / (double)(1L << 30)).ToString("0.0") + " gigabytes"
                                     : Math.Max(1, Bytes >> 20) + " megabytes";
        return size + (HasLooseIni ? ". Has loose files that may not load." : "");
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

class Key : Button
{
    bool down, over;
    public bool Primary;
    public Key()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        Cursor = Cursors.Hand;
    }
    protected override void OnMouseEnter(EventArgs e) { over = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { over = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var back = Primary ? (!Enabled ? Look.Rule : down ? Look.AmberDown : over ? ControlPaint.Light(Look.Amber, 0.3f) : Look.Amber)
                           : (down ? Look.Rule : over ? Look.Row : Look.Board);
        g.Clear(back);
        if (!Primary) using (var p = new Pen(Look.Rule)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        var ink = Primary ? Look.Board : Enabled ? Look.Text : Look.Quiet;
        TextRenderer.DrawText(g, Text, Font, new Rectangle(0, down ? 1 : 0, Width, Height), ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        if (Focused && ShowFocusCues)
            using (var p = new Pen(Primary ? Look.Board : Look.Text)) g.DrawRectangle(p, 3, 3, Width - 7, Height - 7);
    }
}

class Menu : Form
{
    readonly ListBox list = new ListBox();
    readonly Key play = new Key { Text = "Play", Primary = true };
    readonly Key add = new Key { Text = "Add a mod" };
    readonly Key open = new Key { Text = "Open mods folder" };
    readonly Key shortcut = new Key { Text = "Put on desktop" };
    readonly CheckBox newMenus = new CheckBox { Text = "Use the new menus" };
    readonly CheckBox original = new CheckBox { Text = "Use the original version instead" };
    readonly Label status = new Label();
    List<Mod> mods = new List<Mod>();
    string note;

    public Menu()
    {
        Text = "Zero Hour Mod Menu";
        BackColor = Look.Board; ForeColor = Look.Text;
        FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(Look.S(760), Look.S(584));
        DoubleBuffered = true; AllowDrop = true; KeyPreview = true;
        try { Icon = new Icon(Path.Combine(Core.GameFolder, "GeneralsZH.ico")); } catch (Exception) { }

        int edge = Look.S(40), right = ClientSize.Width - edge;

        list.SetBounds(edge, Look.S(128), right - edge, Look.S(240));
        list.BorderStyle = BorderStyle.None; list.BackColor = Look.Board; list.ForeColor = Look.Text;
        list.DrawMode = DrawMode.OwnerDrawFixed; list.ItemHeight = Look.S(60); list.IntegralHeight = false;
        list.DrawItem += DrawRow;
        list.SelectedIndexChanged += delegate { note = null; RefreshState(); };
        list.DoubleClick += delegate { if (list.SelectedIndex >= 0) StartGame(); };
        Controls.Add(list);

        int y = Look.S(392);
        add.SetBounds(edge, y, Look.S(120), Look.S(40));
        open.SetBounds(edge + Look.S(128), y, Look.S(160), Look.S(40));
        shortcut.SetBounds(edge + Look.S(296), y, Look.S(144), Look.S(40));
        foreach (var k in new[] { add, open, shortcut }) { k.Font = Look.Body(14); Controls.Add(k); }

        newMenus.SetBounds(edge, Look.S(448), Look.S(440), Look.S(28));
        newMenus.Font = Look.Body(14); newMenus.ForeColor = Look.Text; newMenus.FlatStyle = FlatStyle.Standard;
        newMenus.CheckedChanged += delegate { note = null; RefreshState(); };
        Controls.Add(newMenus);

        original.SetBounds(edge, Look.S(476), Look.S(440), Look.S(28));
        original.Font = Look.Body(14); original.ForeColor = Look.Text; original.FlatStyle = FlatStyle.Standard;
        original.CheckedChanged += delegate { note = null; RefreshState(); };
        Controls.Add(original);

        status.SetBounds(edge, Look.S(512), Look.S(440), Look.S(52));
        status.Font = Look.Body(14); status.ForeColor = Look.Quiet;
        Controls.Add(status);

        play.SetBounds(right - Look.S(208), y, Look.S(208), Look.S(128));
        play.Font = Look.Heading(48);
        Controls.Add(play);

        play.Click += delegate { StartGame(); };
        add.Click += delegate { PickMod(); };
        open.Click += delegate { Directory.CreateDirectory(Core.ModsFolder); Process.Start("explorer.exe", "\"" + Core.ModsFolder + "\""); };
        shortcut.Click += delegate { MakeShortcut(); };
        DragEnter += (s, e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
        DragDrop += (s, e) => { var f = e.Data.GetData(DataFormats.FileDrop) as string[]; if (f != null && f.Length > 0) Add(f); };
        Activated += delegate { Reload(null); };

        // Tidy up if the menu was closed while a game was running last time.
        try { if (!GameRunning()) Core.PutScriptsBack(); } catch (Exception) { }

        string last; bool orig, menus;
        Core.Load(out last, out orig, out menus);
        original.Checked = orig; newMenus.Checked = menus;
        Reload(last);
        AcceptButton = play; ActiveControl = list;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        int edge = Look.S(40);
        using (var f = Look.Heading(56))
            TextRenderer.DrawText(e.Graphics, "Zero Hour", f, new Point(edge, Look.S(24)), Look.Text, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        using (var f = Look.Body(14))
            TextRenderer.DrawText(e.Graphics, "Pick what to load, then press Play", f, new Rectangle(edge, Look.S(84), Look.S(680), Look.S(28)), Look.Quiet, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        using (var p = new Pen(Look.Rule)) e.Graphics.DrawLine(p, edge, Look.S(120), ClientSize.Width - edge, Look.S(120));
    }

    void DrawRow(object sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= mods.Count) return;
        var mod = mods[e.Index]; var g = e.Graphics; var r = e.Bounds;
        bool on = (e.State & DrawItemState.Selected) != 0;
        using (var b = new SolidBrush(on ? Look.Row : Look.Board)) g.FillRectangle(b, r);
        if (on) using (var b = new SolidBrush(Look.Amber)) g.FillRectangle(b, r.X, r.Y, Look.S(8), r.Height - 1);
        using (var p = new Pen(Look.Rule)) g.DrawLine(p, r.X, r.Bottom - 1, r.Right, r.Bottom - 1);
        int x = r.X + Look.S(24), w = r.Width - Look.S(40);
        using (var f = Look.Heading(24))
            TextRenderer.DrawText(g, mod.Name, f, new Rectangle(x, r.Y + Look.S(6), w, Look.S(30)), mod.Playable ? Look.Text : Look.Quiet, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        using (var f = Look.Body(13))
            TextRenderer.DrawText(g, mod.Detail(), f, new Rectangle(x, r.Y + Look.S(34), w, Look.S(22)), Look.Quiet, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
    }

    Mod Selected { get { return list.SelectedIndex >= 0 && list.SelectedIndex < mods.Count ? mods[list.SelectedIndex] : null; } }

    void Reload(string want)
    {
        var keep = note;
        if (want == null && Selected != null) want = Selected.Folder == null ? "" : Selected.Name;
        try { mods = Core.FindMods(); }
        catch (Exception ex) { note = "Could not read the mods folder: " + ex.Message; RefreshState(); return; }
        list.BeginUpdate();
        list.Items.Clear();
        foreach (var m in mods) list.Items.Add(m.Name);
        int i = mods.FindIndex(m => m.Folder != null && m.Name.Equals(want ?? "", StringComparison.OrdinalIgnoreCase));
        list.SelectedIndex = i < 0 ? 0 : i;
        list.EndUpdate();
        note = keep;
        RefreshState();
    }

    void RefreshState()
    {
        var m = Selected;
        play.Enabled = m != null && m.Playable;
        newMenus.Visible = Core.HasNewMenus();
        if (note != null) { status.ForeColor = Look.Text; status.Text = note; return; }
        status.ForeColor = Look.Quiet;
        int n = Core.CountWorkshop();
        status.Text = original.Checked ? "The original version loads Steam Workshop maps by itself."
                    : n == 0 ? "No Steam Workshop maps found."
                    : n == 1 ? "1 Steam Workshop map will be loaded."
                    : n + " Steam Workshop maps will be loaded.";
    }

    void Say(string text) { note = text; RefreshState(); }

    static bool GameRunning()
    {
        return Process.GetProcessesByName("generalszh").Length + Process.GetProcessesByName("game.dat").Length + Process.GetProcessesByName("Game").Length > 0;
    }

    void StartGame()
    {
        var mod = Selected; bool orig = original.Checked;
        if (mod == null || !mod.Playable) return;
        Core.Save(mod.Folder == null ? "" : mod.Name, orig, newMenus.Checked);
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
            var folder = Core.FolderToLoad(mod, newMenus.Checked);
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
        foreach (Control c in Controls) c.Enabled = false;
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
            foreach (Control c in Controls) c.Enabled = true;
            Reload(name);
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
        try { using (var g = Graphics.FromHwnd(IntPtr.Zero)) Look.Scale = Math.Max(1f, g.DpiX / 96f); } catch (Exception) { }
        Core.GameFolder = Path.GetDirectoryName(Application.ExecutablePath);
        Core.DataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Command and Conquer Generals Zero Hour Data");
        Application.Run(new Menu());
    }
}
