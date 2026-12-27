namespace ElPlus.WinForms.Tests;

/// <summary>
/// <see cref="ElImage"/> 与 WPF 版对齐的属性 / 行为测试：
/// 预览开关、替代文本、错误文案、缩放边界、延迟加载与预览组。
/// </summary>
public class ElImageParityTests
{
    [Fact]
    public void Defaults_ShouldMatchElementPlus()
    {
        WinFormsTestHost.Run(() =>
        {
            var image = new ElImage();
            Assert.False(image.Previewable);
            Assert.Equal(string.Empty, image.Alt);
            Assert.Equal(ElWinLocale.Current.ImageErrorText, image.ErrorText);
            Assert.Null(image.PreviewSource);
            Assert.Null(image.PreviewSourceList);
            Assert.Equal(0, image.InitialIndex);
            Assert.True(image.Infinite);
            Assert.Equal(1.2d, image.ZoomRate);
            Assert.Equal(1d, image.MinScale);
            Assert.Equal(4d, image.MaxScale);
            Assert.True(image.HideOnClickModal);
            Assert.False(image.Lazy);
            Assert.False(image.HasError);
        });
    }

    [Fact]
    public void Previewable_ShouldSwitchCursor()
    {
        WinFormsTestHost.Run(() =>
        {
            var image = new ElImage();
            Assert.Equal(Cursors.Default, image.Cursor);

            image.Previewable = true;
            Assert.Equal(Cursors.Hand, image.Cursor);

            image.Previewable = false;
            Assert.Equal(Cursors.Default, image.Cursor);
        });
    }

    [Fact]
    public void Alt_ShouldFeedAccessibleName()
    {
        WinFormsTestHost.Run(() =>
        {
            var image = new ElImage { Alt = "产品主图" };
            Assert.Equal("产品主图", image.AccessibleName);

            image.Alt = null!;
            Assert.Equal(string.Empty, image.Alt);
            Assert.Equal(string.Empty, image.AccessibleName);
        });
    }

    [Fact]
    public void ErrorText_ShouldBeConfigurable()
    {
        WinFormsTestHost.Run(() =>
        {
            var image = new ElImage { ErrorText = "加载出错" };
            Assert.Equal("加载出错", image.ErrorText);
        });
    }

    [Fact]
    public void MaxScale_ShouldNeverDropBelowMinScale()
    {
        WinFormsTestHost.Run(() =>
        {
            var image = new ElImage { MinScale = 2 };
            image.MaxScale = 0.5;
            Assert.Equal(2d, image.MaxScale);
        });
    }

    [Fact]
    public void ZoomRate_ShouldStayAboveOne()
    {
        WinFormsTestHost.Run(() =>
        {
            var image = new ElImage { ZoomRate = 0.2 };
            Assert.True(image.ZoomRate > 1d);
        });
    }

    [Fact]
    public void InitialIndex_ShouldClampAtZero()
    {
        WinFormsTestHost.Run(() =>
        {
            var image = new ElImage { InitialIndex = -5 };
            Assert.Equal(0, image.InitialIndex);
        });
    }

    [Fact]
    public void MissingFile_ShouldReportError()
    {
        WinFormsTestHost.Run(() =>
        {
            var image = new ElImage { Src = Path.Combine(Path.GetTempPath(), "elplus-missing-image.png") };
            Assert.True(image.HasError);
        });
    }

    [Fact]
    public void SameSource_ShouldNotReload()
    {
        WinFormsTestHost.Run(() =>
        {
            var path = Path.Combine(Path.GetTempPath(), "elplus-missing-image-2.png");
            var image = new ElImage { Src = path };
            Assert.True(image.HasError);

            // 值未变化时 setter 直接返回，不重复读盘（HasError 保持原状态）。
            image.Src = path;
            Assert.True(image.HasError);
        });
    }

    [Fact]
    public void PreviewWithoutSource_ShouldBeNoOp()
    {
        WinFormsTestHost.Run(() =>
        {
            var image = new ElImage { Previewable = true };
            image.Preview();
            Assert.False(ElWinOverlayManager.IsImagePreviewVisible);
            Assert.Equal(0, ElWinOverlayManager.ActivePreviewCount);
        });
    }

    [Fact]
    public void HideImagePreview_ShouldReportNothingToClose()
    {
        WinFormsTestHost.Run(() =>
        {
            ElWinOverlayManager.CloseAll();
            Assert.False(ElWinOverlayManager.HideImagePreview());
        });
    }
}
