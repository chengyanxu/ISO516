using ISO11820.Config;
using ISO11820.Core;
using ISO11820.Services;

namespace ISO11820.Global;

public sealed class AppContext
{
    private static AppContext? _instance;
    public static AppContext Instance => _instance ??= new AppContext();

    public AppSettings Settings { get; private set; } = null!;
    public DbHelper Db { get; private set; } = null!;
    public TestMaster TestMaster { get; private set; } = null!;
    public DaqWorker DaqWorker { get; private set; } = null!;
    public ExportService ExportService { get; private set; } = null!;

    public string CurrentUserId { get; set; } = "";
    public string CurrentUsername { get; set; } = "";
    public string CurrentUserType { get; set; } = "";

    public void Initialize()
    {
        Settings = AppSettings.Load();

        var dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Settings.Database.SqlitePath);
        var dbDir = Path.GetDirectoryName(dbPath);
        if (!string.IsNullOrEmpty(dbDir))
            Directory.CreateDirectory(dbDir);

        Db = new DbHelper(dbPath);
        Db.InitializeDatabase();

        TestMaster = new TestMaster(Settings);
        DaqWorker = new DaqWorker(Settings, TestMaster);
        //测试11
        ExportService = new ExportService(Settings, Db);

        Directory.CreateDirectory(Settings.FileStorage.BaseDirectory);
        Directory.CreateDirectory(Settings.FileStorage.TestDataDirectory);
        Directory.CreateDirectory(Settings.Report.OutputDirectory);
    }
}

