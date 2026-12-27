using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

public partial class ElSelect
{

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        var disabled = !Enabled;
        var focused = Focused || _dropdownOpen;
        var background = disabled ? theme.Color("DisabledBg") : theme.Color("BgBase");
        var borderColor = disabled
            ? theme.Color("DisabledBorder")
            : IsInvalid
                ? theme.Color("Danger")
                : focused ? theme.Color("Primary") : IsHover ? theme.Color("BorderLight") : theme.Color("Border");
        ElPainter.FillRounded(g, bounds, radius, background);
        ElPainter.DrawRounded(g, bounds, radius, borderColor, focused ? ScaleF(1.5f) : 1f);

        var padding = theme.InputPadding(EffectiveSize);
        var left = bounds.X + ScaleDip((float)padding.Left);
        if (!string.IsNullOrEmpty(PrefixIcon))
        {
            var size = ScaleDip(16);
            var rect = new RectangleF(left, bounds.Y + (bounds.Height - size) / 2f, size, size);
            var iconFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
            ElPainter.DrawText(
                g,
                PrefixIcon,
                Rectangle.Round(rect),
                iconFont,
                disabled ? theme.Color("DisabledText") : theme.Color("TextSecondary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            left += size + ScaleDip(4);
        }

        var arrowWidth = ScaleDip(22);
        var hasSelection = _multiple ? _selectedOptions.Count > 0 : SelectedIndex >= 0;
        var showClear = Clearable && hasSelection && !disabled && (IsHover || focused);
        var clearWidth = showClear ? ScaleDip(20) : 0;
        var suffixWidth = string.IsNullOrEmpty(SuffixIcon) ? 0 : ScaleDip(20);
        var textRight = bounds.Right - arrowWidth - clearWidth - suffixWidth;

        var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        _tagRects = Array.Empty<RectangleF>();
        if (_multiple && _selectedOptions.Count > 0 && !_filterable)
        {
            DrawTags(g, theme, bounds, left, textRight, disabled);
        }
        else if (!_filterable)
        {
            var text = hasSelection ? DisplayText : Placeholder;
            var color = hasSelection
                ? (disabled ? theme.Color("DisabledText") : theme.Color("TextRegular"))
                : theme.Color("TextPlaceholder");
            if (!string.IsNullOrEmpty(text))
            {
                ElPainter.DrawText(
                    g,
                    text,
                    new Rectangle((int)left, (int)bounds.Y, Math.Max(0, (int)(textRight - left)), (int)bounds.Height),
                    font,
                    color,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }
        }

        if (showClear)
        {
            _clearRect = new RectangleF(bounds.Right - arrowWidth - ScaleDip(18), bounds.Y + (bounds.Height - ScaleDip(18)) / 2f, ScaleDip(18), ScaleDip(18));
            var clearFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeMedium), FontStyle.Regular, DpiScale);
            ElPainter.DrawText(
                g,
                ClearIcon,
                Rectangle.Round(_clearRect),
                clearFont,
                theme.Color("TextPlaceholder"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
        else
        {
            _clearRect = RectangleF.Empty;
        }

        if (!string.IsNullOrEmpty(SuffixIcon))
        {
            var size = ScaleDip(16);
            var rect = new RectangleF(textRight + ScaleDip(2), bounds.Y + (bounds.Height - size) / 2f, size, size);
            var iconFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
            ElPainter.DrawText(
                g,
                SuffixIcon,
                Rectangle.Round(rect),
                iconFont,
                disabled ? theme.Color("DisabledText") : theme.Color("TextSecondary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        var arrowRect = new RectangleF(bounds.Right - arrowWidth, bounds.Y, arrowWidth, bounds.Height);
        var arrowFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        ElPainter.DrawText(
            g,
            _dropdownOpen ? "▴" : "▾",
            Rectangle.Round(arrowRect),
            arrowFont,
            disabled ? theme.Color("DisabledText") : theme.Color("TextSecondary"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

        if (Focused && ShowFocusCues && Enabled)
        {
            ElPainter.DrawFocusRing(g, RectangleF.Inflate(bounds, -1, -1), Math.Max(0, radius - 1), theme.Color("PrimaryLight5"), ScaleF(1.5f));
        }
    }

    private string LabelOf(ElOption option) => DisplayMemberPath?.Invoke(option) ?? option.Label;

    private void DrawTags(Graphics g, ElWinTheme theme, RectangleF bounds, float left, float right, bool disabled)
    {
        var tagHeight = Math.Max(1, bounds.Height - ScaleDip(10));
        var padX = ScaleDip(6);
        var closeSize = ScaleDip(12);
        var gap = ScaleDip(4);
        var y = bounds.Y + (bounds.Height - tagHeight) / 2f;
        var limit = _collapseTags ? Math.Max(0, _maxCollapseTags) : _selectedOptions.Count;
        var rects = new List<RectangleF>();
        var tagFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
        var closeFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);

        for (var i = 0; i < _selectedOptions.Count && i < limit; i++)
        {
            var text = LabelOf(_selectedOptions[i]);
            var textWidth = TextRenderer.MeasureText(g, text, tagFont, Size.Empty, TextFormatFlags.SingleLine).Width;
            var tagWidth = padX * 2 + textWidth + closeSize + gap;
            if (left + tagWidth > right)
            {
                break;
            }

            var tagRect = new RectangleF(left, y, tagWidth, tagHeight);
            rects.Add(tagRect);
            var tagColor = disabled ? theme.Color("DisabledBg") : theme.Color("FillLight");
            ElPainter.FillRounded(g, tagRect, ScaleF(2), tagColor);
            ElPainter.DrawText(
                g,
                text,
                new Rectangle((int)(tagRect.X + padX), (int)tagRect.Y, Math.Max(0, textWidth + 1), (int)tagRect.Height),
                tagFont,
                disabled ? theme.Color("DisabledText") : theme.Color("TextRegular"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            ElPainter.DrawText(
                g,
                "×",
                new Rectangle((int)(tagRect.Right - closeSize - padX / 2), (int)tagRect.Y, closeSize, (int)tagRect.Height),
                closeFont,
                theme.Color("TextPlaceholder"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            left += tagWidth + gap;
        }

        var collapsed = CollapsedTagsText;
        if (!string.IsNullOrEmpty(collapsed) && left + ScaleDip(28) <= right)
        {
            var rect = new RectangleF(left, y, ScaleDip(28), tagHeight);
            ElPainter.FillRounded(g, rect, ScaleF(2), theme.Color("FillLight"));
            ElPainter.DrawText(
                g,
                collapsed,
                Rectangle.Round(rect),
                tagFont,
                theme.Color("TextSecondary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        _tagRects = rects.ToArray();
    }

}
