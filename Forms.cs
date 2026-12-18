namespace FitnessTracker;

internal sealed class LoginForm : Form
{
    private readonly AuthenticationService _authentication;
    private readonly TextBox _username = new() { Width = 220 };
    private readonly TextBox _password = new() { Width = 220, UseSystemPasswordChar = true };

    public LoginForm(AuthenticationService authentication)
    {
        _authentication = authentication;
        Text = "Fitness Tracker - Sign in";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        ClientSize = new Size(390, 230);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24), ColumnCount = 2, RowCount = 4 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 105));
        layout.Controls.Add(new Label { Text = "Username", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        layout.Controls.Add(_username, 1, 0);
        layout.Controls.Add(new Label { Text = "Password", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
        layout.Controls.Add(_password, 1, 1);
        var login = new Button { Text = "Log in", Width = 100 };
        login.Click += (_, _) => SignIn();
        var register = new Button { Text = "Create account", Width = 130 };
        register.Click += (_, _) => CreateAccount();
        var buttons = new FlowLayoutPanel { AutoSize = true };
        buttons.Controls.Add(login);
        buttons.Controls.Add(register);
        layout.Controls.Add(buttons, 1, 2);
        var note = new Label { Text = "Your account and activity history are saved locally.", AutoSize = true, ForeColor = Color.DimGray };
        layout.Controls.Add(note, 0, 3);
        layout.SetColumnSpan(note, 2);
        Controls.Add(layout);
        AcceptButton = login;
    }

    private void SignIn()
    {
        try
        {
            var user = _authentication.Login(_username.Text, _password.Text);
            Hide();
            using var dashboard = new DashboardForm(user, _authentication);
            dashboard.ShowDialog(this);
            Close();
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or InvalidOperationException)
        {
            MessageBox.Show(ex.Message, "Sign-in failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void CreateAccount()
    {
        using var form = new RegisterForm(_authentication);
        if (form.ShowDialog(this) == DialogResult.OK) _username.Text = form.CreatedUsername;
    }
}

internal sealed class RegisterForm : Form
{
    private readonly AuthenticationService _authentication;
    private readonly TextBox _username = new() { Width = 230 };
    private readonly TextBox _password = new() { Width = 230, UseSystemPasswordChar = true };
    public string CreatedUsername { get; private set; } = "";

    public RegisterForm(AuthenticationService authentication)
    {
        _authentication = authentication;
        Text = "Create account";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        ClientSize = new Size(420, 220);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20), ColumnCount = 2, RowCount = 4 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        layout.Controls.Add(new Label { Text = "Username", AutoSize = true }, 0, 0);
        layout.Controls.Add(_username, 1, 0);
        layout.Controls.Add(new Label { Text = "Password", AutoSize = true }, 0, 1);
        layout.Controls.Add(_password, 1, 1);
        var help = new Label { Text = "Password must be exactly 12 characters, with at least one uppercase and one lowercase letter.", AutoSize = true, MaximumSize = new Size(350, 0) };
        layout.Controls.Add(help, 0, 2);
        layout.SetColumnSpan(help, 2);
        var create = new Button { Text = "Register", Width = 100 };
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
                MessageBox.Show(ex.Message, "Registration failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };
        layout.Controls.Add(create, 1, 3);
        Controls.Add(layout);
    }
}

internal sealed class DashboardForm : Form
{
    private readonly UserAccount _user;
    private readonly FitnessService _fitness;
    private readonly ComboBox _activity = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
    private readonly Label[] _metricLabels = [new(), new(), new()];
    private readonly NumericUpDown[] _metrics = new NumericUpDown[3];
    private readonly NumericUpDown _weight = new() { Minimum = 20, Maximum = 300, DecimalPlaces = 1, Value = 75, Width = 100 };
    private readonly NumericUpDown _goal = new() { Minimum = 1, Maximum = 100000, Width = 120, Value = 300 };
    private readonly Label _summary = new() { AutoSize = true, Font = new Font("Segoe UI", 11, FontStyle.Bold) };
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, RowHeadersVisible = false };

    public DashboardForm(UserAccount user, AuthenticationService authentication)
    {
        _user = user;
        _fitness = new FitnessService(authentication);
        Text = $"Fitness Tracker - {_user.Username}";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(850, 580);
        Size = new Size(1050, 700);

        for (var i = 0; i < 3; i++)
            _metrics[i] = new NumericUpDown { DecimalPlaces = 1, Minimum = 0, Maximum = 1000000, Width = 115, Increment = 1 };

        _activity.Items.AddRange(ActivityFactory.Names);
        _activity.SelectedIndexChanged += (_, _) => UpdateMetricLabels();
        _activity.SelectedIndex = 0;

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(18), RowCount = 4, ColumnCount = 1 };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var header = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
        header.Controls.Add(new Label { Text = $"Welcome, {_user.Username}", AutoSize = true, Font = new Font("Segoe UI", 16, FontStyle.Bold), Margin = new Padding(0, 4, 24, 8) });
        header.Controls.Add(new Label { Text = "Calorie goal (kcal):", AutoSize = true, Margin = new Padding(0, 12, 4, 0) });
        _goal.Value = (decimal)Math.Clamp(_user.CalorieGoal, 1, 100000);
        header.Controls.Add(_goal);
        var saveGoal = new Button { Text = "Save goal", AutoSize = true };
        saveGoal.Click += (_, _) => SaveGoal();
        header.Controls.Add(saveGoal);
        root.Controls.Add(header, 0, 0);

        var entry = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Padding = new Padding(0, 12, 0, 12) };
        entry.Controls.Add(new Label { Text = "Activity", AutoSize = true, Margin = new Padding(0, 8, 4, 0) });
        entry.Controls.Add(_activity);
        for (var i = 0; i < 3; i++)
        {
            var group = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, Margin = new Padding(10, 0, 2, 0) };
            group.Controls.Add(_metricLabels[i]);
            group.Controls.Add(_metrics[i]);
            entry.Controls.Add(group);
        }
        var weightGroup = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, Margin = new Padding(10, 0, 2, 0) };
        weightGroup.Controls.Add(new Label { Text = "Weight (kg)", AutoSize = true });
        weightGroup.Controls.Add(_weight);
        entry.Controls.Add(weightGroup);
        var add = new Button { Text = "Record activity", Height = 36, AutoSize = true, Margin = new Padding(8, 14, 0, 0) };
        add.Click += (_, _) => AddActivity();
        entry.Controls.Add(add);
        root.Controls.Add(entry, 0, 1);

        _grid.Columns.Add("Date", "Date");
        _grid.Columns.Add("Activity", "Activity");
        _grid.Columns.Add("Metrics", "Metrics");
        _grid.Columns.Add("Calories", "Calories burned (kcal)");
        root.Controls.Add(_grid, 0, 2);
        root.Controls.Add(_summary, 0, 3);
        Controls.Add(root);
        RefreshDashboard();
    }

    private void UpdateMetricLabels()
    {
        if (_activity.SelectedItem is not string name) return;
        // Use valid representative values because the factory validates heart rate and intensity.
        var sampleThirdMetric = name is ("Swimming" or "Running") ? 100 : 1;
        var sample = ActivityFactory.Create(name, 1, 1, sampleThirdMetric);
        _metricLabels[0].Text = sample.Metric1Name;
        _metricLabels[1].Text = sample.Metric2Name;
        _metricLabels[2].Text = sample.Metric3Name;
        // Count, heart-rate, and intensity inputs are whole-number values.
        var wholeNumberFields = name switch
        {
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
            case "Walking": SetMetricDefaults(5000, 3, 30); break;
            case "Swimming": SetMetricDefaults(10, 30, 120); break;
            case "Running": SetMetricDefaults(5, 30, 150); break;
            case "Cycling": SetMetricDefaults(10, 30, 18); break;
            case "Yoga": SetMetricDefaults(30, 1, 2); break;
            case "Strength training": SetMetricDefaults(45, 3, 2); break;
        }
    }

    private void SetMetricDefaults(decimal first, decimal second, decimal third)
    {
        _metrics[0].Value = first;
        _metrics[1].Value = second;
        _metrics[2].Value = third;
    }

    private void SaveGoal()
    {
        try
        {
            _fitness.SetGoal(_user, (double)_goal.Value);
            RefreshDashboard();
            MessageBox.Show("Your calorie goal has been saved.", "Goal updated");
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Could not save goal"); }
    }

    private void AddActivity()
    {
        try
        {
            var name = (string)_activity.SelectedItem!;
            var values = _metrics.Select(m => (double)m.Value).ToArray();
            if (values.Any(v => v <= 0)) throw new ArgumentException("All three activity metrics must be greater than zero.");
            if ((name is "Yoga" or "Strength training") && values[2] > 3)
                throw new ArgumentException("Intensity must be between 1 and 3.");
            var activity = ActivityFactory.Create(name, values[0], values[1], values[2]);
            var log = _fitness.AddActivity(_user, activity, (double)_weight.Value);
            RefreshDashboard();
            MessageBox.Show($"Recorded {log.ActivityName}: {log.CaloriesBurned:N1} estimated calories burned.", "Activity recorded");
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or IOException)
        {
            MessageBox.Show(ex.Message, "Invalid activity", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void RefreshDashboard()
    {
        _grid.Rows.Clear();
        foreach (var item in _user.Activities.OrderByDescending(a => a.RecordedAt))
        {
            var metrics = $"{item.Metric1Name}: {item.Metric1Value:N1}; {item.Metric2Name}: {item.Metric2Value:N1}; {item.Metric3Name}: {item.Metric3Value:N1}";
            _grid.Rows.Add(item.RecordedAt.ToString("g"), item.ActivityName, metrics, item.CaloriesBurned.ToString("N1"));
        }
        var total = _fitness.TotalCalories(_user);
        _summary.Text = $"Total calories burned: {total:N1} kcal   |   Goal: {_user.CalorieGoal:N1} kcal   |   {(_fitness.GoalAchieved(_user) ? "Goal achieved!" : $"Remaining: {Math.Max(0, _user.CalorieGoal - total):N1} kcal")}";
    }
}
