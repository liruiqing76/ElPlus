using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using ElPlus;
using ElPlus.WeChatDemo.ViewModels;

namespace ElPlus.WeChatDemo;

public partial class MainWindow : ElWindow
{
    private MainViewModel ViewModel => (MainViewModel)DataContext;
    private bool _isReady;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            _isReady = true;
            var view = CollectionViewSource.GetDefaultView(ViewModel.Sessions);
            view.Filter = FilterSession;
            SessionList.ItemsSource = view;
            ViewModel.PropertyChanged += OnViewModelPropertyChanged;
            UpdateView(0);
            ScrollMessagesToEnd();
        };
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.SearchText))
        {
            CollectionViewSource.GetDefaultView(ViewModel.Sessions)?.Refresh();
        }
    }

    private bool FilterSession(object obj)
    {
        if (obj is not Models.ChatSession session)
        {
            return false;
        }

        var q = ViewModel.SearchText;
        if (string.IsNullOrWhiteSpace(q))
        {
            return true;
        }

        return session.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
            || session.LastMessage.Contains(q, StringComparison.OrdinalIgnoreCase);
    }

    private void OnNavChecked(object sender, RoutedEventArgs e)
    {
        if (!_isReady)
        {
            return;
        }

        if (sender is not RadioButton radio || radio.Tag is not string tagText)
        {
            return;
        }

        if (!int.TryParse(tagText, out var index))
        {
            return;
        }

        if (DataContext is not MainViewModel vm)
        {
            return;
        }

        vm.SelectedNavIndex = index;
        UpdateView(index);
    }

    private void UpdateView(int index)
    {
        // 0=聊天 1=通讯录 2=收藏 3=文件 4=设置
        SessionList.Visibility = index == 1 ? Visibility.Collapsed : Visibility.Visible;
        ContactList.Visibility = index == 1 ? Visibility.Visible : Visibility.Collapsed;

        ChatView.Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed;
        ContactsView.Visibility = index == 1 ? Visibility.Visible : Visibility.Collapsed;
        PlaceholderView.Visibility = index > 1 ? Visibility.Visible : Visibility.Collapsed;

        PlaceholderTitleText.Text = index switch
        {
            2 => "收藏",
            3 => "聊天文件",
            4 => "设置",
            _ => "微信"
        };

        if (index == 0)
        {
            ScrollMessagesToEnd();
        }
    }

    private void OnSessionSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isReady || DataContext is not MainViewModel vm)
        {
            return;
        }

        // CurrentMessages 是派生集合（指向当前会话 Messages），切换后刷新 ItemsControl
        MessageList.ItemsSource = null;
        MessageList.ItemsSource = vm.CurrentMessages;
        Dispatcher.BeginInvoke(ScrollMessagesToEnd, System.Windows.Threading.DispatcherPriority.Background);
    }

    private void OnSendClick(object sender, RoutedEventArgs e)
    {
        SendCurrentMessage();
    }

    private void OnComposerKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control)
        {
            // Ctrl+Enter：插入换行
            var box = (TextBox)sender;
            var caret = box.CaretIndex;
            box.Text = box.Text.Insert(caret, Environment.NewLine);
            box.CaretIndex = caret + Environment.NewLine.Length;
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None)
        {
            e.Handled = true;
            SendCurrentMessage();
        }
    }

    private void SendCurrentMessage()
    {
        if (DataContext is not MainViewModel vm)
        {
            return;
        }

        vm.SendMessage();
        Dispatcher.BeginInvoke(ScrollMessagesToEnd, System.Windows.Threading.DispatcherPriority.Background);
    }

    private void ScrollMessagesToEnd()
    {
        MessageScroll?.ScrollToBottom();
    }

    private async void OnAddChat(object sender, RoutedEventArgs e)
    {
        // 演示 ElPlus 对话框能力（OverlayManager）
        await ElMessageBox.AlertAsync(
            "发起群聊功能为演示占位。\n本示例重点展示如何用 ElPlus 组件搭建微信风格客户端。",
            "提示",
            new ElMessageBoxOptions { Owner = this });
    }

    private void OnEmojiClick(object sender, RoutedEventArgs e)
    {
        ElMessage.Info("表情面板为演示占位");
    }

    private void OnFileClick(object sender, RoutedEventArgs e)
    {
        ElMessage.Info("文件选择为演示占位");
    }

    private void OnScreenshotClick(object sender, RoutedEventArgs e)
    {
        ElMessage.Info("截图功能为演示占位");
    }

    private void OnChatInfoClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm || vm.SelectedSession == null)
        {
            return;
        }

        var s = vm.SelectedSession;
        ElMessageBox.AlertAsync(
            $"会话：{s.Name}\n未读：{s.UnreadCount}\n最近消息：{s.LastMessage}",
            "聊天信息",
            new ElMessageBoxOptions { Owner = this });
    }

    private void OnOpenChatFromContact(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm || vm.SelectedContact == null)
        {
            return;
        }

        var contact = vm.SelectedContact;
        var session = vm.Sessions.FirstOrDefault(s => s.Name == contact.Name);
        if (session == null)
        {
            session = new Models.ChatSession
            {
                Id = contact.Id,
                Name = contact.Name,
                AvatarText = contact.AvatarText,
                AvatarBrush = contact.AvatarBrush,
                LastMessage = "我们已经是好友了，开始聊天吧",
                LastTime = DateTime.Now.ToString("HH:mm")
            };
            session.Messages.Add(new Models.ChatMessage
            {
                IsTimeSeparator = true,
                Text = DateTime.Now.ToString("HH:mm")
            });
            session.Messages.Add(new Models.ChatMessage
            {
                SenderName = contact.Name,
                AvatarText = contact.AvatarText,
                AvatarBrush = contact.AvatarBrush,
                Text = "我们已经是好友了，开始聊天吧",
                Direction = Models.MessageDirection.Incoming
            });
            vm.Sessions.Insert(0, session);
        }

        // 切回聊天视图
        vm.SelectedSession = session;
        vm.SelectedNavIndex = 0;
        NavChat.IsChecked = true;
        UpdateView(0);

        MessageList.ItemsSource = null;
        MessageList.ItemsSource = vm.CurrentMessages;
        ScrollMessagesToEnd();
    }
}
