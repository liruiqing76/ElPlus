using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ElPlus.Icons;

namespace ElPlus.Tests;

public class BaseCapabilityTests
{
    [Fact]
    public void ElSize_DefaultFallback_IsDefault()
    {
        Wpf.Run(() =>
        {
            ElSizeScope.Default = ElSize.Default;
            var isolated = new Border();
            Assert.Null(ElSizeScope.GetSize(isolated));
            Assert.Equal(ElSize.Default, ElSizeScope.GetEffectiveSize(isolated));
        });
    }

    [Fact]
    public void ElSize_InheritsDownTheTree_AndCanBeOverriddenPerSubtree()
    {
        Wpf.Run(() =>
        {
            ElSizeScope.Default = ElSize.Default;
            try
            {
                var root = new Border();
                var panel = new StackPanel();
                var child = new Button();
                var grandChild = new Border();
                root.Child = panel;
                panel.Children.Add(child);
                panel.Children.Add(grandChild);

                ElSizeScope.SetSize(root, ElSize.Small);
                Assert.Equal(ElSize.Small, ElSizeScope.GetEffectiveSize(root));
                Assert.Equal(ElSize.Small, ElSizeScope.GetEffectiveSize(child));
                Assert.Equal(ElSize.Small, ElSizeScope.GetEffectiveSize(grandChild));

                ElSizeScope.SetSize(panel, ElSize.Large);
                Assert.Equal(ElSize.Small, ElSizeScope.GetEffectiveSize(root));
                Assert.Equal(ElSize.Large, ElSizeScope.GetEffectiveSize(child));
                Assert.Equal(ElSize.Large, ElSizeScope.GetEffectiveSize(grandChild));

                // 清除本层设置后，子级重新继承上级
                ElSizeScope.SetSize(panel, null);
                Assert.Equal(ElSize.Small, ElSizeScope.GetEffectiveSize(child));

                // 全局兜底
                ElSizeScope.Default = ElSize.Large;
                var orphan = new TextBlock();
                Assert.Equal(ElSize.Large, ElSizeScope.GetEffectiveSize(orphan));
            }
            finally
            {
                ElSizeScope.Default = ElSize.Default;
            }
        });
    }

    [Fact]
    public void ElSizeScope_AddOwner_SharesSamePropertyBetweenScopeAndControls()
    {
        Wpf.Run(() =>
        {
            Assert.Same(ElSizeScope.SizeProperty, ElButton.SizeProperty);

            var button = new ElButton();
            ElSizeScope.SetSize(button, ElSize.Small);
            Assert.Equal(ElSize.Small, button.Size);

            button.Size = ElSize.Large;
            Assert.Equal(ElSize.Large, ElSizeScope.GetSize(button));

            button.Size = null;
            Assert.Null(ElSizeScope.GetSize(button));
            Assert.Equal(ElSize.Default, ElSizeScope.GetEffectiveSize(button));
        });
    }

    [Fact]
    public void ElValidate_StateRoundTrips_AndResolvesThemeBrushes()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            var box = new TextBox();
            Assert.Equal(ElValidationState.None, ElValidate.GetState(box));

            ElValidate.SetState(box, ElValidationState.Error);
            Assert.Equal(ElValidationState.Error, ElValidate.GetState(box));

            Assert.Equal(Brush(app, "ElBrushDanger").Color, ((SolidColorBrush)ElValidate.GetBorderBrush(ElValidationState.Error)).Color);
            Assert.Equal(Brush(app, "ElBrushSuccess").Color, ((SolidColorBrush)ElValidate.GetBorderBrush(ElValidationState.Success)).Color);
            Assert.Equal(Brush(app, "ElBrushWarning").Color, ((SolidColorBrush)ElValidate.GetBorderBrush(ElValidationState.Warning)).Color);
            Assert.Equal(Brush(app, "ElBrushPrimary").Color, ((SolidColorBrush)ElValidate.GetBorderBrush(ElValidationState.Validating)).Color);
            Assert.Equal(Brush(app, "ElBrushBorder").Color, ((SolidColorBrush)ElValidate.GetBorderBrush(ElValidationState.None)).Color);

            Assert.Equal(Brush(app, "ElBrushDangerLight9").Color, ((SolidColorBrush)ElValidate.GetLightBrush(ElValidationState.Error)).Color);
            Assert.Equal(Brush(app, "ElBrushSuccess").Color, ((SolidColorBrush)ElValidate.GetAccentBrush(ElValidationState.Success)).Color);
        });
    }

    [Fact]
    public void Icons_All293AreGenerated_AndEveryGeometryIsValid()
    {
        Assert.Equal(293, ElIcons.Names.Count);
        Assert.Equal(ElIcons.Names.Count, ElIcons.ByName.Count);

        foreach (var name in ElIcons.Names)
        {
            Assert.True(ElIcons.ByName.TryGetValue(name, out var geometry), $"缺少图标 {name}");
            Assert.NotNull(geometry);
            Assert.True(geometry!.Bounds.Width > 0 && geometry.Bounds.Height > 0, $"{name} 几何为空");
            Assert.True(geometry.IsFrozen);
        }
    }

    [Theory]
    [InlineData("arrow-down", "ArrowDown")]
    [InlineData("element-plus", "ElementPlus")]
    [InlineData("search", "Search")]
    [InlineData("edit", "Edit")]
    [InlineData("circle-close-filled", "CircleCloseFilled")]
    public void Icons_NamingConvention_KebabToPascal(string kebab, string pascal)
    {
        Assert.Contains(kebab, ElIcons.Names);
        var byField = (Geometry?)typeof(ElIcons).GetField(pascal)?.GetValue(null);
        Assert.NotNull(byField);
        Assert.Same(byField, ElIcons.ByName[kebab]);
        Assert.Same(byField, ElIcons.ByName[kebab.ToUpperInvariant()]);
    }

    [Fact]
    public void Icons_Coordinates_StayWithinElementPlusViewBox()
    {
        foreach (var name in new[] { "arrow-down", "close", "search", "aim", "add-location" })
        {
            var bounds = ElIcons.ByName[name].Bounds;
            Assert.InRange(bounds.Left, 0, 1024);
            Assert.InRange(bounds.Top, 0, 1024);
            Assert.InRange(bounds.Right, 0, 1024);
            Assert.InRange(bounds.Bottom, 0, 1024);
        }
    }

    [Fact]
    public void ElIcon_RendersGeometry_WithRequestedSize_AndDefaultForeground()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var icon = new ElIcon { Data = ElIcons.Edit, IconSize = 20 };
            var window = new Window
            {
                Content = icon,
                Width = 100,
                Height = 100,
                WindowStyle = WindowStyle.None,
                ShowInTaskbar = false,
                ShowActivated = false,
                Left = -3000,
                Top = -3000,
                WindowStartupLocation = WindowStartupLocation.Manual,
            };
            window.Show();
            Wpf.DoEvents();
            try
            {
                Assert.Equal(20, icon.ActualWidth);
                Assert.Equal(20, icon.ActualHeight);
                Assert.NotNull(icon.Template);
                var path = Assert.IsType<System.Windows.Shapes.Path>(icon.Template!.FindName("PART_Path", icon));
                Assert.Same(ElIcons.Edit, path.Data);
                Assert.Equal(Color.FromRgb(0x60, 0x62, 0x66), ((SolidColorBrush)path.Fill).Color);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    private static SolidColorBrush Brush(Application app, string key) =>
        Assert.IsType<SolidColorBrush>(app.TryFindResource(key));
}
