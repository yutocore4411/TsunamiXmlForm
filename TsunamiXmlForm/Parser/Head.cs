using System;
using System.Linq;
using System.Xml.Linq;

// ReSharper disable PossibleNullReferenceException

namespace TsunamiXmlForm.Parser
{
    internal class Head
    {
        private static readonly XNamespace JmxEb = "http://xml.kishou.go.jp/jmaxml1/informationBasis1/";

        public static Root Parse(XElement report)
        {
            var root = new Root();

            // ＊＊＊＊＊＊＊　ヘッダ部　＊＊＊＊＊＊
            var head = report.Element(JmxEb + "Head");
            // 標題
            root.Title = head.Element(JmxEb + "Title").Value;
            // 発表時刻
            root.ReportDateTime = DateTime.Parse(head.Element(JmxEb + "ReportDateTime").Value);
            // 基点時刻
            var targetDateTime = head.Element(JmxEb + "TargetDateTime");
            if (targetDateTime != null)
            {
                root.TargetDateTime = DateTime.Parse(targetDateTime.Value);
            }

            // 識別情報
            root.EventID = head.Element(JmxEb + "EventID")?.Value;
            // 情報形態
            root.InfoType = head.Element(JmxEb + "InfoType").Value;
            // 情報番号
            root.Serial = head.Element(JmxEb + "Serial")?.Value;
            // スキーマの運用種別情報
            root.InfoKind = head.Element(JmxEb + "InfoKind").Value;
            // スキーマの運用種別情報のバージョン番号
            root.InfoKindVersion = head.Element(JmxEb + "InfoKindVersion").Value;
            // 見出し文
            root.Text = head.Element(JmxEb + "Headline").Element(JmxEb + "Text")?.Value;
            // 防災気象情報事項
            root.Information = head.Element(JmxEb + "Headline").Elements(JmxEb + "Information").Select(information => new Information
            {
                Type = information.Attribute("type").Value,
                Item = information.Elements(JmxEb + "Item").Select(item => new Item
                {
                    Kind = item.Element(JmxEb + "Kind").Element(JmxEb + "Name").Value,                      // 防災気象情報要素
                    Area = item.Element(JmxEb + "Areas").Elements(JmxEb + "Area").Select(area => new Area    // 対象地域・地点
                    {
                        Name = area.Element(JmxEb + "Name").Value,
                        Code = area.Element(JmxEb + "Code")?.Value
                    }).ToArray()
                }).ToArray()
            }).ToArray();

            return root;
        }

        public class Root
        {
            public string Title { get; set; }

            public DateTime ReportDateTime { get; set; }

            public DateTime TargetDateTime { get; set; }

            public string ValidDateTime { get; set; }

            public string EventID { get; set; }

            public string InfoType { get; set; }

            public string Serial { get; set; }

            public string InfoKind { get; set; }

            public string InfoKindVersion { get; set; }

            public string Text { get; set; }

            public Information[] Information { get; set; }
        }

        public class Information
        {
            public string Type { get; set; }

            public Item[] Item { get; set; }
        }

        public class Item
        {
            public string Kind { get; set; }

            public Area[] Area { get; set; }
        }

        public class Area
        {
            public string Name { get; set; }

            public string Code { get; set; }
        }
    }
}
