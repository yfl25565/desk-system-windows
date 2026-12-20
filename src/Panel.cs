using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DeskSystem
{
    // 放大後點方格跳出來的清單
    sealed class PopList
    {
        public string Key;
        public Border Box;
        public TextBlock Note;
        public StackPanel Rows;
        public Color[] Colors;
        public double Width;        // 內容的寬度
    }

    sealed partial class Card
    {
        const int Pop = 260;        // 清單跳出來的動畫長度（毫秒）

        PopList panel;

        // 測試用
        public string PanelKey => panel?.Key;
        public List<string> PanelLines => panel == null ? new List<string>() :
            panel.Rows.Children.OfType<Grid>().Select(line => string.Join(" ", line.Children.OfType<TextBlock>().Select(text => text.Text))).ToList();
        public string PanelNote => panel?.Note.Text;

        // 從被點的方格的位置長出來，蓋住方格以下的區域
        void OpenPanel(string key)
        {
            ClosePanel(false);
            double saved = zoom;
            zoom = detailZoom;
            var tiles = largeView.Tiles;
            Point first = tiles["cpu"].TransformToAncestor(stage).Transform(new Point());
            FrameworkElement tile = tiles[key];
            Point spot = tile.TransformToAncestor(stage).Transform(new Point(tile.RenderSize.Width / 2, tile.RenderSize.Height / 2));
            double left = Math.Round(first.X), top = Math.Round(first.Y), width = detail.Width, height = backdrop.Height - top - left;
            double padX = Px(20), padY = Px(18);
            var colors = key == "cpu" ? Theme.Cpu : key == "memory" ? Theme.Memory : key == "heat" ? Theme.Heat : Theme.Network;
            string title = key == "cpu" ? "最吃 CPU 的程式" : key == "memory" ? "最吃記憶體的程式" : key == "heat" ? "所有溫度感測器" : "所有網路連線";
            var note = Label(" ", 11, Theme.Ink2);
            note.Margin = new Thickness(0, Px(4), 0, 0);
            var rows = new StackPanel();
            var box = Corner(new Border
            {
                Width = width, Height = height, Margin = new Thickness(left, top, 0, 0), Padding = new Thickness(padX, padY, padX, padY),
                CornerRadius = new CornerRadius(Px(16)), Background = new SolidColorBrush(Color.FromRgb(36, 36, 36)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(74, 74, 74)), BorderThickness = new Thickness(1),
                Child = new StackPanel { Children = { Line(DotLabel(new View(), title, colors[0], 15, "panel"), Label("✕", 16, Theme.Ink2, true), Px(24)), note, rows } },
                RenderTransformOrigin = new Point((spot.X - left) / width, (spot.Y - top) / height),
            });
            panel = new PopList { Key = key, Box = box, Note = note, Rows = rows, Colors = colors, Width = width - 2 * padX - 2 };
            stage.Children.Add(box);
            zoom = saved;
            if (key == "cpu" || key == "memory") StartCounting();
            FillPanel();
            Motion.Place(box, 0.4, 0.4, 0, 0, 0);
            Motion.Ease(Motion.Scale(box), System.Windows.Media.ScaleTransform.ScaleXProperty, 1, 0, Pop, Motion.Out);
            Motion.Ease(Motion.Scale(box), System.Windows.Media.ScaleTransform.ScaleYProperty, 1, 0, Pop, Motion.Out);
            Motion.Ease(box, OpacityProperty, 1, 0, Pop, Motion.Out);
        }

        async void ClosePanel(bool animated)
        {
            var old = panel;
            if (old == null) return;
            panel = null;
            StopCounting();
            if (animated)
            {
                var easing = new System.Windows.Media.Animation.CubicEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseIn };
                Motion.Ease(Motion.Scale(old.Box), System.Windows.Media.ScaleTransform.ScaleXProperty, 0.6, 0, Pop * 0.7, easing);
                Motion.Ease(Motion.Scale(old.Box), System.Windows.Media.ScaleTransform.ScaleYProperty, 0.6, 0, Pop * 0.7, easing);
                Motion.Ease(old.Box, OpacityProperty, 0, 0, Pop * 0.7, easing);
                await Task.Delay(Pop);
            }
            stage.Children.Remove(old.Box);
        }

        // 清單的每一列：名稱、數值、說明（可以沒有）、橫條的 %（可以沒有）、要不要警示
        List<(string Name, string Value, string Note, double? Share, bool Alert)> PanelItems(string key)
        {
            string Percent(double n) => Math.Round(n) + "%";
            var items = new List<(string, string, string, double?, bool)>();
            if (key == "cpu" || key == "memory")
            {
                if (ranking == null) return null;
                foreach (var usage in key == "cpu" ? ranking.Cpu : ranking.Memory)
                {
                    if (key == "cpu") items.Add((usage.Name, usage.Value < 1 ? "<1%" : Percent(usage.Value), null, usage.Value, false));
                    else items.Add((usage.Name, Theme.Bytes(usage.Value, 1024), null, usage.Value / now.MemoryTotal * 100, false));
                }
            }
            else if (key == "heat")
            {
                foreach (var zone in now.Zones)
                    items.Add((zone.Key, Math.Round(zone.Value) + "°C", null, zone.Value, zone.Value >= settings.Hot));
            }
            else
            {
                foreach (var link in now.Links)
                    items.Add((link.Name, $"↓ {Theme.Bytes(link.Down)}/s　↑ {Theme.Bytes(link.Up)}/s",
                        $"{link.Kind} · {(link.Connected ? "已連線" : "未連線")} · 累計收到 {Theme.Bytes(link.Received)}，送出 {Theme.Bytes(link.Sent)}", null, false));
            }
            return items;
        }

        void FillPanel()
        {
            if (panel == null || now == null) return;
            double saved = zoom;
            zoom = detailZoom;
            string key = panel.Key;
            var items = PanelItems(key);
            string note = key == "cpu" ? "同一個程式的多個行程合併計算，100% 是所有核心全滿"
                : key == "memory" ? "扣掉和其他程式共用的部分"
                : key == "heat" ? $"Windows 提供的溫度區；超過 {settings.Hot:0}°C 會變成黃色"
                : "總網速只算實體網卡；VPN 的流量也會經過它們";
            panel.Note.Text = items == null ? "讀取中…" : note;
            panel.Rows.Children.Clear();
            if (items != null && items.Count == 0)
            {
                var empty = Label(key == "heat" ? "這台電腦沒有提供溫度感測器" : "沒有資料", 13, Theme.Ink2);
                empty.Margin = new Thickness(0, Px(12), 0, 0);
                panel.Rows.Children.Add(empty);
            }
            foreach (var (name, value, detailNote, share, alert) in items ?? new List<(string, string, string, double?, bool)>())
            {
                var left = Label((alert ? "⚠ " : "") + name, 13, alert ? Theme.Alert : Theme.Ink);
                left.MaxWidth = Math.Max(1, panel.Width - Px(key == "network" ? 230 : 110));
                panel.Rows.Children.Add(Line(left, Label(value, 13, alert ? Theme.Alert : Theme.Ink2, true), Px(20), Px(10)));
                if (detailNote != null)
                {
                    var small = Label(detailNote, 11, Theme.Ink2);
                    small.Margin = new Thickness(0, Px(2), 0, 0);
                    panel.Rows.Children.Add(small);
                }
                if (share == null) continue;
                var track = Bar(panel.Width, Px(4), alert ? new[] { Theme.Alert, Color.FromRgb(74, 58, 18) } : panel.Colors, Px(4), "panel:bar", out Border fill);
                panel.Rows.Children.Add(track);
                Motion.Set(fill, WidthProperty, Math.Max(track.Height, Math.Round(track.Width * Math.Min(100, share.Value) / 100)));
            }
            zoom = saved;
        }
    }
}
