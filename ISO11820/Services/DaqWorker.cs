using ISO11820.Config;
using ISO11820.Core;

namespace ISO11820.Services;

public class DaqWorker : IDisposable
{
    private readonly AppSettings _settings;
    private readonly TestMaster _testMaster;
    private System.Threading.Timer? _daqTimer;
    private System.Threading.Timer? _workTimer;

    public DaqWorker(AppSettings settings, TestMaster testMaster)
    {
        _settings = settings;
        _testMaster = testMaster;
    }

    public void Start()
    {
        _daqTimer = new System.Threading.Timer(_ =>
        {
            if (_settings.Simulation.EnableSimulation)
                _testMaster.UpdateSimulation();
        }, null, 0, 800);

        _workTimer = new System.Threading.Timer(_ => _testMaster.DoWorkTick(), null, 1000, 1000);
    }

    public void Stop()
    {
        _daqTimer?.Dispose();
        _workTimer?.Dispose();
    }

    public void Dispose() => Stop();
}
