using System.Windows;
using System.Windows.Media;

namespace Hotzone.App;

/// <summary><see cref="IconArt"/> 그림 하나를 <see cref="Foreground"/> 색으로 그린다. 글꼴 기호를 쓰던 TextBlock 자리에 들어간다.</summary>
public sealed class IconView : FrameworkElement
{
    private const double Grid = 24;
    private string _icon;
    private Brush _foreground = Brushes.White;

    public IconView(string icon, double size)
    {
        _icon = icon;
        Width = Height = size;
    }

    /// <summary>그림 이름 (변환 대상 이름 또는 "check" 같은 화면 이름).</summary>
    public string Icon
    {
        get => _icon;
        set
        {
            if (_icon == value) return;
            _icon = value;
            InvalidateVisual();
        }
    }

    public Brush Foreground
    {
        get => _foreground;
        set
        {
            if (ReferenceEquals(_foreground, value)) return;
            _foreground = value;
            InvalidateVisual();
        }
    }

    protected override void OnRender(DrawingContext dc)
    {
        // 투명하게라도 칠해 둬야 그림 사이 빈 곳도 눌린다 (알림 창의 닫기)
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, Width, Height));
        dc.PushTransform(new ScaleTransform(Width / Grid, Height / Grid));
        foreach (var layer in IconArt.Find(_icon))
        {
            // 고대비 모드에서는 옅은 면이 안 보일 수 있으니 뒷면을 또렷한 테두리로 바꾼다
            var solid = layer.IsBack && SystemParameters.HighContrast;
            var width = layer.Pen > 0 ? layer.Pen : solid ? 1.6 : 0;
            var pen = width > 0
                ? new Pen(_foreground, width) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }
                : null;
            dc.PushOpacity(solid ? 1 : layer.Opacity);
            dc.DrawGeometry(pen is null ? _foreground : null, pen, layer.Shape);
            dc.Pop();
        }
        dc.Pop();
    }
}
