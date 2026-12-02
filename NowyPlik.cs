// NowyPlik.cs – okno "Nowy -> Dowolny plik..." dla Eksploratora Windows.
// Kompilowane przy instalacji wbudowanym w Windows kompilatorem .NET Framework (C# 5).
// Eksplorator uruchamia NowyPlik.exe z menu "Nowy" i podaje ścieżkę,
// pod którą chciał utworzyć plik – bierzemy z niej tylko folder.

using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("Nowy plik")]
[assembly: System.Reflection.AssemblyVersion("1.3.0.0")]

static class Program
{
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    [STAThread]
    static int Main(string[] args)
    {
        try { SetProcessDPIAware(); } catch { }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        string target = args.Length > 0 ? args[0] : null;
        string folder = ResolveFolder(target);
        if (folder == null)
        {
            MessageBox.Show("Nie udało się ustalić folderu, w którym ma powstać plik.\n\nOtrzymana ścieżka: " + target,
                            "Nowy plik", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }

        string created, topLevel;
        bool openAfter;
        using (NewFileForm form = new NewFileForm(folder))
        {
            form.ShowDialog();
            created   = form.CreatedPath;
            topLevel  = form.TopLevelName;
            openAfter = form.OpenAfter;
        }

        if (created != null)
        {
            ExplorerHelper.Select(folder, topLevel);
            if (openAfter) Opener.Open(created);
        }
        return 0;
    }

    static string ResolveFolder(string target)
    {
        try
        {
            if (string.IsNullOrEmpty(target)) return null;
            if (Directory.Exists(target)) return target;
            string dir = Path.GetDirectoryName(target);
            // Jeśli Eksplorator założył pusty plik zastępczy – usuwamy go
            if (string.Equals(Path.GetExtension(target), ".nowyplik", StringComparison.OrdinalIgnoreCase) && File.Exists(target))
            {
                try { if (new FileInfo(target).Length == 0) File.Delete(target); } catch { }
            }
            return (dir != null && Directory.Exists(dir)) ? dir : null;
        }
        catch { return null; }
    }
}

class NewFileForm : Form
{
    const string RegKey = @"Software\NowyPlik";
    static readonly Regex Reserved = new Regex(@"^(CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])(\..*)?$", RegexOptions.IgnoreCase);

    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] static extern bool BringWindowToTop(IntPtr hWnd);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, IntPtr processId);
    [DllImport("user32.dll")] static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();

    readonly string folder;
    readonly float scale;
    readonly Point cursorAtStart;
    readonly TextBox tb;
    readonly Label lblErr;
    readonly CheckBox chk;

    public string CreatedPath;
    public string TopLevelName;
    public bool OpenAfter;

    int S(double v) { return (int)Math.Round(v * scale); }

    public NewFileForm(string folder)
    {
        this.folder = folder;
        cursorAtStart = Cursor.Position;
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;

        Color gray = Color.FromArgb(110, 110, 110);
        int boxWidth = S(400);

        Text            = "Nowy plik";
        Font            = new Font("Segoe UI", 10f);
        AutoScaleMode   = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox     = false;
        MinimizeBox     = false;
        ShowIcon        = false;
        ShowInTaskbar   = true;
        TopMost         = true;
        StartPosition   = FormStartPosition.Manual;
        AutoSize        = true;
        AutoSizeMode    = AutoSizeMode.GrowAndShrink;
        Padding         = new Padding(S(10));

        TableLayoutPanel layout = new TableLayoutPanel();
        layout.AutoSize     = true;
        layout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        layout.ColumnCount  = 1;
        layout.Dock         = DockStyle.Fill;

        Label lblFolder = new Label();
        lblFolder.Text         = "W folderze:  " + folder;
        lblFolder.ForeColor    = gray;
        lblFolder.AutoSize     = false;
        lblFolder.AutoEllipsis = true;
        lblFolder.Width        = boxWidth;
        lblFolder.Height       = Font.Height + S(4);
        lblFolder.Margin       = new Padding(0, 0, 0, S(6));

        Label lblName = new Label();
        lblName.Text     = "Nazwa pliku z rozszerzeniem:";
        lblName.AutoSize = true;
        lblName.Margin   = new Padding(0, 0, 0, S(3));

        tb = new TextBox();
        tb.Width  = boxWidth;
        tb.Margin = new Padding(0);
        tb.TextChanged += delegate { lblErr.Text = ""; };

        lblErr = new Label();
        lblErr.ForeColor   = Color.FromArgb(196, 30, 30);
        lblErr.AutoSize    = true;
        lblErr.MaximumSize = new Size(boxWidth, 0);
        lblErr.Margin      = new Padding(0, S(4), 0, 0);

        Label lblHint = new Label();
        lblHint.Text      = "np.  config.yml    .env    Dockerfile    src/app.py  (utworzy też folder)";
        lblHint.ForeColor = gray;
        lblHint.AutoSize  = true;
        lblHint.Margin    = new Padding(0, S(4), 0, S(10));

        TableLayoutPanel bottom = new TableLayoutPanel();
        bottom.AutoSize    = true;
        bottom.ColumnCount = 3;
        bottom.MinimumSize = new Size(boxWidth, 0);
        bottom.Margin      = new Padding(0);
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        chk = new CheckBox();
        chk.Text     = "Otwórz po utworzeniu";
        chk.AutoSize = true;
        chk.Anchor   = AnchorStyles.Left;
        chk.Checked  = LoadOpenAfter();

        Button btnOk = new Button();
        btnOk.Text        = "Utwórz";
        btnOk.AutoSize    = true;
        btnOk.MinimumSize = new Size(S(88), 0);
        btnOk.Click      += OnCreate;

        Button btnCancel = new Button();
        btnCancel.Text         = "Anuluj";
        btnCancel.AutoSize     = true;
        btnCancel.MinimumSize  = new Size(S(88), 0);
        btnCancel.DialogResult = DialogResult.Cancel;

        bottom.Controls.Add(chk, 0, 0);
        bottom.Controls.Add(btnOk, 1, 0);
        bottom.Controls.Add(btnCancel, 2, 0);

        layout.Controls.Add(lblFolder);
        layout.Controls.Add(lblName);
        layout.Controls.Add(tb);
        layout.Controls.Add(lblErr);
        layout.Controls.Add(lblHint);
        layout.Controls.Add(bottom);
        Controls.Add(layout);

        AcceptButton = btnOk;
        CancelButton = btnCancel;
    }

    // Okno na środku ekranu, na którym jest kursor
    void CenterOnScreen()
    {
        Rectangle wa = Screen.FromPoint(cursorAtStart).WorkingArea;
        int x = wa.Left + (wa.Width  - Width)  / 2;
        int y = wa.Top  + (wa.Height - Height) / 2;
        Location = new Point(Math.Max(wa.Left, x), Math.Max(wa.Top, y));
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        PerformLayout();      // najpierw ustal ostateczny rozmiar okna
        CenterOnScreen();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        CenterOnScreen();     // na wypadek, gdyby rozmiar zmienił się przy pokazywaniu
        ForceForeground();
        Activate();
        tb.Focus();
    }

    // Gdyby Windows nie oddał fokusu od razu – bez symulowania klawiszy
    void ForceForeground()
    {
        IntPtr fg = GetForegroundWindow();
        if (fg == Handle) return;
        uint me = GetCurrentThreadId();
        uint other = fg == IntPtr.Zero ? 0 : GetWindowThreadProcessId(fg, IntPtr.Zero);
        if (other != 0 && other != me)
        {
            AttachThreadInput(me, other, true);
            BringWindowToTop(Handle);
            SetForegroundWindow(Handle);
            AttachThreadInput(me, other, false);
        }
        else
        {
            SetForegroundWindow(Handle);
        }
    }

    void OnCreate(object sender, EventArgs e)
    {
        string name = tb.Text.Trim().Trim('"').Trim();
        string msg = Validate(name);
        if (msg != null) { lblErr.Text = msg; tb.Focus(); return; }

        string rel  = name.Replace('/', '\\');
        string full = Path.Combine(folder, rel);
        if (File.Exists(full) || Directory.Exists(full))
        {
            lblErr.Text = "Plik lub folder o tej nazwie już tu istnieje.";
            tb.Focus(); tb.SelectAll();
            return;
        }
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            using (new FileStream(full, FileMode.CreateNew)) { }
        }
        catch (Exception ex)
        {
            lblErr.Text = "Nie udało się utworzyć pliku: " + ex.Message;
            return;
        }

        SaveOpenAfter(chk.Checked);
        CreatedPath  = full;
        TopLevelName = rel.Split('\\')[0];
        OpenAfter    = chk.Checked;
        Close();
    }

    static string Validate(string name)
    {
        if (name.Length == 0) return "Wpisz nazwę pliku, np. config.yml";
        if (name.StartsWith("/") || name.StartsWith("\\") || Regex.IsMatch(name, "^[A-Za-z]:"))
            return "Podaj samą nazwę (lub ścieżkę względną, np. src/app.py).";

        char[] invalid = Path.GetInvalidFileNameChars();
        foreach (string part in name.Split('/', '\\'))
        {
            if (part.Length == 0)              return "Nazwa nie może kończyć się ukośnikiem ani zawierać \"//\".";
            if (part == "." || part == "..")   return "Nie można używać \".\" ani \"..\" jako nazwy folderu.";
            if (part.IndexOfAny(invalid) >= 0) return "Niedozwolony znak. Windows nie pozwala na:  : * ? \" < > |";
            if (part.EndsWith(".") || part.EndsWith(" "))
                return "Nazwa nie może kończyć się kropką ani spacją: \"" + part + "\"";
            if (Reserved.IsMatch(part))        return "\"" + part + "\" to nazwa zarezerwowana przez Windows.";
        }
        return null;
    }

    static bool LoadOpenAfter()
    {
        try
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RegKey))
            {
                if (k == null) return false;
                object v = k.GetValue("OpenAfter");
                return v is int && (int)v != 0;
            }
        }
        catch { return false; }
    }

    static void SaveOpenAfter(bool value)
    {
        try
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RegKey))
                k.SetValue("OpenAfter", value ? 1 : 0, RegistryValueKind.DWord);
        }
        catch { }
    }
}

// Zaznacza nowy plik w otwartym oknie Eksploratora pokazującym ten folder
static class ExplorerHelper
{
    public static void Select(string folder, string leaf)
    {
        try
        {
            Type t = Type.GetTypeFromProgID("Shell.Application");
            dynamic shell = Activator.CreateInstance(t);
            dynamic windows = shell.Windows();
            int count = windows.Count;
            string want = folder.TrimEnd('\\');

            for (int i = 0; i < count; i++)
            {
                try
                {
                    dynamic w = windows.Item(i);
                    if (w == null) continue;
                    dynamic doc = w.Document;
                    string p = doc.Folder.Self.Path;
                    if (p == null || !string.Equals(p.TrimEnd('\\'), want, StringComparison.OrdinalIgnoreCase)) continue;

                    dynamic item = doc.Folder.ParseName(leaf);
                    if (item == null) continue;
                    string itemPath = item.Path;

                    for (int attempt = 0; attempt < 8; attempt++)
                    {
                        Thread.Sleep(100);
                        doc.SelectItem(item, 29);   // zaznacz + odznacz resztę + pokaż + fokus
                        dynamic sel = doc.SelectedItems();
                        int selCount = sel.Count;
                        if (selCount == 1)
                        {
                            string selPath = sel.Item(0).Path;
                            if (string.Equals(selPath, itemPath, StringComparison.OrdinalIgnoreCase)) break;
                        }
                    }
                }
                catch { }
            }
        }
        catch { }
    }
}

static class Opener
{
    public static void Open(string path)
    {
        try { Process.Start(path); }
        catch
        {
            // Brak programu skojarzonego z tym rozszerzeniem – pokaż okno "Otwórz za pomocą"
            try { Process.Start("rundll32.exe", "shell32.dll,OpenAs_RunDLL " + path); } catch { }
        }
    }
}
