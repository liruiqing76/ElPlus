using System.Drawing;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

public class ElClientEnhancementTests
{
    [Fact]
    public void SearchBox_ShouldRaiseSearch()
    {
        WinFormsTestHost.Run(() =>
        {
            var box = new ElSearchBox();
            string? text = null;
            box.Search += (_, t) => text = t;
            using var form = WinFormsTestHost.ShowOffscreen(box);
            box.Text = "abc";
            box.RaiseSearch();
            Assert.Equal("abc", text);
        });
    }

    [Fact]
    public void PathPicker_ShouldSetPath()
    {
        WinFormsTestHost.Run(() =>
        {
            var picker = new ElPathPicker { Path = "C:/tmp/a.txt" };
            using var form = WinFormsTestHost.ShowOffscreen(picker);
            Assert.Equal("C:/tmp/a.txt", picker.Path);
        });
    }

    [Fact]
    public void ListBox_ShouldSelectItem()
    {
        WinFormsTestHost.Run(() =>
        {
            var list = new ElListBox();
            list.Items.Add("A");
            list.Items.Add("B");
            using var form = WinFormsTestHost.ShowOffscreen(list);
            list.SelectedIndex = 1;
            Assert.Equal("B", list.SelectedItem);
        });
    }

    [Fact]
    public void ListBox_EmptyState_ShouldShowOverlayAndFollowLocale()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinLocale.Reset();
                var list = new ElListBox();
                using var form = WinFormsTestHost.ShowOffscreen(list);
                Assert.True(list.EmptyStateVisible);
                Assert.Equal("暂无数据", list.EmptyStateText);

                list.Items.Add("A");
                WinFormsTestHost.DoEvents();
                Assert.False(list.EmptyStateVisible);

                list.Items.Clear();
                WinFormsTestHost.DoEvents();
                Assert.True(list.EmptyStateVisible);

                ElWinLocale.Apply(ElWinLocale.EnUS);
                Assert.Equal("No Data", list.EmptyStateText);
                Assert.Equal("No Data", list.EmptyText);
            }
            finally
            {
                ElWinLocale.Reset();
            }
        });
    }

    [Fact]
    public void ModelPicker_Title_ShouldSyncAccessibleName()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinLocale.Reset();
                using var picker = new ElModelPicker();
                Assert.Equal("选择模型", picker.Title);
                Assert.Equal("选择模型", picker.AccessibleName);
                picker.Title = "模型选择";
                Assert.Equal("模型选择", picker.AccessibleName);
                ElWinLocale.Apply(ElWinLocale.EnUS);
                Assert.Equal("Select model", picker.Placeholder);
            }
            finally
            {
                ElWinLocale.Reset();
            }
        });
    }

    [Fact]
    public void ToolBarAndStatusBar_ShouldRender()
    {
        WinFormsTestHost.Run(() =>
        {
            var tool = new ElToolBar();
            tool.Controls.Add(new ElButton { Text = "Run" });
            var status = new ElStatusBar();
            status.Controls.Add(new Label { Text = "Ready" });
            using var form = WinFormsTestHost.ShowOffscreen(tool);
            using var bmp = new Bitmap(tool.Width, tool.Height);
            tool.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
            using var bmp2 = new Bitmap(status.Width, status.Height);
            status.DrawToBitmap(bmp2, new Rectangle(0, 0, bmp2.Width, bmp2.Height));

            var theme = ElWinThemeManager.Current;
            Assert.Equal(theme.Color("BgBase"), tool.BackColor);
            Assert.Equal(theme.Color("FillLight"), status.BackColor);
            Assert.Equal((int)Math.Round(theme.Scalar(ElTokenKeys.ControlHeightLarge) * (tool.DeviceDpi / 96f)), tool.Height);
            Assert.Equal((int)Math.Round(theme.Scalar(ElTokenKeys.ControlHeightSmall) * (status.DeviceDpi / 96f)), status.Height);

            ElWinThemeManager.Apply("Dark");
            Assert.Equal(ElWinThemeManager.Current.Color("BgBase"), tool.BackColor);
            Assert.Equal(ElWinThemeManager.Current.Color("FillLight"), status.BackColor);
            ElWinThemeManager.Reset();
        });
    }

    [Fact]
    public void SidePanel_CloseShouldHide()
    {
        WinFormsTestHost.Run(() =>
        {
            var panel = new ElSidePanel { Title = "信息", Closable = true, Width = 240, Height = 120 };
            var closed = false;
            panel.Closed += (_, _) => closed = true;
            using var form = WinFormsTestHost.ShowOffscreen(panel);
            Assert.False(panel.TryCloseAt(Point.Empty));
            var bounds = panel.CloseBounds;
            Assert.False(bounds.IsEmpty);
            var center = new Point(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
            Assert.True(panel.TryCloseAt(center));
            Assert.False(panel.Visible);
            Assert.True(closed);
        });
    }

    [Fact]
    public void NotificationCenter_ShouldAddAndClear()
    {
        WinFormsTestHost.Run(() =>
        {
            var center = new ElNotificationCenter();
            center.Add(new ElNotificationItem { Title = "t", Message = "m" });
            Assert.Single(center.Items);
            center.MarkAllRead();
            Assert.True(center.Items[0].IsRead);
            center.ClearItems();
            Assert.Empty(center.Items);
        });
    }

    [Fact]
    public void CommandPalette_ShouldFilterAndExecute()
    {
        WinFormsTestHost.Run(() =>
        {
            var palette = new ElCommandPalette();
            palette.Items.Add(new ElCommandPaletteItem { Title = "Open" });
            palette.Items.Add(new ElCommandPaletteItem { Title = "Save" });
            ElCommandPaletteItem? executed = null;
            palette.Executed += (_, item) => executed = item;
            using var form = WinFormsTestHost.ShowOffscreen(palette);
            palette.Query = "Sav";
            palette.Open();
            WinFormsTestHost.DoEvents();
            palette.ExecuteSelected();
            Assert.NotNull(executed);
            Assert.Equal("Save", executed!.Title);
        });
    }

    [Fact]
    public void CommandPalette_ShouldGroupNavigateRememberAndToggleHotKey()
    {
        WinFormsTestHost.Run(() =>
        {
            var palette = new ElCommandPalette { RecentLimit = 2 };
            Assert.Equal(Keys.Control | Keys.K, palette.HotKey);
            Assert.True(palette.HotKeyEnabled);
            Assert.Equal(5, new ElCommandPalette().RecentLimit);
            var a = new ElCommandPaletteItem { Title = "打开设置", Group = "应用", Shortcut = "Ctrl+," };
            var b = new ElCommandPaletteItem { Title = "新建会话", Group = "文件", Description = "新建" };
            var c = new ElCommandPaletteItem { Title = "搜索文件", Group = "文件" };
            var d = new ElCommandPaletteItem { Title = "关于" };
            palette.Items.Add(a);
            palette.Items.Add(b);
            palette.Items.Add(c);
            palette.Items.Add(d);
            using var form = WinFormsTestHost.ShowOffscreen(palette);
            Assert.True(form.KeyPreview);

            palette.Open();
            WinFormsTestHost.DoEvents();

            // 行：应用头、a、文件头、b、c、其他头、d
            Assert.Equal(7, palette.DisplayRows.Count);
            Assert.Contains(palette.DisplayRows, r => r.IsHeader && r.Group == "应用");
            Assert.Equal(1, palette.SelectedIndex);
            palette.MoveSelection(1);
            Assert.Equal(3, palette.SelectedIndex);
            palette.MoveSelectionToLast();
            Assert.Equal(6, palette.SelectedIndex);
            palette.MoveSelection(5);
            Assert.Equal(6, palette.SelectedIndex);
            palette.MoveSelectionToFirst();
            Assert.Equal(1, palette.SelectedIndex);

            // 过滤命中分组与描述
            palette.Query = "文件";
            Assert.Equal(3, palette.DisplayRows.Count);
            Assert.All(palette.DisplayRows.Where(r => !r.IsHeader), r => Assert.Equal("文件", r.Group));
            palette.Query = "新建";
            Assert.Equal("新建会话", Assert.Single(palette.DisplayRows, r => !r.IsHeader).Item!.Title);
            palette.Query = "不存在";
            Assert.Empty(palette.DisplayRows);
            palette.Query = string.Empty;
            WinFormsTestHost.DoEvents();
            Assert.Equal(7, palette.DisplayRows.Count);

            // 快捷键开关
            palette.ClosePanel();
            Assert.False(palette.Visible);
            Assert.True(palette.HandleHotKey(Keys.Control | Keys.K));
            Assert.True(palette.Visible);
            palette.HotKeyEnabled = false;
            Assert.False(palette.HandleHotKey(Keys.Control | Keys.K));
            palette.HotKeyEnabled = true;
            Assert.True(palette.HandleHotKey(Keys.Control | Keys.K));
            Assert.False(palette.Visible);
            Assert.False(palette.HandleHotKey(Keys.Control | Keys.J));

            // 执行选中项并记录最近使用
            palette.Open();
            palette.MoveSelectionToFirst();
            var selected = palette.DisplayRows[palette.SelectedIndex].Item!;
            ElCommandPaletteItem? executed = null;
            palette.Executed += (_, item) => executed = item;
            palette.ExecuteSelected();
            Assert.Same(selected, executed);
            Assert.Single(palette.RecentItems);
            Assert.Equal(selected, palette.RecentItems[0]);

            // 最近使用置顶展示，上限裁剪
            palette.RecentLimit = 1;
            palette.Query = "搜索";
            palette.Open();
            palette.ExecuteSelected();
            Assert.Equal("搜索文件", palette.RecentItems[0].Title);
            Assert.Single(palette.RecentItems);
            palette.Query = string.Empty;
            palette.Open();
            Assert.True(palette.DisplayRows[0].IsHeader);
            Assert.True(palette.DisplayRows[1].IsRecent);

            palette.ClearRecent();
            Assert.Empty(palette.RecentItems);
        });
    }

    [Fact]
    public void Wizard_ShouldNavigate()
    {
        WinFormsTestHost.Run(() =>
        {
            var wizard = new ElWizard();
            wizard.AddPage(new Panel());
            wizard.AddPage(new Panel());
            using var form = WinFormsTestHost.ShowOffscreen(wizard);
            Assert.Equal(0, wizard.SelectedIndex);
            // 触发“下一步”按钮点击
            var next = wizard.Controls.OfType<Panel>().SelectMany(p => p.Controls.OfType<ElButton>()).FirstOrDefault(b => b.Text == "下一步" || b.Text == "完成");
            Assert.NotNull(next);
            next!.PerformClick();
            Assert.Equal(1, wizard.SelectedIndex);
        });
    }

    [Fact]
    public void ImageCropper_ShouldCrop()
    {
        WinFormsTestHost.Run(() =>
        {
            using var bmp = new Bitmap(100, 80);
            var cropper = new ElImageCropper { Source = bmp, CropRect = new Rectangle(10, 10, 30, 20) };
            using var result = cropper.Crop();
            Assert.NotNull(result);
            Assert.Equal(30, result!.Width);
            Assert.Equal(20, result.Height);
        });
    }

    [Fact]
    public void ImageCropper_ShouldSupportMoveResizeAspectZoomAndPan()
    {
        WinFormsTestHost.Run(() =>
        {
            using var bmp = new Bitmap(100, 80);
            var cropper = new ElImageCropper { Source = bmp, CropRect = new Rectangle(10, 10, 40, 40) };
            using var form = WinFormsTestHost.ShowOffscreen(cropper);
            Assert.Equal(0d, cropper.AspectRatio);
            Assert.Equal(1d, cropper.Zoom);
            cropper.AspectRatio = -1d;
            Assert.Equal(0d, cropper.AspectRatio);
            cropper.AspectRatio = double.NaN;
            Assert.Equal(0d, cropper.AspectRatio);
            cropper.Zoom = 0d;
            Assert.Equal(1d, cropper.Zoom);
            cropper.Zoom = 99d;
            Assert.Equal(8d, cropper.Zoom);
            cropper.Zoom = 1d;

            var img = cropper.GetImageRect();
            var disp = cropper.GetCropDisplayRect();
            var sx = img.Width / 100d;
            var sy = img.Height / 80d;
            var center = new Point((disp.Left + disp.Right) / 2, (disp.Top + disp.Bottom) / 2);
            Assert.Equal(ElWinCropHandle.Move, cropper.HitTestHandle(center));
            Assert.Equal(ElWinCropHandle.NW, cropper.HitTestHandle(new Point(disp.Left, disp.Top)));
            Assert.Equal(ElWinCropHandle.NE, cropper.HitTestHandle(new Point(disp.Right, disp.Top)));
            Assert.Equal(ElWinCropHandle.SW, cropper.HitTestHandle(new Point(disp.Left, disp.Bottom)));
            Assert.Equal(ElWinCropHandle.SE, cropper.HitTestHandle(new Point(disp.Right, disp.Bottom)));
            Assert.Equal(ElWinCropHandle.N, cropper.HitTestHandle(new Point(center.X, disp.Top)));
            Assert.Equal(ElWinCropHandle.S, cropper.HitTestHandle(new Point(center.X, disp.Bottom)));
            Assert.Equal(ElWinCropHandle.W, cropper.HitTestHandle(new Point(disp.Left, center.Y)));
            Assert.Equal(ElWinCropHandle.E, cropper.HitTestHandle(new Point(disp.Right, center.Y)));
            Assert.Equal(ElWinCropHandle.None, cropper.HitTestHandle(new Point(cropper.Width - 1, cropper.Height - 1)));

            cropper.BeginInteraction(ElWinCropHandle.Move, center);
            cropper.UpdateInteraction(new Point(center.X + 20, center.Y + 10));
            cropper.EndInteraction();
            Assert.Equal(10 + (int)Math.Round(20 / sx), cropper.CropRect.X);
            Assert.Equal(10 + (int)Math.Round(10 / sy), cropper.CropRect.Y);
            Assert.Equal(40, cropper.CropRect.Width);
            Assert.Equal(40, cropper.CropRect.Height);

            cropper.CropRect = new Rectangle(10, 10, 40, 40);
            var se = new Point(disp.Right, disp.Bottom);
            cropper.BeginInteraction(ElWinCropHandle.SE, se);
            cropper.UpdateInteraction(new Point(se.X + 10, se.Y + 10));
            cropper.EndInteraction();
            Assert.Equal(40 + (int)Math.Round(10 / sx), cropper.CropRect.Width);
            Assert.Equal(40 + (int)Math.Round(10 / sy), cropper.CropRect.Height);
            Assert.Equal(10, cropper.CropRect.X);
            Assert.Equal(10, cropper.CropRect.Y);

            cropper.AspectRatio = 0d;
            cropper.CropRect = new Rectangle(10, 10, 40, 40);
            cropper.AspectRatio = 2d;
            Assert.Equal(40, cropper.CropRect.Width);
            Assert.Equal(20, cropper.CropRect.Height);
            Assert.Equal(10, cropper.CropRect.X);
            Assert.Equal(20, cropper.CropRect.Y);
            Assert.Equal(2d, cropper.CropRect.Width / (double)cropper.CropRect.Height, 2);

            var ratioDisp = cropper.GetCropDisplayRect();
            cropper.BeginInteraction(ElWinCropHandle.SE, new Point(ratioDisp.Right, ratioDisp.Bottom));
            cropper.UpdateInteraction(new Point(ratioDisp.Right + 20, ratioDisp.Bottom));
            cropper.EndInteraction();
            Assert.True(cropper.CropRect.Width > 40);
            Assert.Equal(10, cropper.CropRect.X);
            Assert.Equal(20, cropper.CropRect.Y);
            Assert.Equal(2d, cropper.CropRect.Width / (double)cropper.CropRect.Height, 1);

            // 缩放与平移
            cropper.Zoom = 2d;
            var zoomed = cropper.GetImageRect();
            Assert.Equal(img.Width * 2d, zoomed.Width, 0);
            Assert.Equal(img.Height * 2d, zoomed.Height, 0);
            cropper.BeginInteraction(ElWinCropHandle.Pan, new Point(100, 100));
            cropper.UpdateInteraction(new Point(70, 100));
            cropper.EndInteraction();
            var panned = cropper.GetImageRect();
            Assert.Equal(zoomed.X - 30d, panned.X, 0);
            cropper.Zoom = 1d;
            Assert.Equal(img.X, cropper.GetImageRect().X);
        });
    }
}
