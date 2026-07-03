using ISO11820.UI;

namespace ISO11820.Forms;

public class TestRecordForm : Form
{
    private readonly CheckBox _chkFlame = new() { Text = "是否出现持续火焰", AutoSize = true };
    private readonly NumericUpDown _numFlameTime = new() { Minimum = 0, Maximum = 3600, Enabled = false };
    private readonly NumericUpDown _numFlameDuration = new() { Minimum = 0, Maximum = 3600, Enabled = false };
    private readonly NumericUpDown _numPostWeight = new() { Minimum = 0.1m, Maximum = 10000, DecimalPlaces = 1 };
    private readonly TextBox _txtMemo = new() { Multiline = true, Height = 80 };

    public double PostWeight => (double)_numPostWeight.Value;
    public bool HasFlame => _chkFlame.Checked;
    public int FlameTime => (int)_numFlameTime.Value;
    public int FlameDuration => (int)_numFlameDuration.Value;
    public string Memo => _txtMemo.Text;
    public string Phenocode => _chkFlame.Checked ? "FLAME" : "";

    public TestRecordForm(double preWeight)
    {
        AppTheme.ApplyClassicForm(this);
        Text = "试验记录";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        ClientSize = new Size(420, 340);
        MaximizeBox = false;
        MinimizeBox = false;

        _chkFlame.CheckedChanged += (_, _) =>
        {
            _numFlameTime.Enabled = _chkFlame.Checked;
            _numFlameDuration.Enabled = _chkFlame.Checked;
        };

        _numPostWeight.Value = (decimal)Math.Max(0.1, preWeight * 0.95);

        var y = 20;
        _chkFlame.Location = new Point(20, y);
        Controls.Add(_chkFlame);
        y += 36;

        AddRow("火焰发生时刻(秒)", _numFlameTime, ref y);
        AddRow("火焰持续时间(秒)", _numFlameDuration, ref y);
        AddRow("试验后质量(g)*", _numPostWeight, ref y);

        Controls.Add(new Label { Text = "备注", Location = new Point(20, y), ForeColor = AppTheme.TextSecondary, AutoSize = true });
        _txtMemo.Location = new Point(20, y + 24);
        _txtMemo.Width = 380;
        _txtMemo.BackColor = Color.White;
        _txtMemo.ForeColor = AppTheme.TextPrimary;
        Controls.Add(_txtMemo);
        y += 120;

        var btnSave = AppTheme.CreateToolbarButton("保存", ToolbarStyle.Green, 100);
        btnSave.Location = new Point(100, y);
        btnSave.Click += (_, _) =>
        {
            if (_numPostWeight.Value <= 0)
            {
                MessageBox.Show("请填写试验后质量。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        };

        var btnCancel = AppTheme.CreateToolbarButton("取消", ToolbarStyle.Gray, 100);
        btnCancel.Location = new Point(220, y);
        btnCancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

        Controls.Add(btnSave);
        Controls.Add(btnCancel);
    }

    private void AddRow(string label, Control control, ref int y)
    {
        Controls.Add(new Label { Text = label, Location = new Point(20, y + 4), ForeColor = AppTheme.TextSecondary, AutoSize = true });
        control.Location = new Point(180, y);
        control.Width = 200;
        Controls.Add(control);
        y += 36;
    }
}
