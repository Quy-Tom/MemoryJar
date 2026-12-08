using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MemoryJar.Models;
using MemoryJar.Rendering;
using MemoryJar.Worlds;

namespace MemoryJar.Controls;

public sealed class MemoryObjectPreviewControl : FrameworkElement
{
    public static readonly DependencyProperty EmotionProperty = DependencyProperty.Register(nameof(Emotion), typeof(MemoryEmotion), typeof(MemoryObjectPreviewControl), new FrameworkPropertyMetadata(MemoryEmotion.Neutral, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty ThemeProperty = DependencyProperty.Register(nameof(Theme), typeof(JarTheme), typeof(MemoryObjectPreviewControl), new FrameworkPropertyMetadata(JarTheme.Sakura, FrameworkPropertyMetadataOptions.AffectsRender));
    private readonly AssetLoader _assets = new();
    public MemoryEmotion Emotion { get => (MemoryEmotion)GetValue(EmotionProperty); set => SetValue(EmotionProperty, value); }
    public JarTheme Theme { get => (JarTheme)GetValue(ThemeProperty); set => SetValue(ThemeProperty, value); }

    public MemoryObjectPreviewControl()
    {
        SnapsToDevicePixels = true;
        UseLayoutRounding = true;
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        var objectDefinition = WorldThemeRegistry.Get(Theme).ObjectFor(Emotion);
        var path = objectDefinition.AssetPath;
        var frameWidth = objectDefinition.Width;
        var frameHeight = objectDefinition.Height;
        if (_assets.Load(path) is not BitmapSource source) return;
        BitmapSource image = source;
        if (source.PixelWidth > frameWidth) { image = new CroppedBitmap(source, new Int32Rect(0, 0, frameWidth, frameHeight)); image.Freeze(); }
        var scale = Math.Min(RenderSize.Width / image.PixelWidth, RenderSize.Height / image.PixelHeight);
        if (double.IsNaN(scale) || double.IsInfinity(scale) || scale <= 0) return;
        var width = image.PixelWidth * scale;
        var height = image.PixelHeight * scale;
        drawingContext.DrawImage(image, new Rect((RenderSize.Width - width) / 2, (RenderSize.Height - height) / 2, width, height));
    }
}
