using DotAndGame.Shared;
using Microsoft.Maui.Graphics;

namespace DotAndGame.Graphics;

public sealed class GameFieldDrawable : IDrawable
{
    public List<GamePoint> Points { get; } = new();

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.FillColor = Colors.White;
        canvas.FillRectangle(dirtyRect);

        foreach (GamePoint point in Points)
        {
            canvas.FillColor = string.IsNullOrEmpty(point.Color)
                ? Colors.Black
                : Color.FromArgb(point.Color);

            float x = point.X * dirtyRect.Width;
            float y = point.Y * dirtyRect.Height;

            canvas.FillCircle(x, y, 6);
        }
    }
}