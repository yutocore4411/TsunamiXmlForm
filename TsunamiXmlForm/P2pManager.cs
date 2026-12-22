using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.WebSockets;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace TsunamiXmlForm
{
    /// <summary>
    /// P2P地震情報 JSON API v2 から津波予報（code 552）を WebSocket で受け取り、
    /// 既存の描画（Renderer.Tsunami.Tsunami41）へ流す。
    /// 仕様: https://www.p2pquake.net/json_api_v2/#/
    ///   WebSocket: wss://api.p2pquake.net/v2/ws （IPアドレスあたり2接続まで）
    ///   履歴:      https://api.p2pquake.net/v2/history?codes=552&amp;limit=1 （IPアドレスあたり1分60回まで）
    /// 同一情報が複数回配信される可能性があるため、id で重複を取り除く。
    /// </summary>
    internal static class P2pManager
    {
        private const string WebSocketUri = "wss://api.p2pquake.net/v2/ws";
        private const string HistoryUri = "https://api.p2pquake.net/v2/history?codes=552&limit=1";
        private const int TsunamiCode = 552;

        private static readonly object SeenLock = new object();
        private static readonly HashSet<string> SeenIds = new HashSet<string>();
        private static readonly Queue<string> SeenOrder = new Queue<string>();

        private static CancellationTokenSource _cts;
        private static Task _loopTask;

        public static void Start()
        {
            if (_loopTask != null) return;
            // .NET Framework 4.7.1 では既定で TLS 1.2 が有効でない環境があるため明示する。
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            _cts = new CancellationTokenSource();
            _loopTask = Task.Run(() => RunAsync(_cts.Token));
        }

        public static void Stop()
        {
            try { _cts?.Cancel(); } catch { /* 終了時なので無視 */ }
        }

        private static async Task RunAsync(CancellationToken token)
        {
            // 起動直後は WebSocket では過去分が来ないため、まず履歴で現在の状態を取る。
            await FetchHistoryAsync(token).ConfigureAwait(false);

            var backoffSeconds = 2;
            while (!token.IsCancellationRequested)
            {
                try
                {
                    using (var socket = new ClientWebSocket())
                    {
                        socket.Options.KeepAliveInterval = TimeSpan.FromSeconds(30);
                        await socket.ConnectAsync(new Uri(WebSocketUri), token).ConfigureAwait(false);
                        backoffSeconds = 2;
                        await ReceiveLoopAsync(socket, token).ConfigureAwait(false);
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Console.WriteLine("P2P WebSocket: " + ex.Message);
                }

                if (token.IsCancellationRequested) break;
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(backoffSeconds), token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                // 再接続の間隔は 2秒→4秒→…→最大30秒。切断中に発表された分は履歴で補う。
                backoffSeconds = Math.Min(backoffSeconds * 2, 30);
                await FetchHistoryAsync(token).ConfigureAwait(false);
            }
        }

        private static async Task ReceiveLoopAsync(ClientWebSocket socket, CancellationToken token)
        {
            var buffer = new byte[64 * 1024];
            while (socket.State == WebSocketState.Open && !token.IsCancellationRequested)
            {
                using (var stream = new MemoryStream())
                {
                    WebSocketReceiveResult result;
                    do
                    {
                        result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), token)
                                             .ConfigureAwait(false);
                        if (result.MessageType == WebSocketMessageType.Close)
                        {
                            try
                            {
                                await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None)
                                            .ConfigureAwait(false);
                            }
                            catch { /* 相手が既に切っている場合は無視 */ }
                            return;
                        }
                        stream.Write(buffer, 0, result.Count);
                    } while (!result.EndOfMessage);

                    if (result.MessageType != WebSocketMessageType.Text) continue;
                    var json = Encoding.UTF8.GetString(stream.ToArray());
                    HandleJson(json);
                }
            }
        }

        private static async Task FetchHistoryAsync(CancellationToken token)
        {
            try
            {
                using (var client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromSeconds(15);
                    var json = await client.GetStringAsync(HistoryUri).ConfigureAwait(false);
                    if (token.IsCancellationRequested) return;
                    var messages = Deserialize<Message[]>(json);
                    if (messages == null) return;
                    foreach (var message in messages)
                    {
                        HandleMessage(message, fromHistory: true);
                    }
                }
            }
            catch (Exception ex)
            {
                // 履歴が取れなくても WebSocket と XML フォールバックで継続する。
                Console.WriteLine("P2P history: " + ex.Message);
            }
        }

        private static void HandleJson(string json)
        {
            try
            {
                var message = Deserialize<Message>(json);
                HandleMessage(message, fromHistory: false);
            }
            catch (Exception ex)
            {
                Console.WriteLine("P2P parse: " + ex.Message);
            }
        }

        private static T Deserialize<T>(string json) where T : class
        {
            var serializer = new DataContractJsonSerializer(typeof(T));
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                return serializer.ReadObject(stream) as T;
            }
        }

        private static void HandleMessage(Message message, bool fromHistory)
        {
            if (message == null || message.Code != TsunamiCode) return;

            if (!string.IsNullOrEmpty(message.Id))
            {
                lock (SeenLock)
                {
                    if (SeenIds.Contains(message.Id)) return;
                    SeenIds.Add(message.Id);
                    SeenOrder.Enqueue(message.Id);
                    while (SeenOrder.Count > 256)
                    {
                        SeenIds.Remove(SeenOrder.Dequeue());
                    }
                }
            }

            var reportTime = ParseTime(message.Issue?.Time) ?? ParseTime(message.Time) ?? DateTime.Now;

            // 履歴の古い情報で現在の画面を上書きしない。解除済み・対象なしも同じ。
            // ただし起動直後（まだ何も表示していない）なら解除状態として反映する。
            var areas = (message.Areas ?? new Area[0])
                .Where(a => a != null && GradeLabel(a.Grade) != null)
                .ToArray();

            List<Bitmap> bitmaps;
            if (message.Cancelled || areas.Length == 0 ||
                (fromHistory && DateTime.Now - reportTime > TimeSpan.FromHours(12)))
            {
                // 履歴の古い警報を現在の警報として出さない。発表時刻はそのまま記録するので、
                // それより新しい XML / P2P が来れば通常どおり上書きされる。
                bitmaps = Renderer.Tsunami.Placeholder(Settings.Renderer.PlaceholderText);
            }
            else
            {
                var control = new Parser.Control.Root
                {
                    Title = "津波警報・注意報・予報a",
                    DateTime = reportTime,
                    Status = "通常",
                    EditorialOffice = message.Issue?.Source,
                    PublishingOffice = string.IsNullOrEmpty(message.Issue?.Source) ? "気象庁" : message.Issue.Source
                };
                var head = new Parser.Head.Root
                {
                    Title = "津波警報・注意報・予報",
                    ReportDateTime = reportTime,
                    InfoKind = "津波警報・注意報・予報"
                };
                var body = new Parser.Tsunami.Root
                {
                    Forecasts = areas.Select(a => new Parser.Tsunami.Forecast
                    {
                        Area = a.Name,
                        Kind = GradeLabel(a.Grade),
                        LastKind = "",
                        FirstHeight = new Parser.Tsunami.FirstHeight
                        {
                            ArrivalTime = ParseTime(a.FirstHeight?.ArrivalTime) ?? default(DateTime),
                            Condition = a.FirstHeight?.Condition ?? ""
                        },
                        MaxHeight = new Parser.Tsunami.MaxHeight
                        {
                            TsunamiHeight = HeightText(a.MaxHeight)
                        },
                        Stations = new Parser.Tsunami.Station[0]
                    }).ToArray(),
                    Observations = new Parser.Tsunami.Observation[0]
                };
                bitmaps = Renderer.Tsunami.Tsunami41(control, head, body)
                          ?? Renderer.Tsunami.Placeholder(Settings.Renderer.PlaceholderText);
            }

            MainWindow.ApplyScreenList(bitmaps, reportTime, "P2P");
        }

        private static string GradeLabel(string grade)
        {
            switch (grade)
            {
                case "MajorWarning": return "大津波警報";
                case "Warning": return "津波警報";
                case "Watch": return "津波注意報";
                default: return null; // Unknown（津波予報・若干の海面変動）等は既存描画でも表示対象外
            }
        }

        private static string HeightText(MaxHeight maxHeight)
        {
            if (maxHeight == null) return "";
            if (!string.IsNullOrEmpty(maxHeight.Description))
            {
                return maxHeight.Description.ToHankaku();
            }
            if (maxHeight.Value.HasValue)
            {
                return maxHeight.Value.Value.ToString("0.##", CultureInfo.InvariantCulture) + "m";
            }
            return "";
        }

        private static DateTime? ParseTime(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            DateTime parsed;
            // P2P の時刻は "yyyy/MM/dd HH:mm:ss" 形式。ISO 形式でも読めるよう両対応にする。
            if (DateTime.TryParseExact(value.Trim(),
                    new[] { "yyyy/MM/dd HH:mm:ss", "yyyy/MM/dd HH:mm", "yyyy-MM-ddTHH:mm:sszzz", "yyyy-MM-ddTHH:mm:ss" },
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
            {
                return parsed;
            }
            return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed)
                ? parsed
                : (DateTime?)null;
        }

        [DataContract]
        private class Message
        {
            [DataMember(Name = "id")] public string Id { get; set; }
            [DataMember(Name = "code")] public int Code { get; set; }
            [DataMember(Name = "time")] public string Time { get; set; }
            [DataMember(Name = "cancelled")] public bool Cancelled { get; set; }
            [DataMember(Name = "issue")] public Issue Issue { get; set; }
            [DataMember(Name = "areas")] public Area[] Areas { get; set; }
        }

        [DataContract]
        private class Issue
        {
            [DataMember(Name = "source")] public string Source { get; set; }
            [DataMember(Name = "time")] public string Time { get; set; }
            [DataMember(Name = "type")] public string Type { get; set; }
        }

        [DataContract]
        private class Area
        {
            [DataMember(Name = "name")] public string Name { get; set; }
            [DataMember(Name = "grade")] public string Grade { get; set; }
            [DataMember(Name = "immediate")] public bool Immediate { get; set; }
            [DataMember(Name = "firstHeight")] public FirstHeight FirstHeight { get; set; }
            [DataMember(Name = "maxHeight")] public MaxHeight MaxHeight { get; set; }
        }

        [DataContract]
        private class FirstHeight
        {
            [DataMember(Name = "arrivalTime")] public string ArrivalTime { get; set; }
            [DataMember(Name = "condition")] public string Condition { get; set; }
        }

        [DataContract]
        private class MaxHeight
        {
            [DataMember(Name = "description")] public string Description { get; set; }
            [DataMember(Name = "value")] public double? Value { get; set; }
        }
    }
}
