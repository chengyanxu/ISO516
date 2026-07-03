using Microsoft.Extensions.Configuration;

namespace ISO11820.Config;

public class AppSettings
{
    public DatabaseSettings Database { get; set; } = new();
    public HardwareSettings Hardware { get; set; } = new();
    public SimulationSettings Simulation { get; set; } = new();
    public FileStorageSettings FileStorage { get; set; } = new();
    public ReportSettings Report { get; set; } = new();
    public TestSettings Test { get; set; } = new();

    public static AppSettings Load()
    {
        var config = new ConfigurationBuilder()
            .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .Build();

        var settings = new AppSettings();
        config.Bind(settings);
        return settings;
    }
}

public class DatabaseSettings
{
    public string Provider { get; set; } = "Sqlite";
    public string SqlitePath { get; set; } = "Data\\ISO11820.db";
}

public class HardwareSettings
{
    public int ConstPower { get; set; } = 2048;
    public double PidTemperature { get; set; } = 750;
    public string SensorProtocol { get; set; } = "ModbusRtu";
}

public class SimulationSettings
{
    public bool EnableSimulation { get; set; } = true;
    public bool SimulateSensors { get; set; } = true;
    public bool SimulatePidController { get; set; } = true;
    public double InitialFurnaceTemp { get; set; } = 720;
    public double TargetFurnaceTemp { get; set; } = 750;
    public double HeatingRatePerSecond { get; set; } = 40;
    public double TempFluctuation { get; set; } = 0.5;
    public double StableThreshold { get; set; } = 3;
    public bool SimulateFlame { get; set; }
}

public class FileStorageSettings
{
    public string BaseDirectory { get; set; } = "D:\\ISO11820";
    public string TestDataDirectory { get; set; } = "D:\\ISO11820\\TestData";
}

public class ReportSettings
{
    public string OutputDirectory { get; set; } = "D:\\ISO11820\\Reports";
    public bool EnablePdfExport { get; set; } = true;
}

public class TestSettings
{
    public double MaxTemperatureDriftPerTenMinutes { get; set; } = 2.0;
    public int StandardDurationSeconds { get; set; } = 3600;
}
