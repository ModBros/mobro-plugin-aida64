using MoBro.Plugin.SDK.Enums;

namespace MoBro.Plugin.Aida64.Extensions;

/// <summary>
/// How a single AIDA64 sensor is mapped onto a MoBro metric.
/// Determined once when the metric is registered and cached from then on, so the registered metric type and the
/// unit conversion applied to its values can not diverge as the raw value changes.
/// </summary>
/// <param name="Type">The metric type the sensor is registered as</param>
/// <param name="Category">The category the sensor is registered in</param>
/// <param name="UnitFactor">The factor converting the raw sensor values to the base unit of the metric type</param>
internal readonly record struct SensorClassification(
  CoreMetricType Type,
  CoreCategory Category,
  double UnitFactor
);