#:package Svg.Skia
#:package SkiaSharp
#:package SkiaSharp.NativeAssets.Linux.NoDependencies

using SkiaSharp;
using Svg.Skia;

if (
    args.Length != 4
    || !int.TryParse(args[2], out var width)
    || !int.TryParse(args[3], out var height)
    || width <= 0
    || height <= 0
)
{
    Console.Error.WriteLine("Usage: RenderSvg <svg file> <png file> <width> <height>");
    return 1;
}

var svgFile = args[0];
var pngFile = args[1];
if (!File.Exists(svgFile))
{
    Console.Error.WriteLine($"SVG file '{svgFile}' does not exist");
    return 1;
}

using var svg = new SKSvg();
var picture = svg.Load(svgFile);
if (picture is null || picture.CullRect.IsEmpty)
{
    Console.Error.WriteLine($"Could not read '{svgFile}' as an SVG image");
    return 1;
}

using var bitmap = new SKBitmap(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
using (var canvas = new SKCanvas(bitmap))
{
    canvas.Clear(SKColors.Transparent);
    canvas.Scale(width / picture.CullRect.Width, height / picture.CullRect.Height);
    canvas.DrawPicture(picture);
}

using var image = SKImage.FromBitmap(bitmap);
using var png = image.Encode(SKEncodedImageFormat.Png, 100);
using var output = File.Create(pngFile);
png.SaveTo(output);
return 0;
