namespace ISO11820.UI;

public enum ToolbarStyle
{
    Gray,
    DarkGray,
    Blue,
    Green,
    Red
}

public static class AppTheme
{
    public static readonly Color FormBackground = Color.FromArgb(236, 233, 216);
    public static readonly Color PanelBackground = Color.FromArgb(240, 240, 240);
    public static readonly Color PanelBorder = Color.FromArgb(120, 120, 120);
    public static readonly Color TextPrimary = Color.Black;
    public static readonly Color TextSecondary = Color.FromArgb(64, 64, 64);
    public static readonly Color TitleBar = Color.FromArgb(220, 220, 220);
    public static readonly Color HeaderDarkBlue = Color.FromArgb(47, 79, 111);
    public static readonly Color ButtonGreen = Color.FromArgb(0, 100, 0);
    public static readonly Color ButtonRed = Color.FromArgb(178, 34, 34);
    public static readonly Color ButtonBlue = Color.FromArgb(70, 130, 180);
    public static readonly Color ButtonGray = Color.FromArgb(190, 190, 190);
    public static readonly Color ButtonDarkGray = Color.FromArgb(105, 105, 105);
    public static readonly Color ValueBlue = Color.FromArgb(41, 98, 155);
    public static readonly Color ValueTemperature = Color.FromArgb(196, 64, 45);
    public static readonly Color ValueFurnace = Color.FromArgb(41, 98, 155);
    public static readonly Color ValueSample = Color.FromArgb(39, 119, 72);
    public static readonly Color ValueCenter = Color.FromArgb(180, 95, 20);
    public static readonly Color ValueTimer = Color.FromArgb(64, 64, 64);
    public static readonly Color ValueDrift = Color.FromArgb(92, 68, 140);
    public static readonly Color ValueInfo = Color.FromArgb(47, 79, 111);
    public static readonly Color ValueAccent = Color.FromArgb(0, 120, 140);
    public static readonly Color ValueText = Color.FromArgb(51, 51, 51);
    public static readonly Color ValueActive = Color.FromArgb(196, 98, 16);
    public static readonly Color StatusGreen = Color.FromArgb(0, 128, 0);
    public static readonly Color StatusBadgeGreen = Color.FromArgb(0, 120, 0);
    public static readonly Color ChartBackground = Color.White;
    public static readonly Color LogTabActive = Color.FromArgb(45, 93, 75);
    public static readonly Color LogTabInactive = Color.FromArgb(123, 131, 139);
    public static readonly Color LogHeaderNavy = Color.FromArgb(26, 42, 68);
    public static readonly Color LogRowBackground = Color.FromArgb(245, 245, 243);
    public static readonly Color LogHeaderHint = Color.FromArgb(190, 198, 208);

    public static void ApplyClassicForm(Form form)
    {
        form.BackColor = FormBackground;
        form.ForeColor = TextPrimary;
        form.Font = new Font("Microsoft YaHei UI", 9F);
    }

    public static Button CreateToolbarButton(string text, ToolbarStyle style, int width = 96, int height = 30)
    {
        var (back, fore) = style switch
        {
            ToolbarStyle.Green => (ButtonGreen, Color.White),
            ToolbarStyle.Red => (ButtonRed, Color.White),
            ToolbarStyle.Blue => (ButtonBlue, Color.White),
            ToolbarStyle.DarkGray => (ButtonDarkGray, Color.White),
            _ => (ButtonGray, TextPrimary)
        };

        return new Button
        {
            Text = text,
            Size = new Size(width, height),
            FlatStyle = FlatStyle.Standard,
            BackColor = back,
            ForeColor = fore,
            Margin = new Padding(3, 2, 3, 2),
            Font = new Font("Microsoft YaHei UI", 9F)
        };
    }

    public static Button CreateLoginButton(string text, int width = 120, int height = 34)
    {
        return new Button
        {
            Text = text,
            Size = new Size(width, height),
            FlatStyle = FlatStyle.Standard,
            BackColor = ButtonGreen,
            ForeColor = Color.White,
            Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold)
        };
    }

    public static GroupBox CreateMonitorGroup(string title)
    {
        return new GroupBox
        {
            Text = title,
            ForeColor = TextPrimary,
            BackColor = PanelBackground,
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold),
            Padding = new Padding(4, 4, 4, 2),
            Margin = new Padding(0, 0, 0, 4)
        };
    }

    public static Label CreateValueLabel(string text, float fontSize = 14F, bool bold = true, Color? foreColor = null)
    {
        return new Label
        {
            Text = text,
            AutoSize = true,
            ForeColor = foreColor ?? ValueBlue,
            Font = new Font("Arial", fontSize, bold ? FontStyle.Bold : FontStyle.Regular)
        };
    }

    public static Label CreateMonitorLineLabel(string text)
    {
        return new Label
        {
            Text = text,
            AutoSize = true,
            ForeColor = TextPrimary,
            Font = new Font("Microsoft YaHei UI", 8.5F)
        };
    }

    public static void StyleLogDataGrid(DataGridView grid, int timeColumnWidth = 100)
    {
        grid.BackgroundColor = LogRowBackground;
        grid.BorderStyle = BorderStyle.None;
        grid.GridColor = Color.FromArgb(215, 215, 215);
        grid.RowHeadersVisible = false;
        grid.ColumnHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.RowTemplate.Height = 22;
        grid.DefaultCellStyle.BackColor = LogRowBackground;
        grid.DefaultCellStyle.ForeColor = TextPrimary;
        grid.DefaultCellStyle.Font = new Font("Microsoft YaHei UI", 9F);
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(220, 232, 245);
        grid.DefaultCellStyle.SelectionForeColor = TextPrimary;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleVertical;
        grid.ScrollBars = ScrollBars.Vertical;

        if (grid.Columns.Count > 0)
        {
            grid.Columns[0].Width = timeColumnWidth;
            grid.Columns[0].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            if (grid.Columns.Count > 1)
                grid.Columns[1].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        }
    }

    public static TabControl CreateLogTabControl()
    {
        var tabs = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold),
            DrawMode = TabDrawMode.OwnerDrawFixed,
            ItemSize = new Size(92, 26),
            SizeMode = TabSizeMode.Fixed,
            Padding = new Point(6, 4),
            Appearance = TabAppearance.Normal
        };

        tabs.DrawItem += (_, e) =>
        {
            var selected = e.Index == tabs.SelectedIndex;
            var back = selected ? LogTabActive : LogTabInactive;
            var fore = selected ? Color.White : TextPrimary;
            var bounds = e.Bounds;
            using var brush = new SolidBrush(back);
            e.Graphics.FillRectangle(brush, bounds);
            TextRenderer.DrawText(
                e.Graphics,
                tabs.TabPages[e.Index].Text,
                tabs.Font,
                bounds,
                fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        };
        tabs.SelectedIndexChanged += (_, _) => tabs.Invalidate();

        return tabs;
    }

    public static Panel CreateLogTableHeader(string col1, string col2, string? rightHint = null)
    {
        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 26,
            BackColor = LogHeaderNavy,
            Padding = new Padding(0)
        };

        header.Controls.Add(new Label
        {
            Text = col1,
            ForeColor = Color.White,
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold),
            Location = new Point(10, 4),
            AutoSize = true
        });
        header.Controls.Add(new Panel
        {
            Location = new Point(100, 2),
            Size = new Size(1, 22),
            BackColor = Color.FromArgb(80, 100, 130)
        });
        header.Controls.Add(new Label
        {
            Text = col2,
            ForeColor = Color.White,
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold),
            Location = new Point(112, 4),
            AutoSize = true
        });

        if (!string.IsNullOrEmpty(rightHint))
        {
            header.Controls.Add(new Label
            {
                Text = rightHint,
                ForeColor = LogHeaderHint,
                Font = new Font("Microsoft YaHei UI", 8.5F),
                AutoSize = true,
                Dock = DockStyle.Right,
                Padding = new Padding(0, 5, 10, 0),
                TextAlign = ContentAlignment.MiddleRight
            });
        }

        return header;
    }

    public static void StyleDataGrid(DataGridView grid, bool darkHeader = false)
    {
        grid.BackgroundColor = Color.White;
        grid.BorderStyle = BorderStyle.Fixed3D;
        grid.GridColor = PanelBorder;
        grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.ColumnHeadersHeight = 34;
        grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(4, 2, 4, 2);
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft YaHei UI", 9F, darkHeader ? FontStyle.Bold : FontStyle.Regular);
        grid.ColumnHeadersDefaultCellStyle.ForeColor = darkHeader ? Color.White : TextPrimary;
        grid.ColumnHeadersDefaultCellStyle.BackColor = darkHeader ? HeaderDarkBlue : Color.FromArgb(240, 240, 240);
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = grid.ColumnHeadersDefaultCellStyle.BackColor;
        grid.DefaultCellStyle.Font = new Font("Microsoft YaHei UI", 9F);
        grid.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
        grid.DefaultCellStyle.Padding = new Padding(4, 2, 4, 2);
        grid.RowTemplate.Height = 26;
        grid.RowTemplate.MinimumHeight = 26;
    }

    public static LinkLabel CreateTopLink(string text)
    {
        return new LinkLabel
        {
            Text = text,
            AutoSize = true,
            LinkColor = Color.FromArgb(0, 0, 160),
            ActiveLinkColor = Color.Red,
            VisitedLinkColor = Color.FromArgb(0, 0, 160),
            Font = new Font("Microsoft YaHei UI", 9F),
            Margin = new Padding(10, 4, 10, 4)
        };
    }

    public static RadioButton CreateRoleRadio(string text, Point location)
    {
        return new RadioButton
        {
            Text = text,
            Location = location,
            AutoSize = true,
            ForeColor = TextPrimary,
            Font = new Font("Microsoft YaHei UI", 10F)
        };
    }

    public static Panel CreateStatusDot(bool online = true)
    {
        return new Panel
        {
            Size = new Size(10, 10),
            BackColor = online ? StatusGreen : Color.Gray,
            Margin = new Padding(2, 4, 2, 0)
        };
    }
}
