using ISO11820.Global;
using ISO11820.UI;

namespace ISO11820.Forms;

public class LoginForm : Form
{
    private readonly RadioButton _rbAdmin = AppTheme.CreateRoleRadio("管理员", new Point(16, 24));
    private readonly RadioButton _rbExperimenter = AppTheme.CreateRoleRadio("试验员", new Point(120, 24));
    private readonly TextBox _txtPassword = new();
    private readonly Label _lblError = new();

    public LoginForm()
    {
        InitializeComponent();
        AppTheme.ApplyClassicForm(this);
    }

    private void InitializeComponent()
    {
        Text = "建筑材料不燃性试验系统";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(460, 320);
        BackColor = AppTheme.FormBackground;

        var titlePanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 72,
            BackColor = AppTheme.TitleBar,
            BorderStyle = BorderStyle.FixedSingle
        };

        var lblTitle = new Label
        {
            Text = "建筑材料不燃性试验系统",
            Font = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold),
            ForeColor = AppTheme.TextPrimary,
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter
        };

        var lblVersion = new Label
        {
            Text = "版本 3.0  ·  仿真系统",
            Font = new Font("Microsoft YaHei UI", 9F),
            ForeColor = AppTheme.TextSecondary,
            AutoSize = false,
            Height = 22,
            Dock = DockStyle.Bottom,
            TextAlign = ContentAlignment.MiddleCenter
        };

        titlePanel.Controls.Add(lblTitle);
        titlePanel.Controls.Add(lblVersion);

        var loginGroup = new GroupBox
        {
            Text = "系统登录",
            Location = new Point(40, 88),
            Size = new Size(380, 180),
            ForeColor = AppTheme.TextPrimary,
            Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold)
        };

        var roleGroup = new GroupBox
        {
            Text = "选择角色",
            Location = new Point(16, 28),
            Size = new Size(348, 56),
            Font = new Font("Microsoft YaHei UI", 9F)
        };
        _rbAdmin.Checked = true;
        roleGroup.Controls.Add(_rbAdmin);
        roleGroup.Controls.Add(_rbExperimenter);

        var lblPwd = new Label
        {
            Text = "密码：",
            Location = new Point(16, 96),
            AutoSize = true,
            Font = new Font("Microsoft YaHei UI", 9F)
        };

        _txtPassword.Location = new Point(96, 92);
        _txtPassword.Size = new Size(268, 23);
        _txtPassword.UseSystemPasswordChar = true;
        _txtPassword.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                TryLogin();
            }
        };

        _lblError.Text = "";
        _lblError.ForeColor = Color.Red;
        _lblError.Location = new Point(96, 122);
        _lblError.Size = new Size(268, 18);
        _lblError.Font = new Font("Microsoft YaHei UI", 8.5F);

        var btnLogin = AppTheme.CreateLoginButton("登  录", 100, 32);
        btnLogin.Location = new Point(140, 144);
        btnLogin.Click += (_, _) => TryLogin();

        loginGroup.Controls.AddRange(new Control[] { roleGroup, lblPwd, _txtPassword, _lblError, btnLogin });

        Controls.Add(titlePanel);
        Controls.Add(loginGroup);

        AcceptButton = btnLogin;
    }

    private void TryLogin()
    {
        _lblError.Text = "";
        var username = _rbAdmin.Checked ? "admin" : "experimenter";
        var pwd = _txtPassword.Text;

        if (string.IsNullOrWhiteSpace(pwd))
        {
            _lblError.Text = "请输入密码";
            return;
        }

        var ctx = Global.AppContext.Instance;
        if (!ctx.Db.Login(username, pwd, out var userid, out var usertype))
        {
            _lblError.Text = "密码错误，请重新输入";
            _txtPassword.SelectAll();
            _txtPassword.Focus();
            return;
        }

        ctx.CurrentUserId = userid;
        ctx.CurrentUsername = username;
        ctx.CurrentUserType = usertype;

        Hide();
        var mainForm = new MainForm();
        mainForm.FormClosed += (_, _) => Close();
        mainForm.Show();
    }
}
