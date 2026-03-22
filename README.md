# mobro-plugin-aida64

![GitHub tag (latest by date)](https://img.shields.io/github/v/tag/ModBros/mobro-plugin-aida64?label=version)
![GitHub](https://img.shields.io/github/license/ModBros/mobro-plugin-aida64)
[![MoBro](https://img.shields.io/badge/-MoBro-red.svg)](https://mobro.app)
[![Discord](https://img.shields.io/discord/620204412706750466.svg?color=7389D8&labelColor=6A7EC2&logo=discord&logoColor=ffffff&style=flat-square)](https://discord.com/invite/DSNX4ds)

**AIDA64 plugin for MoBro**

Import detailed system metrics from [AIDA64](https://www.aida64.com/) into [MoBro](https://mobro.app) using AIDA64's
shared memory interface.

> This plugin is created and provided by **ModBros**, with no official affiliation to **FinalWire Ltd (AIDA64)**.

## Requirements

To use this plugin, make sure:

- **AIDA64** is installed and running
- **Shared Memory** is enabled in AIDA64
- The plugin is installed and enabled in MoBro

Once AIDA64 is running with shared memory enabled, the plugin will automatically detect and import available metrics
into MoBro.

### How to enable Shared Memory

For MoBro to receive data from AIDA64, you must enable shared memory in AIDA64:

1. Open **AIDA64**
2. Go to **Preferences**
3. Open **External Applications** in the left sidebar
4. Enable **Shared Memory**
5. Click **Apply** or **OK**

## Settings

| Setting          | Default | Description                                                                                                                                         |
|------------------|--------:|-----------------------------------------------------------------------------------------------------------------------------------------------------|
| Update frequency | 1000 ms | Controls how often the plugin reads and updates metrics from AIDA64 shared memory. Lower values refresh faster but may slightly increase CPU usage. |

## SDK

This plugin is built using the [MoBro Plugin SDK](https://github.com/ModBros/mobro-plugin-sdk).  
Developer documentation is available at [developer.mobro.app](https://developer.mobro.app).
