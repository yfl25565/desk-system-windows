using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace DeskSystem
{
    sealed class Series
    {
        public Func<Snapshot, double?> Value;
        public Color Color;
        public bool Filled;
    }

    // 曲線圖，最新的在最右邊
    sealed class Chart : FrameworkElement
    {
        public const int Points = 60;

        public IReadOnlyList<Snapshot> History;
        public Series[] Lines;
        public Func<double[]> Range;
        public double Stroke;

        protected override void OnRender(DrawingContext context)
        {
            double w = RenderSize.Width, h = RenderSize.Height;
            if (w < 2 || h < 4) return;
            context.DrawRectangle(new SolidColorBrush(Theme.Line), null, new Rect(0, h - 1, w, 1));
            double step = w / (Points - 1), top = Stroke, rise = h - 1 - 2 * Stroke;
            double[] range = Range();
            foreach (var line in Lines)
            {
                var points = new List<Point>();
                for (int i = 0; i < History.Count; i++)
                {
                    double? value = line.Value(History[i]);
                    if (value == null) continue;
                    double part = Math.Max(0, Math.Min(1, (value.Value - range[0]) / (range[1] - range[0])));
                    points.Add(new Point(w - (History.Count - 1 - i) * step, top + rise * (1 - part)));
                }
                if (points.Count < 2) continue;
                if (line.Filled)
                {
                    var area = new StreamGeometry();
                    using (var pen = area.Open())
                    {
                        pen.BeginFigure(new Point(points[0].X, h - 1), true, true);
                        pen.PolyLineTo(points, false, false);
                        pen.LineTo(new Point(points[points.Count - 1].X, h - 1), false, false);
                    }
                    context.DrawGeometry(new SolidColorBrush(line.Color) { Opacity = 0.22 }, null, area);
                }
                var curve = new StreamGeometry();
                using (var pen = curve.Open())
                {
                    pen.BeginFigure(points[0], false, false);
                    pen.PolyLineTo(points.Skip(1).ToList(), true, true);
                }
                context.DrawGeometry(null, new Pen(new SolidColorBrush(line.Color), Stroke) { LineJoin = PenLineJoin.Round }, curve);
            }
        }
    }
}
