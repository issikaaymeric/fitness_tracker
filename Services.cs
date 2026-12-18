using System.Security.Cryptography;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace FitnessTracker;

public sealed class JsonDataStore
{
    private readonly string _path;
    private readonly JsonSerializerOptions _options = new() { WriteIndented = true };

    public JsonDataStore(string? path = null)
    {
        _path = path ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FitnessTracker", "users.json");
    }

    public List<UserAccount> LoadUsers()
    {
        try
        {
            if (!File.Exists(_path)) return [];
            return JsonSerializer.Deserialize<List<UserAccount>>(File.ReadAllText(_path), _options) ?? [];
        }
        catch (JsonException)
        {
            throw new InvalidOperationException("Saved data is damaged. Check the users.json file in your local FitnessTracker application-data folder.");
        }
    }

    public void SaveUsers(List<UserAccount> users)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var temporary = _path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(users, _options));
        File.Move(temporary, _path, true);
    }
}

public sealed class AuthenticationService
{
    private readonly JsonDataStore _store;
    private readonly List<UserAccount> _users;
    private const int MaxAttempts = 5;
    private static readonly TimeSpan Lockout = TimeSpan.FromMinutes(1);

    public AuthenticationService(JsonDataStore store) { _store = store; _users = store.LoadUsers(); }

    public UserAccount Register(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username)) throw new ArgumentException("Username is required.");
        if (password is null) throw new ArgumentException("Password is required.");
        username = username.Trim();
        if (!Regex.IsMatch(username, "^[A-Za-z0-9]+$"))
            throw new ArgumentException("Username must contain letters and numbers only.");
        if (password.Length != 12 || !password.Any(char.IsLower) || !password.Any(char.IsUpper))
            throw new ArgumentException("Password must be exactly 12 characters and include at least one uppercase and one lowercase letter.");
        if (_users.Any(u => string.Equals(u.Username, username, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("That username is already registered.");

        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
        var user = new UserAccount { Username = username, PasswordSalt = Convert.ToBase64String(salt), PasswordHash = Convert.ToBase64String(hash) };
        _users.Add(user);
        Save();
        return user;
    }

    public UserAccount Login(string username, string password)
    {
        var user = _users.FirstOrDefault(u => string.Equals(u.Username, (username ?? "").Trim(), StringComparison.OrdinalIgnoreCase));
        if (user is null) throw new UnauthorizedAccessException("Invalid username or password.");
        if (user.LockoutUntilUtc is DateTime until && until > DateTime.UtcNow)
            throw new UnauthorizedAccessException($"Account temporarily locked. Try again in {(int)Math.Ceiling((until - DateTime.UtcNow).TotalSeconds)} seconds.");

        if (password is null) password = "";
        var salt = Convert.FromBase64String(user.PasswordSalt);
        var expected = Convert.FromBase64String(user.PasswordHash);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, expected.Length);
        if (!CryptographicOperations.FixedTimeEquals(expected, actual))
        {
            user.FailedLoginAttempts++;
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

    public void Save() => _store.SaveUsers(_users);
}

public static class CsvDataStore
{
    public static void ExportActivityHistory(UserAccount user, string path)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("A CSV file path is required.", nameof(path));

        var lines = new List<string>
        {
            "Username,Recorded At,Activity,Metric 1,Metric 1 Value,Metric 2,Metric 2 Value,Metric 3,Metric 3 Value,Calories (kcal)"
        };

        foreach (var activity in user.Activities.OrderByDescending(a => a.RecordedAt))
        {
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

    private static string CsvField(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\r') || value.Contains('\n'))
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
    }
}

public sealed class FitnessService(AuthenticationService authentication)
{
    public void SetGoal(UserAccount user, double calories)
    {
        if (!double.IsFinite(calories) || calories <= 0 || calories > 100_000) throw new ArgumentOutOfRangeException(nameof(calories), "Goal must be between 1 and 100,000 calories.");
        user.CalorieGoal = calories;
        authentication.Save();
    }

    public ActivityLog AddActivity(UserAccount user, FitnessActivity activity, double weightKg)
    {
        if (!double.IsFinite(weightKg) || weightKg < 20 || weightKg > 300) throw new ArgumentOutOfRangeException(nameof(weightKg), "Weight must be between 20 and 300 kg.");
        var log = activity.ToLog(activity.CalculateCalories(weightKg));
        user.Activities.Add(log);
        authentication.Save();
        return log;
    }

    public double TotalCalories(UserAccount user) => user.Activities.Sum(a => a.CaloriesBurned);
    public bool GoalAchieved(UserAccount user) => TotalCalories(user) >= user.CalorieGoal;
}
