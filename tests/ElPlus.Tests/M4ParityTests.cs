using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus.Tests;

/// <summary>M4 组件与 Element Plus 对齐能力的补充测试（日期 / 时间 / 级联 / 树选择 / 自动补全 / 上传 / 穿梭框 / 颜色选择器）。</summary>
[Collection("M4")]
public class M4ParityTests
{
    private sealed class ParityCascadeRegion
    {
        public string Code { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public bool Off { get; set; }

        public List<ParityCascadeRegion> Items { get; set; } = new();
    }

    private sealed class ParityTreeRegion
    {
        public string Key { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public List<ParityTreeRegion> Items { get; set; } = new();
    }

    private sealed class ParityAutoCity
    {
        public string Name { get; set; } = string.Empty;

        public string Code { get; set; } = string.Empty;
    }

    private sealed class ParityTransport : IUploadTransport
    {
        public ElUploadFile? LastFile { get; private set; }

        public Task<ElUploadResult> UploadAsync(ElUploadFile file, IProgress<double>? progress, CancellationToken cancellationToken)
        {
            LastFile = file;
            progress?.Report(100);
            return Task.FromResult(new ElUploadResult { Success = true, Url = "memory://" + file.Name });
        }
    }

    private static void WithClock(DateTime now, Action action)
    {
        try
        {
            ElClock.SetProvider(() => now);
            action();
        }
        finally
        {
            ElClock.SetProvider(null);
        }
    }

    private static DataTemplate CreateEmptyTemplate()
    {
        var template = new DataTemplate();
        var factory = new FrameworkElementFactory(typeof(TextBlock));
        factory.SetBinding(TextBlock.TextProperty, new Binding("Label"));
        template.VisualTree = factory;
        return template;
    }

    private static IReadOnlyList<ParityCascadeRegion> CascadeRegions() => new[]
    {
        new ParityCascadeRegion
        {
            Code = "zj",
            Title = "浙江",
            Items = new List<ParityCascadeRegion>
            {
                new() { Code = "hz", Title = "杭州" },
                new() { Code = "nb", Title = "宁波" },
            },
        },
        new ParityCascadeRegion
        {
            Code = "js",
            Title = "江苏",
            Items = new List<ParityCascadeRegion> { new() { Code = "sz", Title = "苏州" } },
        },
    };

    private static IReadOnlyList<ParityTreeRegion> TreeRegions() => new[]
    {
        new ParityTreeRegion
        {
            Key = "zj",
            Title = "浙江",
            Items = new List<ParityTreeRegion>
            {
                new() { Key = "hz", Title = "杭州" },
                new() { Key = "nb", Title = "宁波" },
            },
        },
        new ParityTreeRegion
        {
            Key = "js",
            Title = "江苏",
            Items = new List<ParityTreeRegion> { new() { Key = "sz", Title = "苏州" } },
        },
    };

    private static ElTreeNode BuildTreeNodes()
    {
        var zj = new ElTreeNode { Label = "浙江", Value = "zhejiang" };
        zj.Children.Add(new ElTreeNode { Label = "杭州", Value = "hz" });
        zj.Children.Add(new ElTreeNode { Label = "宁波", Value = "nb" });
        var js = new ElTreeNode { Label = "江苏", Value = "jiangsu" };
        js.Children.Add(new ElTreeNode { Label = "苏州", Value = "su" });
        return zj;
    }

    private static void RaisePreviewMouseUp(UIElement target)
    {
        target.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
        {
            RoutedEvent = Mouse.MouseUpEvent,
        });
    }

    private static void ClickTreeNodeByIndex(ListBox listBox, int index)
    {
        listBox.UpdateLayout();
        Wpf.DoEvents();
        var container = listBox.ItemContainerGenerator.ContainerFromIndex(index) as ListBoxItem
            ?? M4TestUtil.FindDescendants<ListBoxItem>(listBox).ElementAtOrDefault(index);
        Assert.NotNull(container);
        RaisePreviewMouseUp(container!);
        Wpf.DoEvents();
    }

    private static void Close(Window window)
    {
        window.Close();
        Wpf.DoEvents();
    }

    [Fact]
    public void DatePicker_DatesAndYearsModes_ShouldToggleMultipleDates()
    {
        Wpf.EnsureTheme();
        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var picker = new ElDatePicker { Mode = ElDatePickerMode.Dates };
            var window = Wpf.ShowOffscreen(picker, 340, 260);
            try
            {
                Wpf.DoEvents();
                picker.IsDropDownOpen = true;
                Wpf.DoEvents();
                var list = M4TestUtil.FindDescendant<ListBox>(window)!;
                list.SelectedItem = list.Items.Cast<ElDateCell>().Single(c => c.Date == new DateTime(2026, 3, 18));
                M4TestUtil.RaiseKey(list, Key.Enter);
                Wpf.DoEvents();

                Assert.Equal(new[] { new DateTime(2026, 3, 18) }, picker.SelectedDates.ToArray());
                Assert.Equal(new DateTime(2026, 3, 18), picker.Value);
                Assert.True(picker.IsDropDownOpen);

                list = M4TestUtil.FindDescendant<ListBox>(window)!;
                list.SelectedItem = list.Items.Cast<ElDateCell>().Single(c => c.Date == new DateTime(2026, 3, 20));
                M4TestUtil.RaiseKey(list, Key.Enter);
                Wpf.DoEvents();

                Assert.Equal(new[] { new DateTime(2026, 3, 18), new DateTime(2026, 3, 20) }, picker.SelectedDates.ToArray());
                Assert.Equal(new DateTime(2026, 3, 18), picker.Value);
                Assert.Contains("2026-03-18", picker.ValueText);
                Assert.Contains("2026-03-20", picker.ValueText);
            }
            finally
            {
                Close(window);
            }
        }));

        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var picker = new ElDatePicker { Mode = ElDatePickerMode.Years };
            var window = Wpf.ShowOffscreen(picker, 340, 260);
            try
            {
                Wpf.DoEvents();
                picker.IsDropDownOpen = true;
                Wpf.DoEvents();
                var list = M4TestUtil.FindDescendant<ListBox>(window)!;
                Assert.Equal(10, list.Items.Count);
                list.SelectedItem = list.Items.Cast<ElDateCell>().Single(c => c.Date.Year == 2028);
                M4TestUtil.RaiseKey(list, Key.Enter);
                Wpf.DoEvents();

                Assert.Equal(new[] { new DateTime(2028, 1, 1) }, picker.SelectedDates.ToArray());
                Assert.Equal(new DateTime(2028, 1, 1), picker.Value);
                Assert.Equal("2028", picker.ValueText);
                Assert.True(picker.IsDropDownOpen);
            }
            finally
            {
                Close(window);
            }
        }));
    }

    [Fact]
    public void DatePicker_WeekMonthRangeAndRangeSeparator_ShouldWork()
    {
        Wpf.EnsureTheme();
        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var week = new ElDatePicker { Mode = ElDatePickerMode.Week };
            var window = Wpf.ShowOffscreen(week, 340, 260);
            try
            {
                Wpf.DoEvents();
                week.IsDropDownOpen = true;
                Wpf.DoEvents();
                var list = M4TestUtil.FindDescendant<ListBox>(window)!;
                list.SelectedItem = list.Items.Cast<ElDateCell>().Single(c => c.Date == new DateTime(2026, 3, 18));
                M4TestUtil.RaiseKey(list, Key.Enter);
                Wpf.DoEvents();

                Assert.Equal(new DateTime(2026, 3, 16), week.Value);
                Assert.Equal(new DateTime(2026, 3, 22), week.EndValue);
                Assert.False(week.IsDropDownOpen);
                Assert.Contains("周", week.ValueText);
            }
            finally
            {
                Close(window);
            }
        }));

        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var monthRange = new ElDatePicker { Mode = ElDatePickerMode.MonthRange };
            Assert.True(monthRange.IsRange);
            var window = Wpf.ShowOffscreen(monthRange, 340, 260);
            try
            {
                Wpf.DoEvents();
                monthRange.IsDropDownOpen = true;
                Wpf.DoEvents();
                var list = M4TestUtil.FindDescendant<ListBox>(window)!;
                Assert.Equal(12, list.Items.Count);
                list.SelectedItem = list.Items.Cast<ElDateCell>().Single(c => c.Date == new DateTime(2026, 3, 1));
                M4TestUtil.RaiseKey(list, Key.Enter);
                Wpf.DoEvents();

                Assert.Equal(new DateTime(2026, 3, 1), monthRange.Value);
                Assert.Null(monthRange.EndValue);
                Assert.True(monthRange.IsDropDownOpen);

                list = M4TestUtil.FindDescendant<ListBox>(window)!;
                list.SelectedItem = list.Items.Cast<ElDateCell>().Single(c => c.Date == new DateTime(2026, 7, 1));
                M4TestUtil.RaiseKey(list, Key.Enter);
                Wpf.DoEvents();

                Assert.Equal(new DateTime(2026, 3, 1), monthRange.Value);
                Assert.Equal(new DateTime(2026, 7, 1), monthRange.EndValue);
                Assert.Equal("2026-03 - 2026-07", monthRange.ValueText);
                Assert.False(monthRange.IsDropDownOpen);
            }
            finally
            {
                Close(window);
            }
        }));

        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var picker = new ElDatePicker
            {
                Type = ElDatePickerType.DateRange,
                RangeSeparator = " ~ ",
                Value = new DateTime(2026, 3, 1),
                EndValue = new DateTime(2026, 3, 5),
            };
            Assert.Equal("2026-03-01 ~ 2026-03-05", picker.ValueText);
            var window = Wpf.ShowOffscreen(picker, 340, 260);
            try
            {
                Wpf.DoEvents();
                var box = (TextBox)picker.Template!.FindName(ElDatePicker.PartTextBox, picker)!;
                box.Text = "2026-03-10 ~ 2026-03-20";
                M4TestUtil.RaiseKey(box, Key.Enter);
                Wpf.DoEvents();
                Assert.Equal(new DateTime(2026, 3, 10), picker.Value);
                Assert.Equal(new DateTime(2026, 3, 20), picker.EndValue);
            }
            finally
            {
                Close(window);
            }
        }));
    }

    [Fact]
    public void DatePicker_DefaultTimeUnlinkPanelsAndCellTemplate_ShouldWork()
    {
        Wpf.EnsureTheme();
        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var picker = new ElDatePicker
            {
                Type = ElDatePickerType.DateTime,
                DefaultTime = new TimeSpan(9, 30, 0),
            };
            var window = Wpf.ShowOffscreen(picker, 340, 300);
            try
            {
                Wpf.DoEvents();
                picker.IsDropDownOpen = true;
                Wpf.DoEvents();
                var list = M4TestUtil.FindDescendant<ListBox>(window)!;
                list.SelectedItem = list.Items.Cast<ElDateCell>().Single(c => c.Date == new DateTime(2026, 3, 18));
                M4TestUtil.RaiseKey(list, Key.Enter);
                Wpf.DoEvents();
                Assert.Equal(new DateTime(2026, 3, 18, 9, 30, 0), picker.Value);
            }
            finally
            {
                Close(window);
            }
        }));

        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var picker = new ElDatePicker
            {
                Type = ElDatePickerType.DateTimeRange,
                DefaultTime = new TimeSpan(8, 0, 0),
                EndDefaultTime = new TimeSpan(18, 0, 0),
            };
            var window = Wpf.ShowOffscreen(picker, 340, 320);
            try
            {
                Wpf.DoEvents();
                picker.IsDropDownOpen = true;
                Wpf.DoEvents();
                var list = M4TestUtil.FindDescendant<ListBox>(window)!;
                list.SelectedItem = list.Items.Cast<ElDateCell>().Single(c => c.Date == new DateTime(2026, 3, 10));
                M4TestUtil.RaiseKey(list, Key.Enter);
                Wpf.DoEvents();
                Assert.Null(picker.Value);

                list = M4TestUtil.FindDescendant<ListBox>(window)!;
                list.SelectedItem = list.Items.Cast<ElDateCell>().Single(c => c.Date == new DateTime(2026, 3, 20));
                M4TestUtil.RaiseKey(list, Key.Enter);
                Wpf.DoEvents();
                Assert.Equal(new DateTime(2026, 3, 10, 8, 0, 0), picker.Value);
                Assert.Equal(new DateTime(2026, 3, 20, 18, 0, 0), picker.EndValue);
            }
            finally
            {
                Close(window);
            }
        }));

        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var picker = new ElDatePicker { Type = ElDatePickerType.DateRange, UnlinkPanels = true };
            var window = Wpf.ShowOffscreen(picker, 620, 320);
            try
            {
                Wpf.DoEvents();
                picker.IsDropDownOpen = true;
                Wpf.DoEvents();
                var lists = M4TestUtil.FindDescendants<ListBox>(window).ToList();
                Assert.Equal(2, lists.Count);
                var leftDates = lists[0].Items.Cast<ElDateCell>().Select(c => c.Date).ToList();
                var rightDates = lists[1].Items.Cast<ElDateCell>().Select(c => c.Date).ToList();
                Assert.Contains(new DateTime(2026, 3, 1), leftDates);
                Assert.DoesNotContain(new DateTime(2026, 3, 1), rightDates);
                Assert.Contains(new DateTime(2026, 4, 1), rightDates);
            }
            finally
            {
                Close(window);
            }
        }));

        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var template = CreateEmptyTemplate();
            var picker = new ElDatePicker { CellTemplate = template };
            var window = Wpf.ShowOffscreen(picker, 340, 260);
            try
            {
                Wpf.DoEvents();
                picker.IsDropDownOpen = true;
                Wpf.DoEvents();
                var list = M4TestUtil.FindDescendant<ListBox>(window)!;
                Assert.Same(template, list.ItemTemplate);
            }
            finally
            {
                Close(window);
            }
        }));
    }

    [Fact]
    public void Calendar_ViewsDateCellTemplateAndRange_ShouldWork()
    {
        Wpf.EnsureTheme();
        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var calendar = new ElCalendar { View = ElCalendarView.Year };
            Assert.Equal("2026 年", calendar.HeaderText);
            Assert.Equal(12, calendar.Cells.Count);
            Assert.Empty(calendar.WeekDays);
            calendar.NextMonth();
            Assert.Equal("2027 年", calendar.HeaderText);

            calendar.View = ElCalendarView.Decade;
            Assert.Equal("2020 - 2029", calendar.HeaderText);
            Assert.Equal(10, calendar.Cells.Count);
            calendar.NextMonth();
            Assert.Equal("2030 - 2039", calendar.HeaderText);
        }));

        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var template = CreateEmptyTemplate();
            var calendar = new ElCalendar();
            var window = Wpf.ShowOffscreen(calendar, 360, 360);
            try
            {
                Wpf.DoEvents();
                calendar.DateCellTemplate = template;
                var list = (ListBox)calendar.Template!.FindName(ElCalendar.PartList, calendar)!;
                Assert.Same(template, list.ItemTemplate);
            }
            finally
            {
                Close(window);
            }
        }));

        WithClock(new DateTime(2026, 3, 15), () => Wpf.Run(() =>
        {
            var calendar = new ElCalendar { Range = true };
            var selected = 0;
            calendar.DateSelected += (_, _) => selected++;
            var window = Wpf.ShowOffscreen(calendar, 360, 360);
            try
            {
                Wpf.DoEvents();
                var list = (ListBox)calendar.Template!.FindName(ElCalendar.PartList, calendar)!;
                list.SelectedItem = list.Items.Cast<ElDateCell>().Single(c => c.Date == new DateTime(2026, 3, 18));
                M4TestUtil.RaiseKey(list, Key.Enter);
                Wpf.DoEvents();
                Assert.Equal(new DateTime(2026, 3, 18), calendar.Value);
                Assert.Null(calendar.EndValue);
                Assert.Equal(1, selected);

                list.SelectedItem = list.Items.Cast<ElDateCell>().Single(c => c.Date == new DateTime(2026, 3, 10));
                M4TestUtil.RaiseKey(list, Key.Enter);
                Wpf.DoEvents();
                Assert.Equal(new DateTime(2026, 3, 10), calendar.Value);
                Assert.Equal(new DateTime(2026, 3, 18), calendar.EndValue);
                Assert.Equal(2, selected);
                Assert.True(list.Items.Cast<ElDateCell>().Single(c => c.Date == new DateTime(2026, 3, 12)).IsInRange);
            }
            finally
            {
                Close(window);
            }
        }));
    }

    [Fact]
    public void TimePicker_RangeFormatDisabledAndArrowControl_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElTimePicker
            {
                IsRange = true,
                StartPlaceholder = "开始",
                EndPlaceholder = "结束",
            };
            var window = Wpf.ShowOffscreen(picker, 320, 160);
            try
            {
                Wpf.DoEvents();
                var startPlaceholder = (TextBlock)picker.Template!.FindName("PART_StartPlaceholder", picker)!;
                var endPlaceholder = (TextBlock)picker.Template.FindName("PART_EndPlaceholder", picker)!;
                Assert.Equal("开始", startPlaceholder.Text);
                Assert.Equal("结束", endPlaceholder.Text);

                var box = (TextBox)picker.Template.FindName(ElTimePicker.PartTextBox, picker)!;
                box.Text = "09:30 - 18:45";
                M4TestUtil.RaiseKey(box, Key.Enter);
                Wpf.DoEvents();
                Assert.Equal(new TimeSpan(9, 30, 0), picker.Value);
                Assert.Equal(new TimeSpan(18, 45, 0), picker.EndValue);
                Assert.Equal("09:30:00 - 18:45:00", picker.DisplayText);

                picker.ValueFormat = "HH时mm分";
                Assert.Equal("09时30分 - 18时45分", picker.FormattedValue);
            }
            finally
            {
                Close(window);
            }
        });

        Wpf.Run(() =>
        {
            var picker = new ElTimePicker { DisabledTime = time => time.Hours < 10 };
            var window = Wpf.ShowOffscreen(picker, 300, 160);
            try
            {
                Wpf.DoEvents();
                var box = (TextBox)picker.Template!.FindName(ElTimePicker.PartTextBox, picker)!;
                box.Text = "09:00";
                M4TestUtil.RaiseKey(box, Key.Enter);
                Wpf.DoEvents();
                Assert.Null(picker.Value);
                Assert.Equal(string.Empty, box.Text);

                box.Text = "11:00";
                M4TestUtil.RaiseKey(box, Key.Enter);
                Wpf.DoEvents();
                Assert.Equal(new TimeSpan(11, 0, 0), picker.Value);
            }
            finally
            {
                Close(window);
            }
        });

        Wpf.Run(() =>
        {
            var picker = new ElTimePicker
            {
                ArrowControl = true,
                DisabledHours = hour => hour < 8,
            };
            var window = Wpf.ShowOffscreen(picker, 300, 200);
            try
            {
                Wpf.DoEvents();
                picker.IsDropDownOpen = true;
                Wpf.DoEvents();
                var lists = M4TestUtil.FindDescendants<ListBox>(window).ToList();
                Assert.Equal(3, lists.Count);
                var hours = lists[0].Items.Cast<ElSelectOption>().Select(o => (int)o.Value!).ToList();
                Assert.Equal(16, hours.Count);
                Assert.DoesNotContain(0, hours);
                Assert.Contains(8, hours);
                Assert.Contains(23, hours);
                Assert.Contains(M4TestUtil.FindDescendants<Button>(window), b => Equals(b.Content, "▲"));
            }
            finally
            {
                Close(window);
            }
        });
    }

    [Fact]
    public void TimeSelect_MinTimeAndMaxTime_ShouldFilterOptions()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElTimeSelect
            {
                MinTime = "10:00",
                MaxTime = "12:00",
            };
            var options = select.BuildOptions();
            Assert.Equal(
                new[]
                {
                    new TimeSpan(10, 0, 0),
                    new TimeSpan(10, 30, 0),
                    new TimeSpan(11, 0, 0),
                    new TimeSpan(11, 30, 0),
                    new TimeSpan(12, 0, 0),
                },
                options.Select(o => (TimeSpan)o.Value!).ToArray());
            Assert.Null(new ElTimeSelect().MinTime);
            Assert.Null(new ElTimeSelect().MaxTime);
        });
    }

    [Fact]
    public void Cascader_PropsItemsSourceShowAllLevelsAndCheckStrictly_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var cascader = new ElCascader
            {
                Props = new ElCascaderProps { Value = "Code", Label = "Title", Children = "Items", Disabled = "Off" },
                ItemsSource = CascadeRegions(),
            };
            Assert.Equal(2, cascader.Options.Count);
            Assert.Equal("浙江", cascader.Options[0].Label);
            Assert.Equal("hz", cascader.Options[0].Children[0].Value);

            cascader.SelectedValue = "hz";
            Assert.Equal("浙江 / 杭州", cascader.DisplayText);
            cascader.ShowAllLevels = false;
            Assert.Equal("杭州", cascader.DisplayText);

            var multiple = new ElCascader
            {
                ItemsSource = CascadeRegions(),
                Props = new ElCascaderProps { Value = "Code", Label = "Title", Children = "Items" },
                Multiple = true,
                CollapseTags = true,
            };
            multiple.SelectedValues = new List<object?> { "hz", "nb" };
            Assert.Equal(new[] { "杭州", "+1" }, multiple.SelectedLabels.ToArray());

            var strict = new ElCascader
            {
                Props = new ElCascaderProps { Value = "Code", Label = "Title", Children = "Items" },
                ItemsSource = CascadeRegions(),
                CheckStrictly = true,
            };
            var window = Wpf.ShowOffscreen(strict, 300, 200);
            try
            {
                Wpf.DoEvents();
                strict.IsDropDownOpen = true;
                Wpf.DoEvents();
                var list = M4TestUtil.FindDescendant<ListBox>(window)!;
                list.SelectedItem = list.Items.Cast<ElCascaderOption>().First(o => o.Label == "浙江");
                M4TestUtil.RaiseKey(list, Key.Enter);
                Wpf.DoEvents();
                Assert.Equal("zj", strict.SelectedValue);
                Assert.False(strict.IsDropDownOpen);
                Assert.Equal(ElCascaderExpandTrigger.Click, strict.ExpandTrigger);
                Assert.True(strict.Teleported);
            }
            finally
            {
                Close(window);
            }
        });
    }

    [Fact]
    public void Cascader_FilteringOptions_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var cascader = new ElCascader
            {
                Props = new ElCascaderProps { Value = "Code", Label = "Title", Children = "Items" },
                ItemsSource = CascadeRegions(),
                Filterable = true,
                BeforeFilter = text => text.Length > 1,
            };
            var window = Wpf.ShowOffscreen(cascader, 320, 240);
            try
            {
                Wpf.DoEvents();
                cascader.IsDropDownOpen = true;
                Wpf.DoEvents();

                cascader.FilterText = "杭";
                var list = M4TestUtil.FindDescendant<ListBox>(window)!;
                Assert.Contains(list.Items.Cast<ElCascaderOption>(), o => o.Label == "浙江");
                Assert.DoesNotContain(list.Items.Cast<ElCascaderOption>(), o => o.Label.Contains("杭州"));

                cascader.FilterText = "杭州";
                list = M4TestUtil.FindDescendant<ListBox>(window)!;
                Assert.Contains(list.Items.Cast<ElCascaderOption>(), o => o.Label == "浙江 / 杭州");

                cascader.BeforeFilter = null;
                cascader.FilterMethod = (option, keyword) => option.Label == "苏州";
                cascader.FilterText = "任意";
                list = M4TestUtil.FindDescendant<ListBox>(window)!;
                Assert.Contains(list.Items.Cast<ElCascaderOption>(), o => o.Label == "江苏 / 苏州");
                Assert.DoesNotContain(list.Items.Cast<ElCascaderOption>(), o => o.Label.Contains("杭州"));
            }
            finally
            {
                Close(window);
            }
        });

        Wpf.Run(() =>
        {
            var cascader = new ElCascader
            {
                Props = new ElCascaderProps { Value = "Code", Label = "Title", Children = "Items" },
                ItemsSource = CascadeRegions(),
                Filterable = true,
                Debounce = 120,
            };
            var window = Wpf.ShowOffscreen(cascader, 320, 240);
            try
            {
                Wpf.DoEvents();
                cascader.IsDropDownOpen = true;
                Wpf.DoEvents();
                cascader.FilterText = "杭州";
                var list = M4TestUtil.FindDescendant<ListBox>(window)!;
                Assert.DoesNotContain(list.Items.Cast<ElCascaderOption>(), o => o.Label.Contains("杭州"));

                M4TestUtil.WaitFor(() =>
                {
                    var current = M4TestUtil.FindDescendant<ListBox>(window);
                    return current is not null && current.Items.Cast<ElCascaderOption>().Any(o => o.Label == "浙江 / 杭州");
                });
            }
            finally
            {
                Close(window);
            }
        });
    }

    [Fact]
    public void TreeSelect_PropsItemsSourceCollapseAndCheckbox_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElTreeSelect
            {
                Props = new ElTreeSelectProps { Label = "Title", Value = "Key", Children = "Items" },
                ItemsSource = TreeRegions(),
            };
            Assert.Equal(2, select.Nodes.Count);
            Assert.Equal("浙江", select.Nodes[0].Label);
            var window = Wpf.ShowOffscreen(select, 320, 240);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                var list = M4TestUtil.FindDescendant<ListBox>(window)!;
                list.SelectedItem = list.Items.Cast<ElTreeNode>().First(n => n.Label == "浙江");
                M4TestUtil.RaiseKey(list, Key.Right);
                Wpf.DoEvents();
                list = M4TestUtil.FindDescendant<ListBox>(window)!;
                var child = list.Items.Cast<ElTreeNode>().Single(n => n.Label == "杭州");
                list.SelectedItem = child;
                M4TestUtil.RaiseKey(list, Key.Enter);
                Wpf.DoEvents();
                Assert.Equal("hz", select.SelectedValue);
                Assert.Equal("杭州", select.DisplayText);
            }
            finally
            {
                Close(window);
            }
        });

        Wpf.Run(() =>
        {
            var select = new ElTreeSelect { Multiple = true, CollapseTags = true };
            select.Nodes.Add(BuildTreeNodes());
            select.SelectedValues = new List<object?> { "hz", "nb" };
            Assert.Equal(new[] { "杭州", "+1" }, select.SelectedLabels.ToArray());
            Assert.Equal(0, select.MultipleLimit);
            Assert.True(select.ExpandOnClickNode);
        });

        Wpf.Run(() =>
        {
            var select = new ElTreeSelect
            {
                Multiple = true,
                ShowCheckbox = true,
                DefaultExpandAll = true,
            };
            var root = BuildTreeNodes();
            select.Nodes.Add(root);
            var window = Wpf.ShowOffscreen(select, 320, 240);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                var list = M4TestUtil.FindDescendant<ListBox>(window)!;
                ClickTreeNodeByIndex(list, 1);
                Assert.True(select.SelectedValues is not null && select.SelectedValues.Cast<object?>().Any(v => Equals(v, "hz")));
                Assert.True(root.IsIndeterminate);

                list = M4TestUtil.FindDescendant<ListBox>(window)!;
                ClickTreeNodeByIndex(list, 2);
                Assert.True(select.SelectedValues is not null && select.SelectedValues.Cast<object?>().Any(v => Equals(v, "nb")));
                Assert.True(root.IsChecked);
            }
            finally
            {
                Close(window);
            }
        });

        Wpf.Run(() =>
        {
            var select = new ElTreeSelect
            {
                Multiple = true,
                ShowCheckbox = true,
                CheckStrictly = true,
            };
            var root = BuildTreeNodes();
            select.Nodes.Add(root);
            var window = Wpf.ShowOffscreen(select, 320, 240);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                var list = M4TestUtil.FindDescendant<ListBox>(window)!;
                ClickTreeNodeByIndex(list, 0);
                Assert.True(select.SelectedValues is not null && select.SelectedValues.Cast<object?>().Any(v => Equals(v, "zhejiang")));
                Assert.DoesNotContain("hz", select.SelectedValues!.Cast<object?>());
            }
            finally
            {
                Close(window);
            }
        });
    }

    [Fact]
    public void TreeSelect_AccordionLimitExpandClickAndFiltering_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElTreeSelect { Accordion = true };
            var rootA = new ElTreeNode { Label = "A", Value = "a" };
            rootA.Children.Add(new ElTreeNode { Label = "A1", Value = "a1" });
            var rootB = new ElTreeNode { Label = "B", Value = "b" };
            rootB.Children.Add(new ElTreeNode { Label = "B1", Value = "b1" });
            select.Nodes.Add(rootA);
            select.Nodes.Add(rootB);
            var window = Wpf.ShowOffscreen(select, 320, 240);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                var list = M4TestUtil.FindDescendant<ListBox>(window)!;
                list.SelectedItem = list.Items.Cast<ElTreeNode>().Single(n => n.Label == "A");
                M4TestUtil.RaiseKey(list, Key.Right);
                Wpf.DoEvents();
                Assert.True(rootA.IsExpanded);

                list = M4TestUtil.FindDescendant<ListBox>(window)!;
                list.SelectedItem = list.Items.Cast<ElTreeNode>().Single(n => n.Label == "B");
                M4TestUtil.RaiseKey(list, Key.Right);
                Wpf.DoEvents();
                Assert.False(rootA.IsExpanded);
                Assert.True(rootB.IsExpanded);
            }
            finally
            {
                Close(window);
            }
        });

        Wpf.Run(() =>
        {
            var select = new ElTreeSelect { Multiple = true, MultipleLimit = 1 };
            select.Nodes.Add(BuildTreeNodes());
            var window = Wpf.ShowOffscreen(select, 320, 240);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                var list = M4TestUtil.FindDescendant<ListBox>(window)!;
                list.SelectedItem = list.Items.Cast<ElTreeNode>().First(n => n.Label == "浙江");
                M4TestUtil.RaiseKey(list, Key.Right);
                Wpf.DoEvents();
                list = M4TestUtil.FindDescendant<ListBox>(window)!;
                list.SelectedItem = list.Items.Cast<ElTreeNode>().Single(n => n.Label == "杭州");
                M4TestUtil.RaiseKey(list, Key.Enter);
                Wpf.DoEvents();
                Assert.Single(select.SelectedValues!.Cast<object?>());

                list = M4TestUtil.FindDescendant<ListBox>(window)!;
                list.SelectedItem = list.Items.Cast<ElTreeNode>().Single(n => n.Label == "宁波");
                M4TestUtil.RaiseKey(list, Key.Enter);
                Wpf.DoEvents();
                Assert.Single(select.SelectedValues!.Cast<object?>());
            }
            finally
            {
                Close(window);
            }
        });

        Wpf.Run(() =>
        {
            var select = new ElTreeSelect();
            var root = BuildTreeNodes();
            select.Nodes.Add(root);
            var window = Wpf.ShowOffscreen(select, 320, 240);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                var list = M4TestUtil.FindDescendant<ListBox>(window)!;
                ClickTreeNodeByIndex(list, 0);
                M4TestUtil.WaitFor(() => root.IsExpanded);
                Assert.Null(select.SelectedValue);
            }
            finally
            {
                Close(window);
            }
        });

        Wpf.Run(() =>
        {
            var select = new ElTreeSelect { Filterable = true, FilterNodeMethod = (text, node) => Equals(node.Value, "hz") };
            select.Nodes.Add(BuildTreeNodes());
            var window = Wpf.ShowOffscreen(select, 320, 240);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                select.FilterText = "任意";
                var list = M4TestUtil.FindDescendant<ListBox>(window)!;
                var labels = list.Items.Cast<ElTreeNode>().Select(n => n.Label).ToList();
                Assert.Equal(new[] { "浙江", "杭州" }, labels);
            }
            finally
            {
                Close(window);
            }
        });

        Wpf.Run(() =>
        {
            var select = new ElTreeSelect { Filterable = true, AllowCreate = true };
            select.Nodes.Add(BuildTreeNodes());
            var window = Wpf.ShowOffscreen(select, 320, 240);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                select.FilterText = "新节点";
                var list = M4TestUtil.FindDescendant<ListBox>(window)!;
                var created = list.Items.Cast<ElTreeNode>().Single();
                Assert.Equal("新节点", created.Label);
                list.SelectedItem = created;
                M4TestUtil.RaiseKey(list, Key.Enter);
                Wpf.DoEvents();
                Assert.Equal("新节点", select.SelectedValue);
                Assert.False(select.IsDropDownOpen);
            }
            finally
            {
                Close(window);
            }
        });

        Wpf.Run(() =>
        {
            var calls = 0;
            var select = new ElTreeSelect
            {
                Filterable = true,
                RemoteMethod = async query =>
                {
                    calls++;
                    await Task.Delay(10);
                    return new[] { new ElTreeNode { Label = "远程-" + query, Value = "r-" + query } };
                },
            };
            var window = Wpf.ShowOffscreen(select, 320, 240);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                select.FilterText = "q1";
                M4TestUtil.WaitFor(() => calls == 1 && select.Nodes.Count == 1 && select.Nodes[0].Label == "远程-q1");
                Wpf.DoEvents();
                var list = M4TestUtil.FindDescendant<ListBox>(window)!;
                Assert.Equal("远程-q1", list.Items.Cast<ElTreeNode>().Single().Label);
            }
            finally
            {
                Close(window);
            }
        });
    }

    [Fact]
    public void AutoComplete_DebouncePlacementValueKeyAndUnmatched_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var calls = 0;
            var auto = new ElAutoComplete
            {
                Debounce = 150,
                FetchSuggestions = async query =>
                {
                    calls++;
                    await Task.CompletedTask;
                    return new[] { "北京-" + query };
                },
            };
            var window = Wpf.ShowOffscreen(auto, 320, 200);
            try
            {
                Wpf.DoEvents();
                var box = (TextBox)auto.Template!.FindName(ElAutoComplete.PartTextBox, auto)!;
                box.Text = "北";
                Wpf.DoEvents();
                Assert.Equal(0, calls);
                Assert.False(auto.IsDropDownOpen);

                M4TestUtil.WaitFor(() => calls == 1 && auto.IsDropDownOpen);
                var list = M4TestUtil.FindDescendant<ListBox>(window)!;
                Assert.Equal("北京-北", list.Items.Cast<ElSelectOption>().Single().Label);
            }
            finally
            {
                Close(window);
            }
        });

        Wpf.Run(() =>
        {
            var template = CreateEmptyTemplate();
            var auto = new ElAutoComplete
            {
                Suggestions = new[] { "北京", "上海" },
                HighlightFirstItem = true,
                FitInputWidth = true,
                Placement = OverlayPlacement.TopStart,
                SuggestionTemplate = template,
            };
            var window = Wpf.ShowOffscreen(auto, 320, 200);
            try
            {
                Wpf.DoEvents();
                var box = (TextBox)auto.Template!.FindName(ElAutoComplete.PartTextBox, auto)!;
                box.Text = "北";
                Wpf.DoEvents();
                var list = M4TestUtil.FindDescendant<ListBox>(window)!;
                Assert.Same(template, list.ItemTemplate);
                Assert.NotNull(list.SelectedItem);
                Assert.Equal("北京", list.Items.Cast<ElSelectOption>().First().Label);
                M4TestUtil.RaiseKey(list, Key.Enter);
                Wpf.DoEvents();
                Assert.Equal("北京", auto.SelectedItem);
                Assert.Equal("北京", auto.Text);
            }
            finally
            {
                Close(window);
            }
        });

        Wpf.Run(() =>
        {
            var shanghai = new ParityAutoCity { Name = "上海", Code = "sh" };
            var auto = new ElAutoComplete
            {
                Suggestions = new[] { shanghai },
                DisplayMemberPath = "Name",
                ValueKey = "Code",
            };
            var window = Wpf.ShowOffscreen(auto, 320, 200);
            try
            {
                Wpf.DoEvents();
                var box = (TextBox)auto.Template!.FindName(ElAutoComplete.PartTextBox, auto)!;
                box.Text = "上";
                Wpf.DoEvents();
                var list = M4TestUtil.FindDescendant<ListBox>(window)!;
                list.SelectedItem = list.Items.Cast<ElSelectOption>().First();
                M4TestUtil.RaiseKey(list, Key.Enter);
                Wpf.DoEvents();
                Assert.Equal("sh", auto.SelectedItem);
                Assert.Equal("上海", auto.Text);
            }
            finally
            {
                Close(window);
            }
        });

        Wpf.Run(() =>
        {
            var auto = new ElAutoComplete { SelectWhenUnmatched = true };
            var picked = 0;
            auto.SuggestionSelected += (_, _) => picked++;
            var window = Wpf.ShowOffscreen(auto, 320, 200);
            try
            {
                Wpf.DoEvents();
                auto.Text = "自定义文本";
                M4TestUtil.RaiseKey(auto, Key.Enter);
                Wpf.DoEvents();
                Assert.Equal("自定义文本", auto.SelectedItem);
                Assert.Equal(1, picked);
            }
            finally
            {
                Close(window);
            }
        });
    }

    [Fact]
    public void Upload_BeforeHooksTransportControlledListAndListType_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var transport = new ParityTransport();
            var upload = new ElUpload
            {
                Transport = transport,
                AutoUpload = false,
                BeforeUpload = file => file.Name != "blocked.txt",
                Headers = new Dictionary<string, string> { ["Authorization"] = "token" },
                Data = new Dictionary<string, object?> { ["biz"] = "ok" },
                WithCredentials = true,
                Name = "upload",
            };
            var rejected = 0;
            var changed = 0;
            upload.FileRejected += (_, _) => rejected++;
            upload.Change += (_, _) => changed++;
            var window = Wpf.ShowOffscreen(upload, 360, 280);
            try
            {
                Wpf.DoEvents();
                upload.AddFiles(new[]
                {
                    new ElUploadFile { Name = "blocked.txt" },
                    new ElUploadFile { Name = "good.txt" },
                });
                Assert.Single(upload.Files);
                Assert.Equal("good.txt", upload.Files[0].Name);
                Assert.Equal(1, rejected);
                Assert.True(changed >= 1);
            }
            finally
            {
                Close(window);
            }

            var transportUpload = new ElUpload
            {
                Transport = transport,
                AutoUpload = true,
                Headers = new Dictionary<string, string> { ["Authorization"] = "token" },
                Data = new Dictionary<string, object?> { ["biz"] = "ok" },
                WithCredentials = true,
                Name = "upload",
            };
            var transportWindow = Wpf.ShowOffscreen(transportUpload, 360, 280);
            try
            {
                Wpf.DoEvents();
                var file = new ElUploadFile { Name = "a.txt" };
                transportUpload.AddFile(file);
                M4TestUtil.WaitFor(() => file.Status == ElUploadFileStatus.Success);
                Assert.Same(file, transport.LastFile);
                Assert.Equal("token", file.Headers!["Authorization"]);
                Assert.Equal("ok", file.FormData!["biz"]);
                Assert.True(file.WithCredentials);
                Assert.Equal("upload", file.FieldName);
            }
            finally
            {
                Close(transportWindow);
            }
        });

        Wpf.Run(() =>
        {
            var upload = new ElUpload
            {
                AutoUpload = false,
                BeforeRemove = file => file.Name != "keep.txt",
            };
            var removed = 0;
            var changed = 0;
            upload.Remove += (_, _) => removed++;
            upload.Change += (_, _) => changed++;
            var window = Wpf.ShowOffscreen(upload, 360, 280);
            try
            {
                Wpf.DoEvents();
                var keep = new ElUploadFile { Name = "keep.txt" };
                var drop = new ElUploadFile { Name = "drop.txt" };
                upload.AddFiles(new[] { keep, drop });
                upload.RemoveFile(keep);
                Assert.Contains(keep, upload.Files);
                Assert.Equal(0, removed);

                upload.RemoveFile(drop);
                Assert.DoesNotContain(drop, upload.Files);
                Assert.Equal(1, removed);
                Assert.True(changed >= 2);

                var extra = new ElUploadFile { Name = "extra.txt" };
                upload.AddFile(extra);
                upload.ClearFiles();
                Assert.Single(upload.Files);
                Assert.Same(keep, upload.Files[0]);
            }
            finally
            {
                Close(window);
            }
        });

        Wpf.Run(() =>
        {
            var external = new ObservableCollection<ElUploadFile>();
            var upload = new ElUpload { AutoUpload = false, FileList = external };
            var window = Wpf.ShowOffscreen(upload, 360, 280);
            try
            {
                Wpf.DoEvents();
                var first = new ElUploadFile { Name = "a.txt" };
                upload.AddFile(first);
                Assert.Same(first, Assert.Single(external));

                var second = new ElUploadFile { Name = "b.txt" };
                external.Add(second);
                Wpf.DoEvents();
                Assert.Equal(2, upload.Files.Count);
                Assert.Contains(second, upload.Files);

                upload.RemoveFile(first);
                Wpf.DoEvents();
                Assert.Single(external);
                Assert.Same(second, external[0]);
            }
            finally
            {
                Close(window);
            }
        });

        Wpf.Run(() =>
        {
            var upload = new ElUpload { AutoUpload = false, ListType = ElUploadListType.Picture };
            var previewed = 0;
            var removed = 0;
            upload.Preview += (_, _) => previewed++;
            upload.Remove += (_, _) => removed++;
            var window = Wpf.ShowOffscreen(upload, 360, 280);
            try
            {
                Wpf.DoEvents();
                var list = (ItemsControl)upload.Template!.FindName(ElUpload.PartList, upload)!;
                Assert.IsType<WrapPanel>(list.ItemsPanel.LoadContent());
                Assert.Same(upload.TryFindResource("ElUploadPictureItemTemplate"), list.ItemTemplate);

                upload.ListType = ElUploadListType.Text;
                Wpf.DoEvents();
                Assert.IsType<StackPanel>(list.ItemsPanel.LoadContent());
                Assert.Same(upload.TryFindResource("ElUploadFileItemTemplate"), list.ItemTemplate);

                var file = new ElUploadFile
                {
                    Name = "photo.png",
                    Url = "pack://application:,,,/preview.png",
                };
                upload.AddFile(file);
                upload.UpdateLayout();
                Wpf.DoEvents();
                var previewButton = M4TestUtil.FindDescendants<Button>(upload).FirstOrDefault(b => b.Name == "Preview");
                Assert.NotNull(previewButton);
                M4TestUtil.Click(previewButton!);
                Wpf.DoEvents();
                Assert.Equal(1, previewed);
                Assert.Contains(file, upload.Files);

                var removeButton = M4TestUtil.FindDescendants<Button>(upload).FirstOrDefault(b => b.Name == "Remove");
                Assert.NotNull(removeButton);
                M4TestUtil.Click(removeButton!);
                Wpf.DoEvents();
                Assert.Equal(1, removed);
                Assert.DoesNotContain(file, upload.Files);
            }
            finally
            {
                Close(window);
            }
        });
    }

    [Fact]
    public void Transfer_FilterFormatOrderTemplateButtonsAndSize_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var people = new[]
            {
                new ElTransferItem { Key = 1, Label = "张三" },
                new ElTransferItem { Key = 2, Label = "李四" },
                new ElTransferItem { Key = 3, Label = "王五" },
            };
            var transfer = new ElTransfer
            {
                ItemsSource = people,
                TargetValues = new List<object?> { 1, 3 },
                Filterable = true,
                FilterMethod = (item, keyword) => item.Label.StartsWith(keyword, StringComparison.Ordinal),
                ButtonTexts = new[] { "右移", "全右", "左移", "全左" },
                Format = item => item.Label + "(" + item.Key + ")",
                TargetOrder = ElTransferTargetOrder.Unshift,
                ItemTemplate = CreateEmptyTemplate(),
                Size = ElSize.Small,
            };
            Assert.Equal("请输入搜索内容", new ElTransfer().FilterPlaceholder);
            Assert.Equal(ElTransferTargetOrder.Original, new ElTransfer().TargetOrder);
            Assert.Null(new ElTransfer().FilterMethod);
            Assert.Null(new ElTransfer().ButtonTexts);
            Assert.Null(new ElTransfer().Format);
            Assert.Null(new ElTransfer().ItemTemplate);
            Assert.Null(new ElTransfer().Size);
            Assert.Equal("请输入搜索内容", transfer.FilterPlaceholder);

            var window = Wpf.ShowOffscreen(transfer, 640, 340);
            try
            {
                Wpf.DoEvents();
                var toRight = (Button)transfer.Template!.FindName(ElTransfer.PartToRight, transfer)!;
                var allRight = (Button)transfer.Template.FindName(ElTransfer.PartAllRight, transfer)!;
                var toLeft = (Button)transfer.Template.FindName(ElTransfer.PartToLeft, transfer)!;
                var allLeft = (Button)transfer.Template.FindName(ElTransfer.PartAllLeft, transfer)!;
                Assert.Equal("右移", toRight.Content);
                Assert.Equal("全右", allRight.Content);
                Assert.Equal("左移", toLeft.Content);
                Assert.Equal("全左", allLeft.Content);

                var leftList = (ListBox)transfer.Template.FindName(ElTransfer.PartLeftList, transfer)!;
                var rightList = (ListBox)transfer.Template.FindName(ElTransfer.PartRightList, transfer)!;
                Assert.Same(transfer.ItemTemplate, leftList.ItemTemplate);
                Assert.Same(transfer.ItemTemplate, rightList.ItemTemplate);
                Assert.Equal(new[] { "李四(2)" }, transfer.LeftItems.Select(i => i.DisplayLabel).ToArray());
                Assert.Equal(new[] { "王五(3)", "张三(1)" }, transfer.RightItems.Select(i => i.DisplayLabel).ToArray());

                var smallFont = transfer.TryFindResource("ElFontSizeExtraSmall");
                Assert.NotNull(smallFont);
                Assert.Equal((double)smallFont, leftList.FontSize);
                transfer.Size = ElSize.Large;
                var largeFont = transfer.TryFindResource("ElFontSizeMedium");
                Assert.NotNull(largeFont);
                Assert.Equal((double)largeFont, leftList.FontSize);

                var leftFilter = (TextBox)transfer.Template.FindName(ElTransfer.PartLeftFilter, transfer)!;
                leftFilter.Text = "李";
                Wpf.DoEvents();
                Assert.Equal(new[] { "李四(2)" }, transfer.LeftItems.Select(i => i.DisplayLabel).ToArray());

                transfer.TargetOrder = ElTransferTargetOrder.Original;
                Wpf.DoEvents();
                Assert.Equal(new[] { "张三(1)", "王五(3)" }, transfer.RightItems.Select(i => i.DisplayLabel).ToArray());
            }
            finally
            {
                Close(window);
            }
        });
    }

    [Fact]
    public void ColorPicker_ColorFormatAndHsvPanel_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElColorPicker { Value = "#409EFF" };
            Assert.Equal(ElColorFormat.Hex, picker.ColorFormat);
            Assert.Equal("#409EFF", picker.DisplayText);
            Assert.True(picker.Teleported);
            Assert.Null(picker.PopperClass);
            Assert.True(picker.ShowEyedropper);

            picker.ColorFormat = ElColorFormat.Rgb;
            Assert.Equal("rgb(64, 158, 255)", picker.DisplayText);
            picker.ColorFormat = ElColorFormat.Hsl;
            Assert.StartsWith("hsl(", picker.DisplayText);
            Assert.EndsWith(")", picker.DisplayText);
        });

        Wpf.Run(() =>
        {
            Assert.True(ElColorPickerMath.TryParseAny("rgb(64, 158, 255)", true, out var format, out var hex));
            Assert.Equal(ElColorFormat.Rgb, format);
            Assert.Equal("#FF409EFF", hex);
            Assert.True(ElColorUtil.TryParse(hex, out var color));
            Assert.Equal("rgb(64, 158, 255)", ElColorPickerMath.Format(color, ElColorFormat.Rgb, false));
        });

        Wpf.Run(() =>
        {
            var picker = new ElColorPicker
            {
                Value = "#409EFF",
                PopperClass = "CustomSurface",
                ShowEyedropper = true,
            };
            picker.Resources["CustomSurface"] = new Style(typeof(Border));
            var window = Wpf.ShowOffscreen(picker, 300, 160);
            try
            {
                Wpf.DoEvents();
                picker.IsDropDownOpen = true;
                Wpf.DoEvents();
                Assert.Equal(1, OverlayManager.GetOpenCount(window));
                var eyedropper = M4TestUtil.FindDescendants<Button>(window)
                    .FirstOrDefault(b => string.Equals(b.Content as string, "吸管取色", StringComparison.Ordinal));
                Assert.NotNull(eyedropper);

                picker.ShowEyedropper = false;
                picker.IsDropDownOpen = false;
                Wpf.DoEvents();
                picker.IsDropDownOpen = true;
                Wpf.DoEvents();
                Assert.DoesNotContain(
                    M4TestUtil.FindDescendants<Button>(window),
                    b => string.Equals(b.Content as string, "吸管取色", StringComparison.Ordinal));
            }
            finally
            {
                Close(window);
            }
        });
    }
}
