using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Linq;
using static TsunamiXmlForm.Settings.Renderer;

namespace TsunamiXmlForm.Renderer
{
    internal class Tsunami
    {
        public static List<Bitmap> Tsunami41(Parser.Control.Root control, Parser.Head.Root head, Parser.Tsunami.Root body)
        {
            var bitmapList = new List<Bitmap>();

            var forecasts = (body.Forecasts ?? new Parser.Tsunami.Forecast[0]).Where(x => x.Kind != null && !x.Kind.Contains("津波予報"))
                                          .OrderBy(x => x.Kind)
                                          .ThenByDescending(x => (x.MaxHeight?.TsunamiHeight ?? "").Contains("超"))
                                          .ThenBy(x => x.MaxHeight?.TsunamiHeight ?? "")
                                          .ThenBy(x => x.FirstHeight?.ArrivalTime)
                                          .ThenBy(x => x.FirstHeight?.Condition).ToArray();
            if (!forecasts.Any())
            {
                Console.WriteLine("津波警報・注意報なし");
                return null;
            }

            var totalPage = 1;
            var cursor = 0;
            for (var page = 0; page < totalPage; page++)
            {
                bool majorWarning = false, warning = false, advisory = false;

                var bitmap = new Bitmap(SaveWidth, SaveHeight);
                using (var graphics = Graphics.FromImage(bitmap))
                {
                    graphics.Clear(BackColor);
                    graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
                    using (var normalBrush = new SolidBrush(White))
                    {
                        SizeF relative;
                        using (var font = new Font(FontName, TitleFontSize))
                        {
                            graphics.DrawString(head.InfoKind, font, normalBrush, InitialX, InitialY);
                            relative = graphics.MeasureString(head.InfoKind, font);
                        }

                        using (var font = new Font(FontName, HeadFontSize))
                        {
                            var text = $"{head.ReportDateTime:yyyy年MM月dd日HH時mm分}　{control.PublishingOffice}発表";
                            graphics.DrawString(text, font, normalBrush, InitialX, InitialY + relative.Height);
                            relative += graphics.MeasureString(text, font);
                        }

                        using (var font = new Font(FontName, BodyFontSize))
                        using (var majorWarningBrush = new SolidBrush(Purple))
                        using (var warningBrush = new SolidBrush(Red))
                        using (var advisoryBrush = new SolidBrush(Yellow))
                        for (var line = 0; line < LineNum; line++)
                        {
                            if (forecasts.Length <= cursor) break;
                            var y = InitialY + relative.Height * 1.2f + Margin * line;
                            if (forecasts[cursor].Kind.Contains("大津波警報") && !majorWarning)
                            {
                                graphics.DrawString("大津波警報", font, majorWarningBrush, InitialX, y);
                                majorWarning = true;
                            }
                            else if (!forecasts[cursor].Kind.Contains("大津波警報") && forecasts[cursor].Kind.Contains("津波警報") && !warning)
                            {
                                graphics.DrawString("津波警報", font, warningBrush, InitialX, y);
                                warning = true;
                            }
                            else if (forecasts[cursor].Kind.Contains("津波注意報") && !advisory)
                            {
                                graphics.DrawString("津波注意報", font, advisoryBrush, InitialX, y);
                                advisory = true;
                            }
                            else
                            {
                                graphics.DrawString(forecasts[cursor].Area, font, normalBrush, InitialX, y);
                                if (forecasts[cursor].FirstHeight == null || forecasts[cursor].FirstHeight.ArrivalTime == default)
                                {
                                    var condition = (forecasts[cursor].FirstHeight?.Condition ?? "").Replace("津波", "");
                                    condition = condition.Replace("第１波の", "");
                                    graphics.DrawString(condition, font, normalBrush, InitialX + 720, y);
                                }
                                else
                                {
                                    graphics.DrawString(forecasts[cursor].FirstHeight.ArrivalTime.ToString("HH時mm分"), font, normalBrush, InitialX + 720, y);
                                }

                                graphics.DrawString(forecasts[cursor].MaxHeight?.TsunamiHeight ?? "", font, normalBrush, InitialX + 1200, y);
                                cursor++;
                            }
                        }

                        if (forecasts.Length > cursor) totalPage++;
                        bitmapList.Add(bitmap);
                    }
                }
            }

            return bitmapList;
        }

        public static List<Bitmap> Tsunami51(Parser.Control.Root control, Parser.Head.Root head, Parser.Tsunami.Root body)
        {
            var bitmapList = new List<Bitmap>();

            var totalPage = 1;
            var cursor = 0;
            if (head.Title == "各地の満潮時刻・津波到達予想時刻に関する情報")
            {
                var forecasts = body.Forecasts.SelectMany(x => x.Stations)
                                              .OrderBy(x => x.FirstHeight.ArrivalTime)
                                              .ThenBy(x => x.HighTideDateTime).ToArray();
                for (var page = 0; page < totalPage; page++)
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
                                graphics.DrawString(head.Title.Replace("に関する情報", ""), font, brush, InitialX, InitialY);
                                relative = graphics.MeasureString(head.InfoKind, font);
                            }

                            using (var font = new Font(FontName, HeadFontSize))
                            {
                                var text = $"{head.ReportDateTime:yyyy年MM月dd日HH時mm分}　{control.PublishingOffice}発表";
                                graphics.DrawString(text, font, brush, InitialX, InitialY + relative.Height);
                                relative += graphics.MeasureString(text, font);
                            }

                            using (var font = new Font(FontName, BodyFontSize))
                            for (var line = 0; line < LineNum; line++)
                            {
                                if (forecasts.Length <= cursor) break;
                                var y = InitialY + relative.Height * 1.2f + Margin * line;
                                graphics.DrawString(forecasts[cursor].Name, font, brush, InitialX, y);
                                graphics.DrawString(forecasts[cursor].HighTideDateTime.ToString("HH時mm分"), font, brush, InitialX + 720, y);
                                graphics.DrawString(forecasts[cursor].FirstHeight.ArrivalTime == default
                                        ? forecasts[cursor].FirstHeight.Condition
                                        : forecasts[cursor].FirstHeight.ArrivalTime.ToString("HH時mm分"), font, brush, InitialX + 1200, y);
                                cursor++;
                            }
                        }
                    }

                    if (forecasts.Length > cursor) totalPage++;
                    bitmapList.Add(bitmap);
                }
            }
            else if (head.Title == "津波観測に関する情報")
            {
                var observations = body.Observations.SelectMany(x => x.Stations)
                                                    .OrderByDescending(x => x.MaxHeight.TsunamiHeight)
                                                    .ThenBy(x => x.MaxHeight.DateTime).ToArray();
                for (var page = 0; page < totalPage; page++)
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
                                graphics.DrawString(head.Title, font, brush, InitialX, InitialY);
                                relative = graphics.MeasureString(head.InfoKind, font);
                            }

                            using (var font = new Font(FontName, HeadFontSize))
                            {
                                var text = $"{head.ReportDateTime:yyyy年MM月dd日HH時mm分}　{control.PublishingOffice}発表";
                                graphics.DrawString(text, font, brush, InitialX, InitialY + relative.Height);
                                relative += graphics.MeasureString(text, font);
                            }

                            using (var font = new Font(FontName, BodyFontSize))
                            for (var line = 0; line < LineNum; line++)
                            {
                                if (observations.Length <= cursor) break;
                                var y = InitialY + relative.Height * 1.2f + Margin * line;
                                graphics.DrawString(observations[cursor].Name, font, brush, InitialX, y);
                                graphics.DrawString(observations[cursor].MaxHeight.DateTime == default
                                        ? observations[cursor].MaxHeight.Condition
                                        : observations[cursor].MaxHeight.DateTime.ToString("HH時mm分"), font, brush, InitialX + 720, y);
                                var height = "";
                                if (observations[cursor].MaxHeight.TsunamiHeight != null)
                                {
                                    height = ToCentimeter(observations[cursor].MaxHeight.TsunamiHeight);
                                    if (observations[cursor].MaxHeight.Condition != null)
                                    {
                                        height += "（" + observations[cursor].MaxHeight.Condition + "）";
                                    }
                                }

                                graphics.DrawString(height, font, brush, InitialX + 1200, y);
                                cursor++;
                            }
                        }
                    }

                    if (observations.Length > cursor) totalPage++;
                    bitmapList.Add(bitmap);
                }
            }

            return bitmapList;
        }

        public static List<Bitmap> Tsunami52(Parser.Control.Root control, Parser.Head.Root head, Parser.Tsunami.Root body)
        {
            var bitmapList = new List<Bitmap>();

            var observations = body.Observations.SelectMany(x => x.Stations)
                .OrderByDescending(x => x.MaxHeight.TsunamiHeight)
                .ThenBy(x => x.MaxHeight.DateTime).ToArray();
            var totalPage = 1;
            var cursor = 0;

            for (var page = 0; page < totalPage; page++)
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
                            graphics.DrawString(head.Title, font, brush, 60, 64);
                            relative = graphics.MeasureString(head.InfoKind, font);
                        }

                        using (var font = new Font(FontName, HeadFontSize))
                        {
                            var text = $"{head.ReportDateTime:yyyy年MM月dd日HH時mm分}　{control.PublishingOffice}発表";
                            graphics.DrawString(text, font, brush, InitialX, InitialY + relative.Height);
                            relative += graphics.MeasureString(text, font);
                        }

                        using (var font = new Font(FontName, BodyFontSize))
                        for (var line = 0; line < LineNum; line++)
                        {
                            if (observations.Length <= cursor) break;
                            var y = InitialY + relative.Height * 1.2f + Margin * line;
                            graphics.DrawString(observations[cursor].Name, font, brush, InitialX, y);
                            graphics.DrawString(observations[cursor].MaxHeight.DateTime == default
                                    ? observations[cursor].MaxHeight.Condition
                                    : observations[cursor].MaxHeight.DateTime.ToString("HH時mm分"), font, brush, InitialX + 720, y);
                            if (observations[cursor].MaxHeight.TsunamiHeight != null)
                            {
                                graphics.DrawString(ToCentimeter(observations[cursor].MaxHeight.TsunamiHeight),
                                    font, brush, InitialX + 1200, y);
                            }

                            cursor++;
                        }
                    }

                    if (observations.Length > cursor) totalPage++;
                    bitmapList.Add(bitmap);
                }
            }

            return bitmapList;
        }

        public static List<Bitmap> Placeholder(string str)
        {
            var bitmapList = new List<Bitmap>();

            var bitmap = new Bitmap(SaveWidth, SaveHeight);
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(BackColor);
                graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
                using (var brush = new SolidBrush(White))
                using (var font = new Font(FontName, TitleFontSize))
                {
                    var rect = new Rectangle(0, 0, bitmap.Width, bitmap.Height);
                    var format = new StringFormat
                    {
                        Alignment = StringAlignment.Center,
                        LineAlignment = StringAlignment.Center
                    };
                    graphics.DrawString(str, font, brush, rect, format);
                }

                bitmapList.Add(bitmap);
            }

            return bitmapList;
        }

        /// <summary>
        /// 文字列の単位をセンチメートルに変換して返します。
        /// </summary>
        /// <param name="str"></param>
        /// <returns></returns>
        private static string ToCentimeter(string str)
        {
            if (!double.TryParse(str.TrimEnd('m'), out var value))
            {
                return str;
            }

            if (value < 1.0)
            {
                return value * 100 + "cm";
            }

            return $"{Math.Truncate(value)}m{value % 1 * 100:00}cm";
        }
    }
}
