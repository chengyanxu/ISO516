using ISO11820.Core;
using ISO11820.Global;
using ISO11820.Models;
using ISO11820.UI;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using OxyPlot.WindowsForms;

namespace ISO11820.Forms;

public class MainForm : Form
{
    private readonly Global.AppContext _ctx = Global.AppContext.Instance;
    private readonly TestMaster _testMaster;

    private readonly Label _lblTimerValue = AppTheme.CreateValueLabel("0.0", 24F, foreColor: AppTheme.ValueTimer);
    private readonly Label _lblTf1Value = AppTheme.CreateValueLabel("0.0", 11F, foreColor: AppTheme.ValueTemperature);
    private readonly Label _lblTf2Value = AppTheme.CreateValueLabel("0.0", 11F, foreColor: AppTheme.ValueFurnace);
    private readonly Label _lblTsValue = AppTheme.CreateValueLabel("0.0", 11F, foreColor: AppTheme.ValueSample);
    private readonly Label _lblTcValue = AppTheme.CreateValueLabel("0.0", 11F, foreColor: AppTheme.ValueCenter);
    private readonly Label _lblDriftValue = AppTheme.CreateValueLabel("0.0", 11F, foreColor: AppTheme.ValueDrift);
    private readonly Label _lblCalValue = AppTheme.CreateValueLabel("0.0", 11F, foreColor: AppTheme.ValueInfo);
    private readonly Label _lblCurrentState = new();
    private readonly Label _lblTargetTemp = new() { ForeColor = AppTheme.ValueTemperature };
    private readonly Label _lblStationNo = new() { ForeColor = AppTheme.ValueInfo };
    private readonly TextBox _txtDuration = new() { Width = 36, ReadOnly = true, Text = "60", TextAlign = System.Windows.Forms.HorizontalAlignment.Center };
    private readonly Label _lblProductNo = new() { Text = "--", AutoSize = true, ForeColor = AppTheme.ValueText };
    private readonly Label _lblTestId = new() { Text = "--", AutoSize = true, ForeColor = AppTheme.ValueAccent };
    private readonly Label _lblTestModeHint = new();
    private readonly Label _lblConnHelper = new();
    private readonly Label _lblSampleInterval = new();
    private readonly Label _lblSummaryRecord = new();
    private readonly Label _lblAlarmStatus = new();
    private readonly Label _lblCurrentMode = new();
    private readonly Label _lblRecordingBadge = new();
    private readonly Label _lblTargetBadge = new();
    private readonly Label _lblCalTemp = new();
    private readonly ComboBox _cmbTestMode = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
    private readonly ListBox _lstRecent = new();

    private readonly PlotView _plotView = new();
    private readonly PlotModel _plotModel = new();
    private readonly LineSeries _seriesTf1 = new() { Title = "炉温1", StrokeThickness = 1.5 };
    private readonly LineSeries _seriesTf2 = new() { Title = "炉温2", StrokeThickness = 1.5 };
    private readonly LineSeries _seriesTs = new() { Title = "表面温", StrokeThickness = 1.5 };
    private readonly LineSeries _seriesTc = new() { Title = "中心温", StrokeThickness = 1.5 };

    private readonly Button _btnContinue = AppTheme.CreateToolbarButton("新建试验", ToolbarStyle.Blue);
    private readonly Button _btnStartRecord = AppTheme.CreateToolbarButton("开始记录", ToolbarStyle.Green);
    private readonly Button _btnStopRecord = AppTheme.CreateToolbarButton("停止记录", ToolbarStyle.Red);
    private readonly Button _btnTestRecord = AppTheme.CreateToolbarButton("试验记录", ToolbarStyle.DarkGray);
    private readonly Button _btnSettings = AppTheme.CreateToolbarButton("参数设置", ToolbarStyle.DarkGray);
    private readonly Button _btnStartHeat = AppTheme.CreateToolbarButton("开始升温", ToolbarStyle.Green);
    private readonly Button _btnStopHeat = AppTheme.CreateToolbarButton("停止升温", ToolbarStyle.Red);

    private readonly TabControl _tabs = new();
    private readonly DataGridView _logGrid = new();
    private readonly DataGridView _realtimeGrid = new();
    private readonly DataGridView _historyGrid = new();
    private readonly DataGridView _calGrid = new();
    private readonly Label _lblHistoryEmpty = new();
    private readonly Label _lblCalEmpty = new();
    private readonly ListBox _calPendingPoints = new();
    private readonly DateTimePicker _dtFrom = new() { Value = DateTime.Today.AddMonths(-1) };
    private readonly DateTimePicker _dtTo = new() { Value = DateTime.Today };
    private readonly TextBox _txtSearchProduct = new();
    private readonly ComboBox _cmbOperator = new() { DropDownStyle = ComboBoxStyle.DropDownList };

    private Panel _toolbarPanel = null!;
    private SplitContainer? _contentSplit;
    private SplitContainer? _centerRightSplit;
    private SplitContainer? _mainSplit;

    private bool _syncingTestPanel;

    private const int MonitorPanelWidth = 170;
    private const int StatusPanelWidth = 300;

    public MainForm()
    {
        _testMaster = _ctx.TestMaster;
        InitializeComponent();
        AppTheme.ApplyClassicForm(this);
        _testMaster.DataBroadcast += OnDataBroadcast;
        _ctx.DaqWorker.Start();
        SeedInitialLogs();
        UpdateButtonStates();
        UpdateTestInfoPanel();
        UpdateRunSummary();
        Shown += (_, _) => BeginInvoke(AdjustContentLayout);
    }

    private static void SafeSetSplitterDistance(SplitContainer split, int desired)
    {
        try
        {
            var size = split.Orientation == Orientation.Vertical ? split.Width : split.Height;
            if (size <= 0) return;

            var min = split.Panel1MinSize;
            var max = size - split.Panel2MinSize - split.SplitterWidth;
            if (max < min) return;

            split.SplitterDistance = Math.Clamp(desired, min, max);
        }
        catch
        {
            // 布局尚未就绪时忽略
        }
    }

    private void AdjustContentLayout()
    {
        if (_contentSplit != null && _contentSplit.Width > MonitorPanelWidth + 80)
        {
            _contentSplit.Panel1MinSize = MonitorPanelWidth;
            SafeSetSplitterDistance(_contentSplit, MonitorPanelWidth);
        }

        if (_centerRightSplit != null && _centerRightSplit.Width > StatusPanelWidth + 220)
        {
            _centerRightSplit.Panel2MinSize = StatusPanelWidth;
            _centerRightSplit.Panel1MinSize = 200;
            var chartWidth = _centerRightSplit.Width - StatusPanelWidth - _centerRightSplit.SplitterWidth;
            SafeSetSplitterDistance(_centerRightSplit, chartWidth);
        }

        if (_mainSplit != null && _mainSplit.Height > 280)
            SafeSetSplitterDistance(_mainSplit, (int)(_mainSplit.Height * 0.68));
    }

    private void SeedInitialLogs()
    {
        AppendLog("系统初始化，操作员：" + _ctx.CurrentUsername);
        AppendLog("创建驱动成功");
        AppendLog("试验准备中...");
    }

    private void InitializeComponent()
    {
        Text = "建筑材料不燃性试验系统 版本 3.0";
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1024, 680);

        var topBar = BuildTopBar();
        _toolbarPanel = BuildToolbarPanel();

        _tabs.Dock = DockStyle.Fill;
        _tabs.Font = new Font("Microsoft YaHei UI", 10F);
        _tabs.Padding = new Point(8, 6);
        _tabs.SelectedIndexChanged += OnMainTabChanged;

        _tabs.TabPages.Add(BuildSampleTestTab());
        _tabs.TabPages.Add(BuildCalibrationTab());
        _tabs.TabPages.Add(BuildReportTab());
        _tabs.TabPages.Add(BuildHistoryTab());

        Controls.Add(_tabs);
        Controls.Add(_toolbarPanel);
        Controls.Add(topBar);

        LoadHistory();

        FormClosing += (_, _) =>
        {
            _testMaster.DataBroadcast -= OnDataBroadcast;
            _ctx.DaqWorker.Stop();
        };
    }

    private Panel BuildTopBar()
    {
        var panel = new Panel { Dock = DockStyle.Top, Height = 30, BackColor = AppTheme.TitleBar };

        var lblTitle = new Label
        {
            Text = "建筑材料不燃性试验系统 版本 3.0",
            Dock = DockStyle.Left,
            Width = 320,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(10, 0, 0, 0),
            Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold)
        };

        var linkPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 2, 6, 0)
        };

        var linkExit = AppTheme.CreateTopLink("退出");
        linkExit.Click += (_, _) => Close();
        var linkAbout = AppTheme.CreateTopLink("关于");
        linkAbout.Click += (_, _) => MessageBox.Show(
            "建筑材料不燃性试验系统\n版本 3.0\nISO 11820 仿真系统",
            "关于", MessageBoxButtons.OK, MessageBoxIcon.Information);
        var linkLog = AppTheme.CreateTopLink("日志");
        linkLog.Click += (_, _) => _tabs.SelectedIndex = 0;
        var linkExport = AppTheme.CreateTopLink("导出");
        linkExport.Click += (_, _) => OnExport();
        linkPanel.Controls.AddRange(new Control[] { linkExit, linkAbout, linkLog, linkExport });

        panel.Controls.Add(linkPanel);
        panel.Controls.Add(lblTitle);
        return panel;
    }

    private Panel BuildToolbarPanel()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 38,
            BackColor = AppTheme.PanelBackground,
            Padding = new Padding(6, 3, 6, 3)
        };

        var btnFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        _lblCurrentState.AutoSize = true;
        _lblCurrentState.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
        _lblCurrentState.ForeColor = AppTheme.ValueInfo;
        _lblCurrentState.Margin = new Padding(8, 8, 16, 0);
        _lblCurrentState.Text = "当前状态：空闲";

        _btnContinue.Click += (_, _) => OnNewTest();
        _btnStartHeat.Click += (_, _) => { _testMaster.StartHeating(); UpdateButtonStates(); UpdateRunSummary(); };
        _btnStopHeat.Click += (_, _) => { _testMaster.StopHeating(); UpdateButtonStates(); UpdateRunSummary(); };
        _btnStartRecord.Click += (_, _) => { _testMaster.StartRecording(); ClearChart(); UpdateButtonStates(); UpdateRunSummary(); };
        _btnStopRecord.Click += (_, _) => { _testMaster.StopRecording(); UpdateButtonStates(); UpdateRunSummary(); };
        _btnTestRecord.Click += (_, _) => OnSaveTestRecord();
        _btnSettings.Click += (_, _) => MessageBox.Show("参数请在 appsettings.json 中配置。", "参数设置", MessageBoxButtons.OK, MessageBoxIcon.Information);

        btnFlow.Controls.AddRange(new Control[]
        {
            _btnContinue, _btnStartRecord, _btnStopRecord, _btnTestRecord,
            _btnSettings, _btnStartHeat, _btnStopHeat, _lblCurrentState
        });

        panel.Controls.Add(btnFlow);
        return panel;
    }

    private TabPage BuildSampleTestTab()
    {
        var page = new TabPage("样品试验") { BackColor = AppTheme.FormBackground };

        var mainSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            Panel1MinSize = 80,
            Panel2MinSize = 120,
            SplitterWidth = 4,
            BackColor = AppTheme.FormBackground
        };
        _mainSplit = mainSplit;

        var contentSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            FixedPanel = FixedPanel.Panel1,
            Panel1MinSize = 25,
            Panel2MinSize = 25,
            SplitterWidth = 3,
            BackColor = AppTheme.FormBackground
        };
        _contentSplit = contentSplit;

        contentSplit.Panel1.Controls.Add(BuildLeftMonitorPanel());

        var centerRightSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            FixedPanel = FixedPanel.Panel2,
            Panel1MinSize = 25,
            Panel2MinSize = 25,
            SplitterWidth = 3,
            BackColor = AppTheme.FormBackground
        };
        _centerRightSplit = centerRightSplit;

        centerRightSplit.Panel1.Controls.Add(BuildChartPanel());
        centerRightSplit.Panel2.Controls.Add(BuildRightStatusPanel());
        contentSplit.Panel2.Controls.Add(centerRightSplit);

        mainSplit.Panel1.Controls.Add(contentSplit);
        mainSplit.Panel2.Controls.Add(BuildLogPanel());

        page.Controls.Add(mainSplit);
        return page;
    }

    private Control BuildLeftMonitorPanel()
    {
        var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(2), BackColor = AppTheme.FormBackground };

        var header = new Panel { Dock = DockStyle.Top, Height = 36, BackColor = AppTheme.FormBackground };
        header.Controls.Add(new Label
        {
            Text = "实时监测",
            Location = new Point(2, 2),
            AutoSize = true,
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold)
        });
        header.Controls.Add(new Label
        {
            Text = "1秒刷新",
            Location = new Point(2, 18),
            AutoSize = true,
            ForeColor = AppTheme.TextSecondary,
            Font = new Font("Microsoft YaHei UI", 8F)
        });

        var stack = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 380,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = AppTheme.FormBackground
        };
        stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));

        var grpTimer = AppTheme.CreateMonitorGroup("计时");
        grpTimer.Dock = DockStyle.Fill;
        _lblTimerValue.Location = new Point(10, 22);
        grpTimer.Controls.Add(_lblTimerValue);

        var grpFurnace = AppTheme.CreateMonitorGroup("炉内温度");
        grpFurnace.Dock = DockStyle.Fill;
        AddTempRow(grpFurnace, "炉内温度1(℃):", _lblTf1Value, 22);
        AddTempRow(grpFurnace, "炉内温度2(℃):", _lblTf2Value, 46);

        var grpSample = AppTheme.CreateMonitorGroup("试样温度");
        grpSample.Dock = DockStyle.Fill;
        AddTempRow(grpSample, "表面温度(℃):", _lblTsValue, 22);
        AddTempRow(grpSample, "中心温度(℃):", _lblTcValue, 46);

        var grpDrift = AppTheme.CreateMonitorGroup("温度漂移");
        grpDrift.Dock = DockStyle.Fill;
        grpDrift.Controls.Add(AppTheme.CreateMonitorLineLabel("℃/10min:"));
        grpDrift.Controls[0].Location = new Point(8, 22);
        _lblDriftValue.Location = new Point(72, 20);
        grpDrift.Controls.Add(_lblDriftValue);

        var grpCal = AppTheme.CreateMonitorGroup("校准温度");
        grpCal.Dock = DockStyle.Fill;
        AddTempRow(grpCal, "校准温(℃):", _lblCalValue, 22);

        stack.Controls.Add(grpTimer, 0, 0);
        stack.Controls.Add(grpFurnace, 0, 1);
        stack.Controls.Add(grpSample, 0, 2);
        stack.Controls.Add(grpDrift, 0, 3);
        stack.Controls.Add(grpCal, 0, 4);

        panel.Controls.Add(stack);
        panel.Controls.Add(header);
        return panel;
    }

    private static void AddTempRow(Control parent, string caption, Label value, int y)
    {
        var lbl = AppTheme.CreateMonitorLineLabel(caption);
        lbl.Location = new Point(8, y);
        value.Location = new Point(96, y - 2);
        parent.Controls.Add(lbl);
        parent.Controls.Add(value);
    }

    private Control BuildChartPanel()
    {
        var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(2), BackColor = AppTheme.FormBackground };

        var title = new Label
        {
            Text = "实时温度趋势",
            Dock = DockStyle.Top,
            Height = 24,
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = AppTheme.FormBackground
        };

        var chartHost = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(248, 248, 248),
            Padding = new Padding(6, 4, 6, 6)
        };

        InitPlot();
        _plotView.Model = _plotModel;
        _plotView.Dock = DockStyle.Fill;
        _plotView.BackColor = Color.FromArgb(248, 248, 248);
        _plotView.Margin = new Padding(0);

        chartHost.Controls.Add(_plotView);
        panel.Controls.Add(chartHost);
        panel.Controls.Add(title);
        return panel;
    }

    private Control BuildRightStatusPanel()
    {
        StyleReadonlyTextBox(_txtDuration);

        var outer = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(4, 2, 4, 2) };

        var topBar = new Panel { Dock = DockStyle.Top, Height = 34, BackColor = Color.White };
        _lblRecordingBadge.Text = " 记录中 ";
        _lblRecordingBadge.Size = new Size(58, 24);
        _lblRecordingBadge.Location = new Point(4, 5);
        _lblRecordingBadge.TextAlign = ContentAlignment.MiddleCenter;
        _lblRecordingBadge.BackColor = AppTheme.StatusBadgeGreen;
        _lblRecordingBadge.ForeColor = Color.White;
        _lblRecordingBadge.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
        _lblRecordingBadge.Visible = false;

        _lblTargetBadge.AutoSize = false;
        _lblTargetBadge.Size = new Size(118, 24);
        _lblTargetBadge.Location = new Point(170, 5);
        _lblTargetBadge.TextAlign = ContentAlignment.MiddleCenter;
        _lblTargetBadge.BackColor = Color.FromArgb(245, 245, 245);
        _lblTargetBadge.BorderStyle = BorderStyle.FixedSingle;
        _lblTargetBadge.Font = new Font("Microsoft YaHei UI", 9F);
        _lblTargetBadge.ForeColor = AppTheme.ValueTemperature;
        _lblTargetBadge.Text = $"目标 {_ctx.Settings.Simulation.TargetFurnaceTemp:F1} ℃";
        topBar.Controls.Add(_lblRecordingBadge);
        topBar.Controls.Add(_lblTargetBadge);

        var stack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = Color.White,
            Padding = new Padding(0, 4, 0, 0)
        };
        stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 118));
        stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 188));
        stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 96));
        stack.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));

        stack.Controls.Add(BuildCom9Panel(), 0, 0);
        stack.Controls.Add(BuildTestStatusPanel(), 0, 1);
        stack.Controls.Add(BuildRunSummaryPanel(), 0, 2);
        stack.Controls.Add(BuildRecentPanel(), 0, 3);

        var footer = new Panel { Dock = DockStyle.Fill, Height = 36 };
        _lblCurrentMode.Text = "当前：纯仿真模式";
        _lblCurrentMode.Location = new Point(2, 9);
        _lblCurrentMode.AutoSize = true;
        _lblCurrentMode.Font = new Font("Microsoft YaHei UI", 8.5F);
        var btnDiag = AppTheme.CreateToolbarButton("诊断", ToolbarStyle.DarkGray, 56, 24);
        btnDiag.Location = new Point(228, 5);
        btnDiag.Click += (_, _) => MessageBox.Show("仿真模式运行正常。\n曲线仿真，不访问真实串口。", "诊断", MessageBoxButtons.OK, MessageBoxIcon.Information);
        footer.Controls.Add(_lblCurrentMode);
        footer.Controls.Add(btnDiag);
        stack.Controls.Add(footer, 0, 4);

        outer.Controls.Add(stack);
        outer.Controls.Add(topBar);
        return outer;
    }

    private GroupBox BuildCom9Panel()
    {
        var box = CreateRightSection("COM9 串口", 112);
        var lblSim = new Label
        {
            Text = "仿真模式",
            ForeColor = AppTheme.StatusGreen,
            Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(210, 2)
        };
        box.Controls.Add(lblSim);

        var pidPanel = BuildDeviceCard("PID 控制器", "COM9 / 站号 2", 22, 8);
        var adamPanel = BuildDeviceCard("ADAM 采集", "COM9 / 站号 1", 22, 148);
        box.Controls.Add(pidPanel);
        box.Controls.Add(adamPanel);

        box.Controls.Add(new Label
        {
            Text = "曲线仿真，不访问真实串口",
            Location = new Point(8, 88),
            AutoSize = true,
            ForeColor = AppTheme.TextSecondary,
            Font = new Font("Microsoft YaHei UI", 8F)
        });
        box.Controls.Add(new Label
        {
            Text = "仿真",
            Location = new Point(248, 88),
            AutoSize = true,
            ForeColor = AppTheme.StatusGreen,
            Font = new Font("Microsoft YaHei UI", 8F, FontStyle.Bold)
        });
        return box;
    }

    private GroupBox BuildTestStatusPanel()
    {
        var box = CreateRightSection("试验状态", 182);
        _lblTargetTemp.Text = "750.0 ℃";
        _lblStationNo.Text = "PID 2  ADAM 1";
        _cmbTestMode.Items.AddRange(new object[] { "标准模式", "自定义模式" });
        _cmbTestMode.SelectedIndex = 0;
        _cmbTestMode.Font = new Font("Microsoft YaHei UI", 8.5F);
        _cmbTestMode.SelectedIndexChanged += (_, _) => OnTestModeChanged();
        _txtDuration.Leave += (_, _) => OnDurationChanged();

        var y = 22;
        AddRightField(box, "目标温度", _lblTargetTemp, ref y);
        AddRightField(box, "站号", _lblStationNo, ref y);
        box.Controls.Add(new Label { Text = "试验模式", Location = new Point(10, y), AutoSize = true, Font = new Font("Microsoft YaHei UI", 8.5F) });
        _cmbTestMode.Location = new Point(88, y - 3);
        box.Controls.Add(_cmbTestMode);
        y += 26;
        box.Controls.Add(new Label { Text = "试验时长", Location = new Point(10, y + 2), AutoSize = true, Font = new Font("Microsoft YaHei UI", 8.5F) });
        _txtDuration.Location = new Point(88, y);
        box.Controls.Add(_txtDuration);
        box.Controls.Add(new Label { Text = "分", Location = new Point(128, y + 2), AutoSize = true, Font = new Font("Microsoft YaHei UI", 8.5F) });
        y += 26;
        AddRightField(box, "样品编号", _lblProductNo, ref y);
        AddRightField(box, "样品标识", _lblTestId, ref y);

        _lblTestModeHint.Text = "正在记录，试验模式已锁定";
        _lblTestModeHint.ForeColor = AppTheme.TextSecondary;
        _lblTestModeHint.Font = new Font("Microsoft YaHei UI", 8F);
        _lblTestModeHint.Location = new Point(10, 156);
        _lblTestModeHint.AutoSize = true;
        _lblTestModeHint.Visible = false;
        box.Controls.Add(_lblTestModeHint);
        return box;
    }

    private GroupBox BuildRunSummaryPanel()
    {
        var box = CreateRightSection("运行摘要", 90);
        box.Controls.Add(new Label
        {
            Text = "随结果刷新",
            Location = new Point(210, 2),
            AutoSize = true,
            ForeColor = AppTheme.TextSecondary,
            Font = new Font("Microsoft YaHei UI", 8F)
        });

        _lblConnHelper.Text = "仿真";
        _lblSampleInterval.Text = "0.8s";
        _lblSummaryRecord.Text = "空闲";
        _lblAlarmStatus.Text = "仿真";
        _lblConnHelper.ForeColor = AppTheme.ValueAccent;
        _lblSampleInterval.ForeColor = AppTheme.ValueFurnace;
        _lblSummaryRecord.ForeColor = AppTheme.ValueText;
        _lblAlarmStatus.ForeColor = AppTheme.StatusGreen;
        foreach (var lbl in new[] { _lblConnHelper, _lblSampleInterval, _lblSummaryRecord, _lblAlarmStatus })
        {
            lbl.AutoSize = true;
            lbl.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold);
        }

        AddSummaryCell(box, "连接助手", _lblConnHelper, 10, 24);
        AddSummaryCell(box, "采样节拍", _lblSampleInterval, 158, 24);
        AddSummaryCell(box, "记录状态", _lblSummaryRecord, 10, 54);
        AddSummaryCell(box, "报警状态", _lblAlarmStatus, 158, 54);
        return box;
    }

    private GroupBox BuildRecentPanel()
    {
        var box = CreateRightSection("最近状态", 120);
        box.Dock = DockStyle.Fill;
        box.Controls.Add(new Label
        {
            Text = "最近 3 条",
            Location = new Point(210, 2),
            AutoSize = true,
            ForeColor = AppTheme.TextSecondary,
            Font = new Font("Microsoft YaHei UI", 8F)
        });
        var listHost = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(6, 20, 6, 4),
            BackColor = Color.White
        };
        _lstRecent.Dock = DockStyle.Fill;
        _lstRecent.BorderStyle = BorderStyle.None;
        _lstRecent.Font = new Font("Microsoft YaHei UI", 8F);
        _lstRecent.IntegralHeight = false;
        listHost.Controls.Add(_lstRecent);
        box.Controls.Add(listHost);
        return box;
    }

    private static GroupBox CreateRightSection(string title, int height)
    {
        return new GroupBox
        {
            Text = "  " + title,
            Height = height,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold),
            ForeColor = AppTheme.TextPrimary,
            BackColor = Color.White,
            Padding = new Padding(6, 4, 6, 4)
        };
    }

    private static Panel BuildDeviceCard(string title, string port, int y, int x)
    {
        var panel = new Panel
        {
            Location = new Point(x, y),
            Size = new Size(128, 58),
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.FromArgb(248, 248, 248)
        };
        panel.Controls.Add(new Label
        {
            Text = title,
            Location = new Point(6, 6),
            AutoSize = true,
            Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold)
        });
        panel.Controls.Add(new Label
        {
            Text = port,
            Location = new Point(6, 24),
            AutoSize = true,
            ForeColor = AppTheme.TextSecondary,
            Font = new Font("Microsoft YaHei UI", 8F)
        });
        var dot = AppTheme.CreateStatusDot();
        dot.Location = new Point(6, 40);
        panel.Controls.Add(dot);
        panel.Controls.Add(new Label
        {
            Text = "正常",
            Location = new Point(20, 38),
            AutoSize = true,
            ForeColor = AppTheme.StatusGreen,
            Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold)
        });
        return panel;
    }

    private static void AddRightField(GroupBox group, string caption, Label value, ref int y)
    {
        group.Controls.Add(new Label { Text = caption, Location = new Point(10, y), AutoSize = true, Font = new Font("Microsoft YaHei UI", 8.5F), ForeColor = AppTheme.TextPrimary });
        value.Location = new Point(88, y);
        value.AutoSize = true;
        value.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold);
        if (value.ForeColor == SystemColors.ControlText)
            value.ForeColor = AppTheme.ValueText;
        group.Controls.Add(value);
        y += 22;
    }

    private static void AddSummaryCell(GroupBox group, string caption, Label value, int x, int y)
    {
        group.Controls.Add(new Label
        {
            Text = caption,
            Location = new Point(x, y),
            AutoSize = true,
            Font = new Font("Microsoft YaHei UI", 8F),
            ForeColor = AppTheme.TextSecondary
        });
        value.Location = new Point(x, y + 16);
        group.Controls.Add(value);
    }

    private static void StyleReadonlyTextBox(TextBox tb)
    {
        tb.BackColor = Color.White;
        tb.BorderStyle = BorderStyle.FixedSingle;
        tb.Font = new Font("Microsoft YaHei UI", 8.5F);
    }

    private Control BuildLogPanel()
    {
        var wrapper = new Panel { Dock = DockStyle.Fill, BackColor = AppTheme.FormBackground, Padding = new Padding(2, 0, 2, 2) };

        var bottomTabs = AppTheme.CreateLogTabControl();
        var tabInfo = new TabPage("系统信息") { BackColor = AppTheme.LogRowBackground, Padding = new Padding(0) };
        var tabData = new TabPage("实时数据") { BackColor = AppTheme.LogRowBackground, Padding = new Padding(0) };

        _logGrid.Dock = DockStyle.Fill;
        AppTheme.StyleLogDataGrid(_logGrid);
        _logGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Time", HeaderText = "时间", FillWeight = 18 });
        _logGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Message", HeaderText = "消息内容", FillWeight = 82 });
        AppTheme.StyleLogDataGrid(_logGrid);

        _realtimeGrid.Dock = DockStyle.Fill;
        AppTheme.StyleLogDataGrid(_realtimeGrid, timeColumnWidth: 120);
        _realtimeGrid.Columns.AddRange(
            new DataGridViewTextBoxColumn { Name = "Channel", HeaderText = "通道" },
            new DataGridViewTextBoxColumn { Name = "Value", HeaderText = "当前值(℃)" }
        );
        AppTheme.StyleLogDataGrid(_realtimeGrid, timeColumnWidth: 120);
        foreach (var ch in new[] { "炉温1", "炉温2", "表面温", "中心温", "校准温" })
            _realtimeGrid.Rows.Add(ch, "0.0");

        tabInfo.Controls.Add(_logGrid);
        tabInfo.Controls.Add(AppTheme.CreateLogTableHeader("时间", "消息内容", "最近 6 条"));
        tabData.Controls.Add(_realtimeGrid);
        tabData.Controls.Add(AppTheme.CreateLogTableHeader("通道", "当前值(℃)", "实时刷新"));
        bottomTabs.TabPages.Add(tabInfo);
        bottomTabs.TabPages.Add(tabData);

        wrapper.Controls.Add(bottomTabs);
        return wrapper;
    }

    private TabPage BuildHistoryTab()
    {
        var page = new TabPage("记录查询") { BackColor = AppTheme.FormBackground, Padding = new Padding(8) };

        var filterPanel = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = AppTheme.PanelBackground };
        filterPanel.Controls.Add(new Label { Text = "开始日期", Location = new Point(8, 12), AutoSize = true });
        _dtFrom.Location = new Point(70, 8);
        _dtFrom.Width = 130;
        filterPanel.Controls.Add(_dtFrom);
        filterPanel.Controls.Add(new Label { Text = "结束日期", Location = new Point(210, 12), AutoSize = true });
        _dtTo.Location = new Point(272, 8);
        _dtTo.Width = 130;
        filterPanel.Controls.Add(_dtTo);
        filterPanel.Controls.Add(new Label { Text = "样品编号", Location = new Point(420, 12), AutoSize = true });
        _txtSearchProduct.Location = new Point(490, 8);
        _txtSearchProduct.Width = 120;
        filterPanel.Controls.Add(_txtSearchProduct);
        filterPanel.Controls.Add(new Label { Text = "操作员", Location = new Point(620, 12), AutoSize = true });
        _cmbOperator.Location = new Point(675, 8);
        _cmbOperator.Width = 120;
        _cmbOperator.Items.Add("");
        foreach (var op in _ctx.Db.GetOperators()) _cmbOperator.Items.Add(op);
        _cmbOperator.SelectedIndex = 0;
        filterPanel.Controls.Add(_cmbOperator);

        var btnQuery = AppTheme.CreateToolbarButton("查询", ToolbarStyle.Green, 80, 28);
        btnQuery.Location = new Point(810, 6);
        btnQuery.Click += (_, _) => LoadHistory();
        filterPanel.Controls.Add(btnQuery);

        var btnExportHistory = AppTheme.CreateToolbarButton("导出", ToolbarStyle.Blue, 80, 28);
        btnExportHistory.Location = new Point(900, 6);
        btnExportHistory.Click += (_, _) => OnExportHistory();
        filterPanel.Controls.Add(btnExportHistory);

        _historyGrid.Dock = DockStyle.Fill;
        AppTheme.StyleDataGrid(_historyGrid);
        _historyGrid.Columns.AddRange(
            new DataGridViewTextBoxColumn { Name = "TestId", HeaderText = "试验ID" },
            new DataGridViewTextBoxColumn { Name = "ProductId", HeaderText = "样品编号" },
            new DataGridViewTextBoxColumn { Name = "ProductName", HeaderText = "样品名称" },
            new DataGridViewTextBoxColumn { Name = "TestDate", HeaderText = "试验日期" },
            new DataGridViewTextBoxColumn { Name = "Operator", HeaderText = "操作员" },
            new DataGridViewTextBoxColumn { Name = "TotalTime", HeaderText = "时长(秒)" },
            new DataGridViewTextBoxColumn { Name = "LostPer", HeaderText = "失重率(%)" },
            new DataGridViewTextBoxColumn { Name = "DeltaTf", HeaderText = "温升(°C)" }
        );
        _historyGrid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex < 0) return;
            var row = _historyGrid.Rows[e.RowIndex];
            var detail = _ctx.Db.GetTestDetail(
                row.Cells["ProductId"].Value?.ToString() ?? "",
                row.Cells["TestId"].Value?.ToString() ?? "");
            MessageBox.Show(detail ?? "未找到试验详情。", "试验详情", MessageBoxButtons.OK, MessageBoxIcon.Information);
        };

        page.Controls.Add(filterPanel);
        page.Controls.Add(_historyGrid);

        _lblHistoryEmpty.Text = "暂无试验记录。\n请先「继续记录」新建试验；完成试验后点「试验记录」保存，或点击「查询」刷新。";
        _lblHistoryEmpty.Dock = DockStyle.Fill;
        _lblHistoryEmpty.TextAlign = ContentAlignment.MiddleCenter;
        _lblHistoryEmpty.ForeColor = AppTheme.TextSecondary;
        _lblHistoryEmpty.Font = new Font("Microsoft YaHei UI", 10F);
        _lblHistoryEmpty.BackColor = Color.White;
        page.Controls.Add(_lblHistoryEmpty);

        return page;
    }

    private TabPage BuildCalibrationTab()
    {
        var page = new TabPage("设备校准") { BackColor = AppTheme.FormBackground, Padding = new Padding(8) };

        var top = new Panel { Dock = DockStyle.Top, Height = 120, BackColor = AppTheme.PanelBackground };
        _lblCalTemp.Text = "校准温度：0.0 ℃";
        _lblCalTemp.Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold);
        _lblCalTemp.ForeColor = AppTheme.ValueCenter;
        _lblCalTemp.Location = new Point(16, 12);
        _lblCalTemp.AutoSize = true;

        var btnAddCalPoint = AppTheme.CreateToolbarButton("添加校准点", ToolbarStyle.Blue, 100, 28);
        btnAddCalPoint.Location = new Point(240, 10);
        btnAddCalPoint.Click += (_, _) =>
        {
            var temp = _testMaster.LatestSnapshot.TCal;
            _calPendingPoints.Items.Insert(0, $"{DateTime.Now:HH:mm:ss}  {temp:F1} ℃");
        };

        var btnSaveCal = AppTheme.CreateToolbarButton("保存校准记录", ToolbarStyle.Green, 120, 28);
        btnSaveCal.Location = new Point(350, 10);
        btnSaveCal.Click += (_, _) =>
        {
            var temp = _testMaster.LatestSnapshot.TCal;
            var points = _calPendingPoints.Items.Count > 0
                ? string.Join("；", _calPendingPoints.Items.Cast<string>())
                : $"{temp:F1} ℃";
            _ctx.Db.SaveCalibrationRecord(_ctx.CurrentUsername, temp, points);
            _calPendingPoints.Items.Clear();
            LoadCalibrationHistory();
            MessageBox.Show("校准记录已保存。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
        };

        _calPendingPoints.Location = new Point(16, 44);
        _calPendingPoints.Size = new Size(454, 68);
        _calPendingPoints.BorderStyle = BorderStyle.FixedSingle;
        _calPendingPoints.Font = new Font("Microsoft YaHei UI", 8.5F);

        top.Controls.Add(_lblCalTemp);
        top.Controls.Add(btnAddCalPoint);
        top.Controls.Add(btnSaveCal);
        top.Controls.Add(_calPendingPoints);

        _calGrid.Dock = DockStyle.Fill;
        AppTheme.StyleDataGrid(_calGrid);
        _calGrid.Columns.AddRange(
            new DataGridViewTextBoxColumn { Name = "Date", HeaderText = "校准日期" },
            new DataGridViewTextBoxColumn { Name = "Operator", HeaderText = "操作员" },
            new DataGridViewTextBoxColumn { Name = "Remarks", HeaderText = "备注" }
        );

        page.Controls.Add(top);
        page.Controls.Add(_calGrid);

        _lblCalEmpty.Text = "暂无校准记录。\n可多次点击「添加校准点」采集温度，再点「保存校准记录」。";
        _lblCalEmpty.Dock = DockStyle.Fill;
        _lblCalEmpty.TextAlign = ContentAlignment.MiddleCenter;
        _lblCalEmpty.ForeColor = AppTheme.TextSecondary;
        _lblCalEmpty.Font = new Font("Microsoft YaHei UI", 10F);
        _lblCalEmpty.BackColor = Color.White;
        page.Controls.Add(_lblCalEmpty);

        LoadCalibrationHistory();
        return page;
    }

    private TabPage BuildReportTab()
    {
        var page = new TabPage("试验报告") { BackColor = AppTheme.FormBackground, Padding = new Padding(16) };
        var lbl = new Label
        {
            Text = "试验报告将在保存试验记录后自动生成。\n\n输出目录：\n" + _ctx.Settings.Report.OutputDirectory,
            Dock = DockStyle.Top,
            Height = 80,
            Font = new Font("Microsoft YaHei UI", 10F)
        };
        var btnExport = AppTheme.CreateToolbarButton("导出当前报告", ToolbarStyle.Green, 120, 32);
        btnExport.Location = new Point(16, 96);
        btnExport.Click += (_, _) => OnExport();
        page.Controls.Add(btnExport);
        page.Controls.Add(lbl);
        return page;
    }

    private void InitPlot()
    {
        var plotBg = OxyColor.FromRgb(248, 248, 248);

        _plotModel.Background = plotBg;
        _plotModel.PlotAreaBackground = plotBg;
        _plotModel.TextColor = OxyColors.Black;
        _plotModel.PlotAreaBorderColor = OxyColor.FromRgb(180, 180, 180);
        _plotModel.IsLegendVisible = true;
        _plotModel.Legends.Add(new OxyPlot.Legends.Legend
        {
            LegendPlacement = OxyPlot.Legends.LegendPlacement.Outside,
            LegendPosition = OxyPlot.Legends.LegendPosition.TopRight,
            LegendBackground = OxyColor.FromArgb(240, 248, 248, 248),
            LegendBorder = OxyColors.Transparent,
            FontSize = 9
        });
        _plotModel.Padding = new OxyThickness(8, 4, 12, 4);

        _seriesTf1.Color = OxyColor.FromRgb(196, 64, 45);
        _seriesTf2.Color = OxyColor.FromRgb(41, 98, 155);
        _seriesTs.Color = OxyColor.FromRgb(39, 119, 72);
        _seriesTc.Color = OxyColor.FromRgb(180, 95, 20);

        _plotModel.Axes.Add(CreateChartAxis(AxisPosition.Bottom, 0, 600, 60, 10));
        _plotModel.Axes.Add(CreateChartAxis(AxisPosition.Left, 0, 800, 100, 20));

        _plotModel.Series.Add(_seriesTf1);
        _plotModel.Series.Add(_seriesTf2);
        _plotModel.Series.Add(_seriesTs);
        _plotModel.Series.Add(_seriesTc);
    }

    private static LinearAxis CreateChartAxis(AxisPosition position, double min, double max, double majorStep, double minorStep)
    {
        var gridMajor = OxyColor.FromRgb(210, 210, 210);
        var gridMinor = OxyColor.FromRgb(232, 232, 232);

        return new LinearAxis
        {
            Position = position,
            Minimum = min,
            Maximum = max,
            MajorStep = majorStep,
            MinorStep = minorStep,
            FontSize = 10,
            TextColor = OxyColors.Black,
            TicklineColor = OxyColors.Black,
            AxislineColor = OxyColors.Black,
            MajorGridlineStyle = LineStyle.Solid,
            MajorGridlineColor = gridMajor,
            MinorGridlineStyle = LineStyle.Dot,
            MinorGridlineColor = gridMinor
        };
    }

    private void OnDataBroadcast(object? sender, DataBroadcastEventArgs e)
    {
        if (InvokeRequired)
        {
            Invoke(() => OnDataBroadcast(sender, e));
            return;
        }

        var s = e.Snapshot;
        _lblTimerValue.Text = e.State == TestState.Recording
            ? s.ElapsedSeconds.ToString()
            : (s.ElapsedSeconds > 0 ? s.ElapsedSeconds.ToString() : "0");
        _lblTf1Value.Text = s.TF1.ToString("F1");
        _lblTf2Value.Text = s.TF2.ToString("F1");
        _lblTsValue.Text = s.TS.ToString("F1");
        _lblTcValue.Text = s.TC.ToString("F1");
        _lblCalValue.Text = s.TCal.ToString("F1");
        _lblDriftValue.Text = s.TempDriftPerTenMin.ToString("F1");
        _lblCalTemp.Text = $"校准温度：{s.TCal:F1} ℃";
        _lblCurrentState.Text = $"当前状态：{GetStateText(e.State)}";

        UpdateRealtimeDataGrid(s);
        UpdateChart(s);
        UpdateButtonStates();
        UpdateTestInfoPanel();
        UpdateRunSummary(e.State);

        foreach (var msg in e.Messages)
            AppendLog(msg.Message, msg.Time);
    }

    private void UpdateRunSummary(TestState? state = null)
    {
        state ??= _testMaster.State;
        _lblSummaryRecord.Text = state switch
        {
            TestState.Recording => "记录中",
            TestState.Complete => "已完成",
            TestState.Preparing => "升温中",
            TestState.Ready => "就绪",
            _ => "空闲"
        };
        _lblSummaryRecord.ForeColor = state switch
        {
            TestState.Recording => AppTheme.ValueActive,
            TestState.Complete => AppTheme.StatusGreen,
            TestState.Preparing => AppTheme.ValueTemperature,
            TestState.Ready => AppTheme.ValueSample,
            _ => AppTheme.ValueText
        };
        _lblConnHelper.Text = "仿真";
        _lblAlarmStatus.Text = "仿真";
        _lblSampleInterval.Text = "0.8s";
        _lblRecordingBadge.Visible = state == TestState.Recording;
        _lblTestModeHint.Visible = state == TestState.Recording;
        UpdateTestModeControls(state ?? _testMaster.State);
    }

    private void UpdateTestModeControls(TestState state)
    {
        var locked = state is TestState.Recording or TestState.Complete;
        _cmbTestMode.Enabled = !locked;
        var custom = _cmbTestMode.SelectedIndex == 1;
        _txtDuration.ReadOnly = locked || !custom;
        _txtDuration.BackColor = _txtDuration.ReadOnly ? Color.White : Color.FromArgb(255, 255, 230);
    }

    private void OnTestModeChanged()
    {
        if (_syncingTestPanel) return;

        var test = _testMaster.CurrentTest;
        if (_cmbTestMode.SelectedIndex == 0)
        {
            test.DurationMode = DurationMode.Standard60Minutes;
            test.TargetDurationSeconds = 3600;
            _txtDuration.Text = "60";
        }
        else
        {
            test.DurationMode = DurationMode.Custom;
            if (!int.TryParse(_txtDuration.Text, out var minutes) || minutes <= 0)
                minutes = 60;
            test.TargetDurationSeconds = minutes * 60;
            _txtDuration.Text = minutes.ToString();
        }

        UpdateTestModeControls(_testMaster.State);
    }

    private void OnDurationChanged()
    {
        if (_syncingTestPanel || _cmbTestMode.SelectedIndex != 1) return;
        if (_testMaster.State is TestState.Recording or TestState.Complete) return;

        if (!int.TryParse(_txtDuration.Text.Trim(), out var minutes) || minutes <= 0)
        {
            minutes = Math.Max(1, _testMaster.CurrentTest.TargetDurationSeconds / 60);
            _txtDuration.Text = minutes.ToString();
        }

        _testMaster.CurrentTest.DurationMode = DurationMode.Custom;
        _testMaster.CurrentTest.TargetDurationSeconds = minutes * 60;
    }

    private void UpdateRealtimeDataGrid(TemperatureSnapshot s)
    {
        if (_realtimeGrid.Rows.Count < 5) return;
        _realtimeGrid.Rows[0].Cells[1].Value = s.TF1.ToString("F1");
        _realtimeGrid.Rows[1].Cells[1].Value = s.TF2.ToString("F1");
        _realtimeGrid.Rows[2].Cells[1].Value = s.TS.ToString("F1");
        _realtimeGrid.Rows[3].Cells[1].Value = s.TC.ToString("F1");
        _realtimeGrid.Rows[4].Cells[1].Value = s.TCal.ToString("F1");
    }

    private void UpdateTestInfoPanel()
    {
        var test = _testMaster.CurrentTest;
        _syncingTestPanel = true;
        try
        {
            _lblProductNo.Text = test.HasActiveTest ? test.ProductId : "--";
            _lblTestId.Text = test.HasActiveTest ? test.TestId : "--";
            _txtDuration.Text = test.DurationMode == DurationMode.Standard60Minutes ? "60" : (test.TargetDurationSeconds / 60).ToString();
            _cmbTestMode.SelectedIndex = test.DurationMode == DurationMode.Standard60Minutes ? 0 : 1;
            _lblTargetTemp.Text = $"{_ctx.Settings.Simulation.TargetFurnaceTemp:F1} ℃";
            _lblTargetBadge.Text = $"目标 {_ctx.Settings.Simulation.TargetFurnaceTemp:F1} ℃";
        }
        finally
        {
            _syncingTestPanel = false;
        }

        UpdateTestModeControls(_testMaster.State);
    }

    private void UpdateChart(TemperatureSnapshot s)
    {
        var sec = s.PlotSeconds;
        if (sec <= 0) return;

        _seriesTf1.Points.Add(new DataPoint(sec, s.TF1));
        _seriesTf2.Points.Add(new DataPoint(sec, s.TF2));
        _seriesTs.Points.Add(new DataPoint(sec, s.TS));
        _seriesTc.Points.Add(new DataPoint(sec, s.TC));

        var window = 600;
        if (sec > window)
        {
            _plotModel.Axes[0].Minimum = sec - window;
            _plotModel.Axes[0].Maximum = sec;
        }
        else
        {
            _plotModel.Axes[0].Minimum = 0;
            _plotModel.Axes[0].Maximum = window;
        }

        TrimSeries(window + 60);
        _plotModel.InvalidatePlot(true);
    }

    private void TrimSeries(int maxPoints)
    {
        foreach (var series in new[] { _seriesTf1, _seriesTf2, _seriesTs, _seriesTc })
        {
            while (series.Points.Count > maxPoints)
                series.Points.RemoveAt(0);
        }
    }

    private void ClearChart()
    {
        _seriesTf1.Points.Clear();
        _seriesTf2.Points.Clear();
        _seriesTs.Points.Clear();
        _seriesTc.Points.Clear();
        _plotModel.Axes[0].Minimum = 0;
        _plotModel.Axes[0].Maximum = 600;
        _plotModel.Axes[1].Minimum = 0;
        _plotModel.Axes[1].Maximum = 800;
        _plotModel.InvalidatePlot(true);
    }

    private void UpdateButtonStates()
    {
        var state = _testMaster.State;
        var test = _testMaster.CurrentTest;
        var unsaved = test.IsCompletedButUnsaved;

        _btnContinue.Enabled = !unsaved && (
            state is TestState.Idle or TestState.Complete ||
            (state == TestState.Preparing && !test.HasActiveTest));

        _btnStartHeat.Enabled = state == TestState.Idle;
        _btnStopHeat.Enabled = state is TestState.Preparing or TestState.Ready or TestState.Complete;
        _btnStartRecord.Enabled = state == TestState.Ready && !unsaved;
        _btnStopRecord.Enabled = state == TestState.Recording;
        _btnTestRecord.Enabled = state == TestState.Complete || unsaved;
        _btnSettings.Enabled = state is not TestState.Recording;
        UpdateTestModeControls(state);
    }

    private void OnNewTest()
    {
        if (_testMaster.CurrentTest.IsCompletedButUnsaved)
        {
            MessageBox.Show("请先保存当前试验记录。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var form = new NewTestForm(_ctx.CurrentUsername);
        if (form.ShowDialog(this) != DialogResult.OK || form.CreatedTest == null) return;

        _testMaster.SetCurrentTest(form.CreatedTest);
        UpdateTestInfoPanel();
        AppendLog($"新建试验：{form.CreatedTest.ProductId} / {form.CreatedTest.TestId}");
        UpdateButtonStates();
        UpdateRunSummary();
    }

    private void OnSaveTestRecord()
    {
        var test = _testMaster.CurrentTest;
        if (!test.HasActiveTest) return;

        using var form = new TestRecordForm(test.PreWeight);
        if (form.ShowDialog(this) != DialogResult.OK) return;

        var result = new TestResultData
        {
            PostWeight = form.PostWeight,
            HasFlame = form.HasFlame,
            FlameTime = form.FlameTime,
            FlameDuration = form.FlameDuration,
            Memo = form.Memo,
            Phenocode = form.Phenocode
        };

        test.TotalTestTime = _testMaster.LatestSnapshot.ElapsedSeconds;
        var final = _testMaster.GetFinalSnapshot();
        var max = _testMaster.GetMaxStats();
        var delta = _testMaster.GetDeltaValues();

        _ctx.Db.UpdateTestCompletion(test, final, result,
            max.MaxTf1, max.MaxTf2, max.MaxTs, max.MaxTc,
            max.MaxTf1Time, max.MaxTf2Time, max.MaxTsTime, max.MaxTcTime,
            delta.DeltaTf1, delta.DeltaTf2, delta.DeltaTs, delta.DeltaTc);

        _ctx.ExportService.ExportExcel(test, final, result);
        _ctx.ExportService.ExportPdf(test, final, result);

        _testMaster.MarkSaved();
        AppendLog("试验记录已保存，报告已生成");
        LoadHistory();
        UpdateButtonStates();
        UpdateRunSummary();
    }

    private void OnExportHistory()
    {
        var op = _cmbOperator.SelectedItem?.ToString() ?? "";
        var rows = _ctx.Db.QueryTests(_dtFrom.Value.Date, _dtTo.Value.Date, _txtSearchProduct.Text.Trim(), op);
        if (rows.Count == 0)
        {
            MessageBox.Show("当前查询条件下没有可导出的记录。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var path = _ctx.ExportService.ExportHistoryExcel(rows);
        MessageBox.Show($"查询结果已导出：\n{path}", "导出完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void OnExport()
    {
        var test = _testMaster.CurrentTest;
        if (!test.HasActiveTest || test.Flag != "10000000")
        {
            MessageBox.Show("请先完成试验并保存记录后再导出。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var final = _testMaster.GetFinalSnapshot();
        var result = new TestResultData { PostWeight = test.PreWeight };
        var excel = _ctx.ExportService.ExportExcel(test, final, result);
        var pdf = _ctx.ExportService.ExportPdf(test, final, result);
        MessageBox.Show($"报告已导出：\n{excel}" + (pdf != null ? $"\n{pdf}" : ""), "导出完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void OnMainTabChanged(object? sender, EventArgs e)
    {
        _toolbarPanel.Visible = _tabs.SelectedIndex == 0;
        if (_tabs.SelectedIndex == 1)
            LoadCalibrationHistory();
        else if (_tabs.SelectedIndex == 3)
            LoadHistory();
    }

    private void LoadHistory()
    {
        _historyGrid.Rows.Clear();
        var op = _cmbOperator.SelectedItem?.ToString() ?? "";
        foreach (var r in _ctx.Db.QueryTests(_dtFrom.Value.Date, _dtTo.Value.Date, _txtSearchProduct.Text.Trim(), op))
        {
            _historyGrid.Rows.Add(r.TestId, r.ProductId, r.ProductName,
                r.TestDate.ToString("yyyy-MM-dd"), r.Operator,
                r.TotalTestTime, r.LostWeightPer.ToString("F2"), r.DeltaTf.ToString("F1"));
        }

        var hasRows = _historyGrid.Rows.Count > 0;
        _lblHistoryEmpty.Visible = !hasRows;
        if (hasRows)
            _historyGrid.BringToFront();
        else
            _lblHistoryEmpty.BringToFront();
    }

    private void LoadCalibrationHistory()
    {
        _calGrid.Rows.Clear();
        foreach (var (date, op, remarks) in _ctx.Db.GetCalibrationHistory())
        {
            var displayDate = DateTime.TryParse(date, out var dt)
                ? dt.ToString("yyyy-MM-dd HH:mm:ss")
                : date;
            _calGrid.Rows.Add(displayDate, op, remarks);
        }

        var hasRows = _calGrid.Rows.Count > 0;
        _lblCalEmpty.Visible = !hasRows;
        if (hasRows)
            _calGrid.BringToFront();
        else
            _lblCalEmpty.BringToFront();
    }

    private void AppendLog(string message, string? time = null)
    {
        var t = time ?? DateTime.Now.ToString("HH:mm:ss");
        var rowIndex = _logGrid.Rows.Add(t, message);
        var row = _logGrid.Rows[rowIndex];
        if (message.Contains("终止") || message.Contains("偏离"))
            row.DefaultCellStyle.ForeColor = Color.FromArgb(180, 120, 0);
        else
            row.DefaultCellStyle.ForeColor = AppTheme.TextPrimary;

        while (_logGrid.Rows.Count > 6)
            _logGrid.Rows.RemoveAt(0);
        if (_logGrid.Rows.Count > 0)
            _logGrid.FirstDisplayedScrollingRowIndex = _logGrid.Rows.Count - 1;

        _lstRecent.Items.Insert(0, $"{t}  {message}");
        while (_lstRecent.Items.Count > 3)
            _lstRecent.Items.RemoveAt(_lstRecent.Items.Count - 1);
    }

    private static string GetStateText(TestState state) => state switch
    {
        TestState.Idle => "空闲",
        TestState.Preparing => "升温中",
        TestState.Ready => "就绪",
        TestState.Recording => "记录中",
        TestState.Complete => "完成",
        _ => state.ToString()
    };
}
