using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Hotzone.Converters;

namespace Hotzone.App;

/// <summary>
/// 앱·트레이 아이콘: 앱의 원형 메뉴를 그대로 줄인 그림. 파란 조각과 가운데 원, 그리고 커서가 올라간 듯 튀어나온 주황 조각 하나.
/// 16px 트레이에서도 조각이 붙지 않도록 조각 수와 틈을 크기마다 따로 정해 그린다. exe 아이콘(app.ico)도 같은 그림으로 만든다.
/// </summary>
internal static class TrayIcon
{
    private static readonly int[] Sizes = [16, 20, 24, 32, 40, 48, 64, 256];

    // 정적 필드는 적힌 순서대로 만들어지므로 ImageSource보다 먼저 있어야 한다
    private static readonly Brush Blue = new LinearGradientBrush(Color.FromRgb(0x5C, 0xB0, 0xFF), Color.FromRgb(0x1A, 0x78, 0xF2), 90);
    private static readonly Brush Orange = new LinearGradientBrush(Color.FromRgb(0xFF, 0xA2, 0x3A), Color.FromRgb(0xF4, 0x61, 0x0B), 90);
    private static readonly Brush HubBlue = new SolidColorBrush(Color.FromRgb(0x1A, 0x78, 0xF2));

    /// <summary>환경설정 머리 등에 쓰는 큰 그림.</summary>
    public static ImageSource ImageSource { get; } = Render(256);

    /// <summary>트레이용 아이콘 (작은 크기를 따로 그린 ICO).</summary>
    public static System.Drawing.Icon Create()
    {
        var stream = new MemoryStream();
        WriteIco(stream);
        stream.Position = 0;
        // 화면 배율에 맞는 크기를 고른다 (100% 16px, 150% 24px, 200% 32px)
        return new System.Drawing.Icon(stream, System.Windows.Forms.SystemInformation.SmallIconSize);
    }

    /// <summary>개발용: exe 아이콘 파일을 만든다 (<c>--make-icon 경로</c>).</summary>
    public static void SaveIco(string path)
    {
        using var file = File.Create(path);
        WriteIco(file);
    }

    private static void WriteIco(Stream stream) =>
        IcoConverter.Write(stream, Sizes.Select(s => (s, Png(Render(s)))).ToList());

    private static BitmapSource Render(int size)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen()) Draw(dc, size);
        var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }

    private static void Draw(DrawingContext dc, int size)
    {
        var small = size <= 24;
        var count = small ? 5 : 6;
        double outer = size * 0.425, inner = size * 0.215;
        var gap = size switch { 16 => 1.3, 20 => 1.5, 24 => 1.7, 32 => 2.1, 40 => 2.6, 48 => 3, _ => size * 0.058 };
        var hub = size switch { 16 => 2.1, 20 => 2.5, 24 => 2.9, _ => size * 0.118 };
        // 주황 조각이 오른쪽 위로 튀어나온 만큼 중심을 왼쪽 아래로 옮긴다
        var center = new Point(size * 0.472, size * 0.54);
        var step = 2 * Math.PI / count;
        for (var i = 0; i < count; i++)
        {
            var start = -Math.PI / 2 + step * i;
            var lit = i == 0;
            var brush = lit ? Orange : Blue;
            var middle = start + step / 2;
            var push = lit ? size * 0.035 : 0;
            var at = new Point(center.X + push * Math.Cos(middle), center.Y + push * Math.Sin(middle));
            // 큰 그림은 같은 색 선을 둘러 모서리를 둥글게 한다. 작은 크기에서는 흐려지기만 하므로 뺀다
            var pen = small ? null : new Pen(brush, size * 0.035) { LineJoin = PenLineJoin.Round };
            dc.DrawGeometry(brush, pen, Slice(at, inner, lit ? outer + size * 0.055 : outer, start, start + step, gap));
        }
        dc.DrawEllipse(HubBlue, null, center, hub, hub);
    }

    /// <summary>고리 조각 하나. 이웃 조각과의 틈이 안쪽에서도 바깥쪽에서도 <paramref name="gap"/>으로 같다.</summary>
    private static Geometry Slice(Point c, double inner, double outer, double start, double end, double gap)
    {
        Point On(double radius, double angle, int side)
        {
            var turn = Math.Asin(gap / 2 / radius) * side;
            return new Point(c.X + radius * Math.Cos(angle + turn), c.Y + radius * Math.Sin(angle + turn));
        }
        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(On(outer, start, 1), isFilled: true, isClosed: true);
            ctx.ArcTo(On(outer, end, -1), new Size(outer, outer), 0, isLargeArc: false, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: false);
            ctx.LineTo(On(inner, end, -1), isStroked: true, isSmoothJoin: false);
            ctx.ArcTo(On(inner, start, 1), new Size(inner, inner), 0, isLargeArc: false, SweepDirection.Counterclockwise, isStroked: true, isSmoothJoin: false);
        }
        geometry.Freeze();
        return geometry;
    }

    private static byte[] Png(BitmapSource bitmap)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }
}
