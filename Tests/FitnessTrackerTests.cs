using FitnessTracker;
using Xunit;

namespace FitnessTracker.Tests;

/// Checks that activity creation, calorie estimates, and invalid inputs behave as intended.
public sealed class ActivityTests
{
    /// Has no inputs and verifies the factory creates all six supported activity names.
    [Fact]
    public void FactoryCreatesAllSixSupportedActivities()
    {
        Assert.Equal(6, ActivityFactory.Names.Length);
        foreach (var name in ActivityFactory.Names)
            Assert.Equal(name, ActivityFactory.Create(name, 10, 30, name is "Yoga" or "Strength training" ? 2 : name is "Running" or "Swimming" ? 120 : 18).Name);
    }

    [Theory]
    [InlineData("Walking", 5000, 3, 30)]
    [InlineData("Swimming", 10, 30, 120)]
    [InlineData("Running", 5, 30, 150)]
    [InlineData("Cycling", 10, 30, 18)]
    [InlineData("Yoga", 30, 1, 2)]
    [InlineData("Strength training", 45, 3, 2)]
    /// Takes example name and metric values and verifies every factory result gives a positive calorie estimate.
    public void EveryActivityProducesPositiveCalorieEstimate(string name, double a, double b, double c)
    {
        var activity = ActivityFactory.Create(name, a, b, c);
        Assert.True(activity.CalculateCalories(75) > 0);
    }

    /// Has no inputs and verifies brisk walking gets a higher estimate than slow walking.
    [Fact]
    public void WalkingUsesDistanceAndDurationForIntensity()
    {
        var brisk = ActivityFactory.Create("Walking", 5000, 5, 30);
        var slow = ActivityFactory.Create("Walking", 5000, 2, 30);
        Assert.True(brisk.CalculateCalories(75) > slow.CalculateCalories(75));
    }

    [Theory]
    [InlineData("Running", 5, 30, 0)]
    [InlineData("Swimming", 10, 30, 250)]
    [InlineData("Yoga", 30, 1, 4)]
    [InlineData("Strength training", 30, 2, 1.5)]
    [InlineData("Walking", 0, 3, 30)]
    /// Takes invalid example metrics and verifies the activity factory rejects each one.
    public void FactoryRejectsInvalidMetrics(string name, double a, double b, double c)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ActivityFactory.Create(name, a, b, c));
    }

    /// Has no inputs and verifies an unrecognized activity name is rejected.
    [Fact]
    public void FactoryRejectsUnknownActivity()
    {
        Assert.Throws<ArgumentException>(() => ActivityFactory.Create("Rowing", 10, 30, 2));
    }
}

/// Checks registration, login, lockout, persistence, and test cleanup for authentication behavior.
public sealed class AuthenticationTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "FitnessTrackerTests", Guid.NewGuid().ToString("N"));
    private readonly JsonDataStore _store;
    private readonly AuthenticationService _auth;

    /// Creates a private temporary JSON store and authentication service for this test instance.
    public AuthenticationTests()
    {
        Directory.CreateDirectory(_directory);
        _store = new JsonDataStore(Path.Combine(_directory, "users.json"));
        _auth = new AuthenticationService(_store);
    }

    [Fact]
    /// Has no inputs and verifies valid registration stores a username and one-way password values, not plain text.
    public void RegistrationAcceptsValidCredentialsAndStoresHashNotPlaintext()
    {
        var user = _auth.Register("TestUser9", "StrongPass12");
        Assert.Equal("TestUser9", user.Username);
        Assert.NotEqual("StrongPass12", user.PasswordHash);
        Assert.NotEmpty(user.PasswordSalt);
        Assert.Equal(user.PasswordHash, Convert.ToBase64String(Convert.FromBase64String(user.PasswordHash)));
    }

    [Theory]
    [InlineData("invalid name", "StrongPass12")]
    [InlineData("user", "short")]
    [InlineData("user", "alllowercase")]
    [InlineData("user", "ALLUPPERCASE")]
    /// Takes invalid credentials and verifies registration rejects them.
    public void RegistrationRejectsInvalidCredentials(string username, string password)
    {
        Assert.Throws<ArgumentException>(() => _auth.Register(username, password));
    }

    [Fact]
    /// Has no inputs and verifies duplicate names are rejected even when letter casing differs.
    public void RegistrationRejectsDuplicateUsernameIgnoringCase()
    {
        _auth.Register("Runner1", "StrongPass12");
        Assert.Throws<ArgumentException>(() => _auth.Register("runner1", "StrongPass12"));
    }

    [Fact]
    /// Has no inputs and verifies a correct login succeeds and clears earlier failed-attempt counts.
    public void LoginSucceedsAndResetsFailedAttempts()
    {
        _auth.Register("Runner1", "StrongPass12");
        Assert.Throws<UnauthorizedAccessException>(() => _auth.Login("Runner1", "WrongPass12"));
        var user = _auth.Login("Runner1", "StrongPass12");
        Assert.Equal("Runner1", user.Username);
        Assert.Equal(0, user.FailedLoginAttempts);
    }

    [Fact]
    /// Has no inputs and verifies five wrong passwords trigger a temporary account lockout.
    public void FiveFailedAttemptsCauseTemporaryLockout()
    {
        _auth.Register("Runner1", "StrongPass12");
        for (var i = 0; i < 5; i++)
            Assert.Throws<UnauthorizedAccessException>(() => _auth.Login("Runner1", "WrongPass12"));
        Assert.Throws<UnauthorizedAccessException>(() => _auth.Login("Runner1", "StrongPass12"));
    }

    [Fact]
    /// Has no inputs and verifies a newly loaded store can find and log in to a previously saved account.
    public void AccountsPersistAcrossStoreInstances()
    {
        _auth.Register("Runner1", "StrongPass12");
        var reloaded = new AuthenticationService(new JsonDataStore(Path.Combine(_directory, "users.json")));
        Assert.Equal("Runner1", reloaded.Login("Runner1", "StrongPass12").Username);
    }

    /// Has no inputs and removes this test instance's temporary directory as cleanup.
    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
    }
}

/// Checks calorie goals, activity totals, persistence calls, and invalid fitness values.
public sealed class FitnessServiceTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "FitnessTrackerTests", Guid.NewGuid().ToString("N"));

    [Fact]
    /// Has no inputs and verifies goals, added activities, totals, goal achievement, and invalid values.
    public void GoalAndActivityTotalsAreCalculatedAndPersisted()
    {
        Directory.CreateDirectory(_directory);
        var auth = new AuthenticationService(new JsonDataStore(Path.Combine(_directory, "users.json")));
        var user = auth.Register("GoalUser", "StrongPass12");
        var fitness = new FitnessService(auth);
        fitness.SetGoal(user, 100);
        var entry = fitness.AddActivity(user, ActivityFactory.Create("Cycling", 10, 30, 18), 75);
        Assert.True(entry.CaloriesBurned > 0);
        Assert.Equal(entry.CaloriesBurned, fitness.TotalCalories(user));
        Assert.Equal(user.CalorieGoal <= entry.CaloriesBurned, fitness.GoalAchieved(user));
        Assert.Throws<ArgumentOutOfRangeException>(() => fitness.SetGoal(user, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => fitness.AddActivity(user, ActivityFactory.Create("Yoga", 30, 1, 2), 10));
    }

    /// Has no inputs and removes this test instance's temporary directory as cleanup.
    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
    }
}

/// Checks CSV export headers, data, and escaping of commas and quotes.
public sealed class CsvDataStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "FitnessTrackerCsvTests", Guid.NewGuid().ToString("N"));

    [Fact]
    /// Has no inputs and verifies exported CSV includes the header, username, activity, and calorie data.
    public void ExportActivityHistoryWritesCsvHeadersAndActivityData()
    {
        Directory.CreateDirectory(_directory);
        var path = Path.Combine(_directory, "history.csv");
        var user = new UserAccount { Username = "CSVUser" };
        user.Activities.Add(new ActivityLog
        {
            ActivityName = "Walking",
            Metric1Name = "Steps (count)",
            Metric1Value = 5000,
            Metric2Name = "Distance (km)",
            Metric2Value = 3,
            Metric3Name = "Duration (min)",
            Metric3Value = 30,
            CaloriesBurned = 169.3,
            RecordedAt = new DateTime(2026, 12, 18, 12, 0, 0)
        });

        CsvDataStore.ExportActivityHistory(user, path);

        var csv = File.ReadAllText(path);
        Assert.Contains("Username,Recorded At,Activity", csv);
        Assert.Contains("CSVUser", csv);
        Assert.Contains("Walking", csv);
        Assert.Contains("169.3", csv);
    }

    [Fact]
    /// Has no inputs and verifies CSV output wraps and escapes commas and quotation marks.
    public void ExportActivityHistoryEscapesCommasAndQuotes()
    {
        Directory.CreateDirectory(_directory);
        var path = Path.Combine(_directory, "escaped.csv");
        var user = new UserAccount { Username = "CSV, \"User\"" };
        user.Activities.Add(new ActivityLog { ActivityName = "Walking, test", Metric1Name = "A \"quote\"" });

        CsvDataStore.ExportActivityHistory(user, path);

        var csv = File.ReadAllText(path);
        Assert.Contains("\"CSV, \"\"User\"\"\"", csv);
        Assert.Contains("\"Walking, test\"", csv);
        Assert.Contains("\"A \"\"quote\"\"\"", csv);
    }

    /// Has no inputs and removes this test instance's temporary directory as cleanup.
    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
    }
}
