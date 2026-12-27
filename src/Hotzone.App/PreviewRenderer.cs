using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Hotzone.App;

/// <summary>개발용: <c>HotzoneConverter.exe --render-preview 폴더</c> → 테마별 패널과 환경설정 창을 PNG로 저장하고 종료.</summary>
internal static class PreviewRenderer
{
    public static void Render(string dir)
    {
        Directory.CreateDirectory(dir);
        foreach (var kind in PanelTheme.All)
        {
            Save(Panel(PanelTheme.Get(kind)), Path.Combine(dir, $"panel_{kind}.png"));
            Save(Toasts(kind), Path.Combine(dir, $"toast_{kind}.png"));
            Save(Wedge(kind), Path.Combine(dir, $"wedge_{kind}.png"));
            Save(Icons(PanelTheme.Get(kind)), Path.Combine(dir, $"icons_{kind}.png"));
        }

        Save(new Image { Source = TrayIcon.ImageSource, Width = 256, Height = 256 }, Path.Combine(dir, "icon.png"));

        var history = new JobHistory();
        foreach (var job in SampleJobs()) history.Add(job);
        var settings = new SettingsWindow(new AppSettings(), history) { Left = -10000, Top = -10000, ShowActivated = false };
        settings.Show();
        var content = (Panel)settings.Content;
        content.Background = settings.Background; // 창 배경은 내용물에 안 들어가므로 같이 칠한다
        foreach (var page in new[] { "general", "look", "toast", "history" })
        {
            settings.ShowPage(page);
            settings.UpdateLayout();
            Save(content, Path.Combine(dir, $"settings_{page}.png"));
        }
        settings.Close();
    }

    /// <summary>진행 중(진행률 있음·없음) / 완료 / 실패 예시.</summary>
    private static List<JobRecord> SampleJobs()
    {
        var failed = new JobRecord { Glyph = PanelController.ZipTile, Action = "ZIP 압축", Detail = "사진 모음", Started = DateTime.Now.AddMinutes(-12) };
        failed.Fail("다른 프로그램이 파일을 사용 중입니다.");
        var done = new JobRecord { Glyph = "jpeg", Action = "JPG 변환", Detail = "보고서.pdf", Started = DateTime.Now.AddMinutes(-3) };
        done.Complete([@"C:\보고서\보고서_01.jpg"]);
        var flowing = new JobRecord { Glyph = "png", Action = "PNG 변환", Detail = "스크린샷 외 4개" };
        var running = new JobRecord { Glyph = "mp4", Action = "MP4 변환", Detail = "여행 영상.mov" };
        running.Report(0.42);
        return [failed, done, flowing, running]; // 마지막이 맨 위에 온다
    }

    private static FrameworkElement Panel(PanelTheme theme)
    {
        const double size = 460, c = size / 2, outer = 163;
        var canvas = new Canvas
        {
            Width = size, Height = size,
            Background = new LinearGradientBrush(
                [new GradientStop(Color.FromRgb(0x5B, 0x8C, 0xFF), 0), new GradientStop(Color.FromRgb(0xB0, 0x6A, 0xF5), 0.55), new GradientStop(Color.FromRgb(0xFF, 0x9E, 0x6B), 1)],
                new Point(0, 0), new Point(1, 1)),
        };
        void Put(FrameworkElement e, double x, double y)
        {
            Canvas.SetLeft(e, x - e.Width / 2);
            Canvas.SetTop(e, y - e.Height / 2);
            canvas.Children.Add(e);
        }
        Put(PanelArt.Disc(theme, outer), c, c);
        PanelController.Tile[] tiles =
        [
            new("jpeg", "JPG"), new("png", "PNG"), new("pdf", "PDF"), new("webp", "WebP"), new("mp4", "MP4"),
            new(PanelController.ShrinkTile, "용량", "줄이기"), new(PanelController.MergeTile, "PDF", "합치기"), new(PanelController.ZipTile, "ZIP", "압축"),
        ];
        for (var i = 0; i < tiles.Length; i++)
        {
            var first = -Math.PI / 2 - Math.PI / tiles.Length;
            var step = 2 * Math.PI / tiles.Length;
            var parts = PanelArt.Sector(theme, tiles[i], outer, 46, outer, first + step * i, first + step * (i + 1));
            if (i == 1) parts.Highlight(theme, true);
            Put(parts.Root, c, c);
        }
        Put(PanelArt.Hub(theme, 40), c, c);
        return canvas;
    }

    /// <summary>진행 중 / 완료 / 실패 카드 세 장을 배경화면 위에.</summary>
    private static FrameworkElement Toasts(PanelThemeKind kind)
    {
        var host = new ToastHost { Settings = new AppSettings { Theme = kind } };
        foreach (var job in SampleJobs()) host.Add(job);
        var card = host.DetachCard();
        host.Hide();
        return new Border
        {
            Padding = new Thickness(30),
            Background = new LinearGradientBrush(
                [new GradientStop(Color.FromRgb(0x5B, 0x8C, 0xFF), 0), new GradientStop(Color.FromRgb(0xB0, 0x6A, 0xF5), 0.55), new GradientStop(Color.FromRgb(0xFF, 0x9E, 0x6B), 1)],
                new Point(0, 0), new Point(1, 1)),
            Child = card,
        };
    }

    /// <summary>회전 묶음을 펼친 조각 + 목록.</summary>
    private static FrameworkElement Wedge(PanelThemeKind kind)
    {
        var registry = new Hotzone.Core.ConverterRegistry(_ => false);
        var panel = new PanelWindow(new PanelController(registry)) { Settings = new AppSettings { Theme = kind } };
        return new Border
        {
            Background = new LinearGradientBrush(
                [new GradientStop(Color.FromRgb(0x5B, 0x8C, 0xFF), 0), new GradientStop(Color.FromRgb(0xB0, 0x6A, 0xF5), 0.55), new GradientStop(Color.FromRgb(0xFF, 0x9E, 0x6B), 1)],
                new Point(0, 0), new Point(1, 1)),
            Child = panel.PreviewWedge(),
        };
    }

    /// <summary>칸·화면 그림 전부 (보통 / 커서를 올린 색). 고대비 모드에서 뽑으면 고대비 모습이 나온다.</summary>
    private static FrameworkElement Icons(PanelTheme theme)
    {
        var dark = theme.Label == Brushes.White;
        var grid = new UniformGrid { Columns = 8, Background = new SolidColorBrush(dark ? Color.FromRgb(0x26, 0x27, 0x2C) : Color.FromRgb(0xF0, 0xF1, 0xF6)) };
        foreach (var key in IconArt.Keys)
        {
            var pair = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            pair.Children.Add(new IconView(key, 22) { Foreground = theme.Glyph, Margin = new Thickness(6) });
            pair.Children.Add(new Border { Background = theme.Hover, CornerRadius = new CornerRadius(8), Child = new IconView(key, 22) { Foreground = theme.HoverText, Margin = new Thickness(6) } });
            grid.Children.Add(new StackPanel { Margin = new Thickness(8), Children = { pair, new TextBlock { Text = key, FontSize = 10, Foreground = theme.Label, HorizontalAlignment = HorizontalAlignment.Center } } });
        }
        return grid;
    }

    private static void Save(FrameworkElement element, string path)
    {
        element.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        element.Arrange(new Rect(element.DesiredSize));
        element.UpdateLayout();
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(element.ActualWidth), (int)Math.Ceiling(element.ActualHeight), 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(element);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(path);
        encoder.Save(stream);
    }
}
