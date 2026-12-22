using System;
using System.Collections.Generic;
using System.Drawing;
using System.ServiceModel.Syndication;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using TsunamiXmlForm.Parser;

namespace TsunamiXmlForm
{
    internal class XmlManager
    {
        private const string Uri = "https://www.data.jma.go.jp/developer/xml/feed/eqvol.xml";

        public static async void RequestFeed(object sender, EventArgs e)
        {
            SyndicationFeed feed = default;
            try
            {
                using (var reader = XmlReader.Create(Uri))
                {
                    feed = SyndicationFeed.Load(reader);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                Console.WriteLine(ex.StackTrace);
            }

            if (feed == default) return;

            var tsunamiInfoExists = false;
            await Task.Run(() =>
            {
                foreach (var item in feed.Items)
                {
                    Console.WriteLine(item.Title.Text);
                    if (!CallParser(item.Links[0].Uri.ToString())) continue;
                    tsunamiInfoExists = true;
                    break;
                }
            });

            if (!tsunamiInfoExists)
            {
                // P2P で受けた直近の警報画面を、フィードに無いという理由だけで消さない。
                MainWindow.ApplyPlaceholderIfStale();
            }
        }

        public static bool CallParser(string uri, bool force = false)
        {
            XElement report = default;
            try
            {
                report = XElement.Load(uri);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                Console.WriteLine(ex.StackTrace);
            }

            if (report == default) return false;

            try
            {
                var control = Control.Parse(report);
                var head = Head.Parse(report);
                var body = Tsunami.Decode(report);
                List<Bitmap> bitmaps;
                switch (control.Title)
                {
                    case "津波警報・注意報・予報a":
                        bitmaps = Renderer.Tsunami.Tsunami41(control, head, body);
                        break;
                    case "津波情報a":
                        bitmaps = Renderer.Tsunami.Tsunami51(control, head, body);
                        break;
                    case "沖合の津波観測に関する情報":
                        bitmaps = Renderer.Tsunami.Tsunami52(control, head, body);
                        break;
                    default:
                        return false;
                }

                // 観測値が入っている情報では、既存画面の後ろに観測グラフのページを足す。
                // P2P 552 には観測値が無いため、グラフは XML 経由でのみ出る。
                // 解除（bitmaps が空）のときはグラフを足さず、解除表示のままにする。
                if (bitmaps != null && bitmaps.Count > 0)
                {
                    bitmaps.AddRange(Renderer.ObservationGraph.Create(control, head, body));
                }

                // 警報・注意報が無い切替情報（津波予報のみ等）は解除として扱う。
                if (bitmaps == null || bitmaps.Count == 0)
                {
                    bitmaps = Renderer.Tsunami.Placeholder(Settings.Renderer.PlaceholderText);
                }

                // P2P で先に受けた新しい画面を、古い XML で上書きしない。
                // 反映されなくても津波情報としては処理済みなので true を返す。
                MainWindow.ApplyScreenList(bitmaps, head.ReportDateTime, "XML", force);
                return true;
            }
            catch (Exception ex)
            {
                // 1件のパース失敗でフィード処理全体を落とさない。次の候補を試す。
                Console.WriteLine(ex.Message);
                Console.WriteLine(ex.StackTrace);
                return false;
            }
        }
    }
}
