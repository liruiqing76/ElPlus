using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>状态栏：窗口底部状态信息容器，默认横向排列。</summary>
public class ElStatusBar : ItemsControl
{
    static ElStatusBar()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElStatusBar), new FrameworkPropertyMetadata(typeof(ElStatusBar)));
    }
}
