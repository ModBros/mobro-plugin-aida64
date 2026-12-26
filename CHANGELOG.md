# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## Unreleased

### Changed

- Marked as a plugin for Windows only, since AIDA64 does not run on Linux

## 1.1.3 - 2026-11-10

### Changed

- Updated MoBro SDK to v1.2.0

### Fixed

- Sensors are no longer put into the wrong category because a category keyword is part of a longer word (e.g. 'ram' in
  'Frame', 'drive' in 'Driver')
- Memory and disk sizes are now converted from AIDA64's binary units (MiB/GiB) instead of decimal ones
- Metrics are reset to no value when AIDA64 is closed instead of keeping their last value
- Avoid accessing the AIDA64 shared memory while the plugin is shutting down

## 1.1.2 - 2026-08-15

### Updated

- Updated AIDA64.SensorValues.Net to v1.2.1

### Fixed

- Dispose the AIDA64 shared memory reader on plugin shutdown
- Register sensors that AIDA64 starts reporting while the total number of sensors stays the same
- Unregister metrics of sensors that AIDA64 stopped reporting instead of keeping them at their last value
- Keep the unit conversion of a metric value consistent with the type the metric was registered as

## 1.1.1 - 2026-07-10

### Changed

- Updated MoBro SDK to v1.1.1
- Catch parsing errors of Aida64 values and only fail the plugin on multiple consecutive errors

## 1.1.0 - 2026-02-16

### Added

- List Aida64 as a dependency

### Changed

- Updated to .NET 10
- Updated to SDK v1.1.0
- Updated dependencies

## 1.0.0 - 2025-06-09

### Added

- Value filter to avoid "flickering" of values that are briefly unavailable

### Changed

- Use AIDA64.SensorValues.Net to read shared memory
- Changed display name to 'AIDA64'
- Updated MoBro SDK to v1.0.1
- Updated to .NET 8

### Fixed

- Handle TRIAL values

## 0.1.3 - 2023-07-27

### Changed

- Updated SDK

## 0.1.2 - 2023-07-03

### Added

- Added Program.cs to run and test the plugin locally
- Expose update frequency as settings

### Changed

- Updated SDK
- Do not publish .dll of SDK
- Set 'InvariantGlobalization' to true

## 0.1.1 - 2023-02-06

### Fixed

- Disk spaces (total, used, free) were off by one unit (GB instead of TB, MB instead of GB,...)

## 0.1.0 - 2023-01-23

### Changed

- Updated to new SDK
- Updated to .NET 7

## 0.0.3 - 2022-11-22

### Fixed

- Parsing for numerical values from shared memory

## 0.0.2 - 2022-11-21

### Changed

- Sensor readings as struct to reduce memory allocations
- Return metrics as type 'text' instead of 'miscellaneous'

### Fixed

- Correctly parse numeric metrics of no specific type as numeric type
- Conversion of dataflow metric values
- Numeric metric values parsed wrong due to cultural formatting
- Wrong type returned for some metrics

## 0.0.1 - 2022-10-17

### Added

- Initial release
