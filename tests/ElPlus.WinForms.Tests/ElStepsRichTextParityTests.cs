using System.Drawing;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

/// <summary>ElSteps / ElRichText 的 Element Plus 语义对齐测试。</summary>
public sealed class ElStepsRichTextParityTests
{
    [Fact]
    public void Steps_Direction_DefaultsToHorizontal()
    {
        WinFormsTestHost.Run(() =>
        {
            using var steps = new ElSteps();
            Assert.Equal(ElStepsDirection.Horizontal, steps.Direction);

            steps.Direction = ElStepsDirection.Vertical;
            Assert.Equal(ElStepsDirection.Vertical, steps.Direction);
        });
    }

    [Fact]
    public void Steps_FinishAndProcessStatus_OverrideDerivedStatus()
    {
        WinFormsTestHost.Run(() =>
        {
            using var steps = new ElSteps();
            steps.Items.Add(new ElStep { Title = "A" });
            steps.Items.Add(new ElStep { Title = "B" });
            steps.Items.Add(new ElStep { Title = "C" });
            steps.SetActive(1);

            // 默认推导：0 完成、1 进行、2 等待。
            Assert.Equal(ElStepStatus.Finish, steps.GetStatus(0));
            Assert.Equal(ElStepStatus.Process, steps.GetStatus(1));

            steps.FinishStatus = ElStepStatus.Success;
            steps.ProcessStatus = ElStepStatus.Error;
            Assert.Equal(ElStepStatus.Success, steps.GetStatus(0));
            Assert.Equal(ElStepStatus.Error, steps.GetStatus(1));

            // 条目自身显式状态优先于 FinishStatus / ProcessStatus。
            steps.Items[0].Status = ElStepStatus.Wait;
            Assert.Equal(ElStepStatus.Wait, steps.GetStatus(0));
        });
    }

    [Fact]
    public void Steps_SimpleAndAlignCenterAndSpace_RoundTrip()
    {
        WinFormsTestHost.Run(() =>
        {
            using var steps = new ElSteps();
            Assert.False(steps.Simple);
            Assert.False(steps.AlignCenter);
            Assert.True(double.IsNaN(steps.Space));

            steps.Simple = true;
            steps.AlignCenter = true;
            steps.Space = 24;

            Assert.True(steps.Simple);
            Assert.True(steps.AlignCenter);
            Assert.Equal(24, steps.Space);
        });
    }

    [Fact]
    public void Steps_SimpleMode_RendersWithoutThrowing()
    {
        WinFormsTestHost.Run(() =>
        {
            using var steps = new ElSteps { Simple = true, Width = 400 };
            steps.Items.Add(new ElStep { Title = "一" });
            steps.Items.Add(new ElStep { Title = "二" });

            using var host = new Form { Width = 500, Height = 200 };
            host.Controls.Add(steps);
            host.Show();

            using var bitmap = new Bitmap(400, 60);
            using var graphics = Graphics.FromImage(bitmap);
            steps.DrawToBitmap(bitmap, new Rectangle(0, 0, 400, 60));

            host.Close();
        });
    }

    [Fact]
    public void RichText_IsReadOnly_AliasesReadOnly()
    {
        WinFormsTestHost.Run(() =>
        {
            using var rich = new ElRichText();
            Assert.False(rich.IsReadOnly);

            rich.IsReadOnly = true;
            Assert.True(rich.ReadOnly);

            rich.ReadOnly = false;
            Assert.False(rich.IsReadOnly);
        });
    }

    [Fact]
    public void RichText_Placeholder_DefaultsEmpty()
    {
        WinFormsTestHost.Run(() =>
        {
            using var rich = new ElRichText();
            Assert.Equal(string.Empty, rich.Placeholder);

            rich.Placeholder = "请输入内容";
            Assert.Equal("请输入内容", rich.Placeholder);
        });
    }

    [Fact]
    public void RichText_SelectionChanged_FiresOnSelectionMove()
    {
        WinFormsTestHost.Run(() =>
        {
            using var host = new Form { Width = 600, Height = 400 };
            using var rich = new ElRichText { Dock = DockStyle.Fill };
            host.Controls.Add(rich);
            host.Show();

            var raised = 0;
            rich.SelectionChanged += (_, _) => raised++;

            // InsertLink 内部会移动选区（Select(start, length)），从而触发 SelectionChanged。
            rich.InsertLink("链接文字", "https://example.com");
            Application.DoEvents();
            Assert.True(raised > 0, "SelectionChanged 应在选区变化时触发。");

            host.Close();
        });
    }

    [Fact]
    public void RichText_InsertLink_WritesLabelIntoDocument()
    {
        WinFormsTestHost.Run(() =>
        {
            using var host = new Form { Width = 600, Height = 400 };
            using var rich = new ElRichText { Dock = DockStyle.Fill };
            host.Controls.Add(rich);
            host.Show();

            rich.InsertLink("Element Plus", "https://element-plus.org");
            Assert.Contains("Element Plus", rich.Text);

            host.Close();
        });
    }

    [Fact]
    public void RichText_InsertImage_WritesAltTextPlaceholder()
    {
        WinFormsTestHost.Run(() =>
        {
            using var host = new Form { Width = 600, Height = 400 };
            using var rich = new ElRichText { Dock = DockStyle.Fill };
            host.Controls.Add(rich);
            host.Show();

            rich.InsertImage("https://example.com/a.png", "示例图");
            Assert.Contains("示例图", rich.Text);

            host.Close();
        });
    }

    [Fact]
    public void RichText_GetXamlAndSetXaml_DelegateToRtf()
    {
        WinFormsTestHost.Run(() =>
        {
            using var host = new Form { Width = 600, Height = 400 };
            using var rich = new ElRichText { Dock = DockStyle.Fill };
            host.Controls.Add(rich);
            host.Show();

            rich.Text = "内容";
            var xaml = rich.GetXaml();
            Assert.False(string.IsNullOrEmpty(xaml));
            Assert.Equal(rich.GetRtf(), xaml);

            rich.Text = string.Empty;
            rich.SetXaml(xaml);
            Assert.Equal("内容", rich.Text);

            host.Close();
        });
    }
}
