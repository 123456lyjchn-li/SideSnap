using System.Runtime.InteropServices;

namespace SideSnap;

internal sealed class HotkeyWindow : NativeWindow, IDisposable
{
    private const int WmHotkey = 0x0312;
    private const uint Modifiers = 0x0001 | 0x0002 | 0x4000; // Alt + Ctrl + NoRepeat
    private readonly List<int> registered = [];
    public event Action<int>? Pressed;
    public List<string> Failed { get; } = [];

    public HotkeyWindow()
    {
        CreateHandle(new CreateParams { Caption = "SideSnapHotkeys" });
        Register(1, Keys.A, "Ctrl + Alt + A（区域截图）");
        Register(2, Keys.F, "Ctrl + Alt + F（全屏截图）");
        Register(3, Keys.S, "Ctrl + Alt + S（设置）");
    }

    private void Register(int id, Keys key, string label)
    {
        if (RegisterHotKey(Handle, id, Modifiers, (uint)key)) registered.Add(id);
        else Failed.Add(label);
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == WmHotkey) Pressed?.Invoke(message.WParam.ToInt32());
        base.WndProc(ref message);
    }

    public void Dispose()
    {
        foreach (int id in registered) UnregisterHotKey(Handle, id);
        DestroyHandle();
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
