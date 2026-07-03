using ISO11820.Config;
using ISO11820.Models;

namespace ISO11820.Services;

public class SensorSimulator
{
    private readonly SimulationSettings _settings;
    private readonly Random _random = new();
    private double _tf1;
    private double _tf2;
    private double _ts;
    private double _tc;
    private double _tCal;
    private int _stableCounter;
    private bool _heatingEnabled;

    public bool IsStable { get; private set; }
    public bool IsRecording { get; set; }

    public SensorSimulator(SimulationSettings settings)
    {
        _settings = settings;
        Reset();
    }

    public void Reset()
    {
        _tf1 = _settings.InitialFurnaceTemp;
        _tf2 = _settings.InitialFurnaceTemp - 0.5;
        _ts = _tf1 * 0.30;
        _tc = _tf1 * 0.25;
        _tCal = _tf1;
        _stableCounter = 0;
        IsStable = false;
        _heatingEnabled = false;
    }

    public void SetHeatingEnabled(bool enabled) => _heatingEnabled = enabled;

    public TemperatureSnapshot Update(double tickSeconds = 0.8)
    {
        var noise = () => (_random.NextDouble() * 2 - 1) * _settings.TempFluctuation;
        var target = _settings.TargetFurnaceTemp;
        var stableLine = target - _settings.StableThreshold;

        if (!_heatingEnabled)
        {
            _tf1 -= 0.5 * tickSeconds + noise() * 0.1;
            _tf2 -= 0.5 * tickSeconds + noise() * 0.1;
            IsStable = false;
            _stableCounter = 0;
        }
        else if (_tf1 < stableLine)
        {
            var delta = _settings.HeatingRatePerSecond * tickSeconds;
            _tf1 += delta + noise();
            _tf2 += delta + noise();
            IsStable = false;
            _stableCounter = 0;
        }
        else
        {
            _tf1 = target + noise();
            _tf2 = target + noise();
            _stableCounter++;
            IsStable = _stableCounter > 3;
        }

        UpdateSampleTemps(noise);
        _tCal = _tf1 + noise() * 2;

        return new TemperatureSnapshot
        {
            TF1 = Math.Round(_tf1, 1),
            TF2 = Math.Round(_tf2, 1),
            TS = Math.Round(_ts, 1),
            TC = Math.Round(_tc, 1),
            TCal = Math.Round(_tCal, 1)
        };
    }

    public bool IsInStableRange() =>
        _tf1 >= 745 && _tf1 <= 755 && _tf2 >= 745 && _tf2 <= 755;

    private void UpdateSampleTemps(Func<double> noise)
    {
        if (IsRecording)
        {
            var surfaceTarget = Math.Min(_tf1 * 0.95, 800);
            _ts += (surfaceTarget - _ts) * 0.02 + noise();
            var centerTarget = Math.Min(_tf1 * 0.85, 750);
            _tc += (centerTarget - _tc) * 0.01 + noise();
            return;
        }

        var idleSurfaceTarget = _tf1 * 0.30;
        var idleCenterTarget = _tf1 * 0.25;
        _ts += (idleSurfaceTarget - _ts) * 0.035 + noise();
        _tc += (idleCenterTarget - _tc) * 0.028 + noise();
    }
}
