using System;
using System.Xml.Linq;

// ReSharper disable PossibleNullReferenceException

namespace TsunamiXmlForm.Parser
{
    internal class Control
    {
        private static readonly XNamespace Jmx = "http://xml.kishou.go.jp/jmaxml1/";

        public static Root Parse(XElement report)
        {
            var root = new Root();

            // ＊＊＊＊＊＊＊　管理部　＊＊＊＊＊＊＊
            var control = report.Element(Jmx + "Control");
            // 情報名称
            root.Title = control.Element(Jmx + "Title").Value;
            // 発表時刻
            root.DateTime = DateTime.Parse(control.Element(Jmx + "DateTime").Value);
            // 運用種別
            root.Status = control.Element(Jmx + "Status").Value;
            // 編集官署名
            root.EditorialOffice = control.Element(Jmx + "EditorialOffice").Value;
            // 発表官署名
            root.PublishingOffice = control.Element(Jmx + "PublishingOffice").Value;

            return root;
        }

        public class Root
        {
            public string Title { get; set; }

            public DateTime DateTime { get; set; }

            public string Status { get; set; }

            public string EditorialOffice { get; set; }

            public string PublishingOffice { get; set; }
        }
    }
}
