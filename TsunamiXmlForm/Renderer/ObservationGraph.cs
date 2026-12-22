using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Globalization;
using System.Linq;
using static TsunamiXmlForm.Settings.Renderer;

namespace TsunamiXmlForm.Renderer
{
    /// <summary>
    /// 津波観測値のグラフ画面。
    /// 潮位観測点ごとの「これまでの最大波の高さ」を横棒で並べる。
    /// 観測値は気象庁 XML（津波情報・沖合の津波観測に関する情報）にしか入っておらず、
    /// P2P 552 には無いため、この画面は XML 経由の情報でのみ追加される。
    /// 既存画面の色・字体・文言は変えず、グラフは後ろのページとして足すだけにする。
    /// </summary>
    internal class ObservationGraph
    {
        // 既存画面（本文7行×96px）と同じ縦の占有量に収める。
        private const int RowsPerPage = 8;
        private const int RowHeight = 84;
        private const int BarHeight = 40;
        private const int NameWidth = 420;
        private const int BarWidth = 760;

        private class Row
        {
            public string Name;
            public double? HeightMeters;
            public string HeightText;
            public string Condition;
            public DateTime MaxTime;
            public DateTime FirstArrivalTime;
        }

        public static List<Bitmap> Create(Parser.Control.Root control, Parser.Head.Root head, Parser.Tsunami.Root body)
        {
            var bitmapList = new List<Bitmap>();
            var rows = BuildRows(body);
            if (rows.Length == 0) return bitmapList;

            // ページが変わっても棒の長さを比べられるよう、軸は全観測点で決める。
            double axisMax, tickStep;
            DecideAxis(rows.Where(r => r.HeightMeters.HasValue)
                           .Select(r => r.HeightMeters.Value)
                           .DefaultIfEmpty(0)
                           .Max(), out axisMax, out tickStep);

            for (var pageStart = 0; pageStart < rows.Length; pageStart += RowsPerPage)
            {
                var pageRows = rows.Skip(pageStart).Take(RowsPerPage).ToArray();
                bitmapList.Add(DrawPage(control, head, pageRows, axisMax, tickStep));
            }

            return bitmapList;
        }

        private static Row[] BuildRows(Parser.Tsunami.Root body)
        {
            if (body?.Observations == null) return new Row[0];

            var rows = body.Observations
                .Where(o => o?.Stations != null)
                .SelectMany(o => o.Stations)
                .Where(s => s != null && !string.IsNullOrEmpty(s.Name))
                .Select(s => new Row
                {
                    Name = s.Name,
                    HeightMeters = TryParseHeightMeters(s.MaxHeight?.TsunamiHeight),
                    HeightText = s.MaxHeight?.TsunamiHeight,
                    Condition = s.MaxHeight?.Condition,
                    MaxTime = s.MaxHeight?.DateTime ?? default(DateTime),
                    FirstArrivalTime = s.FirstHeight?.ArrivalTime ?? default(DateTime)
                })
                .ToArray();

            // 高さが分かっている観測点を高い順に、まだ観測中の観測点は後ろに置く。
            // 観測中の高さを 0 として描くと「波が来ていない」と誤解されるため、棒は描かない。
            return rows.Where(r => r.HeightMeters.HasValue)
                       .OrderByDescending(r => r.HeightMeters.Value)
                       .ThenBy(r => r.MaxTime)
                       .Concat(rows.Where(r => !r.HeightMeters.HasValue)
                                   .OrderBy(r => r.FirstArrivalTime))
                       .ToArray();
        }

        /// <summary>
        /// "3.2m" のような高さ表記をメートル数値にする。
        /// "10m超" "0.2m未満" "20cm" のような表記にも備える。読めなければ null。
        /// </summary>
        internal static double? TryParseHeightMeters(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;

            var value = text.Trim().Replace("超", "").Replace("未満", "").Trim();
            var isCentimeter = value.EndsWith("cm", StringComparison.OrdinalIgnoreCase);
            if (isCentimeter) value = value.Substring(0, value.Length - 2);
            else if (value.EndsWith("m", StringComparison.OrdinalIgnoreCase)) value = value.Substring(0, value.Length - 1);

            double meters;
            if (!double.TryParse(value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out meters))
            {
                return null;
            }

            return isCentimeter ? meters / 100.0 : meters;
        }

        private static void DecideAxis(double maxHeight, out double axisMax, out double tickStep)
        {
            if (maxHeight <= 1.0) { axisMax = 1.0; tickStep = 0.2; }
            else if (maxHeight <= 2.0) { axisMax = 2.0; tickStep = 0.5; }
            else if (maxHeight <= 5.0) { axisMax = 5.0; tickStep = 1.0; }
            else if (maxHeight <= 10.0) { axisMax = 10.0; tickStep = 2.0; }
            else { axisMax = Math.Ceiling(maxHeight / 5.0) * 5.0; tickStep = 5.0; }
        }

        private static Bitmap DrawPage(Parser.Control.Root control, Parser.Head.Root head,
                                       Row[] rows, double axisMax, double tickStep)
        {
            var bitmap = new Bitmap(SaveWidth, SaveHeight);
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(BackColor);
                graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
                using (var brush = new SolidBrush(White))
                {
                    SizeF relative;
                    using (var font = new Font(FontName, TitleFontSize))
                    {
                        graphics.DrawString("津波観測グラフ", font, brush, InitialX, InitialY);
                        relative = graphics.MeasureString("津波観測グラフ", font);
                    }

                    using (var font = new Font(FontName, HeadFontSize))
                    {
                        var text = $"{head.ReportDateTime:yyyy年MM月dd日HH時mm分}　{control.PublishingOffice}発表　これまでの最大波の高さ";
                        graphics.DrawString(text, font, brush, InitialX, InitialY + relative.Height);
                        relative += graphics.MeasureString(text, font);
                    }

                    var graphTop = InitialY + relative.Height * 1.2f;
                    var graphHeight = RowsPerPage * RowHeight;
                    var barX = InitialX + NameWidth + 20;

                    DrawAxis(graphics, barX, graphTop, graphHeight, axisMax, tickStep);

                    using (var font = new Font(FontName, HeadFontSize))
                    using (var barBrush = new SolidBrush(Yellow))
                    {
                        for (var i = 0; i < rows.Length; i++)
                        {
                            var row = rows[i];
                            var y = graphTop + RowHeight * i;
                            var textY = y + (RowHeight - font.Height) / 2f;

                            graphics.DrawString(row.Name, font, brush,
                                new RectangleF(InitialX, textY, NameWidth, font.Height));

                            if (row.HeightMeters.HasValue)
                            {
                                var width = (float)(BarWidth * Math.Min(row.HeightMeters.Value, axisMax) / axisMax);
                                if (width > 0)
                                {
                                    graphics.FillRectangle(barBrush, barX, y + (RowHeight - BarHeight) / 2f, width, BarHeight);
                                }

                                var label = row.HeightText ?? "";
                                if (!string.IsNullOrEmpty(row.Condition)) label += "　" + row.Condition;
                                if (row.MaxTime != default(DateTime)) label += "　" + row.MaxTime.ToString("HH時mm分");
                                graphics.DrawString(label, font, brush, barX + BarWidth + 30, textY);
                            }
                            else
                            {
                                // まだ最大波が観測されていない観測点。棒は描かず状態だけ出す。
                                graphics.DrawString(row.Condition ?? "観測中", font, brush, barX, textY);
                            }
                        }
                    }
                }
            }

            return bitmap;
        }

        private static void DrawAxis(Graphics graphics, float barX, float graphTop, float graphHeight,
                                     double axisMax, double tickStep)
        {
            using (var gridPen = new Pen(Color.FromArgb(90, White)))
            using (var axisPen = new Pen(White, 2))
            using (var brush = new SolidBrush(White))
            using (var font = new Font(FontName, HeadFontSize))
            {
                for (var tick = 0.0; tick <= axisMax + 0.001; tick += tickStep)
                {
                    var x = barX + (float)(BarWidth * tick / axisMax);
                    graphics.DrawLine(tick == 0 ? axisPen : gridPen, x, graphTop, x, graphTop + graphHeight);

                    var label = tick == 0 ? "0" : tick.ToString("0.#", CultureInfo.InvariantCulture) + "m";
                    var size = graphics.MeasureString(label, font);
                    graphics.DrawString(label, font, brush, x - size.Width / 2f, graphTop + graphHeight + 4);
                }
            }
        }
    }
}
