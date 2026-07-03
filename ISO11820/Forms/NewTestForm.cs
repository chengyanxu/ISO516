using ISO11820.Global;
using ISO11820.Models;
using ISO11820.UI;

namespace ISO11820.Forms;

public class NewTestForm : Form
{
    private readonly TextBox _txtProductId = new();
    private readonly TextBox _txtTestId = new();
    private readonly TextBox _txtProductName = new();
    private readonly TextBox _txtSpecific = new();
    private readonly NumericUpDown _numHeight = new() { Minimum = 1, Maximum = 500, Value = 25, DecimalPlaces = 1 };
    private readonly NumericUpDown _numDiameter = new() { Minimum = 1, Maximum = 200, Value = 50, DecimalPlaces = 1 };
    private readonly NumericUpDown _numAmbTemp = new() { Minimum = 0, Maximum = 50, Value = 25, DecimalPlaces = 1 };
    private readonly NumericUpDown _numAmbHumi = new() { Minimum = 0, Maximum = 100, Value = 50, DecimalPlaces = 1 };
    private readonly NumericUpDown _numPreWeight = new() { Minimum = 0.1m, Maximum = 10000, Value = 100, DecimalPlaces = 1 };
    private readonly TextBox _txtOperator = new();
    private readonly RadioButton _rbStandard = new() { Text = "标准60分钟", Checked = true, AutoSize = true };
    private readonly RadioButton _rbCustom = new() { Text = "自定义时长", AutoSize = true };
    private readonly NumericUpDown _numCustomMinutes = new() { Minimum = 1, Maximum = 180, Value = 30, Enabled = false };
    private readonly Label _lblApparatus = new();

    public CurrentTestInfo? CreatedTest { get; private set; }

    public NewTestForm(string operatorName)
    {
        AppTheme.ApplyClassicForm(this);
        Text = "新建试验";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(480, 520);

        var apparatus = Global.AppContext.Instance.Db.GetApparatus();
        var constPower = apparatus?.ConstPower ?? Global.AppContext.Instance.Settings.Hardware.ConstPower;
        _lblApparatus.Text = apparatus != null
            ? $"设备：{apparatus.Value.ApparatusName} ({apparatus.Value.InnerNumber})\n" +
              $"检定有效期：{apparatus.Value.CheckDate:yyyy-MM-dd}    恒功率：{constPower}"
            : $"设备：一号试验炉 (FURNACE-01)    恒功率：{constPower}";

        _txtOperator.Text = operatorName;
        _txtTestId.Text = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        _txtProductId.Text = DateTime.Now.ToString("yyyyMMdd") + "-001";

        _rbCustom.CheckedChanged += (_, _) => _numCustomMinutes.Enabled = _rbCustom.Checked;

        var y = 20;
        AddRow("样品编号", _txtProductId, ref y);
        AddRow("试验标识", _txtTestId, ref y);
        AddRow("样品名称", _txtProductName, ref y);
        AddRow("规格型号", _txtSpecific, ref y);
        AddRow("高度(mm)", _numHeight, ref y);
        AddRow("直径(mm)", _numDiameter, ref y);
        AddRow("环境温度(°C)", _numAmbTemp, ref y);
        AddRow("环境湿度(%)", _numAmbHumi, ref y);
        AddRow("试验前质量(g)", _numPreWeight, ref y);
        AddRow("操作员", _txtOperator, ref y);

        _lblApparatus.Location = new Point(130, y);
        _lblApparatus.Size = new Size(320, 24);
        _lblApparatus.ForeColor = AppTheme.TextSecondary;
        Controls.Add(_lblApparatus);
        y += 32;

        var modePanel = new Panel { Location = new Point(130, y), Size = new Size(320, 60), BackColor = AppTheme.FormBackground };
        _rbStandard.Location = new Point(0, 0);
        _rbCustom.Location = new Point(0, 28);
        _numCustomMinutes.Location = new Point(120, 26);
        _numCustomMinutes.Width = 80;
        modePanel.Controls.AddRange(new Control[] { _rbStandard, _rbCustom, _numCustomMinutes });
        Controls.Add(new Label { Text = "试验时长", Location = new Point(20, y + 4), ForeColor = AppTheme.TextSecondary, AutoSize = true });
        Controls.Add(modePanel);
        y += 70;

        var btnCreate = AppTheme.CreateToolbarButton("创建试验", ToolbarStyle.Green, 120);
        btnCreate.Location = new Point(130, y);
        btnCreate.Click += (_, _) => CreateTest();

        var btnCancel = AppTheme.CreateToolbarButton("取消", ToolbarStyle.Gray, 120);
        btnCancel.Location = new Point(270, y);
        btnCancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

        Controls.Add(btnCreate);
        Controls.Add(btnCancel);
    }

    private void AddRow(string label, Control control, ref int y)
    {
        Controls.Add(new Label
        {
            Text = label,
            Location = new Point(20, y + 4),
            ForeColor = AppTheme.TextSecondary,
            AutoSize = true
        });
        control.Location = new Point(130, y);
        control.Width = 320;
        if (control is TextBox tb)
        {
            tb.BackColor = Color.White;
            tb.ForeColor = AppTheme.TextPrimary;
            tb.BorderStyle = BorderStyle.FixedSingle;
        }
        Controls.Add(control);
        y += 36;
    }

    private void CreateTest()
    {
        if (string.IsNullOrWhiteSpace(_txtProductId.Text) ||
            string.IsNullOrWhiteSpace(_txtTestId.Text) ||
            string.IsNullOrWhiteSpace(_txtProductName.Text))
        {
            MessageBox.Show("请填写样品编号、试验标识和样品名称。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var ctx = Global.AppContext.Instance;
        ctx.Db.UpsertProduct(
            _txtProductId.Text.Trim(),
            _txtProductName.Text.Trim(),
            _txtSpecific.Text.Trim(),
            (double)_numDiameter.Value,
            (double)_numHeight.Value);

        CreatedTest = new CurrentTestInfo
        {
            ProductId = _txtProductId.Text.Trim(),
            TestId = _txtTestId.Text.Trim(),
            ProductName = _txtProductName.Text.Trim(),
            Operator = _txtOperator.Text.Trim(),
            AmbTemp = (double)_numAmbTemp.Value,
            AmbHumi = (double)_numAmbHumi.Value,
            PreWeight = (double)_numPreWeight.Value,
            DurationMode = _rbStandard.Checked ? DurationMode.Standard60Minutes : DurationMode.Custom,
            TargetDurationSeconds = _rbStandard.Checked ? 3600 : (int)_numCustomMinutes.Value * 60
        };

        ctx.Db.InsertTest(CreatedTest, ctx.Db.GetApparatus()?.ConstPower ?? ctx.Settings.Hardware.ConstPower);
        DialogResult = DialogResult.OK;
        Close();
    }
}
