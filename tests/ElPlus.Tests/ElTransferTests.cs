using System.Windows;
using System.Windows.Controls;

namespace ElPlus.Tests;

[Collection("M4")]
public class ElTransferTests
{
    private sealed class Person
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
    }

    private static List<Person> People() => new()
    {
        new Person { Id = 1, Name = "张三" },
        new Person { Id = 2, Name = "李四" },
        new Person { Id = 3, Name = "王五" },
    };

    private static ElTransfer CreateTransfer(out List<object?> target)
    {
        target = new List<object?> { 2 };
        return new ElTransfer
        {
            ItemsSource = People(),
            DisplayMemberPath = "Name",
            ValueMemberPath = "Id",
            TargetValues = target,
        };
    }

    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var transfer = new ElTransfer();
            Assert.Null(transfer.ItemsSource);
            Assert.Null(transfer.DisplayMemberPath);
            Assert.Null(transfer.ValueMemberPath);
            Assert.Null(transfer.TargetValues);
            Assert.Equal("列表 1", transfer.LeftTitle);
            Assert.Equal("列表 2", transfer.RightTitle);
            Assert.False(transfer.Filterable);
            Assert.Equal("0/0", transfer.LeftCountText);
            Assert.Equal("0/0", transfer.RightCountText);
            Assert.Empty(transfer.LeftItems);
            Assert.Empty(transfer.RightItems);
        });
    }

    [Fact]
    public void Template_ShouldApply()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var transfer = CreateTransfer(out _);
            var window = Wpf.ShowOffscreen(transfer, 640, 360);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(transfer.Template);
                Assert.IsType<ListBox>(transfer.Template!.FindName(ElTransfer.PartLeftList, transfer));
                Assert.IsType<ListBox>(transfer.Template.FindName(ElTransfer.PartRightList, transfer));
                Assert.IsType<Button>(transfer.Template.FindName(ElTransfer.PartToRight, transfer));
                Assert.IsType<Button>(transfer.Template.FindName(ElTransfer.PartAllRight, transfer));
                Assert.IsType<Button>(transfer.Template.FindName(ElTransfer.PartToLeft, transfer));
                Assert.IsType<Button>(transfer.Template.FindName(ElTransfer.PartAllLeft, transfer));
                Assert.IsType<TextBox>(transfer.Template.FindName(ElTransfer.PartLeftFilter, transfer));
                Assert.IsType<TextBox>(transfer.Template.FindName(ElTransfer.PartRightFilter, transfer));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void InitialSplit_ShouldFollowTargetValues()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var transfer = CreateTransfer(out _);
            var window = Wpf.ShowOffscreen(transfer, 640, 360);
            try
            {
                Wpf.DoEvents();
                Assert.Equal(new[] { "张三", "王五" }, transfer.LeftItems.Select(i => i.Label).ToArray());
                Assert.Equal(new[] { "李四" }, transfer.RightItems.Select(i => i.Label).ToArray());
                Assert.Equal("2/3", transfer.LeftCountText);
                Assert.Equal("1/3", transfer.RightCountText);
                Assert.Equal(2, transfer.RightItems[0].Key);

                var leftList = (ListBox)transfer.Template!.FindName(ElTransfer.PartLeftList, transfer)!;
                Assert.True(VirtualizingPanel.GetIsVirtualizing(leftList));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void MoveCheckedRight_ShouldUpdateTargetValuesAndRaiseChange()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var transfer = CreateTransfer(out var target);
            var changes = 0;
            transfer.Change += (_, _) => changes++;
            var window = Wpf.ShowOffscreen(transfer, 640, 360);
            try
            {
                Wpf.DoEvents();
                var toRight = (Button)transfer.Template!.FindName(ElTransfer.PartToRight, transfer)!;
                Assert.False(toRight.IsEnabled);

                transfer.LeftItems[0].IsChecked = true;
                Assert.True(toRight.IsEnabled);
                M4TestUtil.Click(toRight);

                Assert.Equal(new object?[] { 2, 1 }, target.ToArray());
                Assert.Equal(new[] { "王五" }, transfer.LeftItems.Select(i => i.Label).ToArray());
                Assert.Equal(new[] { "张三", "李四" }, transfer.RightItems.Select(i => i.Label).ToArray());
                Assert.Equal("1/3", transfer.LeftCountText);
                Assert.Equal("2/3", transfer.RightCountText);
                Assert.Equal(1, changes);
                Assert.False(toRight.IsEnabled);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void MoveCheckedLeft_ShouldRemoveFromTargetValues()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var transfer = CreateTransfer(out var target);
            var window = Wpf.ShowOffscreen(transfer, 640, 360);
            try
            {
                Wpf.DoEvents();
                var toLeft = (Button)transfer.Template!.FindName(ElTransfer.PartToLeft, transfer)!;
                Assert.False(toLeft.IsEnabled);
                transfer.RightItems[0].IsChecked = true;
                Assert.True(toLeft.IsEnabled);
                M4TestUtil.Click(toLeft);

                Assert.Empty(target);
                Assert.Equal(3, transfer.LeftItems.Count);
                Assert.Empty(transfer.RightItems);
                Assert.Equal("3/3", transfer.LeftCountText);
                Assert.Equal("0/3", transfer.RightCountText);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void MoveAll_ShouldMoveEverythingAndBack()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var transfer = CreateTransfer(out var target);
            var window = Wpf.ShowOffscreen(transfer, 640, 360);
            try
            {
                Wpf.DoEvents();
                var allRight = (Button)transfer.Template!.FindName(ElTransfer.PartAllRight, transfer)!;
                var allLeft = (Button)transfer.Template.FindName(ElTransfer.PartAllLeft, transfer)!;
                M4TestUtil.Click(allRight);
                Assert.Empty(transfer.LeftItems);
                Assert.Equal(3, transfer.RightItems.Count);
                Assert.Equal(3, target.Count);
                Assert.False(allRight.IsEnabled);

                M4TestUtil.Click(allLeft);
                Assert.Equal(3, transfer.LeftItems.Count);
                Assert.Empty(transfer.RightItems);
                Assert.Empty(target);
                Assert.False(allLeft.IsEnabled);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void DisabledItems_ShouldNeverMove()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var target = new List<object?>();
            var transfer = new ElTransfer
            {
                ItemsSource = new[]
                {
                    new ElTransferItem { Key = 1, Label = "禁用项", Disabled = true },
                    new ElTransferItem { Key = 2, Label = "可用项" },
                },
                TargetValues = target,
            };
            var window = Wpf.ShowOffscreen(transfer, 640, 360);
            try
            {
                Wpf.DoEvents();
                Assert.Equal(2, transfer.LeftItems.Count);
                var disabled = transfer.LeftItems.Single(i => i.Label == "禁用项");
                Assert.False(disabled.CanSelect);

                var allRight = (Button)transfer.Template!.FindName(ElTransfer.PartAllRight, transfer)!;
                M4TestUtil.Click(allRight);
                Assert.Equal(new object?[] { 2 }, target.ToArray());
                Assert.Single(transfer.LeftItems);
                Assert.Equal("禁用项", transfer.LeftItems[0].Label);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Filterable_ShouldFilterBothSides()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var transfer = CreateTransfer(out _);
            transfer.Filterable = true;
            var window = Wpf.ShowOffscreen(transfer, 640, 360);
            try
            {
                Wpf.DoEvents();
                var leftFilter = (TextBox)transfer.Template!.FindName(ElTransfer.PartLeftFilter, transfer)!;
                Assert.Equal(Visibility.Visible, leftFilter.Visibility);
                leftFilter.Text = "张";
                Wpf.DoEvents();
                Assert.Equal(new[] { "张三" }, transfer.LeftItems.Select(i => i.Label).ToArray());

                leftFilter.Text = string.Empty;
                Wpf.DoEvents();
                Assert.Equal(2, transfer.LeftItems.Count);

                var rightFilter = (TextBox)transfer.Template.FindName(ElTransfer.PartRightFilter, transfer)!;
                rightFilter.Text = "李";
                Wpf.DoEvents();
                Assert.Single(transfer.RightItems);
                rightFilter.Text = "不存在";
                Wpf.DoEvents();
                Assert.Empty(transfer.RightItems);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ExternalTargetValuesChange_ShouldRebuildLists()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var transfer = CreateTransfer(out _);
            var window = Wpf.ShowOffscreen(transfer, 640, 360);
            try
            {
                Wpf.DoEvents();
                transfer.TargetValues = new List<object?> { 1, 3 };
                Wpf.DoEvents();
                Assert.Equal(new[] { "李四" }, transfer.LeftItems.Select(i => i.Label).ToArray());
                Assert.Equal(new[] { "张三", "王五" }, transfer.RightItems.Select(i => i.Label).ToArray());
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void NonFilterable_ShouldHideFilterBoxes()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var transfer = CreateTransfer(out _);
            var window = Wpf.ShowOffscreen(transfer, 640, 360);
            try
            {
                Wpf.DoEvents();
                var leftFilter = (TextBox)transfer.Template!.FindName(ElTransfer.PartLeftFilter, transfer)!;
                Assert.Equal(Visibility.Collapsed, leftFilter.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}
