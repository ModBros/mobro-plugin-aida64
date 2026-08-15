using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AIDA64.Model;
using MoBro.Plugin.SDK.Builders;
using MoBro.Plugin.SDK.Enums;
using MoBro.Plugin.SDK.Models.Metrics;

namespace MoBro.Plugin.Aida64.Extensions;

internal static class SensorValueExtensions
{
  // categories
  private static readonly string[] ProcessorLabels = ["cpu", "processor"];
  private static readonly string[] GraphicsLabels = ["gpu", "video"];
  private static readonly string[] MemoryLabels = ["memory", "dimm", "ram", "ddr"];
  private static readonly string[] StorageLabels = ["drive", "disk", "hdd", "ssd", "nvme"];
  private static readonly string[] BatteryLabels = ["battery"];
  private static readonly string[] NetworkLabels = ["nic"];

  private static readonly string[] MotherboardLabels =
    ["motherboard", "mainboard", "chipset", "vrm", "soc", "asus", "msi", "gigabyte", "asrock", "evga", "acer"];

  // metric types
  private static readonly string[] UsageLabels = ["utilization", "%"];
  private static readonly string[] FrequencyLabels = ["clock", "frequency"];
  private static readonly string[] MultiplierLabels = ["multiplier"];
  private static readonly string[] DataLabels = ["memory", "space"];

  private const string TrialValue = "TRIAL";

  extension(in SensorValue reading)
  {
    public SensorClassification Classify()
    {
      var type = ParseType(reading);
      var category = ParseCategory(reading);
      return new SensorClassification(type, category, ParseUnitFactor(reading, type, category));
    }

    public Metric ToMetric(in SensorClassification classification)
    {
      return MoBroItem
        .CreateMetric()
        .WithId(reading.Id)
        .WithLabel(reading.Label)
        .OfType(classification.Type)
        .OfCategory(classification.Category)
        .OfNoGroup()
        .Build();
    }

    public MetricValue ToMetricValue(in DateTime time, in SensorClassification classification)
    {
      return new MetricValue(
        reading.Id,
        time,
        ReadingToValue(reading, classification)
      );
    }
  }

  private static CoreCategory ParseCategory(in SensorValue reading)
  {
    var id = reading.Id ?? string.Empty;
    var label = reading.Label ?? string.Empty;

    if (ContainsAny(ProcessorLabels, id, label)) return CoreCategory.Cpu;
    if (ContainsAny(GraphicsLabels, id, label)) return CoreCategory.Gpu;
    if (ContainsAny(StorageLabels, id, label)) return CoreCategory.Storage;
    if (ContainsAny(BatteryLabels, id, label)) return CoreCategory.Battery;
    if (ContainsAny(NetworkLabels, id, label)) return CoreCategory.Network;
    if (ContainsAny(MotherboardLabels, id, label)) return CoreCategory.Mainboard;
    if (ContainsAny(MemoryLabels, id, label)) return CoreCategory.Ram;

    // default
    return CoreCategory.Miscellaneous;
  }

  private static CoreMetricType ParseType(in SensorValue reading)
  {
    // check for value of trial version first
    var rawValue = reading.Value?.Trim();
    if (string.Equals(TrialValue, rawValue, StringComparison.OrdinalIgnoreCase)) return CoreMetricType.Text;

    var label = reading.Label ?? string.Empty;

    // check for usage first as it is present across all reading types
    if (ContainsAny(UsageLabels, label)) return CoreMetricType.Usage;

    switch (reading.Type)
    {
      case SensorType.System:

        // all non numeric values => text
        if (!TryParseDouble(reading.Value, out _)) return CoreMetricType.Text;

        if (ContainsAny(FrequencyLabels, label)) return CoreMetricType.Frequency;
        if (ContainsAny(MultiplierLabels, label)) return CoreMetricType.Multiplier;
        if (ContainsAny(DataLabels, label)) return CoreMetricType.Data;

        // network (nic) handling 
        if (ContainsAny(NetworkLabels, label))
        {
          if (label.ContainsAny("total")) return CoreMetricType.Data;
          if (label.ContainsAny("speed", "rate")) return CoreMetricType.DataFlow;
        }
        // handling of drives
        else if (ContainsAny(StorageLabels, label))
        {
          if (label.ContainsAny("read speed", "write speed")) return CoreMetricType.DataFlow;
        }

        // return default type
        break;

      case SensorType.Temperature:
        return CoreMetricType.Temperature;
      case SensorType.FanSpeed:
      case SensorType.CoolingFan:
        return CoreMetricType.Rotation;
      case SensorType.Voltage:
        return CoreMetricType.ElectricPotential;
      case SensorType.Current:
        return CoreMetricType.ElectricCurrent;
      case SensorType.Power:
        return CoreMetricType.Power;
      case SensorType.WaterFlow:
        return CoreMetricType.VolumeFlow;
      case SensorType.Unknown:
      default:
        break;
    }

    return TryParseDouble(reading.Value, out _) ? CoreMetricType.Numeric : CoreMetricType.Text;
  }

  private static object? ReadingToValue(in SensorValue reading, in SensorClassification classification)
  {
    // no need to convert non numeric values
    if (classification.Type == CoreMetricType.Text) return reading.Value;

    // the sensor is registered as a numeric metric, but AIDA64 currently does not report a number for it
    // (empty value, trial version, ...) => report no value instead of a string that would not match the type
    if (!TryParseDouble(reading.Value, out var doubleValue)) return null;

    // the factor to convert to base units is part of the cached classification, so no label has to be
    // inspected again for any of the values that follow the initial registration of the sensor
    return doubleValue * classification.UnitFactor;
  }

  /// <summary>
  /// Determines the constant factor that converts the values of a sensor to the base unit of its metric type.
  /// </summary>
  private static double ParseUnitFactor(in SensorValue reading, CoreMetricType type, CoreCategory category)
  {
    return type switch
    {
      CoreMetricType.Data => category == CoreCategory.Storage
        ? 1_000_000_000 // GB -> byte
        : 1_000_000, // MB -> byte
      CoreMetricType.Frequency => 1_000_000, // MHz -> Hz
      CoreMetricType.DataFlow => ParseDataFlowUnitFactor(reading),
      _ => 1
    };
  }

  private static double ParseDataFlowUnitFactor(in SensorValue reading)
  {
    var label = reading.Label ?? string.Empty;

    // nic connection speed (gbit, 100mbit, ...)
    if (label.ContainsAny("connection speed"))
      return 1_000_000; // MBit -> bit

    // disk speed
    if (label.ContainsAny("read speed", "write speed")) return 8_000_000; // MB -> bit

    // default (download, upload, etc.)
    return 8_000; //KB -> bit
  }

  private static bool ContainsAny(IEnumerable<string> labels, params string[] strs)
  {
    return strs.Length switch
    {
      <= 0 => false,
      1 => labels.Any(l => strs[0].Contains(l, StringComparison.OrdinalIgnoreCase)),
      _ => labels.Any(l => strs.Any(s => s.Contains(l, StringComparison.OrdinalIgnoreCase)))
    };
  }

  private static bool TryParseDouble(string? value, out double parsedValue)
  {
    if (string.IsNullOrWhiteSpace(value))
    {
      parsedValue = -1;
      return false;
    }

    return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out parsedValue);
  }
}