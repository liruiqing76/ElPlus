using System.Collections;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;

namespace ElPlus.Demo.Pages;

public partial class FormPage : UserControl
{
    private readonly RegisterModel _register = new();

    public FormPage()
    {
        InitializeComponent();
        RegisterForm.Model = _register;
        RegisterForm.DataContext = _register;

        RegisterForm.Rules["Email"] = new List<ElFormRule>
        {
            new() { Required = true, Message = "请输入邮箱" },
            new() { Pattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$", Message = "邮箱格式不正确" },
        };
        RegisterForm.Rules["Agree"] = new List<ElFormRule>
        {
            new()
            {
                Validator = value => value is true ? null : "请先阅读并同意用户协议",
            },
        };

        UsernameItem.Rules.Add(new ElFormRule
        {
            AsyncValidator = async value =>
            {
                await Task.Delay(200);
                return string.Equals(value as string, "admin", StringComparison.OrdinalIgnoreCase)
                    ? "用户名已被占用"
                    : null;
            },
        });

        ConfirmItem.Rules.Add(new ElFormRule { Required = true, Message = "请再次输入密码" });
        ConfirmItem.Rules.Add(new ElFormRule
        {
            Validator = value => Equals(value, _register.Password) ? null : "两次输入的密码不一致",
        });
    }

    private async void OnLoginSubmit(object sender, RoutedEventArgs e)
    {
        var result = await LoginForm.Submit();
        if (result.IsValid)
        {
            SetStatus(LoginStatusText, "校验通过：欢迎回来！", "ElBrushSuccess");
        }
        else
        {
            SetStatus(LoginStatusText, $"校验失败：{string.Join("；", result.Errors.Values)}", "ElBrushDanger");
        }
    }

    private void OnLoginReset(object sender, RoutedEventArgs e)
    {
        LoginForm.ResetFields();
        SetStatus(LoginStatusText, "已重置为初始值并清除校验状态", "ElBrushTextSecondary");
    }

    private async void OnRegisterSubmit(object sender, RoutedEventArgs e)
    {
        var result = await RegisterForm.Submit();
        if (result.IsValid)
        {
            SetStatus(RegisterStatusText, $"校验通过：{_register.UserName}（{_register.Role}）注册成功", "ElBrushSuccess");
        }
        else
        {
            SetStatus(RegisterStatusText, $"校验失败：{string.Join("；", result.Errors.Values)}", "ElBrushDanger");
        }
    }

    private void OnRegisterReset(object sender, RoutedEventArgs e)
    {
        RegisterForm.ResetFields();
        SetStatus(RegisterStatusText, "已重置为初始值并清除校验状态", "ElBrushTextSecondary");
    }

    private static void SetStatus(TextBlock target, string text, string brushKey)
    {
        target.Text = text;
        target.SetResourceReference(TextBlock.ForegroundProperty, brushKey);
    }

    /// <summary>注册表单模型：普通属性 + INotifyPropertyChanged，供 ElForm.Model 反射读取与控件双向绑定。</summary>
    private sealed class RegisterModel : INotifyPropertyChanged
    {
        private string _userName = string.Empty;
        private string _email = string.Empty;
        private string _password = string.Empty;
        private string _confirmPassword = string.Empty;
        private object? _role;
        private IList? _interests = new List<object?>();
        private string _bio = string.Empty;
        private bool _agree;

        public event PropertyChangedEventHandler? PropertyChanged;

        public string UserName { get => _userName; set => SetField(ref _userName, value); }

        public string Email { get => _email; set => SetField(ref _email, value); }

        public string Password { get => _password; set => SetField(ref _password, value); }

        public string ConfirmPassword { get => _confirmPassword; set => SetField(ref _confirmPassword, value); }

        public object? Role { get => _role; set => SetField(ref _role, value); }

        public IList? Interests { get => _interests; set => SetField(ref _interests, value); }

        public string Bio { get => _bio; set => SetField(ref _bio, value); }

        public bool Agree { get => _agree; set => SetField(ref _agree, value); }

        private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
            {
                return;
            }

            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
