using System.ComponentModel;

namespace FitnessTracker;

/// Creates a Windows button with softly rounded corners instead of square corners.
internal sealed class RoundedButton : Button
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CornerRadius { get; set; } = 8;

    /// Takes a resize event and redraws the button region so its border follows the rounded radius.
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        var diameter = Math.Max(2, CornerRadius * 2);
        var bounds = new Rectangle(0, 0, Math.Max(1, Width), Math.Max(1, Height));
        using var path = new System.Drawing.Drawing2D.GraphicsPath();
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        Region = new Region(path);
    }
}

/// Provides shared colors, fonts, and control-building helpers for a consistent screen style.
internal static class UiStyle
{
    public static readonly Color Canvas = Color.FromArgb(246, 248, 251);
    public static readonly Color Surface = Color.White;
    public static readonly Color Ink = Color.FromArgb(31, 41, 55);
    public static readonly Color Muted = Color.FromArgb(107, 114, 128);
    public static readonly Color Border = Color.FromArgb(229, 234, 240);
    public static readonly Color Accent = Color.FromArgb(37, 99, 235);
    public static readonly Color AccentDark = Color.FromArgb(29, 78, 216);
    public static readonly Font Body = new("Segoe UI", 9.5F);
    public static readonly Font Small = new("Segoe UI", 8.5F);
    public static readonly Font Heading = new("Segoe UI Semibold", 17F);
    public static readonly Font Section = new("Segoe UI Semibold", 11F);

    /// Takes a text control and applies the app's text, background, border, and control-style colors.
    public static void StyleInput(Control control)
    {
        control.Font = Body;
        control.BackColor = Surface;
        control.ForeColor = Ink;
        if (control is TextBox textBox) textBox.BorderStyle = BorderStyle.FixedSingle;
        if (control is ComboBox comboBox) comboBox.FlatStyle = FlatStyle.Flat;
        if (control is NumericUpDown numeric) numeric.BorderStyle = BorderStyle.FixedSingle;
    }

    /// Takes button text and a primary style flag and gives back a consistently styled rounded button.
    public static Button Button(string text, bool primary = false)
    {
        var button = new RoundedButton
        {
            CornerRadius = 8,
            Text = text,
            AutoSize = true,
            MinimumSize = new Size(104, 38),
            Padding = new Padding(14, 4, 14, 4),
            Font = new Font("Segoe UI Semibold", 9F),
            FlatStyle = FlatStyle.Flat,
            BackColor = primary ? Accent : Color.FromArgb(243, 246, 250),
            ForeColor = primary ? Color.White : Ink,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderSize = primary ? 0 : 1;
        button.FlatAppearance.BorderColor = Border;
        button.FlatAppearance.MouseOverBackColor = primary ? AccentDark : Color.FromArgb(235, 240, 247);
        return button;
    }

    /// Takes no card content and gives back a white padded panel used as a screen card.
    public static Panel Card()
    {
        return new Panel
        {
            BackColor = Surface,
            Padding = new Padding(18),
            Margin = new Padding(0),
            BorderStyle = BorderStyle.FixedSingle
        };
    }

    /// Takes label text and a muted flag and gives back a consistently sized label.
    public static Label Label(string text, bool muted = false)
    {
        return new Label
        {
            Text = text,
            AutoSize = true,
            Font = Body,
            ForeColor = muted ? Muted : Ink,
            Margin = new Padding(0, 0, 0, 6)
        };
    }
}

/// Displays the sign-in and account-creation screen and opens the dashboard after success.
internal sealed class LoginForm : Form
{
    private readonly AuthenticationService _authentication;
    private readonly TextBox _username = new() { Width = 280, Height = 34 };
    private readonly TextBox _password = new() { Width = 280, Height = 34, UseSystemPasswordChar = true };

    /// Takes the authentication service, builds the login screen, and keeps it available for sign-in actions.
    public LoginForm(AuthenticationService authentication)
    {
        _authentication = authentication;
        Text = "Fitness Tracker";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = UiStyle.Canvas;
        ClientSize = new Size(720, 570);
        MinimumSize = new Size(520, 570);
        Font = UiStyle.Body;

        var shell = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(48, 34, 48, 34),
            BackColor = UiStyle.Canvas
        };
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 36));
        shell.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 64));

        var brand = new Panel { Dock = DockStyle.Fill };
        var mark = new Label
        {
            Text = "FIT",
            AutoSize = true,
            Font = new Font("Segoe UI Black", 12F),
            ForeColor = Color.White,
            BackColor = UiStyle.Accent,
            Padding = new Padding(12, 8, 12, 8),
            Location = new Point(0, 8)
        };
        brand.Controls.Add(mark);
        var title = new Label
        {
            Text = "Your movement,\nyour progress.",
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 24F),
            ForeColor = UiStyle.Ink,
            Location = new Point(0, 64)
        };
        brand.Controls.Add(title);
        var subtitle = new Label
        {
            Text = "Sign in to record activities and keep track of your goals.",
            AutoSize = true,
            Font = UiStyle.Body,
            ForeColor = UiStyle.Muted,
            Location = new Point(2, 140)
        };
        brand.Controls.Add(subtitle);
        shell.Controls.Add(brand, 0, 0);

        var card = UiStyle.Card();
        card.Dock = DockStyle.Top;
        card.Padding = new Padding(24);
        card.Height = 258;
        var fields = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5 };
        fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        fields.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        fields.Controls.Add(UiStyle.Label("Username"), 0, 0);
        _username.Dock = DockStyle.Fill;
        UiStyle.StyleInput(_username);
        fields.Controls.Add(_username, 0, 1);
        fields.Controls.Add(UiStyle.Label("Password"), 0, 2);
        _password.Dock = DockStyle.Fill;
        UiStyle.StyleInput(_password);
        fields.Controls.Add(_password, 0, 3);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Padding = new Padding(0, 12, 0, 0) };
        var login = UiStyle.Button("Sign in", true);
        login.Width = 120;
        login.Click += (_, _) => SignIn();
        var register = UiStyle.Button("Create account");
        register.Width = 140;
        register.Click += (_, _) => CreateAccount();
        actions.Controls.Add(login);
        actions.Controls.Add(register);
        fields.Controls.Add(actions, 0, 4);
        card.Controls.Add(fields);
        shell.Controls.Add(card, 0, 1);

        var footer = new Label
        {
            Text = "Your account and activity history are stored locally on this device.",
            AutoSize = true,
            ForeColor = UiStyle.Muted,
            Font = UiStyle.Small,
            Anchor = AnchorStyles.Top | AnchorStyles.Left,
            Margin = new Padding(0, 18, 0, 0)
        };
        shell.Controls.Add(footer, 0, 2);
        Controls.Add(shell);
        AcceptButton = login;
    }

    /// Takes no arguments, tries the entered login, opens the dashboard on success, and shows warnings on expected failures.
    private void SignIn()
    {
        try
        {
            var user = _authentication.Login(_username.Text, _password.Text);
            Hide();
            using var dashboard = new DashboardForm(user, _authentication);
            var result = dashboard.ShowDialog(this);
            if (result == DialogResult.OK)
            {
                _password.Clear();
                Show();
            }
            else
            {
                Close();
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or InvalidOperationException)
        {
            MessageBox.Show(this, ex.Message, "Unable to sign in", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// Takes no arguments, opens the registration dialog, and fills the username field after account creation succeeds.
    private void CreateAccount()
    {
        using var form = new RegisterForm(_authentication);
        if (form.ShowDialog(this) == DialogResult.OK) _username.Text = form.CreatedUsername;
    }
}

/// Displays account registration fields and reports success or validation errors.
internal sealed class RegisterForm : Form
{
    private readonly AuthenticationService _authentication;
    private readonly TextBox _username = new() { Width = 280, Height = 34 };
    private readonly TextBox _password = new() { Width = 280, Height = 34, UseSystemPasswordChar = true };
    public string CreatedUsername { get; private set; } = "";

    /// Takes the authentication service and builds the registration form; CreatedUsername receives the successful account name.
    public RegisterForm(AuthenticationService authentication)
    {
        _authentication = authentication;
        Text = "Create your account";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        BackColor = UiStyle.Canvas;
        ClientSize = new Size(470, 390);
        Padding = new Padding(22);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 7, BackColor = UiStyle.Canvas };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var heading = new Label { Text = "Create account", AutoSize = true, Font = UiStyle.Heading, ForeColor = UiStyle.Ink, Margin = new Padding(0, 0, 0, 18) };
        layout.Controls.Add(heading, 0, 0);
        layout.Controls.Add(UiStyle.Label("Username"), 0, 1);
        _username.Dock = DockStyle.Fill;
        UiStyle.StyleInput(_username);
        layout.Controls.Add(_username, 0, 2);
        layout.Controls.Add(UiStyle.Label("Password"), 0, 3);
        _password.Dock = DockStyle.Fill;
        UiStyle.StyleInput(_password);
        layout.Controls.Add(_password, 0, 4);
        var help = new Label
        {
            Text = "Use exactly 12 characters, including at least one uppercase and one lowercase letter.",
            AutoSize = true,
            MaximumSize = new Size(390, 0),
            ForeColor = UiStyle.Muted,
            Font = UiStyle.Small,
            Margin = new Padding(0, 12, 0, 0)
        };
        layout.Controls.Add(help, 0, 5);
        var create = UiStyle.Button("Create account", true);
        create.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
        create.Click += (_, _) =>
        {
            try
            {
                var user = _authentication.Register(_username.Text, _password.Text);
                CreatedUsername = user.Username;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex) when (ex is ArgumentException or IOException)
            {
                MessageBox.Show(this, ex.Message, "Registration failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };
        layout.Controls.Add(create, 0, 6);
        Controls.Add(layout);
        AcceptButton = create;
    }
}

/// Displays goals and activity history and lets the user record activities or export a CSV file.
internal sealed class DashboardForm : Form
{
    private readonly UserAccount _user;
    private readonly FitnessService _fitness;
    private readonly ComboBox _activity = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 250, Height = 34 };
    private readonly Label[] _metricLabels = [new(), new(), new()];
    private readonly NumericUpDown[] _metrics = new NumericUpDown[3];
    private readonly NumericUpDown _weight = new() { Minimum = 20, Maximum = 300, DecimalPlaces = 1, Value = 75, Width = 250, Height = 34 };
    private readonly NumericUpDown _goal = new() { Minimum = 1, Maximum = 100000, DecimalPlaces = 0, Width = 112, Height = 32, Value = 300 };
    private readonly Label _totalValue = new();
    private readonly Label _goalValue = new();
    private readonly Label _remainingValue = new();
    private readonly DataGridView _grid = new();

    /// Takes the signed-in user and authentication service, builds dashboard controls, and performs the initial refresh.
    public DashboardForm(UserAccount user, AuthenticationService authentication)
    {
        _user = user;
        _fitness = new FitnessService(authentication);
        Text = $"Fitness Tracker — {_user.Username}";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1000, 720);
        Size = new Size(1240, 850);
        BackColor = UiStyle.Canvas;
        Font = UiStyle.Body;

        for (var i = 0; i < 3; i++)
        {
            _metrics[i] = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 1000000,
                DecimalPlaces = 1,
                Width = 250,
                Height = 34,
                Increment = 1,
                ThousandsSeparator = true
            };
            UiStyle.StyleInput(_metrics[i]);
        }
        UiStyle.StyleInput(_activity);
        UiStyle.StyleInput(_weight);
        UiStyle.StyleInput(_goal);

        _activity.Items.AddRange(ActivityFactory.Names);
        _activity.SelectedIndexChanged += (_, _) => UpdateMetricLabels();
        _activity.SelectedIndex = 0;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(28, 22, 28, 24),
            ColumnCount = 1,
            RowCount = 3,
            BackColor = UiStyle.Canvas
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 116));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        root.Controls.Add(BuildHeader(), 0, 0);
        root.Controls.Add(BuildStats(), 0, 1);
        root.Controls.Add(BuildMainContent(), 0, 2);
        Controls.Add(root);
        RefreshDashboard();
    }

    /// Has no inputs and gives back the header control containing welcome text, goal controls, and logout.
    private Control BuildHeader()
    {
        var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = UiStyle.Canvas };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var titleStack = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = UiStyle.Canvas };
        titleStack.Controls.Add(new Label { Text = "Activity overview", AutoSize = true, Font = UiStyle.Heading, ForeColor = UiStyle.Ink, Margin = new Padding(0, 0, 0, 2) });
        titleStack.Controls.Add(new Label { Text = $"Good to see you, {_user.Username}. Keep building your momentum.", AutoSize = true, Font = UiStyle.Small, ForeColor = UiStyle.Muted, Margin = new Padding(1, 0, 0, 0) });
        header.Controls.Add(titleStack, 0, 0);

        var goalPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.LeftToRight, Anchor = AnchorStyles.Right, Padding = new Padding(0, 12, 0, 0) };
        goalPanel.Controls.Add(new Label { Text = "Daily goal · kcal", AutoSize = true, ForeColor = UiStyle.Muted, Margin = new Padding(0, 8, 8, 0) });
        _goal.Value = (decimal)Math.Clamp(_user.CalorieGoal, 1, 100000);
        goalPanel.Controls.Add(_goal);
        var save = UiStyle.Button("Save goal", true);
        save.MinimumSize = new Size(94, 60);
        save.Height = 60;
        save.Click += (_, _) => SaveGoal();
        goalPanel.Controls.Add(save);
        var logout = UiStyle.Button("Logout");
        logout.MinimumSize = new Size(94, 60);
        logout.Height = 60;
        logout.Margin = new Padding(8, 0, 0, 0);
        logout.Click += (_, _) => Logout();
        goalPanel.Controls.Add(logout);
        header.Controls.Add(goalPanel, 1, 0);
        return header;
    }

    /// Has no inputs and gives back three summary cards for total calories, goal, and remaining calories.
    private Control BuildStats()
    {
        var stats = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = UiStyle.Canvas };
        for (var i = 0; i < 3; i++)
            stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F));
        stats.Controls.Add(BuildStatCard("TOTAL CALORIES", _totalValue, "Estimated energy burned · kcal"), 0, 0);
        stats.Controls.Add(BuildStatCard("CALORIE GOAL", _goalValue, "Your current target · kcal"), 1, 0);
        stats.Controls.Add(BuildStatCard("REMAINING", _remainingValue, "Calories left to reach your goal · kcal"), 2, 0);
        return stats;
    }

    /// Takes a caption, value label, and description and gives back one formatted summary card.
    private Control BuildStatCard(string caption, Label value, string description)
    {
        var card = UiStyle.Card();
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(0, 0, 12, 0);
        var stack = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        stack.Controls.Add(new Label { Text = caption, AutoSize = true, Font = new Font("Segoe UI Semibold", 8F), ForeColor = UiStyle.Muted, Margin = new Padding(0, 0, 0, 4) });
        value.AutoSize = true;
        value.Font = new Font("Segoe UI Semibold", 19F);
        value.ForeColor = UiStyle.Ink;
        value.Margin = new Padding(0, 0, 0, 2);
        stack.Controls.Add(value);
        stack.Controls.Add(new Label { Text = description, AutoSize = true, Font = UiStyle.Small, ForeColor = UiStyle.Muted });
        card.Controls.Add(stack);
        return card;
    }

    /// Has no inputs and gives back the entry-card and activity-history layout.
    private Control BuildMainContent()
    {
        var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = UiStyle.Canvas, Padding = new Padding(0, 16, 0, 0) };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 330));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        content.Controls.Add(BuildEntryCard(), 0, 0);
        content.Controls.Add(BuildHistoryCard(), 1, 0);
        return content;
    }

    /// Has no inputs and gives back the activity-entry card with activity and measurement fields.
    private Control BuildEntryCard()
    {
        var card = UiStyle.Card();
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(0, 0, 16, 0);
        var layout = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 1, RowCount = 13 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        for (var i = 0; i < 3; i++)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        }
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(new Label { Text = "Record an activity", AutoSize = true, Font = UiStyle.Section, ForeColor = UiStyle.Ink, Margin = new Padding(0, 0, 0, 14) }, 0, 0);
        layout.Controls.Add(UiStyle.Label("Activity type"), 0, 1);
        _activity.Dock = DockStyle.Fill;
        layout.Controls.Add(_activity, 0, 2);
        for (var i = 0; i < 3; i++)
        {
            _metricLabels[i].AutoSize = true;
            _metricLabels[i].Font = UiStyle.Body;
            _metricLabels[i].ForeColor = UiStyle.Ink;
            _metricLabels[i].Margin = new Padding(0, 10, 0, 5);
            _metrics[i].Dock = DockStyle.Fill;
            layout.Controls.Add(_metricLabels[i], 0, 3 + i * 2);
            layout.Controls.Add(_metrics[i], 0, 4 + i * 2);
        }
        var weightLabel = UiStyle.Label("Body weight (kg)");
        layout.Controls.Add(weightLabel, 0, 9);
        _weight.Dock = DockStyle.Fill;
        layout.Controls.Add(_weight, 0, 10);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.TopDown, Padding = new Padding(0, 14, 0, 0) };
        var add = UiStyle.Button("Record activity", true);
        add.Dock = DockStyle.Top;
        add.Width = 250;
        add.Click += (_, _) => AddActivity();
        actions.Controls.Add(add);
        var note = new Label { Text = "Calories are estimates based on activity intensity and body weight.", AutoSize = true, MaximumSize = new Size(270, 0), Font = UiStyle.Small, ForeColor = UiStyle.Muted, Margin = new Padding(0, 10, 0, 0) };
        actions.Controls.Add(note);
        layout.Controls.Add(actions, 0, 12);
        // Keep weight and action area together in a scrollable content panel on shorter screens.
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        scroll.Controls.Add(layout);
        layout.AutoSize = true;
        layout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        card.Controls.Add(scroll);
        return card;
    }

    /// Has no inputs and gives back the history card containing a newest-first table and CSV export button.
    private Control BuildHistoryCard()
    {
        var card = UiStyle.Card();
        card.Dock = DockStyle.Fill;
        card.Padding = new Padding(16);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var heading = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 3, RowCount = 1, Margin = new Padding(0, 0, 0, 14) };
        heading.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        heading.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        heading.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        heading.Controls.Add(new Label { Text = "Activity history", AutoSize = true, Font = UiStyle.Section, ForeColor = UiStyle.Ink }, 0, 0);
        var newest = new Label { Text = "Newest first", AutoSize = true, Font = UiStyle.Small, ForeColor = UiStyle.Muted, Margin = new Padding(0, 5, 10, 0) };
        heading.Controls.Add(newest, 1, 0);
        var export = UiStyle.Button("Export CSV", false);
        export.MinimumSize = new Size(94, 32);
        export.Height = 32;
        export.Click += (_, _) => ExportCsv();
        heading.Controls.Add(export, 2, 0);
        layout.Controls.Add(heading, 0, 0);

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.AllowUserToResizeRows = false;
        _grid.MultiSelect = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.RowHeadersVisible = false;
        _grid.BackgroundColor = Color.White;
        _grid.BorderStyle = BorderStyle.None;
        _grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        _grid.GridColor = UiStyle.Border;
        _grid.EnableHeadersVisualStyles = false;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(247, 249, 252);
        _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(247, 249, 252);
        _grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = UiStyle.Muted;
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = UiStyle.Muted;
        _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(247, 249, 252);
        _grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = UiStyle.Muted;
        _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 8.5F);
        _grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 7, 8, 7);
        _grid.DefaultCellStyle.Font = UiStyle.Body;
        _grid.DefaultCellStyle.ForeColor = UiStyle.Ink;
        _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(232, 240, 254);
        _grid.DefaultCellStyle.SelectionForeColor = UiStyle.Ink;
        _grid.DefaultCellStyle.Padding = new Padding(8, 6, 8, 6);
        _grid.RowTemplate.Height = 42;
        _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        _grid.Columns.Add("Date", "DATE");
        _grid.Columns.Add("Activity", "ACTIVITY");
        _grid.Columns.Add("Metrics", "ACTIVITY DETAILS");
        _grid.Columns.Add("Calories", "KCAL");
        _grid.Columns["Date"]!.FillWeight = 22;
        _grid.Columns["Activity"]!.FillWeight = 19;
        _grid.Columns["Metrics"]!.FillWeight = 43;
        _grid.Columns["Calories"]!.FillWeight = 16;
        foreach (DataGridViewColumn column in _grid.Columns)
        {
            column.HeaderCell.Style.BackColor = Color.FromArgb(247, 249, 252);
            column.HeaderCell.Style.ForeColor = UiStyle.Muted;
            column.HeaderCell.Style.SelectionBackColor = Color.FromArgb(247, 249, 252);
            column.HeaderCell.Style.SelectionForeColor = UiStyle.Muted;
        }
        layout.Controls.Add(_grid, 0, 1);
        card.Controls.Add(layout);
        return card;
    }

    /// Takes no arguments; reads the selected activity and updates labels, decimal places, and sample defaults for it.
    private void UpdateMetricLabels()
    {
        if (_activity.SelectedItem is not string name) return;
        var sampleThirdMetric = name is ("Swimming" or "Running") ? 100 : 1;
        var sample = ActivityFactory.Create(name, 1, 1, sampleThirdMetric);
        _metricLabels[0].Text = sample.Metric1Name;
        _metricLabels[1].Text = sample.Metric2Name;
        _metricLabels[2].Text = sample.Metric3Name;
        var wholeNumberFields = name switch
        {
            // Whole-number fields prevent fractional values where the measurement has no fractions.
            "Walking" => new[] { true, false, false },
            "Swimming" => new[] { true, false, true },
            "Running" => new[] { false, false, true },
            "Cycling" => new[] { false, false, false },
            "Yoga" => new[] { false, true, true },
            "Strength training" => new[] { false, true, true },
            _ => new[] { false, false, false }
        };
        for (var i = 0; i < _metrics.Length; i++)
            _metrics[i].DecimalPlaces = wholeNumberFields[i] ? 0 : 1;
        switch (name)
        {
            // These defaults are examples, not restrictions; users may replace them.
            case "Walking": SetMetricDefaults(5000, 3, 30); break;
            case "Swimming": SetMetricDefaults(10, 30, 120); break;
            case "Running": SetMetricDefaults(5, 30, 150); break;
            case "Cycling": SetMetricDefaults(10, 30, 18); break;
            case "Yoga": SetMetricDefaults(30, 1, 2); break;
            case "Strength training": SetMetricDefaults(45, 3, 2); break;
        }
    }

    /// Takes three decimal defaults and assigns them to the three activity measurement controls.
    private void SetMetricDefaults(decimal first, decimal second, decimal third)
    {
        _metrics[0].Value = first;
        _metrics[1].Value = second;
        _metrics[2].Value = third;
    }

    /// Takes no arguments, saves the entered calorie goal, refreshes totals, and shows success or warning text.
    private void SaveGoal()
    {
        try
        {
            _fitness.SetGoal(_user, (double)_goal.Value);
            RefreshDashboard();
            MessageBox.Show(this, "Your calorie goal has been saved.", "Goal updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Could not save goal", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    /// Takes no arguments, asks for a CSV destination, exports the history, and reports success or file errors.
    private void ExportCsv()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Export activity history",
            Filter = "CSV files (*.csv)|*.csv",
            DefaultExt = "csv",
            AddExtension = true,
            FileName = $"fitness_history_{_user.Username}_{DateTime.Now:yyyyMMdd}.csv"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            CsvDataStore.ExportActivityHistory(_user, dialog.FileName);
            MessageBox.Show(this, "Activity history exported successfully.", "CSV exported", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            MessageBox.Show(this, ex.Message, "Could not export CSV", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// Takes no arguments and closes the dashboard with OK so the login window can reopen.
    private void Logout()
    {
        DialogResult = DialogResult.OK;
        Close();
    }

    /// Takes no arguments, validates and creates an activity, adds it to the user, refreshes the screen, and shows a warning on failure.
    private void AddActivity()
    {
        try
        {
            var name = (string)_activity.SelectedItem!;
            // Convert all three UI controls once so every metric uses the same numeric type.
            var values = _metrics.Select(m => (double)m.Value).ToArray();
            if (values.Any(v => v <= 0)) throw new ArgumentException("All three activity metrics must be greater than zero.");
            var activity = ActivityFactory.Create(name, values[0], values[1], values[2]);
            var log = _fitness.AddActivity(_user, activity, (double)_weight.Value);
            RefreshDashboard();
            MessageBox.Show(this, $"Recorded {log.ActivityName}. Estimated energy burned: {log.CaloriesBurned:N1} kcal.", "Activity recorded", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or IOException)
        {
            MessageBox.Show(this, ex.Message, "Check your activity details", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// Has no inputs and redraws history rows and calorie summary labels from the current in-memory user.
    private void RefreshDashboard()
    {
        _grid.Rows.Clear();
        foreach (var item in _user.Activities.OrderByDescending(a => a.RecordedAt))
        {
            var metrics = $"{item.Metric1Name}: {item.Metric1Value:N1}; {item.Metric2Name}: {item.Metric2Value:N1}; {item.Metric3Name}: {item.Metric3Value:N1}";
            _grid.Rows.Add(item.RecordedAt.ToString("g"), item.ActivityName, metrics, item.CaloriesBurned.ToString("N1"));
        }
        // Avoid the default blue current-cell highlight on the history header/first column.
        _grid.ClearSelection();
        _grid.CurrentCell = null;
        var total = _fitness.TotalCalories(_user);
        var remaining = Math.Max(0, _user.CalorieGoal - total);
        _totalValue.Text = $"{total:N1} kcal";
        _goalValue.Text = $"{_user.CalorieGoal:N1} kcal";
        _remainingValue.Text = _fitness.GoalAchieved(_user) ? "Goal reached" : $"{remaining:N1} kcal";
    }
}
