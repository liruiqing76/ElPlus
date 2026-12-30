using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using ElPlus;
using ElPlus.WeChatDemo.Models;

namespace ElPlus.WeChatDemo.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private ChatSession? _selectedSession;
    private ContactItem? _selectedContact;
    private string _draft = string.Empty;
    private string _searchText = string.Empty;
    private int _selectedNavIndex;

    public MainViewModel()
    {
        Sessions = new ObservableCollection<ChatSession>(SeedSessions());
        Contacts = new ObservableCollection<ContactItem>(SeedContacts());
        SessionsView = CollectionViewSource.GetDefaultView(Sessions);
        SessionsView.Filter = FilterSession;
        SessionMenuItems = new ObservableCollection<ElDropdownItem>
        {
            new() { Text = "置顶会话", Command = "pin" },
            new() { Text = "标为未读", Command = "unread" },
            new() { Text = "删除会话", Command = "delete", Divided = true },
        };
        SessionMenuCommand = new RelayCommand(ExecuteSessionMenu);
        SelectedSession = Sessions.FirstOrDefault();
        SelectedContact = Contacts.FirstOrDefault();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<ChatSession> Sessions { get; }
    public ICollectionView SessionsView { get; }
    public ObservableCollection<ContactItem> Contacts { get; }
    public ObservableCollection<ElDropdownItem> SessionMenuItems { get; }
    public ICommand SessionMenuCommand { get; }

    public ChatSession? SelectedSession
    {
        get => _selectedSession;
        set
        {
            if (_selectedSession == value) return;
            if (_selectedSession != null)
            {
                _selectedSession.PropertyChanged -= OnSessionPropertyChanged;
            }
            _selectedSession = value;
            if (_selectedSession != null)
            {
                _selectedSession.UnreadCount = 0;
                _selectedSession.PropertyChanged += OnSessionPropertyChanged;
            }
            OnPropertyChanged();
            OnPropertyChanged(nameof(ChatTitle));
            OnPropertyChanged(nameof(CurrentMessages));
            OnPropertyChanged(nameof(TotalUnread));
        }
    }

    private void OnSessionPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ChatSession.UnreadCount))
        {
            OnPropertyChanged(nameof(TotalUnread));
        }
    }

    public ContactItem? SelectedContact
    {
        get => _selectedContact;
        set
        {
            if (_selectedContact == value) return;
            _selectedContact = value;
            OnPropertyChanged();
        }
    }

    public string Draft
    {
        get => _draft;
        set
        {
            if (_draft == value) return;
            _draft = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CanSend));
        }
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (_searchText == value) return;
            _searchText = value;
            SessionsView.Refresh();
            OnPropertyChanged();
        }
    }

    private bool FilterSession(object obj)
    {
        if (obj is not ChatSession session)
        {
            return false;
        }

        var q = SearchText;
        if (string.IsNullOrWhiteSpace(q))
        {
            return true;
        }

        return session.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
            || session.LastMessage.Contains(q, StringComparison.OrdinalIgnoreCase);
    }

    public int SelectedNavIndex
    {
        get => _selectedNavIndex;
        set
        {
            if (_selectedNavIndex == value) return;
            _selectedNavIndex = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsChatView));
            OnPropertyChanged(nameof(IsContactsView));
            OnPropertyChanged(nameof(IsPlaceholderView));
            OnPropertyChanged(nameof(PlaceholderTitle));
        }
    }

    public string ChatTitle
    {
        get
        {
            if (_selectedSession == null) return "微信";
            return _selectedSession.MemberCount > 0
                ? $"{_selectedSession.Name} ({_selectedSession.MemberCount})"
                : _selectedSession.Name;
        }
    }

    public IEnumerable<ChatMessage> CurrentMessages => _selectedSession?.Messages ?? Enumerable.Empty<ChatMessage>();
    public int TotalUnread => Sessions.Sum(s => s.UnreadCount);
    public bool CanSend => !string.IsNullOrWhiteSpace(_draft);
    public bool IsChatView => _selectedNavIndex == 0;
    public bool IsContactsView => _selectedNavIndex == 1;
    public bool IsPlaceholderView => _selectedNavIndex > 1;
    public string PlaceholderTitle => _selectedNavIndex switch
    {
        2 => "收藏",
        3 => "聊天文件",
        4 => "设置",
        _ => string.Empty
    };

    public void SendMessage()
    {
        if (SelectedSession == null) return;
        var text = Draft.Trim();
        if (string.IsNullOrEmpty(text)) return;

        SelectedSession.Messages.Add(new ChatMessage
        {
            SenderName = "我",
            AvatarText = "我",
            AvatarBrush = Brush("WcAvatarGreenBrush"),
            Text = text,
            Direction = MessageDirection.Outgoing
        });
        SelectedSession.LastMessage = text;
        SelectedSession.LastTime = DateTime.Now.ToString("HH:mm");
        Draft = string.Empty;

        // 微信行为：当前会话置顶
        var index = Sessions.IndexOf(SelectedSession);
        if (index > 0)
        {
            Sessions.Move(index, 0);
        }

        OnPropertyChanged(nameof(CurrentMessages));
    }

    private void ExecuteSessionMenu(object? parameter)
    {
        if (parameter is not ElContextMenuClickArgs args)
        {
            return;
        }

        var session = args.Parameter as ChatSession ?? SelectedSession;
        if (session == null)
        {
            return;
        }

        switch (args.Command)
        {
            case "pin":
                MoveSessionToTop(session);
                break;
            case "unread":
                session.UnreadCount = Math.Max(1, session.UnreadCount + 1);
                OnPropertyChanged(nameof(TotalUnread));
                break;
            case "delete":
                var wasSelected = ReferenceEquals(SelectedSession, session);
                Sessions.Remove(session);
                if (wasSelected)
                {
                    SelectedSession = Sessions.FirstOrDefault();
                }
                OnPropertyChanged(nameof(TotalUnread));
                break;
        }
    }

    private void MoveSessionToTop(ChatSession session)
    {
        var index = Sessions.IndexOf(session);
        if (index > 0)
        {
            Sessions.Move(index, 0);
        }
    }

    private static Brush Brush(string resourceKey) =>
        Application.Current?.TryFindResource(resourceKey) as Brush ?? Brushes.Transparent;

    private static IEnumerable<ChatSession> SeedSessions()
    {
        var fileHelper = new ChatSession
        {
            Id = "filehelper",
            Name = "文件传输助手",
            AvatarText = "文",
            AvatarBrush = Brush("WcAvatarBlueBrush"),
            LastMessage = "[图片]",
            LastTime = "10:24"
        };
        fileHelper.Messages.Add(Time("10:12"));
        fileHelper.Messages.Add(In("文件传输助手", "文", "WcAvatarBlueBrush", "已收到，稍后我看一下。"));
        fileHelper.Messages.Add(Out("这是今天整理的 ElPlus 组件清单，你先参考一下结构。"));
        fileHelper.Messages.Add(In("文件传输助手", "文", "WcAvatarBlueBrush", "好，我这边会按会话列表、消息气泡、输入区这三块拆。"));
        fileHelper.Messages.Add(Time("10:24"));
        fileHelper.Messages.Add(Out("[图片]"));

        var design = new ChatSession
        {
            Id = "design",
            Name = "产品设计群",
            AvatarText = "设",
            AvatarBrush = Brush("WcAvatarOliveBrush"),
            LastMessage = "小林：新版排版我发你了",
            LastTime = "09:58",
            UnreadCount = 3,
            MemberCount = 8
        };
        design.Messages.Add(Time("09:40"));
        design.Messages.Add(In("小林", "林", "WcAvatarBrownBrush", "新版排版我发你了，左边导航要再窄一点。"));
        design.Messages.Add(In("小周", "周", "WcAvatarSlateBrush", "消息气泡圆角 4px 就够了，别太圆。"));
        design.Messages.Add(Out("收到，我按 Windows 微信的比例调一版。"));
        design.Messages.Add(Time("09:58"));
        design.Messages.Add(In("小林", "林", "WcAvatarBrownBrush", "好的，辛苦。"));

        var mom = new ChatSession
        {
            Id = "mom",
            Name = "妈妈",
            AvatarText = "妈",
            AvatarBrush = Brush("WcAvatarOrangeBrush"),
            LastMessage = "周末记得回家吃饭",
            LastTime = "昨天"
        };
        mom.Messages.Add(Time("昨天 18:30"));
        mom.Messages.Add(In("妈妈", "妈", "WcAvatarOrangeBrush", "周末记得回家吃饭。"));
        mom.Messages.Add(Out("好，周六晚上到。"));
        mom.Messages.Add(In("妈妈", "妈", "WcAvatarOrangeBrush", "路上注意安全。"));

        var sub = new ChatSession
        {
            Id = "sub",
            Name = "订阅号消息",
            AvatarText = "订",
            AvatarBrush = Brush("WcAvatarAmberBrush"),
            LastMessage = "少数派：本周值得关注的 10 个工具",
            LastTime = "昨天"
        };
        sub.Messages.Add(Time("昨天"));
        sub.Messages.Add(In("订阅号消息", "订", "WcAvatarAmberBrush", "少数派：本周值得关注的 10 个工具"));
        sub.Messages.Add(In("订阅号消息", "订", "WcAvatarAmberBrush", "极客公园：大模型桌面应用正在发生哪些变化"));

        var gh = new ChatSession
        {
            Id = "github",
            Name = "GitHub 通知",
            AvatarText = "G",
            AvatarBrush = Brush("WcAvatarDarkBrush"),
            LastMessage = "[CI] main 分支构建通过",
            LastTime = "星期二",
            IsMuted = true
        };
        gh.Messages.Add(Time("星期二 14:02"));
        gh.Messages.Add(In("GitHub", "G", "WcAvatarDarkBrush", "[CI] main 分支构建通过（#482）"));
        gh.Messages.Add(In("GitHub", "G", "WcAvatarDarkBrush", "ElPlus.WinForms 338 tests passed on net9.0-windows."));

        var team = new ChatSession
        {
            Id = "team",
            Name = "前端小组",
            AvatarText = "前",
            AvatarBrush = Brush("WcAvatarSkyBrush"),
            LastMessage = "阿杰：组件库已经发布了 1.0.2",
            LastTime = "星期一",
            MemberCount = 12
        };
        team.Messages.Add(Time("星期一 16:20"));
        team.Messages.Add(In("阿杰", "杰", "WcAvatarBlueLightBrush", "组件库已经发布了 1.0.2。"));
        team.Messages.Add(Out("收到，我更新一下依赖。"));

        return new[] { fileHelper, design, mom, sub, gh, team };
    }

    private static IEnumerable<ContactItem> SeedContacts() => new[]
    {
        new ContactItem { Id = "newfriend", Name = "新的朋友", AvatarText = "新", AvatarBrush = Brush("WcAvatarOrangeAltBrush"), WeChatId = "new-friends", Region = "广东 深圳", Remark = "系统功能", Group = "功能" },
        new ContactItem { Id = "group", Name = "群聊", AvatarText = "群", AvatarBrush = Brush("WcAvatarBrandGreenBrush"), WeChatId = "group-chats", Region = "-", Remark = "系统功能", Group = "功能" },
        new ContactItem { Id = "tag", Name = "标签", AvatarText = "标", AvatarBrush = Brush("WcAvatarSkyBrush"), WeChatId = "tags", Region = "-", Remark = "系统功能", Group = "功能" },
        new ContactItem { Id = "oa", Name = "公众号", AvatarText = "公", AvatarBrush = Brush("WcAvatarIndigoBrush"), WeChatId = "official-accounts", Region = "-", Remark = "系统功能", Group = "功能" },
        new ContactItem { Id = "mom", Name = "妈妈", AvatarText = "妈", AvatarBrush = Brush("WcAvatarOrangeBrush"), WeChatId = "mom_wx", Region = "广东 广州", Remark = "家人", Group = "联系人" },
        new ContactItem { Id = "lin", Name = "小林", AvatarText = "林", AvatarBrush = Brush("WcAvatarBrownBrush"), WeChatId = "lin_design", Region = "上海", Remark = "产品设计", Group = "联系人" },
        new ContactItem { Id = "jie", Name = "阿杰", AvatarText = "杰", AvatarBrush = Brush("WcAvatarBlueLightBrush"), WeChatId = "jie_dev", Region = "浙江 杭州", Remark = "前端", Group = "联系人" },
    };

    private static ChatMessage Time(string text) => new() { IsTimeSeparator = true, Time = text, Text = text };
    private static ChatMessage In(string name, string avatar, string color, string text) => new()
    {
        SenderName = name,
        AvatarText = avatar,
        AvatarBrush = Brush(color),
        Text = text,
        Direction = MessageDirection.Incoming
    };
    private static ChatMessage Out(string text) => new()
    {
        SenderName = "我",
        AvatarText = "我",
        AvatarBrush = Brush("WcAvatarGreenBrush"),
        Text = text,
        Direction = MessageDirection.Outgoing
    };

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
