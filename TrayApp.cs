using System.Diagnostics;
using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;

namespace SideSnap;

internal sealed class TrayApp : ApplicationContext
{
    private readonly NotifyIcon tray;
    private readonly ContextMenuStrip menu;
    private readonly Icon icon;
    private readonly HotkeyWindow hotkeys;
    private readonly System.Windows.Forms.Timer welcome;
    private AppSettings settings;
    private SettingsForm? settingsForm;
    private bool capturing;
    private string? lastSaved;
    private bool exiting;
    private readonly string? loadWarning;

    public TrayApp()
    {
        bool firstRun = !File.Exists(AppSettings.ConfigPath);
        settings = AppSettings.Load(out loadWarning);
        using var resource = Assembly.GetExecutingAssembly().GetManifestResourceStream("SideSnap.Assets.SideSnap.ico.b64")!;
        using var reader = new StreamReader(resource);
        using var stream = new MemoryStream(Convert.FromBase64String(reader.ReadToEnd()));
        using var original = new Icon(stream);
        icon = (Icon)original.Clone();
        menu = new ContextMenuStrip();
        Add("区域截图     Ctrl + Alt + A", async () => await CaptureAsync(true, false));
        Add("当前屏幕     Ctrl + Alt + F", async () => await CaptureAsync(false, false));
        Add("所有显示器", async () => await CaptureAsync(false, true));
        menu.Items.Add(new ToolStripSeparator());
        Add("设置 / 保存位置     Ctrl + Alt + S", ShowSettings);
        Add("打开截图文件夹", OpenFolder);
        Add("打开最近一张截图", OpenLast);
        menu.Items.Add(new ToolStripSeparator());
        Add("使用说明", () => MessageBox.Show("SideSnap v1.0.0\n\n双击托盘图标，或 Ctrl + Alt + A：拖选区域。\n松开鼠标后按 Enter 或点“保存”。\nEsc 或鼠标右键取消；重新拖动可重选范围。\nCtrl + Alt + F：截取鼠标所在显示器。\nCtrl + Alt + S：修改保存文件夹与格式。\n\n默认：图片\\SideSnap，保存为 PNG。\n支持多显示器、JPEG、剪贴板及每次另存为。\n关闭设置窗口不会退出；退出请使用托盘菜单。\n软件只在你主动操作时截图，不联网、不上传。", "SideSnap · 使用说明", MessageBoxButtons.OK, MessageBoxIcon.Information));
        Add("退出 SideSnap", ExitThread);
        tray = new NotifyIcon { Icon = icon, Text = "SideSnap · 双击区域截图", ContextMenuStrip = menu, Visible = true };
        tray.MouseDoubleClick += async (_, e) => { if (e.Button == MouseButtons.Left) await CaptureAsync(true, false); };
        tray.BalloonTipClicked += (_, _) => OpenLast();
        hotkeys = new HotkeyWindow();
        hotkeys.Pressed += async id =>
        {
            if (id == 1) await CaptureAsync(true, false);
            else if (id == 2) await CaptureAsync(false, false);
            else if (id == 3) ShowSettings();
        };
        welcome = new System.Windows.Forms.Timer { Interval = 700 };
        welcome.Tick += (_, _) =>
        {
            welcome.Stop();
            if (firstRun) ShowSettings();
            if (loadWarning != null) MessageBox.Show(loadWarning, "SideSnap · 设置提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            if (hotkeys.Failed.Count > 0)
                MessageBox.Show("以下快捷键被其他软件占用：\n" + string.Join("\n", hotkeys.Failed) + "\n\n仍可通过托盘菜单截图。", "SideSnap · 快捷键提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            tray.ShowBalloonTip(3000, "SideSnap 已启动", "双击图标开始截图；图标可能在右下角 ^ 隐藏图标中。", ToolTipIcon.Info);
        };
        welcome.Start();
    }

    private void Add(string label, Action action) => menu.Items.Add(label, null, (_, _) => action());

    private void ShowSettings()
    {
        if (capturing || exiting) return;
        if (settingsForm == null || settingsForm.IsDisposed)
        {
            settingsForm = new SettingsForm(icon);
            settingsForm.Saved += value => settings = value;
        }
        if (!settingsForm.Visible) settingsForm.SetValues(settings);
        settingsForm.Show();
        settingsForm.WindowState = FormWindowState.Normal;
        settingsForm.Activate();
    }

    private async Task CaptureAsync(bool region, bool allScreens)
    {
        if (capturing || exiting) return;
        capturing = true;
        bool restoreSettings = settingsForm?.Visible == true;
        settingsForm?.Hide();
        try
        {
            // Let the tray menu and settings window disappear before freezing the desktop.
            await Task.Delay(260);
            if (exiting) return;
            Rectangle bounds = allScreens || region ? SystemInformation.VirtualScreen : Screen.FromPoint(Cursor.Position).Bounds;
            if (bounds.Width <= 0 || bounds.Height <= 0) throw new InvalidOperationException("没有可截图的显示器。");
            using var desktop = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppArgb);
            using (var graphics = Graphics.FromImage(desktop))
                graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size, CopyPixelOperation.SourceCopy);
            if (region)
            {
                using var overlay = new RegionOverlay(desktop, bounds);
                if (overlay.ShowDialog() != DialogResult.OK || exiting) return;
                using var image = desktop.Clone(overlay.SelectedRegion, PixelFormat.Format32bppArgb);
                SaveImage(image);
            }
            else SaveImage(desktop);
        }
        catch (Exception ex)
        {
            if (!exiting) MessageBox.Show("截图未完成：\n" + ex.Message + "\n\n请检查保存文件夹权限。受保护视频、UAC 安全桌面或远程会话可能无法截取。", "SideSnap", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            capturing = false;
            if (restoreSettings && !exiting && settingsForm is { IsDisposed: false }) { settingsForm.Show(); settingsForm.Activate(); }
        }
    }

    private void SaveImage(Bitmap image)
    {
        bool jpeg = settings.Format == "JPEG";
        string extension = jpeg ? ".jpg" : ".png";
        string filename = "SideSnap_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + "_" + Guid.NewGuid().ToString("N")[..6] + extension;
        string destination;
        bool explicitlyChosen = false;
        if (settings.AskWhereToSave)
        {
            using var dialog = new SaveFileDialog
            {
                Title = "保存截图",
                FileName = filename,
                Filter = "PNG 图片 (*.png)|*.png|JPEG 图片 (*.jpg;*.jpeg)|*.jpg;*.jpeg",
                FilterIndex = jpeg ? 2 : 1,
                AddExtension = true,
                DefaultExt = jpeg ? "jpg" : "png",
                OverwritePrompt = true,
                RestoreDirectory = true
            };
            if (Directory.Exists(settings.SaveDirectory)) dialog.InitialDirectory = settings.SaveDirectory;
            if (dialog.ShowDialog() != DialogResult.OK) return;
            destination = dialog.FileName;
            string chosenExtension = Path.GetExtension(destination).ToLowerInvariant();
            if (chosenExtension is not (".png" or ".jpg" or ".jpeg"))
                throw new ArgumentException("请选择 .png 或 .jpg / .jpeg 扩展名。");
            jpeg = chosenExtension != ".png";
            explicitlyChosen = true;
        }
        else
        {
            Directory.CreateDirectory(settings.SaveDirectory);
            destination = Path.Combine(settings.SaveDirectory, filename);
        }
        // Write a complete temporary file before replacing any explicitly confirmed destination.
        string temp = Path.Combine(Path.GetDirectoryName(destination)!, ".sidesnap-" + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                if (jpeg)
                {
                    var codec = ImageCodecInfo.GetImageEncoders().First(x => x.FormatID == ImageFormat.Jpeg.Guid);
                    using var parameters = new EncoderParameters(1);
                    parameters.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 92L);
                    image.Save(output, codec, parameters);
                }
                else image.Save(output, ImageFormat.Png);
                output.Flush(true);
            }
            File.Move(temp, destination, explicitlyChosen);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
        lastSaved = destination;
        string? clipboardWarning = null;
        if (settings.CopyToClipboard)
        {
            try
            {
                // Persist a copy so the clipboard survives process exit.
                var data = new DataObject();
                data.SetData(DataFormats.Bitmap, true, image);
                Clipboard.SetDataObject(data, true, 5, 100);
            }
            catch (Exception ex) when (ex is ExternalException or System.Threading.ThreadStateException)
            {
                clipboardWarning = "截图已保存，但剪贴板被其他软件占用。";
            }
        }
        if (settings.ShowNotification)
            tray.ShowBalloonTip(3500, clipboardWarning ?? "截图已保存", destination + (settings.CopyToClipboard && clipboardWarning == null ? "\n已复制到剪贴板，点击通知查看。" : "\n点击通知查看。"), clipboardWarning == null ? ToolTipIcon.Info : ToolTipIcon.Warning);
        else if (clipboardWarning != null)
            MessageBox.Show(clipboardWarning + "\n" + destination, "SideSnap", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void OpenFolder()
    {
        try
        {
            Directory.CreateDirectory(settings.SaveDirectory);
            Process.Start(new ProcessStartInfo(settings.SaveDirectory) { UseShellExecute = true });
        }
        catch (Exception ex) { MessageBox.Show("无法打开保存文件夹：\n" + ex.Message, "SideSnap"); }
    }

    private void OpenLast()
    {
        if (lastSaved == null || !File.Exists(lastSaved)) { OpenFolder(); return; }
        try { Process.Start(new ProcessStartInfo(lastSaved) { UseShellExecute = true }); }
        catch (Exception ex) { MessageBox.Show("无法打开图片：\n" + ex.Message, "SideSnap"); }
    }

    protected override void ExitThreadCore()
    {
        if (exiting) return;
        exiting = true;
        welcome.Stop();
        foreach (Form form in Application.OpenForms.Cast<Form>().ToArray())
        {
            if (form is RegionOverlay) { form.DialogResult = DialogResult.Cancel; form.Close(); }
        }
        tray.Visible = false;
        settingsForm?.Dispose();
        hotkeys.Dispose();
        tray.Dispose();
        menu.Dispose();
        icon.Dispose();
        welcome.Dispose();
        base.ExitThreadCore();
    }
}
