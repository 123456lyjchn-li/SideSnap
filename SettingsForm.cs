using System.Diagnostics;

namespace SideSnap;

internal sealed class SettingsForm : Form
{
    private readonly TextBox directory = new() { Dock = DockStyle.Fill };
    private readonly ComboBox format = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 190 };
    private readonly CheckBox ask = new() { Text = "每次截图后询问保存位置", AutoSize = true };
    private readonly CheckBox clipboard = new() { Text = "保存后同时复制图片到剪贴板", AutoSize = true };
    private readonly CheckBox notification = new() { Text = "保存成功后显示通知", AutoSize = true };
    private readonly Label status = new() { AutoSize = true, ForeColor = Color.FromArgb(34, 100, 62) };
    public event Action<AppSettings>? Saved;

    public SettingsForm(Icon icon)
    {
        Text = "SideSnap · 截图设置";
        Icon = icon;
        Font = new Font("Microsoft YaHei UI", 10f);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(620, 440);
        MinimumSize = new Size(620, 440);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24, 18, 24, 12), ColumnCount = 1, RowCount = 10 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 10; i++) layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(layout);
        layout.Controls.Add(new Label { Text = "SideSnap  轻巧截图，随手保存", Font = new Font(Font.FontFamily, 16f, FontStyle.Bold), AutoSize = true, Margin = new Padding(0, 0, 0, 8) });
        layout.Controls.Add(new Label { Text = "关闭此窗口后仍在右下角托盘运行；退出请使用托盘菜单。", AutoSize = true, Margin = new Padding(0, 0, 0, 18), ForeColor = Color.DimGray });
        layout.Controls.Add(new Label { Text = "默认保存文件夹", AutoSize = true });
        var folderRow = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Margin = new Padding(0, 3, 0, 12) };
        folderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        folderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 98));
        var browse = new Button { Text = "选择…", Dock = DockStyle.Fill, AutoSize = true, Margin = new Padding(8, 0, 0, 0) };
        browse.Click += (_, _) => Browse();
        folderRow.Controls.Add(directory, 0, 0);
        folderRow.Controls.Add(browse, 1, 0);
        layout.Controls.Add(folderRow);
        var formatRow = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Margin = new Padding(0, 0, 0, 10) };
        formatRow.Controls.Add(new Label { Text = "图片格式", AutoSize = true, Margin = new Padding(0, 5, 12, 0) });
        format.Items.AddRange(["PNG（无损，推荐）", "JPEG（体积较小）"]);
        formatRow.Controls.Add(format);
        layout.Controls.Add(formatRow);
        var options = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = new Padding(0, 0, 0, 12) };
        options.Controls.Add(ask);
        options.Controls.Add(clipboard);
        options.Controls.Add(notification);
        layout.Controls.Add(options);
        layout.Controls.Add(new Label { Text = "快捷键：Ctrl + Alt + A 区域截图   ·   Ctrl + Alt + F 当前屏幕\nCtrl + Alt + S 打开设置   ·   托盘双击开始区域截图", AutoSize = true, Margin = new Padding(0, 0, 0, 14), ForeColor = Color.DimGray });
        var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, Margin = new Padding(0) };
        var save = new Button { Text = "保存设置", AutoSize = true, Height = 34, BackColor = Color.FromArgb(231, 242, 255), Margin = new Padding(0, 0, 8, 0) };
        save.Click += (_, _) => SaveSettings();
        var open = new Button { Text = "打开保存文件夹", AutoSize = true, Height = 34 };
        open.Click += (_, _) => OpenFolder();
        buttons.Controls.Add(save);
        buttons.Controls.Add(open);
        layout.Controls.Add(buttons);
        layout.Controls.Add(status);
        layout.Controls.Add(new Label { Text = "本地截图 · 不联网 · 不上传图片 · 无需管理员权限", AutoSize = true, ForeColor = Color.DimGray, Margin = new Padding(0, 10, 0, 0) });
        AcceptButton = save;
        Resize += (_, _) => { if (WindowState == FormWindowState.Minimized) { Hide(); WindowState = FormWindowState.Normal; } };
    }

    public void SetValues(AppSettings settings)
    {
        directory.Text = settings.SaveDirectory;
        format.SelectedIndex = settings.Format == "JPEG" ? 1 : 0;
        ask.Checked = settings.AskWhereToSave;
        clipboard.Checked = settings.CopyToClipboard;
        notification.Checked = settings.ShowNotification;
        status.Text = "";
    }

    private void Browse()
    {
        using var dialog = new FolderBrowserDialog { Description = "选择截图保存文件夹", UseDescriptionForTitle = true, ShowNewFolderButton = true };
        if (Directory.Exists(directory.Text)) dialog.SelectedPath = directory.Text;
        if (dialog.ShowDialog(this) == DialogResult.OK) directory.Text = dialog.SelectedPath;
    }

    private void SaveSettings()
    {
        try
        {
            string input = directory.Text.Trim();
            if (string.IsNullOrWhiteSpace(input) || !Path.IsPathFullyQualified(input))
                throw new ArgumentException("请选择完整的保存路径，例如 D:\\截图。");
            string path = Path.GetFullPath(input);
            Directory.CreateDirectory(path);
            // Check write permission without touching any existing user file.
            string probe = Path.Combine(path, ".sidesnap-write-test-" + Guid.NewGuid().ToString("N"));
            using (var test = new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose)) { }
            var settings = new AppSettings
            {
                SaveDirectory = path,
                Format = format.SelectedIndex == 1 ? "JPEG" : "PNG",
                AskWhereToSave = ask.Checked,
                CopyToClipboard = clipboard.Checked,
                ShowNotification = notification.Checked
            };
            settings.Save();
            Saved?.Invoke(settings);
            directory.Text = path;
            status.Text = "设置已保存，可以关闭窗口。";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            MessageBox.Show(this, "无法保存设置：\n" + ex.Message, "SideSnap", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OpenFolder()
    {
        try
        {
            string path = Path.GetFullPath(directory.Text.Trim());
            Directory.CreateDirectory(path);
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "无法打开文件夹：\n" + ex.Message, "SideSnap");
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); }
        base.OnFormClosing(e);
    }
}
