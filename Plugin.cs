using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AIDA64;
using AIDA64.Model;
using AIDA64.Readers;
using Microsoft.Extensions.Logging;
using MoBro.Plugin.Aida64.Extensions;
using MoBro.Plugin.SDK;
using MoBro.Plugin.SDK.Enums;
using MoBro.Plugin.SDK.Exceptions;
using MoBro.Plugin.SDK.Models.Metrics;
using MoBro.Plugin.SDK.Services;

namespace MoBro.Plugin.Aida64;

public class Plugin : IMoBroPlugin, IDisposable
{
  private static readonly TimeSpan InitialDelay = TimeSpan.FromSeconds(2);
  private const int DefaultUpdateFrequencyMs = 1000;
  private const int MaxConsecutiveParsingFailures = 5;
  private const string DependencyKey = "aida64";

  private readonly IMoBroService _service;
  private readonly IMoBroScheduler _scheduler;
  private readonly SharedMemoryReader _sharedMemoryReader;
  private readonly ILogger _logger;

  private readonly int _updateFrequency;
  private readonly TimeSpan _nullValueThreshold;
  private readonly IDictionary<string, MetricValue> _values;
  private readonly Dictionary<string, SensorClassification> _classifications;

  private readonly Lock _lock = new();

  private int _consecutiveParsingFailures;
  private bool _disposed;

  public Plugin(IMoBroService service, IMoBroScheduler scheduler, IMoBroSettings settings, ILogger logger)
  {
    _service = service;
    _scheduler = scheduler;
    _logger = logger;
    _updateFrequency = settings.GetValue("update_frequency", DefaultUpdateFrequencyMs);
    _sharedMemoryReader = new SharedMemoryReader();
    _nullValueThreshold = TimeSpan.FromMilliseconds(_updateFrequency * 2);
    _values = new Dictionary<string, MetricValue>();
    _classifications = new Dictionary<string, SensorClassification>(StringComparer.Ordinal);
  }

  public void Init()
  {
    _scheduler.Interval(Update, TimeSpan.FromMilliseconds(_updateFrequency), InitialDelay);
  }

  private void Update()
  {
    lock (_lock)
    {
      if (_disposed) return;
      UpdateInternal(DateTime.UtcNow);
    }
  }

  private void UpdateInternal(DateTime now)
  {
    List<SensorValue> sensorValues;
    try
    {
      sensorValues = _sharedMemoryReader.Read().ToList();
      _consecutiveParsingFailures = 0;
    }
    catch (SensorValueParsingException e)
    {
      _consecutiveParsingFailures++;
      _logger.LogWarning(e, "Failed to parse sensor values ({Count}/{Max} consecutive failures)",
        _consecutiveParsingFailures, MaxConsecutiveParsingFailures);

      if (_consecutiveParsingFailures >= MaxConsecutiveParsingFailures)
      {
        throw new PluginException("Failed to parse sensor values too many times in a row", e);
      }

      return;
    }

    if (sensorValues.Count == 0)
    {
      _service.SetDependencyStatus(DependencyKey, DependencyStatus.Missing);
      ClearStaleValues(now);
      return;
    }

    _service.SetDependencyStatus(DependencyKey, DependencyStatus.Ok);

    SyncRegisteredMetrics(sensorValues);

    // map and update values
    var metricValues = sensorValues
      .Select(r => r.ToMetricValue(now, _classifications[r.Id]))
      .Where(mv => FlickerFilter(mv, now))
      .ToList();

    metricValues.ForEach(mv => _values[mv.Id] = mv);
    _service.UpdateMetricValues(metricValues);
  }

  /// <summary>
  /// Resets all metrics to no value once their last value is older than the null value threshold.
  /// Used while no sensor values are available (e.g. AIDA64 closed), so metrics do not keep their last value forever.
  /// </summary>
  private void ClearStaleValues(DateTime now)
  {
    var cleared = _values.Values
      .Where(v => v.Value != null && now - v.Timestamp > _nullValueThreshold)
      .Select(v => new MetricValue(v.Id, now, null))
      .ToList();

    if (cleared.Count == 0) return;

    cleared.ForEach(mv => _values[mv.Id] = mv);
    _service.UpdateMetricValues(cleared);
  }

  /// <summary>
  /// Registers metrics for sensors seen for the first time and unregisters those AIDA64 no longer reports.
  /// The classification is cached per sensor id, both to keep the registered metric type consistent with the unit
  /// conversion applied to its values and to avoid re-classifying every sensor on every single update.
  /// </summary>
  private void SyncRegisteredMetrics(List<SensorValue> sensorValues)
  {
    var presentIds = new HashSet<string>(sensorValues.Count, StringComparer.Ordinal);
    List<Metric>? newMetrics = null;

    foreach (var sensorValue in sensorValues)
    {
      if (!presentIds.Add(sensorValue.Id)) continue;
      if (_classifications.ContainsKey(sensorValue.Id)) continue;

      var classification = sensorValue.Classify();
      _classifications[sensorValue.Id] = classification;
      (newMetrics ??= []).Add(sensorValue.ToMetric(classification));
    }

    if (newMetrics != null)
    {
      _service.Register(newMetrics);
    }

    // ids are only ever added above, so a mismatch means AIDA64 stopped reporting one or more sensors
    if (_classifications.Count == presentIds.Count) return;

    var removedIds = _classifications.Keys.Where(id => !presentIds.Contains(id)).ToList();
    foreach (var id in removedIds)
    {
      _classifications.Remove(id);
      _values.Remove(id);
    }

    _service.Unregister(removedIds);
  }

  private bool FlickerFilter(in MetricValue newVal, DateTime now)
  {
    // filter out 'null' values in case the existing non-null value is not older than a given threshold
    // this is to avoid 'flickering' of metric values in case the value is not available for short periods
    return newVal.Value != null
           || !_values.TryGetValue(newVal.Id, out var currValue)
           || currValue.Value == null
           || now - currValue.Timestamp > _nullValueThreshold;
  }

  public void Dispose()
  {
    // wait for a running update to finish, as it might still be using the shared memory reader
    lock (_lock)
    {
      if (_disposed) return;
      _disposed = true;
      _sharedMemoryReader.Dispose();
    }
  }
}