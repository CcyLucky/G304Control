using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace G304Control
{
    public class MainForm : Form
    {
        private const string AppName = "G304Control";
        private const string RunRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

        private float _scale = 1.0f;
        private bool _syncingUi = false;
        private bool _allowExit = false;
        private int _isRefreshing = 0;
        private ClaudeTheme _theme = ClaudeTheme.Light;

        // Themeable collections
        private readonly List<ClaudeCard> _cards = new List<ClaudeCard>();
        private readonly List<Control> _cardContainers = new List<Control>();
        private readonly List<ClaudeButton> _buttons = new List<ClaudeButton>();
        private readonly List<Label> _primaryLabels = new List<Label>();
        private readonly List<Label> _secondaryLabels = new List<Label>();
        private readonly List<Label> _mutedLabels = new List<Label>();
        private readonly List<Panel> _inputBoxes = new List<Panel>();

        // Tray
        private NotifyIcon _notifyIcon;
        private ContextMenuStrip _trayMenu;
        private ToolStripMenuItem _traySummaryItem;
        private ToolStripMenuItem _trayVoltageItem;
        private ToolStripMenuItem _trayAutoStartItem;
        private Icon _trayIcon;
        private System.Windows.Forms.Timer _pollTimer;

        // Top Bar
        private Panel _sparkleBadge;
        private Label _lblAppTitle;
        private Label _lblAppSub;
        private ClaudeButton _btnTheme;
        private ClaudeButton _btnRefreshTop;

        // Power & Voltage Card
        private Label _lblDevice;
        private ClaudeBadge _badgeConn;
        private Label _lblPercent;
        private Label _lblVoltage;
        private Label _lblBatState;
        private Label _lblVoltageNote;
        private ClaudeProgressBar _batBar;

        // Performance Card
        private ClaudeSlider _sliderDpi;
        private NumericUpDown _numLiveDpi;
        private ClaudeSegmentedControl _segRate;
        private ClaudeSegmentedControl _segPowerMode;
        private ClaudeBadge _badgeProfileMode;

        // 5 DPI Stages
        private ClaudeSwitch[] _swStages = new ClaudeSwitch[5];
        private NumericUpDown[] _numStages = new NumericUpDown[5];
        private RadioButton[] _rbDefaultStage = new RadioButton[5];

        // 6 Buttons
        private ComboBox[] _cmbButtons = new ComboBox[6];

        // Footer actions
        private ClaudeButton _btnApplyLive;
        private ClaudeButton _btnSaveOnboard;
        private ClaudeButton _btnRestoreDefault;
        private ClaudeButton _btnMinTray;
        private Label _lblStatus;

        private G304State _lastState;

        public MainForm()
        {
            using (Graphics g = CreateGraphics())
            {
                _scale = Math.Max(1.0f, g.DpiX / 96.0f);
            }

            Text = "G304 控制中心";
            Icon = TrayIconGenerator.CreateBatteryIcon(null, true);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Font = new Font("Microsoft YaHei UI", 9.0f);
            Padding = new Padding(S(20), S(16), S(20), S(16));

            BuildUi();
            BuildTray();
            ApplyTheme(_theme);

            _pollTimer = new System.Windows.Forms.Timer { Interval = 30000 };
            _pollTimer.Tick += (s, e) => RefreshStateAsync();
            _pollTimer.Start();

            SystemEvents.PowerModeChanged += SystemEvents_PowerModeChanged;
            RefreshStateAsync();
        }

        private int S(int px)
        {
            return (int)Math.Round(px * _scale);
        }

        private void BuildUi()
        {
            TableLayoutPanel root = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 5,
                Dock = DockStyle.Fill,
                MinimumSize = new Size(S(680), 0),
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            // 0. Claude-style Editorial Top Bar
            TableLayoutPanel topBar = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 4,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, S(14))
            };
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            _sparkleBadge = new Panel
            {
                Size = new Size(S(36), S(36)),
                Margin = new Padding(0, 0, S(12), 0)
            };
            _sparkleBadge.Paint += SparkleBadge_Paint;

            TableLayoutPanel titleStack = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0),
                Anchor = AnchorStyles.Left
            };
            _lblAppTitle = new Label
            {
                Text = "G304 参数与电压控制台",
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 13.0f, FontStyle.Bold),
                Margin = new Padding(0)
            };
            _lblAppSub = new Label
            {
                Text = "Logitech HID++ 2.0 板载内存与实时电源监测",
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 8.5f),
                Margin = new Padding(0, S(1), 0, 0)
            };
            _primaryLabels.Add(_lblAppTitle);
            _mutedLabels.Add(_lblAppSub);
            titleStack.Controls.Add(_lblAppTitle, 0, 0);
            titleStack.Controls.Add(_lblAppSub, 0, 1);

            _btnTheme = new ClaudeButton
            {
                Text = "切换深色",
                Size = new Size(S(88), S(32)),
                Kind = ClaudeButtonKind.Outline,
                Margin = new Padding(S(8), S(2), S(8), 0),
                Font = new Font("Microsoft YaHei UI", 8.5f)
            };
            _btnTheme.Click += (s, e) => ToggleTheme();
            _buttons.Add(_btnTheme);

            _btnRefreshTop = new ClaudeButton
            {
                Text = "刷新状态",
                Size = new Size(S(88), S(32)),
                Kind = ClaudeButtonKind.Secondary,
                Margin = new Padding(0, S(2), 0, 0),
                Font = new Font("Microsoft YaHei UI", 8.5f)
            };
            _btnRefreshTop.Click += (s, e) => RefreshStateAsync();
            _buttons.Add(_btnRefreshTop);

            topBar.Controls.Add(_sparkleBadge, 0, 0);
            topBar.Controls.Add(titleStack, 1, 0);
            topBar.Controls.Add(_btnTheme, 2, 0);
            topBar.Controls.Add(_btnRefreshTop, 3, 0);

            // 1. Power & Voltage Card
            ClaudeCard cardPower = new ClaudeCard
            {
                Padding = new Padding(S(16), S(14), S(16), S(14)),
                Margin = new Padding(0, 0, 0, S(12)),
                Dock = DockStyle.Fill
            };
            _cards.Add(cardPower);

            TableLayoutPanel pPower = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 4,
                Dock = DockStyle.Fill,
                Margin = new Padding(0)
            };
            pPower.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            TableLayoutPanel devRow = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, S(8))
            };
            devRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            devRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            _lblDevice = new Label
            {
                Text = "正在检测 G304 鼠标...",
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 11.0f, FontStyle.Bold),
                Margin = new Padding(0)
            };
            _primaryLabels.Add(_lblDevice);

            _badgeConn = new ClaudeBadge
            {
                Text = "等待连接",
                Font = new Font("Microsoft YaHei UI", 8.2f),
                Anchor = AnchorStyles.Right,
                Margin = new Padding(S(8), 0, 0, 0)
            };
            devRow.Controls.Add(_lblDevice, 0, 0);
            devRow.Controls.Add(_badgeConn, 1, 0);

            TableLayoutPanel voltRow = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, S(10))
            };
            voltRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            voltRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            _lblPercent = new Label
            {
                Text = "--%",
                AutoSize = true,
                Font = new Font("Segoe UI", 26f, FontStyle.Bold),
                Margin = new Padding(0, 0, S(20), 0),
                Anchor = AnchorStyles.Left
            };

            TableLayoutPanel voltInfo = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 2,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0)
            };
            _lblVoltage = new Label
            {
                Text = "电池电压: --",
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 10.0f, FontStyle.Bold),
                Margin = new Padding(0, 0, 0, S(3))
            };
            _lblBatState = new Label
            {
                Text = "供电状态: --",
                AutoSize = true,
                Margin = new Padding(0)
            };
            _primaryLabels.Add(_lblVoltage);
            _secondaryLabels.Add(_lblBatState);
            voltInfo.Controls.Add(_lblVoltage, 0, 0);
            voltInfo.Controls.Add(_lblBatState, 0, 1);

            voltRow.Controls.Add(_lblPercent, 0, 0);
            voltRow.Controls.Add(voltInfo, 1, 0);

            _batBar = new ClaudeProgressBar
            {
                Height = S(9),
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, S(8))
            };

            _lblVoltageNote = new Label
            {
                Text = "",
                AutoSize = true,
                MaximumSize = new Size(S(640), 0),
                Font = new Font("Microsoft YaHei UI", 8.2f),
                Margin = new Padding(0)
            };
            _mutedLabels.Add(_lblVoltageNote);

            pPower.Controls.Add(devRow, 0, 0);
            pPower.Controls.Add(voltRow, 0, 1);
            pPower.Controls.Add(_batBar, 0, 2);
            pPower.Controls.Add(_lblVoltageNote, 0, 3);
            _cardContainers.Add(pPower);
            cardPower.Controls.Add(pPower);

            // 2. Main Two-Column Settings
            TableLayoutPanel mainCols = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, S(12))
            };
            mainCols.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55f));
            mainCols.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45f));

            // Left Card: DPI & Polling & Power Mode
            ClaudeCard cardPerf = new ClaudeCard
            {
                Padding = new Padding(S(16), S(14), S(16), S(14)),
                Margin = new Padding(0, 0, S(8), 0),
                Dock = DockStyle.Fill
            };
            _cards.Add(cardPerf);

            TableLayoutPanel pPerf = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                Dock = DockStyle.Fill,
                Margin = new Padding(0)
            };
            pPerf.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            Label lblPerfHeader = new Label
            {
                Text = "灵敏度与响应设置",
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 10.0f, FontStyle.Bold),
                Margin = new Padding(0, 0, 0, S(10))
            };
            _primaryLabels.Add(lblPerfHeader);
            pPerf.Controls.Add(lblPerfHeader, 0, 0);

            // Live DPI row
            TableLayoutPanel liveDpiRow = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 3,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, S(10))
            };
            liveDpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            liveDpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            liveDpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            Label lblLiveDpi = new Label
            {
                Text = "当前 DPI",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, S(5), S(8), 0)
            };
            _secondaryLabels.Add(lblLiveDpi);

            _sliderDpi = new ClaudeSlider
            {
                Minimum = 200,
                Maximum = 12000,
                Step = 50,
                Value = 1800,
                Height = S(28),
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, S(8), 0)
            };

            _numLiveDpi = new NumericUpDown
            {
                Minimum = 200,
                Maximum = 12000,
                Increment = 50,
                Value = 1800,
                Width = S(70),
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Margin = new Padding(0)
            };
            Panel liveDpiBox = WrapInput(_numLiveDpi, S(78), S(28));

            _sliderDpi.ValueChanged += (s, e) =>
            {
                if (_syncingUi) return;
                _syncingUi = true;
                _numLiveDpi.Value = _sliderDpi.Value;
                _syncingUi = false;
            };
            _numLiveDpi.ValueChanged += (s, e) =>
            {
                if (_syncingUi) return;
                _syncingUi = true;
                _sliderDpi.Value = (int)_numLiveDpi.Value;
                _syncingUi = false;
            };

            liveDpiRow.Controls.Add(lblLiveDpi, 0, 0);
            liveDpiRow.Controls.Add(_sliderDpi, 1, 0);
            liveDpiRow.Controls.Add(liveDpiBox, 2, 0);
            pPerf.Controls.Add(liveDpiRow, 0, 1);

            // Report rate segmented control
            Label lblRateTitle = new Label
            {
                Text = "回报率 (Polling Rate)",
                AutoSize = true,
                Margin = new Padding(0, 0, 0, S(5))
            };
            _secondaryLabels.Add(lblRateTitle);
            pPerf.Controls.Add(lblRateTitle, 0, 2);

            _segRate = new ClaudeSegmentedControl
            {
                Items = new string[] { "1000 Hz", "500 Hz", "250 Hz", "125 Hz" },
                SelectedIndex = 0,
                Height = S(32),
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, S(10)),
                Font = new Font("Segoe UI", 8.8f)
            };
            pPerf.Controls.Add(_segRate, 0, 3);

            // Power mode segmented control
            Label lblPmTitle = new Label
            {
                Text = "功耗模式 (HI / LO)",
                AutoSize = true,
                Margin = new Padding(0, 0, 0, S(5))
            };
            _secondaryLabels.Add(lblPmTitle);
            pPerf.Controls.Add(lblPmTitle, 0, 4);

            _segPowerMode = new ClaudeSegmentedControl
            {
                Items = new string[] { "性能模式 (HI · 低延迟)", "耐久省电 (LO · 长续航)" },
                SelectedIndex = 0,
                Height = S(32),
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, S(12)),
                Font = new Font("Microsoft YaHei UI", 8.5f)
            };
            pPerf.Controls.Add(_segPowerMode, 0, 5);

            // 5 Onboard DPI stages header
            TableLayoutPanel stageHeader = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, S(6))
            };
            stageHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            stageHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            Label lblStages = new Label
            {
                Text = "板载 5 档 DPI 预设",
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 9.0f, FontStyle.Bold),
                Anchor = AnchorStyles.Left
            };
            _primaryLabels.Add(lblStages);

            _badgeProfileMode = new ClaudeBadge
            {
                Text = "板载内存",
                AccentStyle = true,
                Font = new Font("Microsoft YaHei UI", 8.0f),
                Anchor = AnchorStyles.Right
            };
            stageHeader.Controls.Add(lblStages, 0, 0);
            stageHeader.Controls.Add(_badgeProfileMode, 1, 0);
            pPerf.Controls.Add(stageHeader, 0, 6);

            // 5 DPI rows
            TableLayoutPanel stageGrid = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 4,
                RowCount = 5,
                Dock = DockStyle.Fill,
                Margin = new Padding(0)
            };
            stageGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            stageGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            stageGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            stageGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            int[] defaultStages = { 400, 800, 1600, 3200, 0 };
            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                bool en = defaultStages[i] > 0;

                _swStages[i] = new ClaudeSwitch
                {
                    Size = new Size(S(36), S(20)),
                    Checked = en,
                    Anchor = AnchorStyles.Left,
                    Margin = new Padding(0, S(4), S(8), S(4))
                };

                Label lblStageName = new Label
                {
                    Text = "档位 " + (i + 1),
                    AutoSize = true,
                    Anchor = AnchorStyles.Left,
                    Margin = new Padding(0, S(4), S(10), S(4))
                };
                _secondaryLabels.Add(lblStageName);

                _numStages[i] = new NumericUpDown
                {
                    Minimum = 200,
                    Maximum = 12000,
                    Increment = 50,
                    Value = en ? defaultStages[i] : 1600,
                    Enabled = en,
                    BorderStyle = BorderStyle.None,
                    Font = new Font("Segoe UI", 9.0f),
                    Dock = DockStyle.Fill
                };
                Panel stageInput = WrapInput(_numStages[i], S(110), S(26));
                stageInput.Dock = DockStyle.Fill;
                stageInput.Margin = new Padding(0, S(2), S(10), S(2));

                _rbDefaultStage[i] = new RadioButton
                {
                    Text = "默认",
                    AutoSize = true,
                    Checked = (i == 1),
                    Enabled = en,
                    Anchor = AnchorStyles.Left,
                    Margin = new Padding(0, S(3), 0, S(3))
                };

                _swStages[i].CheckedChanged += (s, e) =>
                {
                    bool active = _swStages[idx].Checked;
                    _numStages[idx].Enabled = active;
                    _rbDefaultStage[idx].Enabled = active;
                    if (!active && _rbDefaultStage[idx].Checked)
                    {
                        for (int k = 0; k < 5; k++)
                        {
                            if (_swStages[k].Checked)
                            {
                                _rbDefaultStage[k].Checked = true;
                                break;
                            }
                        }
                    }
                };

                stageGrid.Controls.Add(_swStages[i], 0, i);
                stageGrid.Controls.Add(lblStageName, 1, i);
                stageGrid.Controls.Add(stageInput, 2, i);
                stageGrid.Controls.Add(_rbDefaultStage[i], 3, i);
            }
            pPerf.Controls.Add(stageGrid, 0, 7);
            _cardContainers.Add(pPerf);
            cardPerf.Controls.Add(pPerf);

            // Right Card: 6 Button Mappings
            ClaudeCard cardBtns = new ClaudeCard
            {
                Padding = new Padding(S(16), S(14), S(16), S(14)),
                Margin = new Padding(S(4), 0, 0, 0),
                Dock = DockStyle.Fill
            };
            _cards.Add(cardBtns);

            TableLayoutPanel pBtns = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                Dock = DockStyle.Fill,
                Margin = new Padding(0)
            };
            pBtns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            Label lblBtnHeader = new Label
            {
                Text = "按键功能映射",
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 10.0f, FontStyle.Bold),
                Margin = new Padding(0, 0, 0, S(10))
            };
            _primaryLabels.Add(lblBtnHeader);
            pBtns.Controls.Add(lblBtnHeader, 0, 0);

            TableLayoutPanel btnGrid = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 6,
                Dock = DockStyle.Fill,
                Margin = new Padding(0)
            };
            btnGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            btnGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            string[] btnNames = { "左键", "右键", "中键 (滚轮)", "侧键 · 后退", "侧键 · 前进", "DPI 切换键" };
            for (int i = 0; i < 6; i++)
            {
                Label lb = new Label
                {
                    Text = btnNames[i],
                    AutoSize = true,
                    Anchor = AnchorStyles.Left,
                    Margin = new Padding(0, S(7), S(12), S(7))
                };
                _secondaryLabels.Add(lb);

                _cmbButtons[i] = new ComboBox
                {
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    FlatStyle = FlatStyle.Flat,
                    Dock = DockStyle.Fill,
                    MinimumSize = new Size(S(185), 0),
                    Font = new Font("Microsoft YaHei UI", 8.8f),
                    Margin = new Padding(0, S(4), 0, S(4))
                };
                foreach (var opt in G304HidController.StandardButtonActions)
                    _cmbButtons[i].Items.Add(opt);
                _cmbButtons[i].SelectedIndex = (i < 5) ? i : 5;

                btnGrid.Controls.Add(lb, 0, i);
                btnGrid.Controls.Add(_cmbButtons[i], 1, i);
            }
            pBtns.Controls.Add(btnGrid, 0, 1);

            Label lblBtnTip = new Label
            {
                Text = "提示：按键映射需点击底部「写入板载内存」保存到鼠标闪存后生效。为防止误锁左键，改键时请至少保留一个左键功能。",
                AutoSize = true,
                MaximumSize = new Size(S(265), 0),
                Font = new Font("Microsoft YaHei UI", 8.0f),
                Margin = new Padding(0, S(12), 0, 0)
            };
            _mutedLabels.Add(lblBtnTip);
            pBtns.Controls.Add(lblBtnTip, 0, 2);
            _cardContainers.Add(pBtns);
            cardBtns.Controls.Add(pBtns);

            mainCols.Controls.Add(cardPerf, 0, 0);
            mainCols.Controls.Add(cardBtns, 1, 0);

            // 3. Action Bar
            TableLayoutPanel actionBar = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 4,
                RowCount = 1,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, S(8))
            };
            actionBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26f));
            actionBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36f));
            actionBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 19f));
            actionBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 19f));

            _btnApplyLive = MakeActionBtn("即时应用 DPI / 回报率", ClaudeButtonKind.Secondary);
            _btnSaveOnboard = MakeActionBtn("写入板载内存 (永久保存)", ClaudeButtonKind.Primary);
            _btnRestoreDefault = MakeActionBtn("恢复默认", ClaudeButtonKind.Outline);
            _btnMinTray = MakeActionBtn("最小化托盘", ClaudeButtonKind.Outline);

            _btnApplyLive.Click += (s, e) => ApplyLiveClick();
            _btnSaveOnboard.Click += (s, e) => SaveOnboardClick();
            _btnRestoreDefault.Click += (s, e) => RestoreDefaultClick();
            _btnMinTray.Click += (s, e) => Hide();

            _btnMinTray.Margin = new Padding(0);

            actionBar.Controls.Add(_btnApplyLive, 0, 0);
            actionBar.Controls.Add(_btnSaveOnboard, 1, 0);
            actionBar.Controls.Add(_btnRestoreDefault, 2, 0);
            actionBar.Controls.Add(_btnMinTray, 3, 0);

            _lblStatus = new Label
            {
                Text = "就绪",
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 8.4f),
                Margin = new Padding(S(2), 0, 0, 0)
            };
            _mutedLabels.Add(_lblStatus);

            root.Controls.Add(topBar, 0, 0);
            root.Controls.Add(cardPower, 0, 1);
            root.Controls.Add(mainCols, 0, 2);
            root.Controls.Add(actionBar, 0, 3);
            root.Controls.Add(_lblStatus, 0, 4);

            Controls.Add(root);
        }

        private Panel WrapInput(NumericUpDown num, int width, int height)
        {
            Panel box = new Panel
            {
                Size = new Size(width, height),
                Padding = new Padding(S(6), S(4), S(4), S(3))
            };
            box.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                RectangleF r = new RectangleF(0.5f, 0.5f, box.Width - 1.5f, box.Height - 1.5f);
                using (GraphicsPath p = DrawUtil.RoundedRect(r, 6f))
                using (SolidBrush bg = new SolidBrush(_theme.InputBg))
                using (Pen border = new Pen(_theme.InputBorder, 1f))
                {
                    e.Graphics.FillPath(bg, p);
                    e.Graphics.DrawPath(border, p);
                }
            };
            num.Dock = DockStyle.Fill;
            box.Controls.Add(num);
            _inputBoxes.Add(box);
            return box;
        }

        private ClaudeButton MakeActionBtn(string text, ClaudeButtonKind kind)
        {
            ClaudeButton b = new ClaudeButton
            {
                Text = text,
                Kind = kind,
                Height = S(36),
                Dock = DockStyle.Fill,
                Font = new Font("Microsoft YaHei UI", 9.0f, kind == ClaudeButtonKind.Primary ? FontStyle.Bold : FontStyle.Regular),
                Margin = new Padding(0, 0, S(8), 0)
            };
            _buttons.Add(b);
            return b;
        }

        private void SparkleBadge_Paint(object sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(0.5f, 0.5f, _sparkleBadge.Width - 1.5f, _sparkleBadge.Height - 1.5f);
            using (GraphicsPath path = DrawUtil.RoundedRect(rect, 9f))
            using (SolidBrush bg = new SolidBrush(_theme.AccentSoftBg))
            {
                e.Graphics.FillPath(bg, path);
            }

            // Claude-inspired 8-ray warm terracotta star emblem
            float cx = _sparkleBadge.Width / 2f;
            float cy = _sparkleBadge.Height / 2f;
            float rOuter = _sparkleBadge.Width * 0.30f;
            using (Pen p = new Pen(_theme.Accent, 2.0f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                for (int i = 0; i < 8; i++)
                {
                    double ang = i * Math.PI / 4.0;
                    float len = (i % 2 == 0) ? rOuter : rOuter * 0.72f;
                    e.Graphics.DrawLine(p, cx, cy, cx + (float)Math.Cos(ang) * len, cy + (float)Math.Sin(ang) * len);
                }
            }
        }

        private void ToggleTheme()
        {
            ApplyTheme(_theme.IsDark ? ClaudeTheme.Light : ClaudeTheme.Dark);
        }

        private void ApplyTheme(ClaudeTheme theme)
        {
            _theme = theme;
            BackColor = theme.WindowBg;
            ForeColor = theme.TextPrimary;

            _btnTheme.Text = theme.IsDark ? "切换浅色" : "切换深色";

            foreach (var c in _cards) { c.Theme = theme; c.BackColor = theme.WindowBg; c.Invalidate(); }
            foreach (var cc in _cardContainers) cc.BackColor = theme.CardBg;
            foreach (var b in _buttons) { b.Theme = theme; b.BackColor = theme.WindowBg; b.Invalidate(); }
            foreach (var l in _primaryLabels) l.ForeColor = theme.TextPrimary;
            foreach (var l in _secondaryLabels) l.ForeColor = theme.TextSecondary;
            foreach (var l in _mutedLabels) l.ForeColor = theme.TextMuted;
            foreach (var box in _inputBoxes) { box.BackColor = theme.CardBg; box.Invalidate(); }

            _badgeConn.Theme = theme; _badgeConn.BackColor = theme.CardBg; _badgeConn.Invalidate();
            _badgeProfileMode.Theme = theme; _badgeProfileMode.BackColor = theme.CardBg; _badgeProfileMode.Invalidate();
            _batBar.Theme = theme; _batBar.BackColor = theme.CardBg; _batBar.Invalidate();
            _sliderDpi.Theme = theme; _sliderDpi.BackColor = theme.CardBg; _sliderDpi.Invalidate();
            _segRate.Theme = theme; _segRate.BackColor = theme.CardBg; _segRate.Invalidate();
            _segPowerMode.Theme = theme; _segPowerMode.BackColor = theme.CardBg; _segPowerMode.Invalidate();
            _sparkleBadge.BackColor = theme.WindowBg; _sparkleBadge.Invalidate();

            _numLiveDpi.BackColor = theme.InputBg;
            _numLiveDpi.ForeColor = theme.TextPrimary;

            for (int i = 0; i < 5; i++)
            {
                _swStages[i].Theme = theme; _swStages[i].BackColor = theme.CardBg; _swStages[i].Invalidate();
                _numStages[i].BackColor = theme.InputBg;
                _numStages[i].ForeColor = theme.TextPrimary;
                _rbDefaultStage[i].ForeColor = theme.TextSecondary;
            }

            for (int i = 0; i < 6; i++)
            {
                _cmbButtons[i].BackColor = theme.InputBg;
                _cmbButtons[i].ForeColor = theme.TextPrimary;
            }

            if (_lastState != null && _lastState.Connected)
                _lblPercent.ForeColor = GetBatteryColor(_lastState.BatteryPercent);
            else
                _lblPercent.ForeColor = theme.TextMuted;

            Invalidate(true);
        }

        private Color GetBatteryColor(int pct)
        {
            if (pct <= 20) return _theme.Danger;
            if (pct <= 40) return _theme.Warning;
            return _theme.Success;
        }

        private void BuildTray()
        {
            _trayMenu = new ContextMenuStrip();
            _traySummaryItem = new ToolStripMenuItem("正在检测 G304...") { Enabled = false };
            _trayVoltageItem = new ToolStripMenuItem("电压: --") { Enabled = false };

            var openItem = new ToolStripMenuItem("打开 G304 控制中心", null, (s, e) => RestoreFromTray());
            var refreshItem = new ToolStripMenuItem("立即刷新", null, (s, e) => RefreshStateAsync());

            var quickDpiMenu = new ToolStripMenuItem("快速切换 DPI");
            foreach (int d in new int[] { 400, 800, 1200, 1600, 1800, 2400, 3200 })
            {
                int targetDpi = d;
                quickDpiMenu.DropDownItems.Add(targetDpi + " DPI", null, (s, e) => QuickSetDpi(targetDpi));
            }

            var quickRateMenu = new ToolStripMenuItem("快速切换回报率 (主机模式)");
            foreach (int r in new int[] { 1000, 500, 250, 125 })
            {
                int targetRate = r;
                quickRateMenu.DropDownItems.Add(targetRate + " Hz", null, (s, e) => QuickSetRate(targetRate));
            }

            _trayAutoStartItem = new ToolStripMenuItem("开机自启动")
            {
                CheckOnClick = true,
                Checked = IsAutoStartEnabled()
            };
            _trayAutoStartItem.CheckedChanged += (s, e) => SetAutoStart(_trayAutoStartItem.Checked);

            var exitItem = new ToolStripMenuItem("退出", null, (s, e) => ExitApp());

            _trayMenu.Items.Add(_traySummaryItem);
            _trayMenu.Items.Add(_trayVoltageItem);
            _trayMenu.Items.Add(new ToolStripSeparator());
            _trayMenu.Items.Add(openItem);
            _trayMenu.Items.Add(refreshItem);
            _trayMenu.Items.Add(quickDpiMenu);
            _trayMenu.Items.Add(quickRateMenu);
            _trayMenu.Items.Add(_trayAutoStartItem);
            _trayMenu.Items.Add(new ToolStripSeparator());
            _trayMenu.Items.Add(exitItem);

            _trayIcon = TrayIconGenerator.CreateBatteryIcon(null, true);
            _notifyIcon = new NotifyIcon
            {
                Icon = _trayIcon,
                Text = "G304 控制中心 - 检测中...",
                ContextMenuStrip = _trayMenu,
                Visible = true
            };
            _notifyIcon.MouseClick += (s, e) =>
            {
                if (e.Button == MouseButtons.Left) RestoreFromTray();
            };
        }

        private void RestoreFromTray()
        {
            if (!Visible) Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
        }

        public void RefreshStateAsync()
        {
            if (Interlocked.CompareExchange(ref _isRefreshing, 1, 0) != 0)
                return;

            ThreadPool.QueueUserWorkItem(_ =>
            {
                G304State state = null;
                try
                {
                    state = G304HidController.ReadState();
                }
                catch (Exception ex)
                {
                    state = new G304State
                    {
                        Connected = false,
                        DeviceName = "读取异常",
                        ConnectionNote = ex.Message,
                        VoltageText = "--",
                        BatteryStateText = "异常"
                    };
                }
                finally
                {
                    Interlocked.Exchange(ref _isRefreshing, 0);
                }

                try
                {
                    if (!IsDisposed && IsHandleCreated)
                        BeginInvoke((Action)(() => ApplyStateToUi(state)));
                }
                catch { }
            });
        }

        public void ApplyStateToUi(G304State state)
        {
            _lastState = state;
            _syncingUi = true;
            try
            {
                if (state.Connected)
                {
                    _lblDevice.Text = state.DeviceName;
                    _badgeConn.Text = string.Format("{0} · {1}", state.ProtocolVersion, state.ConnectionNote);
                    _lblPercent.Text = state.BatteryPercent + "%";
                    _lblVoltage.Text = "电池电压: " + state.VoltageText;
                    _lblBatState.Text = "供电状态: " + state.BatteryStateText;
                    _lblVoltageNote.Text = state.VoltageDetailNote ?? "";

                    Color batCol = GetBatteryColor(state.BatteryPercent);
                    _lblPercent.ForeColor = batCol;
                    _batBar.FillColor = batCol;
                    _batBar.Value = state.BatteryPercent;

                    int curDpi = Math.Max(200, Math.Min(12000, ((state.CurrentDpi + 25) / 50) * 50));
                    if (curDpi < 200) curDpi = 800;
                    _numLiveDpi.Value = curDpi;
                    _sliderDpi.Value = curDpi;

                    int rr = state.IsOnboardMode && state.ProfileReportRateHz > 0 ? state.ProfileReportRateHz : state.ReportRateHz;
                    _segRate.SelectedIndex = RateToIndex(rr);
                    _segPowerMode.SelectedIndex = (state.PowerMode == PowerMode.Performance) ? 0 : 1;

                    _badgeProfileMode.Text = state.IsOnboardMode ? "板载内存模式" : "主机软件模式";
                    _badgeProfileMode.AccentStyle = state.IsOnboardMode;
                    _badgeProfileMode.Invalidate();

                    if (state.ProfileDpiStages != null)
                    {
                        bool anyEnabled = false;
                        for (int i = 0; i < 5; i++)
                        {
                            int d = state.ProfileDpiStages[i];
                            bool en = (d >= 200 && d <= 12000);
                            _swStages[i].Checked = en;
                            _numStages[i].Enabled = en;
                            _rbDefaultStage[i].Enabled = en;
                            if (en)
                            {
                                _numStages[i].Value = ((d + 25) / 50) * 50;
                                anyEnabled = true;
                            }
                        }
                        if (anyEnabled)
                        {
                            int defIdx = Math.Max(0, Math.Min(4, state.ProfileDefaultDpiIndex));
                            if (_swStages[defIdx].Checked)
                                _rbDefaultStage[defIdx].Checked = true;
                        }
                    }

                    if (state.ProfileButtonCodes != null)
                    {
                        for (int i = 0; i < 6; i++)
                            SelectButtonCode(_cmbButtons[i], state.ProfileButtonCodes[i]);
                    }

                    _lblStatus.Text = "最后同步: " + DateTime.Now.ToString("HH:mm:ss") + " · 设备在线";
                }
                else
                {
                    _lblDevice.Text = state.DeviceName;
                    _badgeConn.Text = state.ConnectionNote;
                    _lblPercent.Text = "--%";
                    _lblPercent.ForeColor = _theme.TextMuted;
                    _lblVoltage.Text = "电池电压: --";
                    _lblBatState.Text = "供电状态: " + state.BatteryStateText;
                    _lblVoltageNote.Text = "若鼠标处于休眠状态，轻微移动鼠标后点击右上角「刷新状态」即可同步。";
                    _batBar.Value = 0;
                    _lblStatus.Text = "最后检查: " + DateTime.Now.ToString("HH:mm:ss") + " · 等待设备唤醒";
                }
            }
            finally
            {
                _syncingUi = false;
            }

            UpdateTrayVisuals(state);
        }

        private void UpdateTrayVisuals(G304State state)
        {
            Icon old = _trayIcon;
            if (state != null && state.Connected)
            {
                _trayIcon = TrayIconGenerator.CreateBatteryIcon(state.BatteryPercent, false);
                string tip = string.Format("{0}\n电量: {1}% · {2}\n{3} DPI / {4}Hz",
                    state.DeviceName, state.BatteryPercent, state.VoltageText, state.CurrentDpi, state.ReportRateHz);
                _notifyIcon.Text = TruncateNotifyText(tip);
                _traySummaryItem.Text = string.Format("{0}: {1}% ({2} DPI / {3}Hz)", state.DeviceName, state.BatteryPercent, state.CurrentDpi, state.ReportRateHz);
                _trayVoltageItem.Text = "电压: " + state.VoltageText;
            }
            else
            {
                _trayIcon = TrayIconGenerator.CreateBatteryIcon(null, true);
                _notifyIcon.Text = "G304 控制中心 - 鼠标休眠或未连接";
                _traySummaryItem.Text = "G304 休眠或未连接";
                _trayVoltageItem.Text = "电压: --";
            }

            _notifyIcon.Icon = _trayIcon;
            this.Icon = _trayIcon;
            if (old != null) old.Dispose();
        }

        private static string TruncateNotifyText(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            return text.Length <= 63 ? text : text.Substring(0, 60) + "...";
        }

        private void SelectButtonCode(ComboBox cmb, uint code)
        {
            for (int i = 0; i < cmb.Items.Count; i++)
            {
                var opt = cmb.Items[i] as ButtonActionOption;
                if (opt != null && opt.Code == code)
                {
                    cmb.SelectedIndex = i;
                    return;
                }
            }
            var custom = new ButtonActionOption(G304HidController.DescribeButtonCode(code), code);
            cmb.Items.Add(custom);
            cmb.SelectedIndex = cmb.Items.Count - 1;
        }

        private int IndexToRate(int idx)
        {
            switch (idx)
            {
                case 0: return 1000;
                case 1: return 500;
                case 2: return 250;
                case 3: return 125;
                default: return 1000;
            }
        }

        private int RateToIndex(int hz)
        {
            if (hz >= 750) return 0;
            if (hz >= 375) return 1;
            if (hz >= 180) return 2;
            return 3;
        }

        private void ApplyLiveClick()
        {
            int dpi = (int)_numLiveDpi.Value;
            int hz = IndexToRate(_segRate.SelectedIndex);
            PowerMode pm = (_segPowerMode.SelectedIndex == 0) ? PowerMode.Performance : PowerMode.Endurance;

            _lblStatus.Text = "正在即时下发参数到鼠标...";
            Application.DoEvents();

            string err = G304HidController.ApplyLiveParameters(dpi, hz, pm, true);
            if (err != null)
            {
                _lblStatus.Text = "下发失败: " + err;
                MessageBox.Show(err, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _lblStatus.Text = string.Format("已即时应用（主机模式）: {0} DPI, {1} Hz, {2}",
                dpi, hz, pm == PowerMode.Performance ? "性能模式" : "耐久模式");
            RefreshStateAsync();
        }

        private void SaveOnboardClick()
        {
            int[] stages = new int[5];
            int enabledCount = 0;
            int defIdx = 0;
            for (int i = 0; i < 5; i++)
            {
                if (_swStages[i].Checked)
                {
                    stages[i] = (int)_numStages[i].Value;
                    enabledCount++;
                    if (_rbDefaultStage[i].Checked) defIdx = i;
                }
                else
                {
                    stages[i] = 0;
                }
            }

            if (enabledCount == 0)
            {
                MessageBox.Show("请至少启用 1 个 DPI 档位。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!_swStages[defIdx].Checked)
            {
                for (int i = 0; i < 5; i++)
                {
                    if (_swStages[i].Checked) { defIdx = i; break; }
                }
            }

            uint[] btnCodes = new uint[6];
            bool hasLeftClick = false;
            for (int i = 0; i < 6; i++)
            {
                var opt = _cmbButtons[i].SelectedItem as ButtonActionOption;
                btnCodes[i] = opt != null ? opt.Code : 0xFFFFFFFFu;
                if (btnCodes[i] == 0x80010001u) hasLeftClick = true;
            }

            if (!hasLeftClick)
            {
                var res = MessageBox.Show(
                    "检测到当前没有保留“左键”映射，确定要继续写入板载内存吗？",
                    "防误锁确认",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);
                if (res != DialogResult.Yes) return;
            }

            int hz = IndexToRate(_segRate.SelectedIndex);
            PowerMode pm = (_segPowerMode.SelectedIndex == 0) ? PowerMode.Performance : PowerMode.Endurance;
            int activeDpi = stages[defIdx];

            _lblStatus.Text = "正在写入板载闪存，请勿移动或关闭鼠标...";
            Application.DoEvents();

            string err = G304HidController.SaveOnboardProfile(stages, defIdx, activeDpi, hz, pm, btnCodes);
            if (err != null)
            {
                _lblStatus.Text = "保存失败: " + err;
                MessageBox.Show(err, "写入错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            _lblStatus.Text = "已成功写入 G304 板载内存（DPI 档位 / 回报率 / 按键映射永久生效）！";
            RefreshStateAsync();
        }

        private void RestoreDefaultClick()
        {
            _syncingUi = true;
            try
            {
                int[] def = { 400, 800, 1600, 3200, 0 };
                for (int i = 0; i < 5; i++)
                {
                    bool en = def[i] > 0;
                    _swStages[i].Checked = en;
                    _numStages[i].Enabled = en;
                    _rbDefaultStage[i].Enabled = en;
                    _numStages[i].Value = en ? def[i] : 1600;
                    _rbDefaultStage[i].Checked = (i == 1);
                }
                _numLiveDpi.Value = 800;
                _sliderDpi.Value = 800;
                _segRate.SelectedIndex = 0;
                _segPowerMode.SelectedIndex = 0;
                for (int i = 0; i < 6; i++)
                    _cmbButtons[i].SelectedIndex = i;
            }
            finally
            {
                _syncingUi = false;
            }
            _lblStatus.Text = "已加载出厂默认配置到界面，点击「写入板载内存」即可保存到鼠标。";
        }

        private void QuickSetDpi(int dpi)
        {
            int hz = _lastState != null && _lastState.ReportRateHz > 0 ? _lastState.ReportRateHz : 1000;
            PowerMode pm = _lastState != null ? _lastState.PowerMode : PowerMode.Performance;
            bool hostMode = _lastState != null && !_lastState.IsOnboardMode;
            G304HidController.ApplyLiveParameters(dpi, hz, pm, hostMode);
            RefreshStateAsync();
        }

        private void QuickSetRate(int hz)
        {
            int dpi = _lastState != null && _lastState.CurrentDpi >= 200 ? _lastState.CurrentDpi : 800;
            PowerMode pm = _lastState != null ? _lastState.PowerMode : PowerMode.Performance;
            G304HidController.ApplyLiveParameters(dpi, hz, pm, true);
            RefreshStateAsync();
        }

        private void SystemEvents_PowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Resume)
                RefreshStateAsync();
        }

        private bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(AppName);
                    return val != null && !string.IsNullOrEmpty(val.ToString());
                }
            }
            catch { return false; }
        }

        private void SetAutoStart(bool enabled)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, true))
                {
                    if (key != null)
                    {
                        if (enabled)
                            key.SetValue(AppName, "\"" + Application.ExecutablePath + "\"");
                        else
                            key.DeleteValue(AppName, false);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("设置开机自启动失败: " + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ExitApp()
        {
            _allowExit = true;
            SystemEvents.PowerModeChanged -= SystemEvents_PowerModeChanged;
            _pollTimer.Stop();
            _pollTimer.Dispose();
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            if (_trayIcon != null) _trayIcon.Dispose();
            Close();
            Application.Exit();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_allowExit && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            base.OnFormClosing(e);
        }
    }
}
