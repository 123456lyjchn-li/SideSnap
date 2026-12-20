using System.Drawing;
using System.Text.Json;
using SideSnap;

int passed = 0;
void Check(string name, bool condition)
{
    if (!condition) throw new Exception("FAIL: " + name);
    Console.WriteLine("PASS: " + name);
    passed++;
}
var bounds = new Rectangle(0, 0, 1920, 1080);
Check("正向拖选", SelectionGeometry.Between(new(10, 20), new(210, 120), bounds) == new Rectangle(10, 20, 200, 100));
Check("反向拖选", SelectionGeometry.Between(new(210, 120), new(10, 20), bounds) == new Rectangle(10, 20, 200, 100));
Check("越界拖选", SelectionGeometry.Between(new(-20, -50), new(2100, 1300), bounds) == bounds);
Check("左侧负坐标显示器", SelectionGeometry.Between(new(-1800, -200), new(-1400, 100), new(-1920, -400, 3840, 1480)) == new Rectangle(-1800, -200, 400, 300));
Check("零面积拒绝", !SelectionGeometry.IsUsable(SelectionGeometry.Between(new(10, 10), new(10, 10), bounds)));
Check("单像素拒绝", !SelectionGeometry.IsUsable(new(0, 0, 1, 50)));
Check("最小合法区域", SelectionGeometry.IsUsable(new(0, 0, 2, 2)));
Check("鼠标越界钳制", SelectionGeometry.Clamp(new(-20, 1400), bounds) == new Point(0, 1080));
Check("右下边缘像素", SelectionGeometry.Between(new(1900, 1060), new(1920, 1080), bounds) == new Rectangle(1900, 1060, 20, 20));
Check("高分屏物理像素", SelectionGeometry.Between(new(100, 200), new(5100, 2800), new(0, 0, 7680, 4320)).Size == new Size(5000, 2600));
var invalid = new AppSettings { SaveDirectory = " ", Format = "GIF" };
invalid.Normalize();
Check("无效格式回退 PNG", invalid.Format == "PNG");
Check("空路径恢复默认", !string.IsNullOrWhiteSpace(invalid.SaveDirectory) && invalid.SaveDirectory.EndsWith("SideSnap"));
var valid = new AppSettings { SaveDirectory = Path.Combine(Path.GetTempPath(), "截图测试"), Format = "JPEG", AskWhereToSave = true, CopyToClipboard = false, ShowNotification = false };
valid.Normalize();
Check("JPEG 设置保留", valid.Format == "JPEG");
var restored = JsonSerializer.Deserialize<AppSettings>(JsonSerializer.Serialize(valid))!;
Check("路径与开关序列化", restored.SaveDirectory == valid.SaveDirectory && restored.AskWhereToSave && !restored.CopyToClipboard && !restored.ShowNotification);
Check("默认格式与复制", new AppSettings().Format == "PNG" && new AppSettings().CopyToClipboard);
Check("配置位于本地用户目录", AppSettings.ConfigPath.EndsWith(Path.Combine("SideSnap", "settings.json")));
Console.WriteLine($"\nAll {passed} tests passed.");
