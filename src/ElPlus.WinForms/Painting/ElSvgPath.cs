using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace ElPlus.WinForms;

/// <summary>
/// SVG path 数据（<c>d</c> 属性）到 GDI+ <see cref="GraphicsPath"/> 的解析器。
/// 支持 M/m、L/l、H/h、V/v、C/c、S/s、Q/q、T/t、A/a、Z/z 全部命令与隐式重复坐标组，
/// 填充规则采用 SVG 默认的 nonzero（<see cref="FillMode.Winding"/>）。
/// </summary>
internal static class ElSvgPath
{
    /// <summary>解析单段 SVG path 数据。</summary>
    internal static GraphicsPath Parse(string data)
    {
        var path = new GraphicsPath(FillMode.Winding);
        ParseInto(data, path);
        return path;
    }

    /// <summary>把多段 SVG path（同一图标的多条 path）合并进同一个 GraphicsPath。</summary>
    internal static GraphicsPath ParseAll(string[] datas)
    {
        var path = new GraphicsPath(FillMode.Winding);
        foreach (var data in datas)
        {
            ParseInto(data, path);
        }

        return path;
    }

    private static void ParseInto(string data, GraphicsPath path)
    {
        var scanner = new Scanner(data);
        var cmd = '\0';
        float cx = 0f, cy = 0f, sx = 0f, sy = 0f;
        float lastCubicX = 0f, lastCubicY = 0f;
        float lastQuadX = 0f, lastQuadY = 0f;
        var previous = '\0';

        while (true)
        {
            scanner.SkipSeparators();
            if (scanner.End)
            {
                break;
            }

            if (scanner.TryReadCommand(out var letter))
            {
                cmd = letter;
            }
            else if (cmd == '\0')
            {
                throw new FormatException("SVG path 缺少命令字母。");
            }

            switch (cmd)
            {
                case 'M':
                case 'm':
                {
                    var x = scanner.ReadNumber();
                    var y = scanner.ReadNumber();
                    if (cmd == 'm')
                    {
                        x += cx;
                        y += cy;
                    }

                    cx = sx = x;
                    cy = sy = y;
                    path.StartFigure();
                    path.AddLine(cx, cy, cx, cy);
                    previous = cmd;
                    cmd = cmd == 'm' ? 'l' : 'L';
                    break;
                }
                case 'L':
                case 'l':
                {
                    var x = scanner.ReadNumber();
                    var y = scanner.ReadNumber();
                    if (cmd == 'l')
                    {
                        x += cx;
                        y += cy;
                    }

                    path.AddLine(cx, cy, x, y);
                    cx = x;
                    cy = y;
                    previous = cmd;
                    break;
                }
                case 'H':
                case 'h':
                {
                    var x = scanner.ReadNumber();
                    if (cmd == 'h')
                    {
                        x += cx;
                    }

                    path.AddLine(cx, cy, x, cy);
                    cx = x;
                    previous = cmd;
                    break;
                }
                case 'V':
                case 'v':
                {
                    var y = scanner.ReadNumber();
                    if (cmd == 'v')
                    {
                        y += cy;
                    }

                    path.AddLine(cx, cy, cx, y);
                    cy = y;
                    previous = cmd;
                    break;
                }
                case 'C':
                case 'c':
                {
                    var x1 = scanner.ReadNumber();
                    var y1 = scanner.ReadNumber();
                    var x2 = scanner.ReadNumber();
                    var y2 = scanner.ReadNumber();
                    var x = scanner.ReadNumber();
                    var y = scanner.ReadNumber();
                    if (cmd == 'c')
                    {
                        x1 += cx;
                        y1 += cy;
                        x2 += cx;
                        y2 += cy;
                        x += cx;
                        y += cy;
                    }

                    path.AddBezier(cx, cy, x1, y1, x2, y2, x, y);
                    lastCubicX = x2;
                    lastCubicY = y2;
                    cx = x;
                    cy = y;
                    previous = cmd;
                    break;
                }
                case 'S':
                case 's':
                {
                    var x2 = scanner.ReadNumber();
                    var y2 = scanner.ReadNumber();
                    var x = scanner.ReadNumber();
                    var y = scanner.ReadNumber();
                    if (cmd == 's')
                    {
                        x2 += cx;
                        y2 += cy;
                        x += cx;
                        y += cy;
                    }

                    var reflect = previous is 'C' or 'c' or 'S' or 's';
                    var x1 = reflect ? 2f * cx - lastCubicX : cx;
                    var y1 = reflect ? 2f * cy - lastCubicY : cy;
                    path.AddBezier(cx, cy, x1, y1, x2, y2, x, y);
                    lastCubicX = x2;
                    lastCubicY = y2;
                    cx = x;
                    cy = y;
                    previous = cmd;
                    break;
                }
                case 'Q':
                case 'q':
                {
                    var qx = scanner.ReadNumber();
                    var qy = scanner.ReadNumber();
                    var x = scanner.ReadNumber();
                    var y = scanner.ReadNumber();
                    if (cmd == 'q')
                    {
                        qx += cx;
                        qy += cy;
                        x += cx;
                        y += cy;
                    }

                    AddQuadratic(path, cx, cy, qx, qy, x, y);
                    lastQuadX = qx;
                    lastQuadY = qy;
                    cx = x;
                    cy = y;
                    previous = cmd;
                    break;
                }
                case 'T':
                case 't':
                {
                    var x = scanner.ReadNumber();
                    var y = scanner.ReadNumber();
                    if (cmd == 't')
                    {
                        x += cx;
                        y += cy;
                    }

                    var reflect = previous is 'Q' or 'q' or 'T' or 't';
                    var qx = reflect ? 2f * cx - lastQuadX : cx;
                    var qy = reflect ? 2f * cy - lastQuadY : cy;
                    AddQuadratic(path, cx, cy, qx, qy, x, y);
                    lastQuadX = qx;
                    lastQuadY = qy;
                    cx = x;
                    cy = y;
                    previous = cmd;
                    break;
                }
                case 'A':
                case 'a':
                {
                    var rx = scanner.ReadNumber();
                    var ry = scanner.ReadNumber();
                    var rotation = scanner.ReadNumber();
                    var largeArc = scanner.ReadFlag();
                    var sweep = scanner.ReadFlag();
                    var x = scanner.ReadNumber();
                    var y = scanner.ReadNumber();
                    if (cmd == 'a')
                    {
                        x += cx;
                        y += cy;
                    }

                    AddSvgArc(path, cx, cy, rx, ry, rotation, largeArc != 0, sweep != 0, x, y);
                    cx = x;
                    cy = y;
                    previous = cmd;
                    break;
                }
                case 'Z':
                case 'z':
                {
                    path.CloseFigure();
                    cx = sx;
                    cy = sy;
                    previous = cmd;
                    cmd = '\0';
                    break;
                }
                default:
                    throw new FormatException($"不支持的 SVG path 命令: {cmd}");
            }
        }
    }

    private static void AddQuadratic(GraphicsPath path, float x0, float y0, float qx, float qy, float x, float y)
    {
        var c1x = x0 + (2f / 3f) * (qx - x0);
        var c1y = y0 + (2f / 3f) * (qy - y0);
        var c2x = x + (2f / 3f) * (qx - x);
        var c2y = y + (2f / 3f) * (qy - y);
        path.AddBezier(x0, y0, c1x, c1y, c2x, c2y, x, y);
    }

    /// <summary>按 W3C SVG 规范把端点参数化的椭圆弧转成若干段三次贝塞尔并追加到路径。</summary>
    private static void AddSvgArc(
        GraphicsPath path,
        float x1,
        float y1,
        float rx,
        float ry,
        float xAxisRotationDegrees,
        bool largeArc,
        bool sweep,
        float x2,
        float y2)
    {
        if (rx == 0f || ry == 0f || (Math.Abs(x1 - x2) < 1e-6f && Math.Abs(y1 - y2) < 1e-6f))
        {
            if (Math.Abs(x1 - x2) > 1e-6f || Math.Abs(y1 - y2) > 1e-6f)
            {
                path.AddLine(x1, y1, x2, y2);
            }

            return;
        }

        rx = Math.Abs(rx);
        ry = Math.Abs(ry);
        double phi = xAxisRotationDegrees * Math.PI / 180.0;
        double cosPhi = Math.Cos(phi);
        double sinPhi = Math.Sin(phi);

        double dx = (x1 - x2) / 2.0;
        double dy = (y1 - y2) / 2.0;
        double x1p = cosPhi * dx + sinPhi * dy;
        double y1p = -sinPhi * dx + cosPhi * dy;

        double rxSq = (double)rx * rx;
        double rySq = (double)ry * ry;
        double x1pSq = x1p * x1p;
        double y1pSq = y1p * y1p;
        double lambda = x1pSq / rxSq + y1pSq / rySq;
        if (lambda > 1.0)
        {
            var scale = Math.Sqrt(lambda);
            rx = (float)(rx * scale);
            ry = (float)(ry * scale);
            rxSq = (double)rx * rx;
            rySq = (double)ry * ry;
        }

        double numerator = rxSq * rySq - rxSq * y1pSq - rySq * x1pSq;
        double denominator = rxSq * y1pSq + rySq * x1pSq;
        double coefficient = denominator <= 0.0
            ? 0.0
            : Math.Sqrt(Math.Max(0.0, numerator / denominator)) * ((largeArc == sweep) ? -1.0 : 1.0);

        double cxp = coefficient * rx * y1p / ry;
        double cyp = coefficient * -ry * x1p / rx;
        double centerX = cosPhi * cxp - sinPhi * cyp + (x1 + x2) / 2.0;
        double centerY = sinPhi * cxp + cosPhi * cyp + (y1 + y2) / 2.0;

        double ux = (x1p - cxp) / rx;
        double uy = (y1p - cyp) / ry;
        double vx = (-x1p - cxp) / rx;
        double vy = (-y1p - cyp) / ry;
        double startAngle = Math.Atan2(uy, ux);
        double delta = Math.Atan2(ux * vy - uy * vx, ux * vx + uy * vy);

        if (!sweep && delta > 0.0)
        {
            delta -= 2.0 * Math.PI;
        }
        else if (sweep && delta < 0.0)
        {
            delta += 2.0 * Math.PI;
        }

        var segments = Math.Max(1, (int)Math.Ceiling(Math.Abs(delta) / (Math.PI / 2.0)));
        double step = delta / segments;
        double t1 = startAngle;
        double px = x1;
        double py = y1;
        for (var i = 0; i < segments; i++)
        {
            double t2 = t1 + step;
            double alpha = Math.Sin(t2 - t1) * (Math.Sqrt(4.0 + 3.0 * Math.Tan((t2 - t1) / 2.0) * Math.Tan((t2 - t1) / 2.0)) - 1.0) / 3.0;

            double cosT1 = Math.Cos(t1), sinT1 = Math.Sin(t1);
            double cosT2 = Math.Cos(t2), sinT2 = Math.Sin(t2);

            double ex1 = centerX + rx * cosT1 * cosPhi - ry * sinT1 * sinPhi;
            double ey1 = centerY + rx * cosT1 * sinPhi + ry * sinT1 * cosPhi;
            double ex2 = centerX + rx * cosT2 * cosPhi - ry * sinT2 * sinPhi;
            double ey2 = centerY + rx * cosT2 * sinPhi + ry * sinT2 * cosPhi;

            double dx1 = -rx * sinT1 * cosPhi - ry * cosT1 * sinPhi;
            double dy1 = -rx * sinT1 * sinPhi + ry * cosT1 * cosPhi;
            double dx2 = -rx * sinT2 * cosPhi - ry * cosT2 * sinPhi;
            double dy2 = -rx * sinT2 * sinPhi + ry * cosT2 * cosPhi;

            double c1x = ex1 + alpha * dx1;
            double c1y = ey1 + alpha * dy1;
            double c2x = ex2 - alpha * dx2;
            double c2y = ey2 - alpha * dy2;

            path.AddBezier(
                (float)px,
                (float)py,
                (float)c1x,
                (float)c1y,
                (float)c2x,
                (float)c2y,
                (float)ex2,
                (float)ey2);
            px = ex2;
            py = ey2;
            t1 = t2;
        }
    }

    /// <summary>顺序扫描 SVG path 文本：命令字母、数字与单字符标志位（弧命令的 0 / 1）。</summary>
    private struct Scanner
    {
        private readonly string _text;
        private int _index;

        public Scanner(string text)
        {
            _text = text ?? string.Empty;
            _index = 0;
        }

        public bool End
        {
            get
            {
                SkipSeparators();
                return _index >= _text.Length;
            }
        }

        public void SkipSeparators()
        {
            while (_index < _text.Length)
            {
                var c = _text[_index];
                if (char.IsWhiteSpace(c) || c == ',')
                {
                    _index++;
                }
                else
                {
                    break;
                }
            }
        }

        public bool TryReadCommand(out char command)
        {
            SkipSeparators();
            if (_index < _text.Length && char.IsLetter(_text[_index]))
            {
                command = _text[_index++];
                return true;
            }

            command = '\0';
            return false;
        }

        public float ReadNumber()
        {
            SkipSeparators();
            var start = _index;
            if (_index < _text.Length && (_text[_index] == '+' || _text[_index] == '-'))
            {
                _index++;
            }

            var digits = false;
            while (_index < _text.Length && _text[_index] >= '0' && _text[_index] <= '9')
            {
                _index++;
                digits = true;
            }

            if (_index < _text.Length && _text[_index] == '.')
            {
                _index++;
                while (_index < _text.Length && _text[_index] >= '0' && _text[_index] <= '9')
                {
                    _index++;
                    digits = true;
                }
            }

            if (!digits)
            {
                throw new FormatException("SVG path 数字格式非法。");
            }

            if (_index < _text.Length && (_text[_index] == 'e' || _text[_index] == 'E'))
            {
                var save = _index;
                _index++;
                if (_index < _text.Length && (_text[_index] == '+' || _text[_index] == '-'))
                {
                    _index++;
                }

                var exponentDigits = false;
                while (_index < _text.Length && _text[_index] >= '0' && _text[_index] <= '9')
                {
                    _index++;
                    exponentDigits = true;
                }

                if (!exponentDigits)
                {
                    _index = save;
                }
            }

            return float.Parse(_text.Substring(start, _index - start), NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        public int ReadFlag()
        {
            SkipSeparators();
            if (_index >= _text.Length || (_text[_index] != '0' && _text[_index] != '1'))
            {
                throw new FormatException("SVG path 弧标志位必须为 0 或 1。");
            }

            return _text[_index++] - '0';
        }
    }
}
