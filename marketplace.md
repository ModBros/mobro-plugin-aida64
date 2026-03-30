# AIDA64

The **AIDA64 Plugin** allows MoBro to import all system metrics exposed by [AIDA64](https://www.aida64.com/).

---

## Disclaimer

This plugin is created and provided by ModBros, with no official affiliation to FinalWire Ltd (AIDA64).

---

## Requirements

To use this plugin, you'll need:

- **AIDA64** installed and running
- **Shared Memory** enabled in AIDA64

Once AIDA64 is running with shared memory enabled, the plugin will automatically detect and import available metrics
into MoBro.

### How to enable Shared Memory Support

For MoBro to receive data from AIDA64, you must enable shared memory in AIDA64:

1. Open **AIDA64**
2. Go to **Preferences**
3. Open **External Applications** in the left sidebar
4. Enable **Shared Memory**
5. Click **Apply** or **OK**

---

## Settings

| Setting              |   Default | Description                                                                                                                                         |
|----------------------|----------:|-----------------------------------------------------------------------------------------------------------------------------------------------------|
| **Update frequency** | `1000 ms` | Controls how often the plugin reads and updates metrics from AIDA64 shared memory. Lower values refresh faster but may slightly increase CPU usage. |
