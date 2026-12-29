using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace ElPlus.WeChatDemo.Models;

public enum MessageDirection
{
    Incoming,
    Outgoing
}

public sealed class ChatMessage
{
    public string SenderName { get; init; } = string.Empty;
    public string AvatarText { get; init; } = string.Empty;
    public Brush AvatarBrush { get; init; } = Brushes.Gray;
    public string Text { get; init; } = string.Empty;
    public string Time { get; init; } = string.Empty;
    public bool IsTimeSeparator { get; init; }
    public MessageDirection Direction { get; init; }
    public bool IsOutgoing => Direction == MessageDirection.Outgoing;
}

public sealed class ChatSession : INotifyPropertyChanged
{
    private string _lastMessage = string.Empty;
    private string _lastTime = string.Empty;
    private int _unreadCount;

    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string AvatarText { get; init; } = string.Empty;
    public Brush AvatarBrush { get; init; } = Brushes.Gray;
    public bool IsMuted { get; set; }
    public int MemberCount { get; init; }
    public ObservableCollection<ChatMessage> Messages { get; } = new();

    public string LastMessage
    {
        get => _lastMessage;
        set { if (_lastMessage == value) return; _lastMessage = value; OnPropertyChanged(); }
    }

    public string LastTime
    {
        get => _lastTime;
        set { if (_lastTime == value) return; _lastTime = value; OnPropertyChanged(); }
    }

    public int UnreadCount
    {
        get => _unreadCount;
        set { if (_unreadCount == value) return; _unreadCount = value; OnPropertyChanged(); OnPropertyChanged(nameof(HasUnread)); }
    }

    public bool HasUnread => _unreadCount > 0;

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed class ContactItem
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string AvatarText { get; init; } = string.Empty;
    public Brush AvatarBrush { get; init; } = Brushes.Gray;
    public string WeChatId { get; init; } = string.Empty;
    public string Region { get; init; } = string.Empty;
    public string Remark { get; init; } = string.Empty;
    public string Group { get; init; } = "联系人";
}
