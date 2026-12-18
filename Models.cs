namespace FitnessTracker;

/// Stores one person's login details, daily calorie goal, and activity history.
public sealed class UserAccount
{
    // The empty strings and list keep new accounts usable before data has been entered or loaded.
    public string Username { get; set; } = "";
    public string PasswordSalt { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public double CalorieGoal { get; set; } = 300;
    public int FailedLoginAttempts { get; set; }
    public DateTime? LockoutUntilUtc { get; set; }
    public List<ActivityLog> Activities { get; set; } = [];
}

public sealed class ActivityLog
{
    // The first two metrics describe what was recorded (for example, steps and distance).
    public string ActivityName { get; set; } = "";
    public string Metric1Name { get; set; } = "";
    public double Metric1Value { get; set; }
    public string Metric2Name { get; set; } = "";
    public double Metric2Value { get; set; }
    public string Metric3Name { get; set; } = "";
    public double Metric3Value { get; set; }
    public double CaloriesBurned { get; set; }
    public DateTime RecordedAt { get; set; } = DateTime.Now;
}

/// Defines an activity with three measurements and shared calorie-estimate behavior.
public abstract class FitnessActivity
{
    /// Takes three activity measurements and stores them for later calorie estimates and records.
    protected FitnessActivity(double metric1, double metric2, double metric3)
    {
        Metric1 = metric1; Metric2 = metric2; Metric3 = metric3;
    }
    public double Metric1 { get; }
    public double Metric2 { get; }
    public double Metric3 { get; }
    public abstract string Name { get; }
    public abstract string Metric1Name { get; }
    public abstract string Metric2Name { get; }
    public abstract string Metric3Name { get; }
    protected abstract double MetValue { get; }
    protected abstract double DurationHours { get; }

    // MET is a common effort scale: higher MET values mean harder activity.
    /// Takes body weight in kilograms and gives estimated calories; rejects zero or negative duration and weight.
    public double CalculateCalories(double weightKg)
    {
        if (weightKg <= 0) throw new ArgumentOutOfRangeException(nameof(weightKg));
        if (DurationHours <= 0) throw new ArgumentOutOfRangeException(nameof(DurationHours));
        var durationMinutes = DurationHours * 60.0;
        var caloriesPerMinute = MetValue * 3.5 * weightKg / 200.0;
        return Math.Round(caloriesPerMinute * durationMinutes, 1);
    }

    /// Takes an estimated calorie count and turns this activity into a saved history entry.
    public ActivityLog ToLog(double calories) => new()
    {
        ActivityName = Name, Metric1Name = Metric1Name, Metric1Value = Metric1,
        Metric2Name = Metric2Name, Metric2Value = Metric2,
        Metric3Name = Metric3Name, Metric3Value = Metric3,
        CaloriesBurned = calories, RecordedAt = DateTime.Now
    };
}

/// Represents walking and supplies walking names and its duration and effort level.
public sealed class Walking(double steps, double distanceKm, double minutes) : FitnessActivity(steps, distanceKm, minutes)
{
    public override string Name => "Walking";
    public override string Metric1Name => "Steps (count)";
    public override string Metric2Name => "Distance (km)";
    public override string Metric3Name => "Duration (min)";
    protected override double DurationHours => Metric3 / 60.0;
    protected override double MetValue
    {
        // Slower walking has a lower effort value than faster walking.
        get { var speed = Metric2 / DurationHours; return speed < 3 ? 2.5 : speed < 5 ? 3.3 : speed < 6.5 ? 4.3 : 5.0; }
    }
}

/// Represents swimming and uses laps, minutes, and heart rate for calorie estimates.
public sealed class Swimming(double laps, double minutes, double averageHeartRate) : FitnessActivity(laps, minutes, averageHeartRate)
{
    public override string Name => "Swimming";
    public override string Metric1Name => "Laps (count)";
    public override string Metric2Name => "Duration (min)";
    public override string Metric3Name => "Average heart rate (bpm)";
    protected override double DurationHours => Metric2 / 60.0;
    // Higher heart rate moves swimming into a more intense effort category.
    protected override double MetValue => Metric3 < 100 ? 5.8 : Metric3 < 140 ? 7.0 : 9.8;
}

/// Represents running and chooses effort from distance, duration, and heart rate.
public sealed class Running(double distanceKm, double minutes, double averageHeartRate) : FitnessActivity(distanceKm, minutes, averageHeartRate)
{
    public override string Name => "Running";
    public override string Metric1Name => "Distance (km)";
    public override string Metric2Name => "Duration (min)";
    public override string Metric3Name => "Average heart rate (bpm)";
    protected override double DurationHours => Metric2 / 60.0;
    protected override double MetValue
    {
        // Running speed estimates effort; faster speeds receive higher MET values.
        get { var speed = Metric1 / DurationHours; return speed < 6 ? 6.0 : speed < 9 ? 8.3 : speed < 12 ? 10.5 : 12.8; }
    }
}

/// Represents cycling and chooses effort from speed and duration.
public sealed class Cycling(double distanceKm, double minutes, double averageSpeedKmh) : FitnessActivity(distanceKm, minutes, averageSpeedKmh)
{
    public override string Name => "Cycling";
    public override string Metric1Name => "Distance (km)";
    public override string Metric2Name => "Duration (min)";
    public override string Metric3Name => "Average speed (km/h)";
    protected override double DurationHours => Metric2 / 60.0;
    // Average speed places cycling into one of four effort categories.
    protected override double MetValue => Metric3 < 16 ? 4.0 : Metric3 < 20 ? 6.8 : Metric3 < 25 ? 8.0 : 10.0;
}

/// Represents yoga and converts minutes, sessions, and intensity into an effort estimate.
public sealed class Yoga(double minutes, double sessions, double intensityLevel) : FitnessActivity(minutes, sessions, intensityLevel)
{
    public override string Name => "Yoga";
    public override string Metric1Name => "Duration (min)";
    public override string Metric2Name => "Sessions (count)";
    public override string Metric3Name => "Intensity level (1–3)";
    protected override double DurationHours => Metric1 / 60.0;
    // Whole-number intensity levels 1 through 3 map to increasing effort.
    protected override double MetValue => Metric3 <= 1 ? 2.3 : Metric3 <= 2 ? 3.0 : 4.0;
}

/// Represents strength training and uses duration, set count, and intensity.
public sealed class StrengthTraining(double minutes, double sets, double intensityLevel) : FitnessActivity(minutes, sets, intensityLevel)
{
    public override string Name => "Strength training";
    public override string Metric1Name => "Duration (min)";
    public override string Metric2Name => "Sets (count)";
    public override string Metric3Name => "Intensity level (1–3)";
    protected override double DurationHours => Metric1 / 60.0;
    // Whole-number intensity levels 1 through 3 map to increasing effort.
    protected override double MetValue => Metric3 <= 1 ? 3.5 : Metric3 <= 2 ? 5.0 : 6.0;
}

/// Provides the supported activity names and creates the matching activity object.
public static class ActivityFactory
{
    // Keeping names here gives forms and tests one shared list of valid choices.
    public static string[] Names => ["Walking", "Swimming", "Running", "Cycling", "Yoga", "Strength training"];
    /// Takes an activity name and three positive metrics, validates them, and gives back a matching activity or throws for invalid input.
    public static FitnessActivity Create(string name, double a, double b, double c)
    {
        // Reject values that cannot represent a useful measurement, including infinity or NaN.
        if (!double.IsFinite(a) || !double.IsFinite(b) || !double.IsFinite(c) || a <= 0 || b <= 0 || c <= 0)
            throw new ArgumentOutOfRangeException(nameof(a), "All three activity metrics must be finite values greater than zero.");

        if (name is ("Swimming" or "Running") && (c < 30 || c > 220))
            throw new ArgumentOutOfRangeException(nameof(c), "Average heart rate must be between 30 and 220 bpm.");
        if (name is ("Yoga" or "Strength training") && (c < 1 || c > 3 || c != Math.Truncate(c)))
            throw new ArgumentOutOfRangeException(nameof(c), "Intensity must be a whole number from 1 to 3.");

        return name switch
        {
            "Walking" => new Walking(a, b, c),
            "Swimming" => new Swimming(a, b, c),
            "Running" => new Running(a, b, c),
            "Cycling" => new Cycling(a, b, c),
            "Yoga" => new Yoga(a, b, c),
            "Strength training" => new StrengthTraining(a, b, c),
            _ => throw new ArgumentException("Select a valid activity.", nameof(name))
        };
    }
}
