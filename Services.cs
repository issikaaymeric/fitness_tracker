using System.Security.Cryptography;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace FitnessTracker;

/// Reads and writes the account list as a JSON file on this device.
public sealed class JsonDataStore
{
    // JSON options make the saved file readable, and the path can be replaced for tests.
    private readonly string _path;
    private readonly JsonSerializerOptions _options = new() { WriteIndented = true };

    /// Takes an optional file path and stores it for later load and save operations.
    public JsonDataStore(string? path = null)
    {
        _path = path ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FitnessTracker", "users.json");
    }

    /// Has no required input and gives back saved users, or an empty list when there is no file or damaged JSON throws an explained error.
    public List<UserAccount> LoadUsers()
    {
        try
        {
            if (!File.Exists(_path)) return [];
            return JsonSerializer.Deserialize<List<UserAccount>>(File.ReadAllText(_path), _options) ?? [];
        }
        catch (JsonException)
        {
            // This catch translates a technical JSON parse error into an action the user can understand.
            throw new InvalidOperationException("Saved data is damaged. Check the users.json file in your local FitnessTracker application-data folder.");
        }
    }

    /// Takes the current user list and writes it safely as local JSON; the side effect is replacing the saved file.
    public void SaveUsers(List<UserAccount> users)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var temporary = _path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(users, _options));
        // Replacing only after the temporary file is complete prevents partial JSON when saving.
        File.Move(temporary, _path, true);
    }
}

/// Registers and logs in users, password-safely checks them, and limits repeated failed attempts.
public sealed class AuthenticationService
{
    private readonly JsonDataStore _store;
    private readonly List<UserAccount> _users;
    private const int MaxAttempts = 5;
    private static readonly TimeSpan Lockout = TimeSpan.FromMinutes(1);

    /// Takes a data store, loads existing users, and keeps the in-memory list and store for later operations.
    public AuthenticationService(JsonDataStore store) { _store = store; _users = store.LoadUsers(); }

    /// Takes a username and password, validates and stores a hashed account, and gives back the new user; invalid input throws.
    public UserAccount Register(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username)) throw new ArgumentException("Username is required.");
        if (password is null) throw new ArgumentException("Password is required.");
        username = username.Trim();
        // ^ and $ require the whole value to match; this regex (text pattern) allows only letters and digits.
        if (!Regex.IsMatch(username, "^[A-Za-z0-9]+$"))
            throw new ArgumentException("Username must contain letters and numbers only.");
        if (password.Length != 12 || !password.Any(char.IsLower) || !password.Any(char.IsUpper))
            throw new ArgumentException("Password must be exactly 12 characters and include at least one uppercase and one lowercase letter.");
        if (_users.Any(u => string.Equals(u.Username, username, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("That username is already registered.");

        // A salt is random data added before hashing, so equal passwords do not create equal password hashes.
        var salt = RandomNumberGenerator.GetBytes(16);
        // PBKDF2 performs many SHA-256 hashing rounds to make password guessing slower.
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
        var user = new UserAccount { Username = username, PasswordSalt = Convert.ToBase64String(salt), PasswordHash = Convert.ToBase64String(hash) };
        _users.Add(user);
        Save();
        return user;
    }

    /// Takes a username and password and gives back the matching user, or throws for unknown accounts, lockout, or wrong passwords.
    public UserAccount Login(string username, string password)
    {
        var user = _users.FirstOrDefault(u => string.Equals(u.Username, (username ?? "").Trim(), StringComparison.OrdinalIgnoreCase));
        if (user is null) throw new UnauthorizedAccessException("Invalid username or password.");
        if (user.LockoutUntilUtc is DateTime until && until > DateTime.UtcNow)
            throw new UnauthorizedAccessException($"Account temporarily locked. Try again in {(int)Math.Ceiling((until - DateTime.UtcNow).TotalSeconds)} seconds.");

        if (password is null) password = "";
        // Decode the saved salt and hash so the entered password can be checked without storing it in readable form.
        var salt = Convert.FromBase64String(user.PasswordSalt);
        var expected = Convert.FromBase64String(user.PasswordHash);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, expected.Length);
        if (!CryptographicOperations.FixedTimeEquals(expected, actual))
        {
            user.FailedLoginAttempts++;
            // Repeated failures are reset to a short lockout to slow down guessing attempts.
            if (user.FailedLoginAttempts >= MaxAttempts)
            {
                user.FailedLoginAttempts = 0;
                user.LockoutUntilUtc = DateTime.UtcNow.Add(Lockout);
            }
            Save();
            throw new UnauthorizedAccessException("Invalid username or password.");
        }
        user.FailedLoginAttempts = 0;
        user.LockoutUntilUtc = null;
        Save();
        return user;
    }

    /// Has no inputs and writes the current user list through the data store as a side effect.
    public void Save() => _store.SaveUsers(_users);
}

/// Exports account activity history to a spreadsheet-friendly CSV text file.
public static class CsvDataStore
{
    /// Takes a user and output path, writes a header and newest-first history rows, and throws for invalid or unavailable paths.
    public static void ExportActivityHistory(UserAccount user, string path)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("A CSV file path is required.", nameof(path));

        var lines = new List<string>
        {
            "Username,Recorded At,Activity,Metric 1,Metric 1 Value,Metric 2,Metric 2 Value,Metric 3,Metric 3 Value,Calories (kcal)"
        };

        foreach (var activity in user.Activities.OrderByDescending(a => a.RecordedAt))
        {
            // Each row is joined from CSV fields so dates and values stay in separate spreadsheet columns.
            lines.Add(string.Join(",", new[]
            {
                CsvField(user.Username),
                CsvField(activity.RecordedAt.ToString("O", CultureInfo.InvariantCulture)),
                CsvField(activity.ActivityName),
                CsvField(activity.Metric1Name),
                CsvField(activity.Metric1Value.ToString("N1", CultureInfo.InvariantCulture)),
                CsvField(activity.Metric2Name),
                CsvField(activity.Metric2Value.ToString("N1", CultureInfo.InvariantCulture)),
                CsvField(activity.Metric3Name),
                CsvField(activity.Metric3Value.ToString("N1", CultureInfo.InvariantCulture)),
                CsvField(activity.CaloriesBurned.ToString("N1", CultureInfo.InvariantCulture))
            }));
        }

        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);
        File.WriteAllText(path, string.Join(Environment.NewLine, lines), new UTF8Encoding(false));
    }

    /// Takes one text field and gives back a CSV-safe version, doubling embedded quotes and wrapping commas or line breaks.
    private static string CsvField(string value)
    {
        // NOTE: CSV fields beginning with =, +, -, or @ may be treated as formulas by spreadsheet programs.
        // This exporter does not neutralize those characters, so untrusted names or activity text could be a risk.
        if (value.Contains(',') || value.Contains('"') || value.Contains('\r') || value.Contains('\n'))
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
    }
}

/// Changes calorie goals and adds or totals activity records for a signed-in user.
public sealed class FitnessService(AuthenticationService authentication)
{
    /// Takes a user and new calorie goal, validates it, updates the user, and saves the account list.
    public void SetGoal(UserAccount user, double calories)
    {
        if (!double.IsFinite(calories) || calories <= 0 || calories > 100_000) throw new ArgumentOutOfRangeException(nameof(calories), "Goal must be between 1 and 100,000 calories.");
        user.CalorieGoal = calories;
        authentication.Save();
    }

    /// Takes a user, activity, and body weight, adds a calorie record, saves it, and gives back the new history entry.
    public ActivityLog AddActivity(UserAccount user, FitnessActivity activity, double weightKg)
    {
        if (!double.IsFinite(weightKg) || weightKg < 20 || weightKg > 300) throw new ArgumentOutOfRangeException(nameof(weightKg), "Weight must be between 20 and 300 kg.");
        var log = activity.ToLog(activity.CalculateCalories(weightKg));
        user.Activities.Add(log);
        authentication.Save();
        return log;
    }

    /// Takes a user and gives back the sum of calories in that user's activity history.
    public double TotalCalories(UserAccount user) => user.Activities.Sum(a => a.CaloriesBurned);
    /// Takes a user and gives back true when their activity total meets or passes the calorie goal.
    public bool GoalAchieved(UserAccount user) => TotalCalories(user) >= user.CalorieGoal;
}
