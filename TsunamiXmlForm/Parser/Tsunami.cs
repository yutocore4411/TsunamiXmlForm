using System;
using System.Collections.Generic;
using System.Xml.Linq;

// ReSharper disable PossibleNullReferenceException

namespace TsunamiXmlForm.Parser
{
    internal class Tsunami
    {
        private static readonly XNamespace JmxEb = "http://xml.kishou.go.jp/jmaxml1/elementBasis1/";
        private static readonly XNamespace JmxSeis = "http://xml.kishou.go.jp/jmaxml1/body/seismology1/";

        public static Root Decode(XElement report)
        {
            var root = new Root();

            // ＊＊＊＊＊＊＊　内容部　＊＊＊＊＊＊＊
            var body = report.Element(JmxSeis + "Body");
            if (body == null) return root;
            // 津波（0回/1回）
            var tsunami = body.Element(JmxSeis + "Tsunami");
            if (tsunami != null)
            {
                root = new Root();
                // 津波の観測値（0回/1回）
                var observation = tsunami.Element(JmxSeis + "Observation");
                if (observation != null)
                {
                    var observationsClass = new List<Observation>();
                    foreach (var item in observation.Elements(JmxSeis + "Item"))
                    {
                        var observationClass = new Observation
                        {
                            // 津波予報区（1回） - 津波予報区の名称（1回）
                            Area = item.Element(JmxSeis + "Area").Element(JmxSeis + "Name").Value,
                        };
                        var stationsClass = new List<Station>();
                        // 潮位観測点（1回以上）
                        foreach (var station in item.Elements(JmxSeis + "Station"))
                        {
                            var stationClass = new Station
                            {
                                // 潮位観測点の名称の名称（1回）
                                Name = station.Element(JmxSeis + "Name").Value,
                                // 津波の第1波（観測値）（1回）
                                FirstHeight = new FirstHeight(),
                                // 津波の最大波（観測値）（1回）
                                MaxHeight = new MaxHeight()
                            };
                            // 津波の第1波（観測値）（1回） - 観測時刻（0回/1回）
                            var arrivalTime = station.Element(JmxSeis + "FirstHeight").Element(JmxSeis + "ArrivalTime");
                            if (arrivalTime != null)
                            {
                                stationClass.FirstHeight.ArrivalTime = DateTime.Parse(arrivalTime.Value);
                            }

                            // 津波の第1波（観測値）（1回） - 極性（0回/1回）
                            stationClass.FirstHeight.Initial = station.Element(JmxSeis + "FirstHeight").Element(JmxSeis + "Initial")?.Value;
                            // 津波の第1波（観測値）（1回） - 状態（0回/1回）
                            stationClass.FirstHeight.Condition = station.Element(JmxSeis + "FirstHeight").Element(JmxSeis + "Condition")?.Value;
                            // 津波の第1波（観測値）（1回） - 情報の更新（0回/1回）
                            stationClass.FirstHeight.Revise = station.Element(JmxSeis + "FirstHeight").Element(JmxSeis + "Revise")?.Value;
                            // 津波の最大波（観測値）（1回）- 観測時刻（0回/1回）
                            var dateTime = station.Element(JmxSeis + "MaxHeight").Element(JmxSeis + "DateTime");
                            if (dateTime != null)
                            {
                                stationClass.MaxHeight.DateTime = DateTime.Parse(dateTime.Value);
                            }

                            // 津波の最大波（観測値）（1回） - 観測した高さ（0回/1回）
                            stationClass.MaxHeight.TsunamiHeight = (station.Element(JmxSeis + "MaxHeight")?.Element(JmxEb + "TsunamiHeight")?.Attribute("description").Value).ToHankaku();
                            stationClass.MaxHeight.Condition = station.Element(JmxSeis + "MaxHeight")?.Element(JmxEb + "TsunamiHeight")?.Attribute("condition")?.Value;
                            // 津波の最大波（観測値）（1回） - 状態（0回/1回）
                            if (stationClass.MaxHeight.Condition == null)
                            {
                                stationClass.MaxHeight.Condition = station.Element(JmxSeis + "MaxHeight").Element(JmxSeis + "Condition")?.Value;
                            }

                            // 津波の最大波（観測値）（1回） - 情報の更新（0回/1回）
                            stationClass.MaxHeight.Revise = station.Element(JmxSeis + "MaxHeight").Element(JmxSeis + "Revise")?.Value;

                            stationsClass.Add(stationClass);
                        }

                        observationClass.Stations = stationsClass.ToArray();
                        observationsClass.Add(observationClass);
                    }

                    root.Observations = observationsClass.ToArray();
                }

                // 津波の予測値（0回/1回）
                var forecast = tsunami.Element(JmxSeis + "Forecast");
                if (forecast != null)
                {
                    var forecastsClass = new List<Forecast>();
                    // 津波の予測値（津波予報区毎）（1回以上）
                    foreach (var item in forecast.Elements(JmxSeis + "Item"))
                    {
                        var forecastClass = new Forecast
                        {
                            // 津波予報区（1回） - 津波予報区の名称（1回）
                            Area = item.Element(JmxSeis + "Area").Element(JmxSeis + "Name").Value,
                            // 津波警報等の種類（1回） - 津波警報等の発表状況（1回） - 津波警報等の発表状況の名称（1回）
                            Kind = item.Element(JmxSeis + "Category").Element(JmxSeis + "Kind").Element(JmxSeis + "Name").Value,
                            // 津波警報等の種類（1回） - 一つ前の情報による津波警報等の発表状況（1回） - 津波警報等の発表状況の名称（1回）
                            LastKind = item.Element(JmxSeis + "Category").Element(JmxSeis + "LastKind").Element(JmxSeis + "Name").Value
                        };
                        // 津波の到達予想時刻（津波予報区）（0回/1回）
                        var firstHeight = item.Element(JmxSeis + "FirstHeight");
                        if (firstHeight != null)
                        {
                            forecastClass.FirstHeight = new FirstHeight();

                            // 第1波の到達予想時刻（0回/1回）
                            var arrivalTime = firstHeight.Element(JmxSeis + "ArrivalTime");
                            if (arrivalTime != null)
                            {
                                forecastClass.FirstHeight.ArrivalTime = DateTime.Parse(arrivalTime.Value);
                            }

                            // 状態（0回/1回）
                            forecastClass.FirstHeight.Condition = firstHeight.Element(JmxSeis + "Condition")?.Value;
                        }

                        forecastClass.MaxHeight = new MaxHeight
                        {
                            // 予想される津波の高さ（津波予報区）（0回/1回）
                            TsunamiHeight = (item.Element(JmxSeis + "MaxHeight")?.Element(JmxEb + "TsunamiHeight")?.Attribute("description").Value).ToHankaku()
                        };
                        var stationsClass = new List<Station>();
                        // 潮位観測点（1回以上）
                        foreach (var station in item.Elements(JmxSeis + "Station"))
                        {
                            var stationClass = new Station
                            {
                                // 潮位観測点の名称の名称（1回）
                                Name = station.Element(JmxSeis + "Name").Value,
                                // 満潮時刻（1回）
                                HighTideDateTime = DateTime.Parse(station.Element(JmxSeis + "HighTideDateTime").Value),
                                // 津波の到達予想時刻（1回）
                                FirstHeight = new FirstHeight()
                            };
                            // 津波の到達予想時刻（1回） - 第１波の到達予想時刻（0回/1回）
                            var arrivalTime = station.Element(JmxSeis + "FirstHeight").Element(JmxSeis + "ArrivalTime");
                            if (arrivalTime != null)
                            {
                                stationClass.FirstHeight.ArrivalTime = DateTime.Parse(arrivalTime.Value);
                            }

                            // 津波の到達予想時刻（1回） - 状態（0回/1回）
                            stationClass.FirstHeight.Condition = station.Element(JmxSeis + "FirstHeight").Element(JmxSeis + "Condition")?.Value;
                            // 津波の到達予想時刻（1回） - 情報の更新（0回/1回）
                            stationClass.FirstHeight.Revise = station.Element(JmxSeis + "FirstHeight").Element(JmxSeis + "Revise")?.Value;

                            stationsClass.Add(stationClass);
                        }

                        forecastClass.Stations = stationsClass.ToArray();
                        forecastsClass.Add(forecastClass);
                    }

                    root.Forecasts = forecastsClass.ToArray();
                }

                // 津波の推定値（0回/1回）
                //var estimation = tsunami.Element(JmxSeis + "Estimation");
                //if (estimation != null)
                //{
                //    var estimationsClass = new List<Estimation>();
                //    // 津波の推定値（沿岸地域毎）（1回以上）
                //    foreach (var item in estimation.Elements(JmxSeis + "Item"))
                //    {
                //        var estimationClass = new Estimation
                //        {
                //            // 沿岸地域（1回） - 沿岸地域の名称（1回）
                //            Area = item.Element(JmxSeis + "Area").Element(JmxSeis + "Name").Value,
                //            // 津波到達時刻（推定値）（1回）
                //            FirstHeight = new FirstHeight(),
                //            // 津波の高さ（推定値）（1回）
                //            MaxHeight = new MaxHeight()
                //        };
                //        // 津波到達時刻（推定値）（1回） - 第1波の到達予想時刻（1回）
                //        estimationClass.FirstHeight.ArrivalTime = DateTime.Parse(item.Element(JmxSeis + "FirstHeight").Element(JmxSeis + "ArrivalTime").Value);
                //        // 津波到達時刻（推定値）（1回） - 状態（0回/1回）
                //        estimationClass.FirstHeight.Condition = item.Element(JmxSeis + "FirstHeight").Element(JmxSeis + "Condition")?.Value;
                //        // 津波到達時刻（推定値）（1回） - 情報の更新（0回/1回）
                //        estimationClass.FirstHeight.Revise = item.Element(JmxSeis + "FirstHeight").Element(JmxSeis + "Revise")?.Value;
                //        // 津波の高さ（推定値）（1回） - 到達推定時刻（0回/1回）
                //        var dateTime = item.Element(JmxSeis + "MaxHeight").Element(JmxSeis + "DateTime");
                //        if (dateTime != null)
                //        {
                //            estimationClass.MaxHeight.DateTime = DateTime.Parse(dateTime.Value);
                //        }
                //    }
                //}
            }

            return root;
        }

        public class Root
        {
            public Observation[] Observations { get; set; }

            //public Estimation[] Estimations { get; set; }

            public Forecast[] Forecasts { get; set; }
        }

        public class Observation
        {
            public string Area { get; set; }

            public Station[] Stations { get; set; }
        }

        public class Station
        {
            public string Name { get; set; }

            public DateTime HighTideDateTime { get; set; }

            public FirstHeight FirstHeight { get; set; }

            public MaxHeight MaxHeight { get; set; }
        }

        public class Forecast
        {
            public string Area { get; set; }

            public string Kind { get; set; }

            public string LastKind { get; set; }

            public FirstHeight FirstHeight { get; set; }

            public MaxHeight MaxHeight { get; set; }

            public Station[] Stations { get; set; }
        }

        public class Estimation
        {
            public string Area { get; set; }

            public FirstHeight FirstHeight { get; set; }

            public MaxHeight MaxHeight { get; set; }
        }

        public class FirstHeight
        {
            public DateTime ArrivalTime { get; set; }

            public string Initial { get; set; }

            public string Condition { get; set; }

            public string Revise { get; set; }
        }

        public class MaxHeight
        {
            public DateTime DateTime { get; set; }

            public string Condition { get; set; }

            public string TsunamiHeight { get; set; }

            public string Revise { get; set; }
        }
    }
}
