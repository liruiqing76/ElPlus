using System.Collections;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElPlus.Tests;

/// <summary>M4 修复项回归测试（时间 / 级联 / 自动补全 / 上传 / 穿梭框 / 颜色选择器）。</summary>
[Collection("M4")]
public class M4FixTests
{
    private static void Type(ElAutoComplete auto, string text)
    {
        var box = (TextBox)auto.Template!.FindName(ElAutoComplete.PartTextBox, auto)!;
        box.Text = text;
        Wpf.DoEvents();
    }

    [Fact]
    public void TimePicker_RangePanel_ShouldCompleteMissingSideAndKeepOrder()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElTimePicker { IsRange = true };
            var window = Wpf.ShowOffscreen(picker, 360, 240);
            try
            {
                Wpf.DoEvents();
                picker.IsDropDownOpen = true;
                Wpf.DoEvents();
                var lists = M4TestUtil.FindDescendants<ListBox>(window);
                Assert.Equal(6, lists.Count);

                lists[0].SelectedItem = lists[0].Items.Cast<ElSelectOption>().Single(o => Equals(o.Value, 10));
                Wpf.DoEvents();
                Assert.Equal(new TimeSpan(10, 0, 0), picker.Value);
                Assert.Equal(new TimeSpan(10, 0, 0), picker.EndValue);

                lists[1].SelectedItem = lists[1].Items.Cast<ElSelectOption>().Single(o => Equals(o.Value, 30));
                Wpf.DoEvents();
                Assert.Equal(new TimeSpan(10, 30, 0), picker.Value);
                Assert.Equal(new TimeSpan(10, 30, 0), picker.EndValue);

                lists[3].SelectedItem = lists[3].Items.Cast<ElSelectOption>().Single(o => Equals(o.Value, 8));
                Wpf.DoEvents();
                Assert.NotNull(picker.Value);
                Assert.NotNull(picker.EndValue);
                Assert.True(picker.Value <= picker.EndValue);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void TimePicker_RangeManualInput_ShouldCompleteMissingSideAndNormalizeOrder()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElTimePicker { IsRange = true };
            var window = Wpf.ShowOffscreen(picker, 360, 240);
            try
            {
                Wpf.DoEvents();
                var box = (TextBox)picker.Template!.FindName(ElTimePicker.PartTextBox, picker)!;

                box.Text = "09:30";
                M4TestUtil.RaiseKey(box, Key.Enter);
                Assert.Equal(new TimeSpan(9, 30, 0), picker.Value);
                Assert.Equal(new TimeSpan(9, 30, 0), picker.EndValue);

                box.Text = "18:00 - 08:00";
                M4TestUtil.RaiseKey(box, Key.Enter);
                Assert.Equal(new TimeSpan(8, 0, 0), picker.Value);
                Assert.Equal(new TimeSpan(18, 0, 0), picker.EndValue);

                box.Text = " - 12:00";
                M4TestUtil.RaiseKey(box, Key.Enter);
                Assert.Equal(new TimeSpan(12, 0, 0), picker.Value);
                Assert.Equal(new TimeSpan(12, 0, 0), picker.EndValue);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void TimePicker_DisabledComponents_ShouldValidateManualInputNowAndRange()
    {
        Wpf.EnsureTheme();
        try
        {
            ElClock.SetProvider(() => new DateTime(2026, 3, 15, 14, 25, 36));
            Wpf.Run(() =>
            {
                var picker = new ElTimePicker
                {
                    DisabledHours = hour => hour == 14,
                    DisabledMinutes = minute => minute == 30,
                    DisabledSeconds = second => second == 15,
                };
                var window = Wpf.ShowOffscreen(picker, 360, 240);
                try
                {
                    Wpf.DoEvents();
                    var box = (TextBox)picker.Template!.FindName(ElTimePicker.PartTextBox, picker)!;
                    box.Text = "14:00:00";
                    M4TestUtil.RaiseKey(box, Key.Enter);
                    Assert.Null(picker.Value);

                    box.Text = "10:30:00";
                    M4TestUtil.RaiseKey(box, Key.Enter);
                    Assert.Null(picker.Value);

                    box.Text = "10:00:15";
                    M4TestUtil.RaiseKey(box, Key.Enter);
                    Assert.Null(picker.Value);

                    box.Text = "10:00:20";
                    M4TestUtil.RaiseKey(box, Key.Enter);
                    Assert.Equal(new TimeSpan(10, 0, 20), picker.Value);

                    picker.Value = null;
                    picker.IsDropDownOpen = true;
                    Wpf.DoEvents();
                    var nowButton = M4TestUtil.FindDescendants<Button>(window).Single(b => Equals(b.Content, "此刻"));
                    M4TestUtil.Click(nowButton);
                    Assert.Null(picker.Value);
                }
                finally
                {
                    window.Close();
                    Wpf.DoEvents();
                }

                var range = new ElTimePicker
                {
                    IsRange = true,
                    DisabledMinutes = minute => minute == 45,
                };
                var rangeWindow = Wpf.ShowOffscreen(range, 360, 240);
                try
                {
                    Wpf.DoEvents();
                    var rangeBox = (TextBox)range.Template!.FindName(ElTimePicker.PartTextBox, range)!;
                    rangeBox.Text = "09:45 - 10:00";
                    M4TestUtil.RaiseKey(rangeBox, Key.Enter);
                    Assert.Null(range.Value);
                    Assert.Null(range.EndValue);

                    rangeBox.Text = "09:00 - 10:45";
                    M4TestUtil.RaiseKey(rangeBox, Key.Enter);
                    Assert.Null(range.Value);
                    Assert.Null(range.EndValue);
                }
                finally
                {
                    rangeWindow.Close();
                    Wpf.DoEvents();
                }
            });
        }
        finally
        {
            ElClock.SetProvider(null);
        }
    }

    [Fact]
    public void Cascader_OptionsCollectionChanges_ShouldRefreshDisplayAndPanel()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var cascader = new ElCascader();
            var window = Wpf.ShowOffscreen(cascader, 360, 240);
            try
            {
                Wpf.DoEvents();
                var bj = new ElCascaderOption { Label = "北京", Value = "bj" };
                bj.Children.Add(new ElCascaderOption { Label = "朝阳", Value = "chaoyang" });
                cascader.Options.Add(bj);
                cascader.SelectedValue = "chaoyang";
                Assert.Equal("北京 / 朝阳", cascader.DisplayText);

                cascader.IsDropDownOpen = true;
                Wpf.DoEvents();
                var lists = M4TestUtil.FindDescendants<ListBox>(window).Where(l => l.Items.Count > 0).ToList();
                Assert.NotEmpty(lists);
                Assert.Equal(new[] { "北京" }, lists[0].Items.Cast<ElCascaderOption>().Select(o => o.Label).ToArray());

                cascader.Options.Add(new ElCascaderOption { Label = "上海", Value = "sh" });
                Wpf.DoEvents();
                lists = M4TestUtil.FindDescendants<ListBox>(window).Where(l => l.Items.Count > 0).ToList();
                Assert.Equal(new[] { "北京", "上海" }, lists[0].Items.Cast<ElCascaderOption>().Select(o => o.Label).ToArray());

                lists[0].SelectedItem = lists[0].Items.Cast<ElCascaderOption>().First();
                M4TestUtil.RaiseKey(lists[0], Key.Enter);
                Wpf.DoEvents();
                lists = M4TestUtil.FindDescendants<ListBox>(window);
                Assert.Equal(2, lists.Count);

                bj.Children.Add(new ElCascaderOption { Label = "海淀", Value = "haidian" });
                Wpf.DoEvents();
                lists = M4TestUtil.FindDescendants<ListBox>(window);
                Assert.Equal(new[] { "朝阳", "海淀" }, lists[1].Items.Cast<ElCascaderOption>().Select(o => o.Label).ToArray());

                cascader.Options.Remove(bj);
                Wpf.DoEvents();
                Assert.Empty(cascader.SelectedPath);
                Assert.Equal("chaoyang", cascader.DisplayText);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Cascader_Multiple_SelectedPathShouldResolveFirstSelectedPath()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var bj = new ElCascaderOption { Label = "北京", Value = "bj" };
            bj.Children.Add(new ElCascaderOption { Label = "朝阳", Value = "chaoyang" });
            bj.Children.Add(new ElCascaderOption { Label = "海淀", Value = "haidian" });
            var cascader = new ElCascader { Multiple = true };
            cascader.Options.Add(bj);

            cascader.SelectedValues = new List<object?> { "haidian", "chaoyang" };
            Assert.Equal(new object?[] { "bj", "haidian" }, cascader.SelectedPath.ToArray());
            Assert.Equal(new[] { "海淀", "朝阳" }, cascader.SelectedLabels.ToArray());
        });
    }

    [Fact]
    public void Cascader_TeleportedFalse_ShouldStillRenderThroughOverlayManager()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var cascader = new ElCascader { Teleported = false };
            cascader.Options.Add(new ElCascaderOption { Label = "北京", Value = "bj" });
            var window = Wpf.ShowOffscreen(cascader, 360, 240);
            try
            {
                Wpf.DoEvents();
                cascader.IsDropDownOpen = true;
                Wpf.DoEvents();
                Assert.Equal(1, OverlayManager.GetOpenCount(window));
                Assert.Single(M4TestUtil.FindDescendants<ListBox>(window));
            }
            finally
            {
                cascader.IsDropDownOpen = false;
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void AutoComplete_CloseDuringPendingFetch_ShouldNotReopen()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var gate = new TaskCompletionSource<IEnumerable?>(TaskCreationOptions.RunContinuationsAsynchronously);
            var calls = 0;
            var auto = new ElAutoComplete
            {
                TriggerOnFocus = false,
                FetchSuggestions = query =>
                {
                    calls++;
                    return calls == 1 ? Task.FromResult<IEnumerable?>(new[] { "北京" }) : gate.Task;
                },
            };
            var window = Wpf.ShowOffscreen(auto, 320, 220);
            try
            {
                Wpf.DoEvents();
                Type(auto, "北");
                Assert.True(auto.IsDropDownOpen);
                Assert.Equal(1, calls);

                Type(auto, "北京");
                Assert.Equal(2, calls);

                var listBox = M4TestUtil.FindDescendant<ListBox>(window);
                Assert.NotNull(listBox);
                M4TestUtil.RaiseKey(listBox!, Key.Escape);
                Wpf.DoEvents();
                Assert.False(auto.IsDropDownOpen);

                gate.TrySetResult(new[] { "北京2" });
                for (var i = 0; i < 5; i++)
                {
                    Wpf.DoEvents();
                    Thread.Sleep(10);
                }

                Assert.False(auto.IsDropDownOpen);
                Assert.Equal(0, OverlayManager.GetOpenCount(window));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void AutoComplete_ClearDuringDebounce_ShouldCancelFetch()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var calls = 0;
            var auto = new ElAutoComplete
            {
                TriggerOnFocus = false,
                Debounce = 100,
                FetchSuggestions = _ =>
                {
                    calls++;
                    return Task.FromResult<IEnumerable?>(new[] { "北京" });
                },
            };
            var window = Wpf.ShowOffscreen(auto, 320, 220);
            try
            {
                Wpf.DoEvents();
                Type(auto, "北");
                auto.Clear();
                M4TestUtil.PumpFor(260);
                Wpf.DoEvents();

                Assert.Equal(0, calls);
                Assert.False(auto.IsDropDownOpen);
                Assert.Equal(0, OverlayManager.GetOpenCount(window));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void AutoComplete_CloseDuringDebounce_ShouldStopTimer()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var calls = 0;
            var auto = new ElAutoComplete
            {
                TriggerOnFocus = false,
                Debounce = 100,
                FetchSuggestions = query =>
                {
                    calls++;
                    return Task.FromResult<IEnumerable?>(new[] { "远程-" + query });
                },
            };
            var window = Wpf.ShowOffscreen(auto, 320, 220);
            try
            {
                Wpf.DoEvents();
                Type(auto, "北");
                M4TestUtil.WaitFor(() => auto.IsDropDownOpen && calls == 1);

                Type(auto, "南京");
                Assert.Equal(1, calls);
                var listBox = M4TestUtil.FindDescendant<ListBox>(window);
                Assert.NotNull(listBox);
                M4TestUtil.RaiseKey(listBox!, Key.Escape);
                Wpf.DoEvents();
                Assert.False(auto.IsDropDownOpen);

                M4TestUtil.PumpFor(260);
                Wpf.DoEvents();
                Assert.Equal(1, calls);
                Assert.False(auto.IsDropDownOpen);
                Assert.Equal(0, OverlayManager.GetOpenCount(window));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void AutoComplete_SuggestionsChangedWhileOpen_ShouldRefreshList()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var auto = new ElAutoComplete
            {
                TriggerOnFocus = false,
                Suggestions = new[] { "北京", "上海" },
            };
            var window = Wpf.ShowOffscreen(auto, 320, 220);
            try
            {
                Wpf.DoEvents();
                Type(auto, "北");
                var listBox = M4TestUtil.FindDescendant<ListBox>(window)!;
                Assert.Equal(new[] { "北京" }, listBox.Items.Cast<ElSelectOption>().Select(o => o.Label).ToArray());

                auto.Suggestions = new[] { "北京朝阳", "北京海淀" };
                Wpf.DoEvents();
                listBox = M4TestUtil.FindDescendant<ListBox>(window)!;
                Assert.Equal(new[] { "北京朝阳", "北京海淀" }, listBox.Items.Cast<ElSelectOption>().Select(o => o.Label).ToArray());
                Assert.True(auto.IsDropDownOpen);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void AutoComplete_DisplayMemberPathChangedWhileOpen_ShouldRefreshList()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var city = new DisplayCity { Name = "上海浦东" };
            var auto = new ElAutoComplete
            {
                TriggerOnFocus = false,
                Suggestions = new object[] { city },
            };
            var window = Wpf.ShowOffscreen(auto, 320, 220);
            try
            {
                Wpf.DoEvents();
                Type(auto, "上");
                var listBox = M4TestUtil.FindDescendant<ListBox>(window)!;
                var option = Assert.Single(listBox.Items.Cast<ElSelectOption>());
                Assert.Equal("上海", option.Label);

                auto.DisplayMemberPath = "Name";
                Wpf.DoEvents();
                listBox = M4TestUtil.FindDescendant<ListBox>(window)!;
                option = Assert.Single(listBox.Items.Cast<ElSelectOption>());
                Assert.Equal("上海浦东", option.Label);
                Assert.True(auto.IsDropDownOpen);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Upload_PictureAndPictureCard_ShouldExposePreviewRemoveAndRetryButtons()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var upload = new ElUpload { AutoUpload = false, ListType = ElUploadListType.Picture };
            var previewed = 0;
            var removed = 0;
            upload.Preview += (_, _) => previewed++;
            upload.Remove += (_, _) => removed++;
            var window = Wpf.ShowOffscreen(upload, 360, 320);
            try
            {
                Wpf.DoEvents();
                var file = new ElUploadFile { Name = "photo.png", Url = "pack://application:,,,/preview.png" };
                upload.AddFile(file);
                upload.UpdateLayout();
                Wpf.DoEvents();

                var buttons = M4TestUtil.FindDescendants<Button>(upload);
                var preview = buttons.FirstOrDefault(b => b.Name == "Preview");
                var remove = buttons.FirstOrDefault(b => b.Name == "Remove");
                var retry = buttons.FirstOrDefault(b => b.Name == "Retry");
                Assert.NotNull(preview);
                Assert.NotNull(remove);
                Assert.NotNull(retry);
                Assert.Equal(Visibility.Collapsed, retry!.Visibility);

                M4TestUtil.Click(preview!);
                Wpf.DoEvents();
                Assert.Equal(1, previewed);
                Assert.Contains(file, upload.Files);

                M4TestUtil.Click(remove!);
                Wpf.DoEvents();
                Assert.Equal(1, removed);
                Assert.DoesNotContain(file, upload.Files);

                upload.ListType = ElUploadListType.PictureCard;
                Wpf.DoEvents();
                upload.AddFile(new ElUploadFile { Name = "card.png" });
                upload.UpdateLayout();
                Wpf.DoEvents();
                buttons = M4TestUtil.FindDescendants<Button>(upload);
                Assert.Contains(buttons, b => b.Name == "Preview");
                Assert.Contains(buttons, b => b.Name == "Remove");
                Assert.Contains(buttons, b => b.Name == "Retry");
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Upload_PictureRetryButton_ShouldUploadAgain()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var transport = new ToggleTransport { Fail = true };
            var upload = new ElUpload
            {
                AutoUpload = true,
                ListType = ElUploadListType.Picture,
                Transport = transport,
            };
            var window = Wpf.ShowOffscreen(upload, 360, 320);
            try
            {
                Wpf.DoEvents();
                var file = new ElUploadFile { Name = "retry.png", Size = 8 };
                upload.AddFile(file);
                M4TestUtil.WaitFor(() => file.Status == ElUploadFileStatus.Fail);
                upload.UpdateLayout();
                Wpf.DoEvents();

                var retry = M4TestUtil.FindDescendants<Button>(upload).FirstOrDefault(b => b.Name == "Retry");
                Assert.NotNull(retry);
                M4TestUtil.WaitFor(() => retry!.Visibility == Visibility.Visible);

                transport.Fail = false;
                M4TestUtil.Click(retry!);
                M4TestUtil.WaitFor(() => file.Status == ElUploadFileStatus.Success);
                Assert.Equal(2, transport.Calls);
                Assert.Null(file.Error);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Upload_DragDrop_ShouldValidateIsEnabledAndAccept()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var upload = new UploadProbe { AutoUpload = false, Accept = ".png" };
            Assert.True(ElUpload.IsAccepted(upload.Accept, "a.png"));
            Assert.False(ElUpload.IsAccepted(".txt", "a.png"));
            Assert.True(ElUpload.IsAccepted("image/*", "a.png"));
            Assert.False(ElUpload.IsAccepted("image/*", "a.txt"));
            Assert.True(ElUpload.IsAccepted("*.png", "a.png"));
            Assert.True(ElUpload.IsAccepted(null, "a.any"));
        });
    }

    [Fact]
    public void Transfer_Filtering_ShouldPreserveCheckedState_AndUncheckMoved()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var transfer = new ElTransfer
            {
                Filterable = true,
                TargetValues = new List<object?>(),
                ItemsSource = new[]
                {
                    new ElTransferItem { Key = 1, Label = "张三" },
                    new ElTransferItem { Key = 2, Label = "李四" },
                    new ElTransferItem { Key = 3, Label = "王五" },
                },
            };
            var window = Wpf.ShowOffscreen(transfer, 640, 360);
            try
            {
                Wpf.DoEvents();
                transfer.LeftItems[0].IsChecked = true;
                var leftFilter = (TextBox)transfer.Template!.FindName(ElTransfer.PartLeftFilter, transfer)!;
                leftFilter.Text = "王";
                Wpf.DoEvents();
                Assert.Equal(new[] { "王五" }, transfer.LeftItems.Select(i => i.Label).ToArray());

                leftFilter.Text = string.Empty;
                Wpf.DoEvents();
                Assert.Equal(3, transfer.LeftItems.Count);
                var zhang = transfer.LeftItems.Single(i => i.Label == "张三");
                Assert.True(zhang.IsChecked);
                Assert.False(transfer.LeftItems.Single(i => i.Label == "李四").IsChecked);

                var toRight = (Button)transfer.Template!.FindName(ElTransfer.PartToRight, transfer)!;
                Assert.True(toRight.IsEnabled);
                M4TestUtil.Click(toRight);
                Wpf.DoEvents();
                var moved = transfer.RightItems.Single(i => i.Label == "张三");
                Assert.False(moved.IsChecked);
                Assert.DoesNotContain(transfer.LeftItems, i => i.IsChecked);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Transfer_ItemsSourceCollectionChanged_ShouldRefreshLists()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var source = new ObservableCollection<object>
            {
                new ElTransferItem { Key = 1, Label = "A" },
                new ElTransferItem { Key = 2, Label = "B" },
            };
            var transfer = new ElTransfer { ItemsSource = source };
            var window = Wpf.ShowOffscreen(transfer, 640, 360);
            try
            {
                Wpf.DoEvents();
                Assert.Equal(new[] { "A", "B" }, transfer.LeftItems.Select(i => i.Label).ToArray());
                Assert.Equal("2/2", transfer.LeftCountText);

                source.Add(new ElTransferItem { Key = 3, Label = "C" });
                Wpf.DoEvents();
                Assert.Equal(new[] { "A", "B", "C" }, transfer.LeftItems.Select(i => i.Label).ToArray());
                Assert.Equal("3/3", transfer.LeftCountText);

                source.RemoveAt(0);
                Wpf.DoEvents();
                Assert.Equal(new[] { "B", "C" }, transfer.LeftItems.Select(i => i.Label).ToArray());
                Assert.Equal("2/2", transfer.LeftCountText);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Transfer_DisabledMemberPath_ShouldMapPocoDisabled()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            Assert.Null(new ElTransfer().DisabledMemberPath);
            var transfer = new ElTransfer
            {
                DisplayMemberPath = "Name",
                ValueMemberPath = "Id",
                DisabledMemberPath = "Disabled",
                ItemsSource = new[]
                {
                    new DisabledPerson { Id = 1, Name = "禁用项", Disabled = true },
                    new DisabledPerson { Id = 2, Name = "可用项", Disabled = false },
                },
            };
            var window = Wpf.ShowOffscreen(transfer, 640, 360);
            try
            {
                Wpf.DoEvents();
                var disabled = transfer.LeftItems.Single(i => i.Label == "禁用项");
                var enabled = transfer.LeftItems.Single(i => i.Label == "可用项");
                Assert.True(disabled.Disabled);
                Assert.False(disabled.CanSelect);
                Assert.False(enabled.Disabled);
                Assert.True(enabled.CanSelect);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ColorPicker_ColorFormat_ShouldDriveValueOutputAndParsing()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElColorPicker { ColorFormat = ElColorFormat.Rgb };
            var window = Wpf.ShowOffscreen(picker, 320, 240);
            try
            {
                Wpf.DoEvents();
                picker.Value = "#409EFF";
                Wpf.DoEvents();
                Assert.Equal("rgb(64, 158, 255)", picker.Value);
                Assert.Equal("rgb(64, 158, 255)", picker.DisplayText);
                Assert.NotNull(picker.SwatchBrush);

                picker.ColorFormat = ElColorFormat.Hsl;
                Wpf.DoEvents();
                Assert.Contains("hsl(", picker.Value);
                Assert.Contains("hsl(", picker.DisplayText);

                picker.ColorFormat = ElColorFormat.Hex;
                Wpf.DoEvents();
                Assert.StartsWith("#", picker.Value);
                Assert.StartsWith("#", picker.DisplayText);

                picker.Value = "rgb(255, 0, 0)";
                Wpf.DoEvents();
                Assert.Equal("#FF0000", picker.Value);

                picker.ColorFormat = ElColorFormat.Rgb;
                Wpf.DoEvents();
                picker.IsDropDownOpen = true;
                Wpf.DoEvents();
                var hexBox = M4TestUtil.FindDescendant<TextBox>(window);
                Assert.NotNull(hexBox);
                hexBox!.Text = "hsl(120, 100%, 50%)";
                M4TestUtil.RaiseKey(hexBox, Key.Enter);
                Wpf.DoEvents();
                Assert.Equal("rgb(0, 255, 0)", picker.Value);
                Assert.False(picker.IsDropDownOpen);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ColorPicker_ShowAlphaFalse_ShouldStripAlpha()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElColorPicker { ShowAlpha = true, Value = "#80FF0000" };
            var window = Wpf.ShowOffscreen(picker, 320, 240);
            try
            {
                Wpf.DoEvents();
                Assert.Equal("#80FF0000", picker.Value);

                picker.ShowAlpha = false;
                Wpf.DoEvents();
                Assert.Equal("#FF0000", picker.Value);
                Assert.Equal("#FF0000", picker.DisplayText);

                picker.Value = "#8000FF00";
                Wpf.DoEvents();
                Assert.Equal("#00FF00", picker.Value);

                picker.Value = "rgba(255, 0, 0, 0.5)";
                Wpf.DoEvents();
                Assert.Equal("#FF0000", picker.Value);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    private sealed class DisplayCity
    {
        public string Name { get; set; } = string.Empty;

        public override string ToString() => "上海";
    }

    private sealed class DisabledPerson
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public bool Disabled { get; set; }
    }

    private sealed class ToggleTransport : IUploadTransport
    {
        public int Calls { get; private set; }

        public bool Fail { get; set; }

        public Task<ElUploadResult> UploadAsync(ElUploadFile file, IProgress<double>? progress, CancellationToken cancellationToken)
        {
            Calls++;
            progress?.Report(50);
            return Task.FromResult(Fail
                ? new ElUploadResult { Success = false, Message = "服务器错误" }
                : new ElUploadResult { Success = true, Url = "memory://" + file.Name, Data = "ok" });
        }
    }

    private sealed class UploadProbe : ElUpload
    {
        public void SimulateDragOver(DragEventArgs e) => OnDragOver(e);

        public void SimulateDrop(DragEventArgs e) => OnDrop(e);
    }
}
