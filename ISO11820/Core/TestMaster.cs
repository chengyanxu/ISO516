using ISO11820.Config;
using ISO11820.Models;
using ISO11820.Services;
using MathNet.Numerics;

namespace ISO11820.Core;

public class DataBroadcastEventArgs : EventArgs
{
    public TemperatureSnapshot Snapshot { get; init; } = new();
    public TestState State { get; init; }
    public List<MasterMessage> Messages { get; init; } = new();
    public CurrentTestInfo? CurrentTest { get; init; }
}

public class TestMaster
{
    private static readonly int[] StandardCheckpoints = { 1800, 2100, 2400, 2700, 3000, 3300 };

    private readonly AppSettings _settings;
    private readonly SensorSimulator _simulator;
    private readonly List<double> _tf1History = new();
    private readonly List<(int Second, TemperatureSnapshot Data)> _recordedData = new();
    private readonly Queue<double> _pidQueue = new();

    private TestState _state = TestState.Idle;
    private int _recordingSeconds;
    private int _liveSeconds;
    private int _maxTf1Time, _maxTf2Time, _maxTsTime, _maxTcTime;
    private double _maxTf1, _maxTf2, _maxTs, _maxTc;
    private bool _csvHeaderWritten;
    private StreamWriter? _csvWriter;

    public CurrentTestInfo CurrentTest { get; private set; } = new();
    public TestState State => _state;
    public TemperatureSnapshot LatestSnapshot { get; private set; } = new();
    public double TempDriftPerTenMin { get; private set; }

    public event EventHandler<DataBroadcastEventArgs>? DataBroadcast;

    public TestMaster(AppSettings settings)
    {
        _settings = settings;
        _simulator = new SensorSimulator(settings.Simulation);
    }

    public void SetCurrentTest(CurrentTestInfo test)
    {
        CurrentTest = test;
        ResetRecordingStats();
    }

    public void ClearCurrentTest()
    {
        CurrentTest = new CurrentTestInfo();
        ResetRecordingStats();
        CloseCsv();
    }

    public void StartHeating()
    {
        if (_state != TestState.Idle) return;
        _simulator.Reset();
        _simulator.SetHeatingEnabled(true);
        _liveSeconds = 0;
        TransitionTo(TestState.Preparing, "开始升温，系统升温中");
    }

    public void StopHeating()
    {
        if (_state is not (TestState.Preparing or TestState.Ready or TestState.Complete)) return;
        _simulator.SetHeatingEnabled(false);
        _liveSeconds = 0;
        TransitionTo(TestState.Idle, "停止加热，系统降温中");
    }

    public void StartRecording()
    {
        if (_state != TestState.Ready) return;
        _simulator.IsRecording = true;
        _recordingSeconds = 0;
        _liveSeconds = 0;
        _recordedData.Clear();
        _maxTf1 = _maxTf2 = _maxTs = _maxTc = 0;
        _maxTf1Time = _maxTf2Time = _maxTsTime = _maxTcTime = 0;
        _csvHeaderWritten = false;
        OpenCsv();
        TransitionTo(TestState.Recording, "开始记录，计时开始");
    }

    public void StopRecording(bool manual = true, string? completionMessage = null)
    {
        if (_state != TestState.Recording) return;
        _simulator.IsRecording = false;
        CloseCsv();

        if (_recordingSeconds > 0)
        {
            CurrentTest.TotalTestTime = _recordingSeconds;
            var msg = manual
                ? "用户手动停止记录"
                : completionMessage ?? "满足终止条件，试验结束";
            TransitionTo(TestState.Complete, msg);
        }
        else
        {
            TransitionTo(TestState.Preparing, manual ? "用户手动停止记录" : "记录已停止");
        }
    }

    public void MarkSaved()
    {
        ClearCurrentTest();
        _simulator.IsRecording = false;
        if (_state == TestState.Complete)
            TransitionTo(TestState.Preparing, "试验记录已保存");
    }

    public void UpdateSimulation()
    {
        LatestSnapshot = _simulator.Update(0.8);
        _tf1History.Add(LatestSnapshot.TF1);
        if (_tf1History.Count > 600)
            _tf1History.RemoveAt(0);
        TempDriftPerTenMin = CalculateDrift();
        LatestSnapshot.TempDriftPerTenMin = TempDriftPerTenMin;

        if (_state is TestState.Preparing or TestState.Ready)
        {
            var target = _settings.Simulation.TargetFurnaceTemp;
            var pidOutput = _settings.Hardware.ConstPower + (target - LatestSnapshot.TF1) * 2.5;
            _pidQueue.Enqueue(Math.Clamp(pidOutput, 0, 4095));
        }
        while (_pidQueue.Count > 600)
            _pidQueue.Dequeue();
    }

    public void DoWorkTick()
    {
        var messages = new List<MasterMessage>();

        if (_state == TestState.Recording)
        {
            _recordingSeconds++;
            LatestSnapshot.ElapsedSeconds = _recordingSeconds;
            LatestSnapshot.PlotSeconds = _recordingSeconds;
            _recordedData.Add((_recordingSeconds, CloneSnapshot(LatestSnapshot)));
            WriteCsvRow(_recordingSeconds, LatestSnapshot);
            CheckRecordingTermination(messages);
        }
        else if (_settings.Simulation.EnableSimulation && _state != TestState.Idle)
        {
            _liveSeconds++;
            LatestSnapshot.ElapsedSeconds = _liveSeconds;
            LatestSnapshot.PlotSeconds = _liveSeconds;
        }
        else
        {
            LatestSnapshot.ElapsedSeconds = 0;
            LatestSnapshot.PlotSeconds = 0;
        }

        UpdateStateMachine(messages);
        if (_state == TestState.Recording)
            UpdateMaxValues();

        DataBroadcast?.Invoke(this, new DataBroadcastEventArgs
        {
            Snapshot = LatestSnapshot,
            State = _state,
            Messages = messages,
            CurrentTest = CurrentTest
        });
    }

    public IReadOnlyList<(int Second, TemperatureSnapshot Data)> GetRecordedData() => _recordedData;

    public TemperatureSnapshot GetFinalSnapshot() => CloneSnapshot(LatestSnapshot);

    public (double MaxTf1, double MaxTf2, double MaxTs, double MaxTc,
        int MaxTf1Time, int MaxTf2Time, int MaxTsTime, int MaxTcTime) GetMaxStats() =>
        (_maxTf1, _maxTf2, _maxTs, _maxTc, _maxTf1Time, _maxTf2Time, _maxTsTime, _maxTcTime);

    public (double DeltaTf1, double DeltaTf2, double DeltaTs, double DeltaTc) GetDeltaValues()
    {
        var final = LatestSnapshot;
        var amb = CurrentTest.AmbTemp;
        return (
            final.TF1 - amb,
            final.TF2 - amb,
            final.TS - amb,
            final.TC - amb
        );
    }

    public int GetAverageConstPower()
    {
        if (_pidQueue.Count == 0) return _settings.Hardware.ConstPower;
        return (int)_pidQueue.Average();
    }

    private void UpdateStateMachine(List<MasterMessage> messages)
    {
        switch (_state)
        {
            case TestState.Preparing when _simulator.IsInStableRange() && _simulator.IsStable:
                TransitionTo(TestState.Ready, "温度已稳定，可以开始记录", messages);
                break;
            case TestState.Ready when !_simulator.IsInStableRange():
                TransitionTo(TestState.Preparing, "温度偏离稳定范围，继续升温", messages);
                break;
        }
    }

    private void CheckRecordingTermination(List<MasterMessage> messages)
    {
        if (CurrentTest.DurationMode == DurationMode.Custom)
        {
            if (_recordingSeconds >= CurrentTest.TargetDurationSeconds)
            {
                StopRecording(false, $"记录时间到达 {CurrentTest.TargetDurationSeconds} 秒，试验自动结束");
            }
            return;
        }

        if (_recordingSeconds >= _settings.Test.StandardDurationSeconds)
        {
            StopRecording(false, "记录时间到达 3600 秒，试验自动结束");
            return;
        }

        if (StandardCheckpoints.Contains(_recordingSeconds) &&
            Math.Abs(TempDriftPerTenMin) <= _settings.Test.MaxTemperatureDriftPerTenMinutes)
        {
            StopRecording(false, $"满足终止条件，试验结束（第 {_recordingSeconds / 60} 分钟检查点）");
        }
    }

    private void TransitionTo(TestState newState, string message, List<MasterMessage>? messages = null)
    {
        _state = newState;
        var msg = CreateMessage(message);
        if (messages != null)
            messages.Add(msg);
        else
            DataBroadcast?.Invoke(this, new DataBroadcastEventArgs
            {
                Snapshot = LatestSnapshot,
                State = _state,
                Messages = new List<MasterMessage> { msg },
                CurrentTest = CurrentTest
            });
    }

    private void UpdateMaxValues()
    {
        if (LatestSnapshot.TF1 > _maxTf1) { _maxTf1 = LatestSnapshot.TF1; _maxTf1Time = _recordingSeconds; }
        if (LatestSnapshot.TF2 > _maxTf2) { _maxTf2 = LatestSnapshot.TF2; _maxTf2Time = _recordingSeconds; }
        if (LatestSnapshot.TS > _maxTs) { _maxTs = LatestSnapshot.TS; _maxTsTime = _recordingSeconds; }
        if (LatestSnapshot.TC > _maxTc) { _maxTc = LatestSnapshot.TC; _maxTcTime = _recordingSeconds; }
    }

    private double CalculateDrift()
    {
        if (_tf1History.Count < 2) return 0;
        var xs = Enumerable.Range(0, _tf1History.Count).Select(i => (double)i).ToArray();
        var ys = _tf1History.ToArray();
        var (_, slopePerTick) = Fit.Line(xs, ys);
        return Math.Round(slopePerTick * 600, 2);
    }

    private void OpenCsv()
    {
        if (!CurrentTest.HasActiveTest) return;
        var dir = Path.Combine(
            _settings.FileStorage.TestDataDirectory,
            CurrentTest.ProductId,
            CurrentTest.TestId);
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "sensor_data.csv");
        _csvWriter = new StreamWriter(path, false) { AutoFlush = true };
    }

    private void WriteCsvRow(int second, TemperatureSnapshot s)
    {
        if (_csvWriter == null) return;
        if (!_csvHeaderWritten)
        {
            _csvWriter.WriteLine("Time,Temp1,Temp2,TempSurface,TempCenter,TempCalibration");
            _csvHeaderWritten = true;
        }
        _csvWriter.WriteLine($"{second},{s.TF1:F1},{s.TF2:F1},{s.TS:F1},{s.TC:F1},{s.TCal:F1}");
    }

    private void CloseCsv()
    {
        _csvWriter?.Dispose();
        _csvWriter = null;
    }

    private void ResetRecordingStats()
    {
        _recordingSeconds = 0;
        _liveSeconds = 0;
        _maxTf1 = _maxTf2 = _maxTs = _maxTc = 0;
        _maxTf1Time = _maxTf2Time = _maxTsTime = _maxTcTime = 0;
        _recordedData.Clear();
        CloseCsv();
    }

    private static TemperatureSnapshot CloneSnapshot(TemperatureSnapshot s) => new()
    {
        TF1 = s.TF1, TF2 = s.TF2, TS = s.TS, TC = s.TC, TCal = s.TCal,
        ElapsedSeconds = s.ElapsedSeconds, PlotSeconds = s.PlotSeconds,
        TempDriftPerTenMin = s.TempDriftPerTenMin
    };

    private static MasterMessage CreateMessage(string text) => new()
    {
        Time = DateTime.Now.ToString("HH:mm:ss"),
        Message = text
    };
}
