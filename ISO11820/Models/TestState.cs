namespace ISO11820.Models;

public enum TestState
{
    Idle,
    Preparing,
    Ready,
    Recording,
    Complete
}

public enum DurationMode
{
    Standard60Minutes,
    Custom
}

public class MasterMessage
{
    public string Time { get; set; } = "";
    public string Message { get; set; } = "";
}

public class SensorReading
{
    public int SensorId { get; set; }
    public string Name { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public double Value { get; set; }
}

public class CurrentTestInfo
{
    public string ProductId { get; set; } = "";
    public string TestId { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string Operator { get; set; } = "";
    public double AmbTemp { get; set; }
    public double AmbHumi { get; set; }
    public double PreWeight { get; set; }
    public int TotalTestTime { get; set; }
    public string? Flag { get; set; }
    public DurationMode DurationMode { get; set; } = DurationMode.Standard60Minutes;
    public int TargetDurationSeconds { get; set; } = 3600;
    public bool HasActiveTest => !string.IsNullOrEmpty(ProductId) && !string.IsNullOrEmpty(TestId);
    public bool IsCompletedButUnsaved => TotalTestTime > 0 && Flag != "10000000";
}

public class TemperatureSnapshot
{
    public double TF1 { get; set; }
    public double TF2 { get; set; }
    public double TS { get; set; }
    public double TC { get; set; }
    public double TCal { get; set; }
    public int ElapsedSeconds { get; set; }
    public double PlotSeconds { get; set; }
    public double TempDriftPerTenMin { get; set; }
}

public class TestResultData
{
    public double PostWeight { get; set; }
    public bool HasFlame { get; set; }
    public int FlameTime { get; set; }
    public int FlameDuration { get; set; }
    public string Memo { get; set; } = "";
    public string Phenocode { get; set; } = "";
}

public class TestHistoryRow
{
    public string TestId { get; set; } = "";
    public string ProductId { get; set; } = "";
    public string ProductName { get; set; } = "";
    public DateTime TestDate { get; set; }
    public string Operator { get; set; } = "";
    public int TotalTestTime { get; set; }
    public double LostWeightPer { get; set; }
    public double DeltaTf { get; set; }
    public string? Flag { get; set; }
}
