<p align="center">
  <img src="docs/assets/banner.png" alt="Modbus Explorer – Read and change any Modbus device. Registers with name, unit and value – over TCP, UDP or RTU, without waiting for the plant software." width="100%">
</p>

<h1 align="center">Modbus Explorer</h1>

<p align="center">
  <a href="https://modbus.de/en/explorer.html"><img alt="Download on modbus.de" src="https://img.shields.io/badge/Download-modbus.de-2ea44f?logo=icloud&logoColor=white"></a>
  <img alt="Windows x64 and ARM64" src="https://img.shields.io/badge/Windows-x64%20%7C%20ARM64-0078D4">
  <img alt="Linux x64, ARM 32 and 64-bit, Raspberry Pi" src="https://img.shields.io/badge/Linux-x64%20%7C%20ARM%20%7C%20Raspberry%20Pi-E95420?logo=linux&logoColor=white">
  <img alt="macOS x64 and ARM64, experimental" src="https://img.shields.io/badge/macOS-experimental-111111?logo=apple&logoColor=white">
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white">
  <img alt="Modbus TCP, UDP and RTU" src="https://img.shields.io/badge/Modbus-TCP%20%7C%20UDP%20%7C%20RTU-FCC000">
  <a href="LICENSE"><img alt="Licence: MIT" src="https://img.shields.io/badge/Licence-MIT-blue"></a>
</p>

<p align="center">
  <b><a href="https://modbus.de/en/explorer.html">Download</a></b>
  &nbsp;·&nbsp; <a href="#what-modbus-explorer-does">Features</a>
  &nbsp;·&nbsp; <a href="#quick-start">Quick start</a>
  &nbsp;·&nbsp; <a href="#device-profiles">Profiles</a>
  &nbsp;·&nbsp; <a href="#rest-api">REST API</a>
  &nbsp;·&nbsp; <a href="#building-from-source">Build</a>
  &nbsp;·&nbsp; <a href="#limits-honestly">Limits</a>
</p>

<br>

<p align="center">
  <b>Read and change the values of a Modbus device – independently of any plant software.</b><br>
  Modbus Explorer is a free Modbus client for commissioning and testing.<br>
  With a profile for the device, every register shows up with its name, unit and current value.
</p>

<p align="center">
  <sub>Modbus TCP, UDP and RTU (serial) &nbsp;·&nbsp; ready-made profiles for meters, inverters, storage and chargers &nbsp;·&nbsp; can act as a Modbus server itself &nbsp;·&nbsp; REST API and CSV logging</sub>
</p>

> [!NOTE]
> **Deutsch:** Modbus Explorer liest und ändert die Werte eines Modbus-Geräts über TCP, UDP oder RTU (seriell) – unabhängig von einer vorhandenen Anlagensoftware, ideal für die Inbetriebnahme. Mit einem Profil für das Gerät erscheinen alle Register mit Name, Einheit und aktuellem Wert; Profile für Energiezähler, Wechselrichter, Speicher und Ladestationen liegen bei. Läuft unter Windows, Linux (auch Raspberry Pi) und macOS (experimentell). Download als ZIP je Plattform auf [modbus.de](https://modbus.de/explorer.html). Die Oberfläche ist englisch, diese Dokumentation auch.

## What Modbus Explorer does

<table>
  <tr>
    <td width="33%" valign="top">
      <picture>
        <source media="(prefers-color-scheme: dark)" srcset="docs/assets/screenshots/registers-dark.png">
        <img alt="Explorer view: a client connected to a MeanWell DRS-480-24 over TCP, with every register listed by name, function code, address, access, type, format and value – input voltage 230.4 V, output voltage 28.12 V, output current 12.46 A, temperature 41.5 °C – and writable registers with an input field and SET button." src="docs/assets/screenshots/registers-light.png" width="290">
      </picture>
      <br><b>Every register, readable</b><br>
      Name, function code, address, access, type, format and the scaled value with its unit. Writable registers get an input field and <b>SET</b>; bit fields open as a list of flags.
    </td>
    <td width="33%" valign="top">
      <picture>
        <source media="(prefers-color-scheme: dark)" srcset="docs/assets/screenshots/add-device-dark.png">
        <img alt="Add New Device dialog: name, type TCP, IP address 127.0.0.1, port 1502, profile MeanWell DRS-480-24, offset 0, and the button Identify Device." src="docs/assets/screenshots/add-device-light.png" width="290">
      </picture>
      <br><b>Connect in one dialog</b><br>
      TCP, UDP or a serial port, address, port and the profile of the device. <i>Identify Device</i> asks the device what it is.
    </td>
    <td width="33%" valign="top">
      <picture>
        <source media="(prefers-color-scheme: dark)" srcset="docs/assets/screenshots/server-dark.png">
        <img alt="Server view: Modbus Explorer itself acts as a MeanWell DRS-480-24 on 127.0.0.1, with input fields for the values it serves." src="docs/assets/screenshots/server-light.png" width="290">
      </picture>
      <br><b>Be the device yourself</b><br>
      <i>New Server</i> starts a Modbus server with any profile – to test a control system before the real device is on site.
    </td>
  </tr>
</table>

### And also

<table>
  <tr>
    <td width="50%" valign="top"><b>Scanner</b><br>Finds devices on the network that answer Modbus requests; pluggable <a href="docs/DeviceDetectors.md">device detectors</a> (WAGO and SMA included) tell what kind of device it is</td>
    <td width="50%" valign="top"><b>SunSpec</b><br>Simple SunSpec models are supported, with the scale factors applied to the values</td>
  </tr>
  <tr>
    <td valign="top"><b>Log to file</b><br>Writes all values of a unit to a CSV file – once, or cyclically together with the automatic refresh</td>
    <td valign="top"><b>Examine single value</b><br>Reads one register at an address you choose, without a profile</td>
  </tr>
  <tr>
    <td valign="top"><b>REST API</b><br>Read and write values from other programs over HTTP, with an OpenAPI description (<a href="#rest-api">below</a>)</td>
    <td valign="top"><b>Light and dark</b><br>The interface follows the light or dark setting of the system</td>
  </tr>
</table>

## Quick start

1. Download the ZIP for your platform from [modbus.de](https://modbus.de/en/explorer.html) and unpack it.
2. Start `ModbusExplorer` (`ModbusExplorer.exe` on Windows). On macOS run `xattr -cr ModbusExplorer.app` in the Terminal before the first start ([details](docs/MacOS.md)).
3. Click **New Client Device**, choose TCP, UDP or the serial port, enter address and port, pick the profile of your device and press **OK**.
4. Select the unit in the tree on the left. The registers and their values appear on the right; refresh them with <kbd>F5</kbd> or set an automatic refresh interval.

On Linux, serial ports need membership in the `tty` group: `sudo usermod -a -G tty $USER`.

**No device at hand?** Start a server with **New Server** (bind address `127.0.0.1`, port `1502`, any profile) and connect a client to `127.0.0.1:1502` with the same profile.

**Start with a saved device:** `ModbusExplorer "Local Test Device"` opens the device with that name right away.

## Device profiles

A profile describes the registers of one device type: address, function code, data type, format, unit and description. Profiles are plain YAML files in [`ModbusExplorer/ModbusProfiles`](ModbusExplorer/ModbusProfiles) (`*.modbus`). Included, among others:

| Area | Devices |
| --- | --- |
| Energy meters | Phoenix EEM-DM357-70, Schneider EasyLogic PM2200, Siemens SENTRON PAC1200 / PAC2200 / PAC3200 / PAC4200, Janitza UMG96RM-E, UMG604-PRO, UMG800, UMG801 |
| Inverters, storage, data loggers | Huawei SUN2000 and SmartLogger 3000, INTILION scalestac V2.5, SMA Data Manager M and Sunny Island, SolarEdge Standard ESS, blue'Log XC, TRUMPF TruConvert AC 3025, Victron CCGX, Danfoss IC7 DC-DC Converter, SunSpec (simple models) |
| Charging, power supplies, heating | Alfen Eve Single Pro, Mennekes ECU, DaheimLader, MeanWell DRS-480-24, Stiebel Eltron WPE, Viessmann |
| Generic | WAGO, Simulator, Default Unit |

Your device is missing? Open an issue or write to [support@ict-baden.de](mailto:support@ict-baden.de) – profiles are added on request.

Data types and formats a profile can use are listed in [docs/MobusExplorer.md](docs/MobusExplorer.md).

## REST API

While Modbus Explorer is running, values can be read and written over HTTP on port **10502**. Items are addressed by their name or symbol; the OpenAPI description is at `http://localhost:10502/swagger/index.html`.

```http
GET http://localhost:10502/items/SampleItem/value
Accept: application/json
```

## Building from source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
git clone https://github.com/ict-baden/modbus-explorer.git
cd modbus-explorer/ModbusExplorer
dotnet run
```

In a debug build the interface is served at `http://127.0.0.1:5080`. Self-contained packages for Linux and Windows are built with [`publish.sh`](publish.sh), all platforms with [`publish.ps1`](publish.ps1).

The interface is a local web page (Vue, Bootstrap) served by [Stonehenge](https://github.com/FrankPfattheicher/Stonehenge4). Its whole appearance lives in [`app/styles/explorer.css`](ModbusExplorer/app/styles/explorer.css); colours are CSS variables at the top of that file.

## Limits, honestly

- **Provided as is.** Modbus Explorer is free; there is no warranty that it works with your device.
- **macOS is experimental** and the app is not notarised yet – `xattr -cr ModbusExplorer.app` is needed before the first start.
- **No ready-made downloads on GitHub yet.** Releases are published on [modbus.de](https://modbus.de/en/explorer.html).
- **English interface only.** The *About* page can switch to German, the rest of the program is English; dates follow the US format.
- **Profiles exist only for the devices listed above.** Without a profile you can still read single registers, but without names and units.

## About

Modbus Explorer is developed by [ICT Baden GmbH](https://ict-baden.de), Karlsruhe.

<sub>Modbus is a registered trademark of Schneider Electric USA, Inc. SunSpec is a registered trademark of the SunSpec Alliance. Manufacturer and product names in the profile list are trademarks of their respective owners and are only used to describe what a profile is for; Modbus Explorer is not affiliated with any of them.</sub>
