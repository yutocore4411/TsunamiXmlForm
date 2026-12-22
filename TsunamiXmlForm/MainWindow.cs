using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Timer = System.Timers.Timer;

namespace TsunamiXmlForm
{
    public sealed partial class MainWindow : Form
    {
        private readonly Timer _timer = new Timer();

        public static MainWindow Instance { get; private set; }

        public static List<Bitmap> ScreenBitmapList { get; set; }

        private static readonly object ScreenLock = new object();
        private static DateTime _lastAppliedReportTime = DateTime.MinValue;
        private static bool _lastAppliedIsPlaceholder = true;

        /// <summary>
        /// P2P と XML のどちらから来た画面でも、発表時刻が新しいものだけを反映する。
        /// 古い情報で新しい画面を上書きしないための調停。UI スレッド以外から呼んでよい。
        /// </summary>
        public static bool ApplyScreenList(List<Bitmap> bitmaps, DateTime reportTime, string source, bool force = false)
        {
            if (bitmaps == null || bitmaps.Count == 0) return false;
            lock (ScreenLock)
            {
                if (!force && reportTime <= _lastAppliedReportTime)
                {
                    foreach (var bitmap in bitmaps) bitmap.Dispose();
                    return false;
                }
                _lastAppliedReportTime = reportTime;
                _lastAppliedIsPlaceholder = false;
            }
            var instance = Instance;
            if (instance == null || instance.IsDisposed)
            {
                foreach (var bitmap in bitmaps) bitmap.Dispose();
                return false;
            }
            PostSwap(instance, bitmaps);
            Console.WriteLine("画面更新: " + source + " " + reportTime.ToString("yyyy/MM/dd HH:mm:ss"));
            return true;
        }

        /// <summary>
        /// フィードに津波情報が無いとき用。直近の警報画面を消さないよう、
        /// 最後に反映した情報が古い場合だけ「発表されていません」に戻す。
        /// 解除は P2P 552 の cancelled / XML の切替情報で即時に反映される。
        /// </summary>
        public static void ApplyPlaceholderIfStale()
        {
            lock (ScreenLock)
            {
                if (!_lastAppliedIsPlaceholder &&
                    DateTime.Now - _lastAppliedReportTime < TimeSpan.FromHours(3))
                {
                    return;
                }
                _lastAppliedIsPlaceholder = true;
            }
            var bitmaps = Renderer.Tsunami.Placeholder(Settings.Renderer.PlaceholderText);
            var instance = Instance;
            if (instance == null || instance.IsDisposed)
            {
                foreach (var bitmap in bitmaps) bitmap.Dispose();
                return;
            }
            PostSwap(instance, bitmaps);
        }

        private static void PostSwap(MainWindow instance, List<Bitmap> bitmaps)
        {
            if (!instance.IsHandleCreated)
            {
                // 起動直後などハンドル未作成の間は、作成された時点で反映する。
                EventHandler handler = null;
                handler = (sender, e) =>
                {
                    instance.HandleCreated -= handler;
                    SwapScreenList(bitmaps);
                };
                instance.HandleCreated += handler;
            }
            else if (instance.InvokeRequired)
            {
                instance.BeginInvoke(new Action(() => SwapScreenList(bitmaps)));
            }
            else
            {
                SwapScreenList(bitmaps);
            }
        }

        private static void SwapScreenList(List<Bitmap> bitmaps)
        {
            var old = ScreenBitmapList;
            ScreenBitmapList = bitmaps;
            Instance.InitializeScreen();
            if (old != null)
            {
                foreach (var bitmap in old.Where(b => !bitmaps.Contains(b)))
                {
                    bitmap.Dispose();
                }
            }
        }

        public MainWindow()
        {
            InitializeComponent();

            Instance = this;
            SetFormColor();
            ScreenBitmapList = Renderer.Tsunami.Placeholder("データを取得しています");
            InitializeScreen();

            var args = Environment.GetCommandLineArgs();
            if (args.Length <= 1)
            {
                _timer.Interval = 1000 * 60;
                _timer.SynchronizingObject = this;
                _timer.Elapsed += XmlManager.RequestFeed;
                _timer.Start();
                XmlManager.RequestFeed(null, EventArgs.Empty);
                // 津波警報・注意報は P2P 552 を WebSocket で即時に受ける。
                // XML は満潮時刻・津波観測・沖合観測と、P2P 障害時のフォールバックとして残す。
                P2pManager.Start();
                // アップデート確認は起動時に1回だけ。失敗しても表示には影響しない。
                CheckForUpdateAsync();
                FormClosed += (sender, e) =>
                {
                    P2pManager.Stop();
                    _timer.Stop();
                    _timer.Dispose();
                };
            }
            else
            {
                Text += " ＊＊＊ テストモード ＊＊＊";
                if (!XmlManager.CallParser(args[1], force: true))
                {
                    ScreenBitmapList = Renderer.Tsunami.Placeholder(Settings.Renderer.PlaceholderText);
                }

                InitializeScreen();
            }
        }

        /// <summary>
        /// 新しいバージョンがあればタイトルバーに知らせる。ダウンロードはしない。
        /// 津波の表示を邪魔しないよう、ダイアログは出さない。
        /// </summary>
        private async void CheckForUpdateAsync()
        {
            try
            {
                var update = await UpdateChecker.CheckAsync();
                if (update == null || IsDisposed) return;
                Console.WriteLine("新しいバージョンがあります: " + update.TagName + " " + update.ReleaseUrl);
                // 起動直後は UI スレッドに戻れない場合があるため、明示的に渡す。
                Action apply = () =>
                {
                    if (!IsDisposed) Text += " ＊＊＊ 新しいバージョン " + update.TagName + " があります ＊＊＊";
                };
                if (InvokeRequired) BeginInvoke(apply);
                else apply();
            }
            catch (Exception ex)
            {
                Console.WriteLine("アップデート通知に失敗: " + ex.Message);
            }
        }

        /// <summary>
        /// 津波情報画面を初期化します。
        /// </summary>
        public void InitializeScreen()
        {
            if (ScreenBitmapList == null)
            {
                ScreenBitmapList = Renderer.Tsunami.Placeholder(Settings.Renderer.PlaceholderText);
            }

            label_DateTime.Text = DateTime.Now.ToString("HH:mm");
            numericUpDown_Page.Maximum = ScreenBitmapList.Count + 1;
            numericUpDown_Page.Value = 1;
            label_MaxPage.Text = "/" + ScreenBitmapList.Count;
            SwapImage(ScreenBitmapList[0]);
        }

        /// <summary>
        /// フォームの色を設定します。
        /// </summary>
        private void SetFormColor()
        {
            BackColor = Settings.Renderer.BackColor;
            label_DateTime.BackColor = Settings.Renderer.BackColor;
            label_DateTime.ForeColor = Settings.Renderer.White;
            numericUpDown_Page.BackColor = Settings.Renderer.BackColor;
            numericUpDown_Page.ForeColor = Settings.Renderer.White;
            label_MaxPage.BackColor = Settings.Renderer.BackColor;
            label_MaxPage.ForeColor = Settings.Renderer.White;
        }
        
        private void numericUpDown_ValueChanged(object sender, EventArgs e)
        {
            if (numericUpDown_Page.Value >= numericUpDown_Page.Maximum)
            {
                numericUpDown_Page.Value = numericUpDown_Page.Minimum + 1;
            }
            else if (numericUpDown_Page.Value <= numericUpDown_Page.Minimum)
            {
                numericUpDown_Page.Value = numericUpDown_Page.Maximum - 1;
            }

            SwapImage(ScreenBitmapList[(int)numericUpDown_Page.Value - 1]);
        }

        private void SwapImage(Image bitmap) => pictureBox_Screen.Image = bitmap;
    }
}
