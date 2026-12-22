using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace TsunamiXmlForm
{
    /// <summary>
    /// 起動時に GitHub Releases の最新版を確認し、新しい版があれば知らせるだけの仕組み。
    /// ダウンロードや入れ替えは行わない。
    ///
    /// 注意: リポジトリが private の間は、認証なしでは Releases API が読めない
    /// （404 が返る）。その場合は何も表示せずに終わる。リポジトリを公開するか、
    /// 公開の場所にバージョン情報ファイルを置く方式に変えると、そのまま動く。
    /// トークンをコードに埋め込むことはしない。
    /// </summary>
    internal static class UpdateChecker
    {
        private const string LatestReleaseUri =
            "https://api.github.com/repos/yutocore4411/TsunamiXmlForm/releases/latest";

        /// <summary>新しい版が見つかったときの情報。</summary>
        internal class UpdateInfo
        {
            public Version LatestVersion { get; set; }
            public string TagName { get; set; }
            public string ReleaseUrl { get; set; }
        }

        /// <summary>このアプリ自身のバージョン（AssemblyVersion）。</summary>
        public static Version CurrentVersion =>
            Assembly.GetExecutingAssembly().GetName().Version;

        /// <summary>
        /// 最新リリースを確認する。新しい版があれば UpdateInfo、なければ null。
        /// 通信失敗・private で読めない・形式が違う等、どんな失敗でも例外は投げず null を返す。
        /// </summary>
        public static async Task<UpdateInfo> CheckAsync()
        {
            try
            {
                // .NET Framework 4.7.1 では既定で TLS 1.2 が有効でない環境があるため明示する。
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

                using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10)))
                using (var client = new HttpClient())
                using (var request = new HttpRequestMessage(HttpMethod.Get, LatestReleaseUri))
                {
                    // GitHub API は User-Agent が無いと 403 を返す。
                    request.Headers.UserAgent.ParseAdd("TsunamiXmlForm");
                    request.Headers.Accept.ParseAdd("application/vnd.github+json");

                    using (var response = await client.SendAsync(request, timeout.Token)
                                                      .ConfigureAwait(false))
                    {
                        // private の間は 404、リリースが無くても 404。どちらも「通知なし」でよい。
                        if (!response.IsSuccessStatusCode) return null;

                        var json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                        return ParseReleaseJson(json, CurrentVersion);
                    }
                }
            }
            catch (Exception ex)
            {
                // アップデート確認の失敗でアプリを止めない。
                Console.WriteLine("アップデート確認に失敗: " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// Releases API の JSON から、新しい版かどうかを判定する。単体で確認できるよう分けてある。
        /// </summary>
        internal static UpdateInfo ParseReleaseJson(string json, Version currentVersion)
        {
            if (string.IsNullOrWhiteSpace(json) || currentVersion == null) return null;

            ReleaseDto dto;
            try
            {
                var serializer = new DataContractJsonSerializer(typeof(ReleaseDto));
                using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                {
                    dto = (ReleaseDto)serializer.ReadObject(stream);
                }
            }
            catch
            {
                return null;
            }

            if (dto == null || !TryParseVersion(dto.TagName, out var latest)) return null;
            if (!IsNewerVersion(currentVersion, latest)) return null;

            return new UpdateInfo
            {
                LatestVersion = latest,
                TagName = dto.TagName,
                ReleaseUrl = dto.HtmlUrl
            };
        }

        /// <summary>
        /// "v1.2.0" のようなタグ名を Version にする。
        /// 先頭の v と、"-beta" や "+build" のような後ろの付記は落とす。
        /// </summary>
        internal static bool TryParseVersion(string text, out Version version)
        {
            version = null;
            if (string.IsNullOrWhiteSpace(text)) return false;

            var s = text.Trim();
            if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase)) s = s.Substring(1);

            var cut = s.IndexOfAny(new[] { '-', '+' });
            if (cut >= 0) s = s.Substring(0, cut);

            if (!Version.TryParse(s, out var parsed)) return false;
            version = Normalize(parsed);
            return true;
        }

        /// <summary>latest が current より新しいかどうか。桁数の違いは 0 で補って比べる。</summary>
        internal static bool IsNewerVersion(Version current, Version latest)
        {
            if (current == null || latest == null) return false;
            return Normalize(latest) > Normalize(current);
        }

        // Version は未指定の桁が -1 になるため、"1.0" と "1.0.0.0" が別物として比べられてしまう。
        // 4桁にそろえてから比較する。
        private static Version Normalize(Version v)
        {
            return new Version(
                Math.Max(v.Major, 0),
                Math.Max(v.Minor, 0),
                Math.Max(v.Build, 0),
                Math.Max(v.Revision, 0));
        }

        [DataContract]
        private class ReleaseDto
        {
            [DataMember(Name = "tag_name")]
            public string TagName { get; set; }

            [DataMember(Name = "html_url")]
            public string HtmlUrl { get; set; }
        }
    }
}
