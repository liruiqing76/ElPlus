using System.Collections.ObjectModel;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using Xunit;

namespace ElPlus.WinForms.Tests;

/// <summary>ElTransfer 的 Element Plus 语义补齐测试（对齐 WPF 同名成员与默认值）。</summary>
public class ElTransferParityTests
{
    private sealed class Person
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public bool Locked { get; set; }

        public Person? Parent { get; set; }
    }

    [Fact]
    public void Transfer_Defaults_ShouldMatchWpf()
    {
        WinFormsTestHost.Run(() =>
        {
            using var transfer = new ElTransfer();

            Assert.Null(transfer.ButtonTexts);
            Assert.Null(transfer.DisabledMemberPath);
            Assert.Null(transfer.DisplayMemberPath);
            Assert.False(transfer.Filterable);
            Assert.Null(transfer.FilterMethod);
            Assert.Equal("请输入搜索内容", transfer.FilterPlaceholder);
            Assert.Null(transfer.Format);
            Assert.Null(transfer.ItemsSource);
            Assert.Equal("列表 1", transfer.LeftTitle);
            Assert.Equal("列表 2", transfer.RightTitle);
            Assert.Equal(ElTransferTargetOrder.Original, transfer.TargetOrder);
            Assert.Null(transfer.TargetValues);
            Assert.Null(transfer.ValueMemberPath);
        });
    }

    [Fact]
    public void Transfer_ItemsSource_ShouldResolveDisplayValueDisabledAndNestedPaths()
    {
        WinFormsTestHost.Run(() =>
        {
            using var transfer = new ElTransfer
            {
                Width = 640,
                Height = 260,
                DisplayMemberPath = "Name",
                ValueMemberPath = "Id",
                DisabledMemberPath = "Locked",
            };
            var people = new List<Person>
            {
                new() { Id = 1, Name = "甲", Locked = false },
                new() { Id = 2, Name = "乙", Locked = true },
            };
            transfer.ItemsSource = people;

            Assert.Equal(2, transfer.Items.Count);
            Assert.Equal("甲", transfer.Items[0].Label);
            Assert.Equal(1, transfer.Items[0].EffectiveValue);
            Assert.False(transfer.Items[0].Disabled);
            Assert.Same(people[0], transfer.Items[0].Data);
            Assert.Equal("乙", transfer.Items[1].Label);
            Assert.Equal(2, transfer.Items[1].EffectiveValue);
            Assert.True(transfer.Items[1].Disabled);
            Assert.Equal("2/2", transfer.LeftCountText);

            transfer.DisplayMemberPath = "Parent.Name";
            people[0].Parent = new Person { Name = "父级" };
            transfer.ItemsSource = null;
            transfer.ItemsSource = people;
            Assert.Equal("父级", transfer.Items[0].Label);
        });
    }

    [Fact]
    public void Transfer_TargetValues_ShouldSyncTwoWayWithTargetKeys()
    {
        WinFormsTestHost.Run(() =>
        {
            using var transfer = new ElTransfer { Width = 640, Height = 260 };
            transfer.Items.Add(new ElOption("北京", "bj"));
            transfer.Items.Add(new ElOption("上海", "sh"));
            transfer.Items.Add(new ElOption("广州", "gz"));

            var external = new List<object?> { "bj" };
            transfer.TargetValues = external;
            Assert.Equal(new object?[] { "bj" }, transfer.TargetKeys.ToList());
            Assert.Equal("1/3", transfer.RightCountText);

            var selected = typeof(ElTransfer).GetField("_leftSelected", BindingFlags.Instance | BindingFlags.NonPublic)!
                .GetValue(transfer)!;
            ((HashSet<object?>)selected).Add("sh");
            transfer.MoveToRight();

            Assert.Equal(new object?[] { "bj", "sh" }, external);
            Assert.Equal(new object?[] { "bj", "sh" }, transfer.TargetKeys.ToList());

            var observable = new ObservableCollection<object?> { "gz" };
            transfer.TargetValues = observable;
            Assert.Equal(new object?[] { "gz" }, transfer.TargetKeys.ToList());

            observable.Add("bj");
            Assert.Equal(new object?[] { "gz", "bj" }, transfer.TargetKeys.ToList());
        });
    }

    [Fact]
    public void Transfer_Titles_ShouldSyncAliases()
    {
        WinFormsTestHost.Run(() =>
        {
            using var transfer = new ElTransfer();

            transfer.LeftTitle = "待选";
            transfer.RightTitle = "已选";
            Assert.Equal("待选", transfer.LeftTitle);
            Assert.Equal("待选", transfer.TitleLeft);
            Assert.Equal("已选", transfer.RightTitle);
            Assert.Equal("已选", transfer.TitleRight);

            transfer.TitleLeft = "候选";
            transfer.TitleRight = "结果";
            Assert.Equal("候选", transfer.LeftTitle);
            Assert.Equal("结果", transfer.RightTitle);
        });
    }

    [Fact]
    public void Transfer_Filterable_ShouldFilterByTextFormatAndCustomMethod()
    {
        WinFormsTestHost.Run(() =>
        {
            using var transfer = new ElTransfer { Width = 640, Height = 260, Filterable = true };
            transfer.Items.Add(new ElOption("Beijing", "bj"));
            transfer.Items.Add(new ElOption("Shanghai", "sh"));
            transfer.Items.Add(new ElOption("Guangzhou", "gz"));
            using var form = WinFormsTestHost.ShowOffscreen(transfer, 680, 320);
            WinFormsTestHost.DoEvents();

            transfer.ApplyFilter("bei", null);
            Draw(transfer);
            Assert.Single(GetVisible(transfer, "_leftVisible"));
            Assert.Equal("Beijing", GetVisible(transfer, "_leftVisible")[0].Label);
            Assert.Equal("3/3", transfer.LeftCountText);

            transfer.Format = option => $"[{option.Label}]";
            transfer.ApplyFilter("[sha", null);
            Draw(transfer);
            Assert.Single(GetVisible(transfer, "_leftVisible"));
            Assert.Equal("Shanghai", GetVisible(transfer, "_leftVisible")[0].Label);

            var methodCalls = 0;
            transfer.FilterMethod = (option, keyword) =>
            {
                methodCalls++;
                return option.EffectiveValue?.ToString()?.StartsWith(keyword, StringComparison.OrdinalIgnoreCase) == true;
            };
            transfer.ApplyFilter("g", null);
            Draw(transfer);
            Assert.True(methodCalls > 0);
            Assert.Single(GetVisible(transfer, "_leftVisible"));
            Assert.Equal("Guangzhou", GetVisible(transfer, "_leftVisible")[0].Label);

            transfer.ApplyFilter(string.Empty, string.Empty);
            Draw(transfer);
            Assert.Equal(3, GetVisible(transfer, "_leftVisible").Count);
        });
    }

    [Fact]
    public void Transfer_ButtonTexts_ShouldCustomizeAndDriveFourMoveActions()
    {
        WinFormsTestHost.Run(() =>
        {
            using var transfer = new ElTransfer { Width = 640, Height = 260 };
            transfer.Items.Add(new ElOption("甲", "a"));
            transfer.Items.Add(new ElOption("乙", "b"));
            transfer.Items.Add(new ElOption("丙", "c"));
            var texts = new List<string> { ">", ">>", "<", "<<" };
            transfer.ButtonTexts = texts;
            Assert.Same(texts, transfer.ButtonTexts);

            using var form = WinFormsTestHost.ShowOffscreen(transfer, 680, 320);
            WinFormsTestHost.DoEvents();
            Draw(transfer);
            var rects = GetButtonRects(transfer);

            // 第 0 个按钮对应“全部向右”
            InvokeMouseUp(transfer, rects[0]);
            Assert.Equal(new object?[] { "a", "b", "c" }, transfer.TargetKeys.ToList());

            // 第 2 个按钮对应“向左”，第 3 个按钮对应“全部向左”
            InvokeMouseUp(transfer, rects[3]);
            Assert.Empty(transfer.TargetKeys);

            var leftSelected = (HashSet<object?>)typeof(ElTransfer)
                .GetField("_leftSelected", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(transfer)!;
            leftSelected.Add("a");
            Draw(transfer);
            InvokeMouseUp(transfer, rects[1]);
            Assert.Equal(new object?[] { "a" }, transfer.TargetKeys.ToList());
        });
    }

    [Fact]
    public void Transfer_TargetOrder_ShouldOrderRightItems()
    {
        WinFormsTestHost.Run(() =>
        {
            using var transfer = new ElTransfer { Width = 640, Height = 260 };
            transfer.Items.Add(new ElOption("甲", "a"));
            transfer.Items.Add(new ElOption("乙", "b"));
            transfer.Items.Add(new ElOption("丙", "c"));
            transfer.TargetValues = new List<object?> { "c", "a" };

            Assert.Equal(new[] { "甲", "丙" }, transfer.RightItems.Select(item => item.Label));

            transfer.TargetOrder = ElTransferTargetOrder.Push;
            Assert.Equal(new[] { "丙", "甲" }, transfer.RightItems.Select(item => item.Label));

            transfer.TargetOrder = ElTransferTargetOrder.Unshift;
            Assert.Equal(new[] { "甲", "丙" }, transfer.RightItems.Select(item => item.Label));

            var range = ElTransfer.ComputeVisibleRowRange(500, 32f, 1000f, 200f);
            Assert.Equal(30, range.First);
            Assert.Equal(38, range.Last);
            Assert.Equal((0, -1), ElTransfer.ComputeVisibleRowRange(0, 32f, 0f, 200f));

            for (var i = 0; i < 500; i++)
            {
                transfer.Items.Add(new ElOption($"项{i}", $"k{i}"));
            }

            Draw(transfer);
            var visible = GetVisible(transfer, "_leftVisible");
            Assert.Equal(501, visible.Count);
            var rowRects = (List<RectangleF>)typeof(ElTransfer)
                .GetField("_leftRowRects", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(transfer)!;
            Assert.InRange(rowRects.Count, 1, 20);
        });
    }

    [Fact]
    public void Transfer_FilterInput_ShouldAcceptKeyboardEdits()
    {
        WinFormsTestHost.Run(() =>
        {
            using var transfer = new ElTransfer { Width = 640, Height = 260, Filterable = true };
            transfer.Items.Add(new ElOption("Alpha", "a"));
            transfer.Items.Add(new ElOption("Beta", "b"));
            using var form = WinFormsTestHost.ShowOffscreen(transfer, 680, 320);
            WinFormsTestHost.DoEvents();
            Draw(transfer);

            var filterRect = (RectangleF)typeof(ElTransfer)
                .GetField("_leftFilterRect", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(transfer)!;
            InvokeMouseUp(transfer, new Point((int)(filterRect.X + 5), (int)(filterRect.Y + 5)));
            InvokeNonPublic(transfer, "OnKeyPress", new KeyPressEventArgs('l'));
            Draw(transfer);
            Assert.Single(GetVisible(transfer, "_leftVisible"));
            Assert.Equal("Alpha", GetVisible(transfer, "_leftVisible")[0].Label);

            InvokeNonPublic(transfer, "OnKeyDown", new KeyEventArgs(Keys.Back));
            Draw(transfer);
            Assert.Equal(2, GetVisible(transfer, "_leftVisible").Count);
        });
    }

    private static void Draw(Control control)
    {
        using var bitmap = new Bitmap(Math.Max(1, control.Width), Math.Max(1, control.Height));
        control.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
    }

    private static List<ElOption> GetVisible(ElTransfer transfer, string fieldName) =>
        (List<ElOption>)typeof(ElTransfer).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(transfer)!;

    private static RectangleF[] GetButtonRects(ElTransfer transfer) =>
        (RectangleF[])typeof(ElTransfer).GetField("_buttonRects", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(transfer)!;

    private static void InvokeMouseUp(ElTransfer transfer, Point point) =>
        InvokeNonPublic(transfer, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, point.X, point.Y, 0));

    private static void InvokeMouseUp(ElTransfer transfer, RectangleF rect) =>
        InvokeMouseUp(transfer, new Point((int)(rect.X + rect.Width / 2), (int)(rect.Y + rect.Height / 2)));

    private static void InvokeNonPublic(object target, string method, params object?[] args) =>
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(target, args);
}
