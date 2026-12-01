# S7ClassicDriver

A .NET Framework communication driver for the Siemens S7comm (STEP7 classic) protocol, shipped as a prebuilt library with a console demo and a WinForms demo.

- Target framework: .NET Framework 4.0 (buildable with VS2017+)
- Namespace: `S7ClassicDriver`
- Default port: TCP 102
- AnyCPU build: a single output runs on both x86 and x64.

## Package Layout

```
S7ClassicDriver.sln                       Solution file
├─ Lib\                                   Prebuilt assemblies
│  ├─ S7ClassicDriver.dll                 Driver library (namespace: S7ClassicDriver)
│  ├─ S7ProjectParser.dll                 STEP7 classic project parser
│  └─ Net4x.Extensions.Logging.Abstractions.dll   ILogger abstraction dependency
├─ TestS7ClassicDriver.Console\           Console demo
└─ TestS7ClassicDriver.GUI\               WinForms demo
```

## Key Features

- **S7comm protocol stack**: an independent managed implementation of the Siemens S7comm (STEP7 classic) protocol — no third-party S7 communication library is required.
- **CPU family selection**: `CpuType` covers S7-200, LOGO! 0BA8, S7-200 Smart, S7-300, S7-400, S7-1200 and S7-1500; addressing uses rack / slot.
- **Offline symbol tree**: load a STEP7 classic project (`*.s7p`); multi-PLC projects are supported (`GetListOfPlcs` / `SelectPlc`). Classic S7comm does not fetch the symbol tree online (`LoadSymbolsFromPLC` returns `false`).
- **Classic absolute addressing**: every leaf resolves to a classic address (`DB` / `I` / `Q` / `M` / `T` / `C`); classic projects have no optimized blocks, so each leaf is addressable.
- **Dynamic tree browsing**: nested structs and arrays with lazy expansion (`Browse`); arrays appear as a group node with indexed elements beneath it.
- **Batched read/write**: variables addressed by full symbolic path; typed values via `PValue`, or text auto-parsed to the symbol type (`WriteByText`).
- **Auto-reconnect**: built-in, disabled by default (`Reconnect.Enabled = true`); raises `ConnectionLost` / `Reconnecting` / `Reconnected`.
- **Per-instance error ledger**: read/write return `false` with `LastErrorCode` / `LastErrorText` instead of throwing.
- **Logging via ILogger injection**: assign the public `Logger` property; when unset, logging is silently discarded (NullLogger).
- **IDisposable**: `Dispose()` disconnects and releases the offline symbol source (classic semantics).

## Quick Start

```csharp
using S7ClassicDriver;

var driver = new S7ClassicController();
// driver.Logger = new MyLogger();        // optional: inject Microsoft.Extensions.Logging.ILogger

// Connect (no credentials; address by CPU family / rack / slot)
bool ok = driver.Connect("192.168.0.1", 102, CpuType.S7300, 0, 2);   // true = success

// Offline STEP7 classic project (*.s7p). LoadSymbolsFromFile returns 0 on success.
bool loaded = driver.LoadSymbolsFromFile("project.s7p") == 0;

// Browse the tree: null = top level; pass a node's SymbolPath to expand it
List<SymbolNode> groups = driver.Browse(null);
List<SymbolNode> leaves = driver.LoadAllSymbolicInfo();   // all leaf symbols

// Batch read
var names = new List<string> { "DB1.Start", "DB1.Speed" };
List<PValue> values;
ok = driver.Read(names, out values);       // values[i].ToString() shows the value

// Write (by text, auto-parsed to the symbol type; or typed value)
ok = driver.WriteByText("DB1.Start", "true");
ok = driver.Write("DB1.Speed", new ValueReal(12.5f));

driver.Disconnect();                       // idempotent
```

## API Reference

### S7ClassicController — Methods

| Member | Description |
|---|---|
| `bool Connect(string ipAddress, int port = 102, CpuType cpu = CpuType.S7300, short rack = 0, short slot = 2, int timeoutMs = 5000)` | Connect (no credentials); `true` on success |
| `void Disconnect()` | Disconnect and release the link (idempotent) |
| `void Dispose()` | Disconnect and release the offline symbol source (classic semantics) |
| `int LoadSymbolsFromFile(string projectPath)` | Load the symbol tree from a STEP7 classic project (`*.s7p`); returns `0` on success. `null` / empty unloads the source |
| `bool LoadSymbolsFromPLC()` | Always `false` — classic S7comm does not support fetching the symbol tree online |
| `List<string> GetListOfPlcs()` | PLC names in the loaded project (multi-PLC offline projects) |
| `int SelectPlc(string name)` | Switch the active PLC in a multi-PLC offline project (re-materializes the leaf table); `0` on success, `-1` if the name is not in the project |
| `List<SymbolNode> Browse(string parentPath)` | Expand one level of the tree (`null` = top level; lazy loading) |
| `List<SymbolNode> LoadAllSymbolicInfo()` | Fully expand and return all leaf symbols |
| `bool Read(List<string> symbols, out List<PValue> values)` | Batch read |
| `bool Write(string symbol, PValue value)` | Single typed write (e.g. `new ValueReal(12.5f)`) |
| `bool Write(List<string> symbols, List<PValue> values)` | Batch write |
| `bool WriteByText(string symbol, string value)` | Write by text, auto-parsed to the symbol type |
| `bool TryCreateValueFromText(string symbol, string text, out PValue value)` | Parse text into a typed `PValue` for the symbol's type (no write); `true` on success |
| `bool TryResolveSymbolType(string variableName, out VarType datatype)` | Resolve an addressable leaf's native data type; `false` for bare containers or when symbols are not loaded |
| `bool TryGetClassicAddress(string variableName, out string area, out int dbNumber, out uint byteOffset, out int bitOffset)` | Get the classic S7 address: `area` = `"DB"`/`"I"`/`"Q"`/`"M"`/`"T"`/`"C"` (`null` when unavailable), DB number, byte / bit offset. Requires symbols loaded; does not access the PLC |
| `bool TryGetDbNumber(string variableName, out int dbNumber)` | Get the DB number of a symbol; `true` when it resolves to a DB leaf |
| `bool TryGetNonOptimizedOffset(string variableName, out uint byteOffset, out int bitOffset)` | Get a symbol's byte / bit offset |
| `bool TryGetComment(string symbol, out string comment)` | Get a symbol's declaration comment; `true` when the name is an addressable leaf (empty `comment` = no comment). Same source as `SymbolNode.Comment` |
| `bool TryGetStringLength(string variableName, out int length)` | Get a STRING leaf's declared length; `true` for string leaves |
| `int SetPlcOperatingState(int state)` | Set the CPU operating state (RUN / STOP); `0` on success |

### S7ClassicController — Properties

| Member | Description |
|---|---|
| `bool IsConnected` | Connection state |
| `DeviceInfo DeviceInformation` | Device info (available after Connect): `DeviceName` (CPU model read online via SZL) / `DeviceType` (CPU family) / `Vendor` / `Version` (firmware) / `OrderCode` (MLFB order code). Identification is best-effort: fields stay empty if the CPU does not answer |
| `int LastErrorCode` / `string LastErrorText` | Per-instance result of the last operation (`0` = success, device code = device reply, `-1` = local decision) |
| `ILogger Logger` | Optional logging injection (NullLogger when unset) |
| `LogLevel MinimumLogLevel` | Minimum log level forwarded to `Logger` |
| `ReconnectOptions Reconnect` | Auto-reconnect config: `Enabled` / `MaxRetries` / `InitialDelayMs` / `MaxDelayMs` / `Multiplier` |
| `int ReconnectAttempts` | Reconnect attempt counter |
| Events `ConnectionLost` / `Reconnecting` / `Reconnected` | Reconnect notifications (background thread; UI must marshal) |

### SymbolNode (tree node / symbol)

| Member | Description |
|---|---|
| `string Name` / `string SymbolPath` | Node name / full symbol path |
| `VarType Datatype` | Data type |
| `bool IsContainer` | `true` for groups / structs / arrays that can be expanded further |
| `AccessRight Access` | Access right (`None` / `Read` / `ReadWrite`) |
| `VarType ArrayDataType` | Element type when the node is an array group |
| `string Comment` | Declaration comment; empty when none |

### CpuType (CPU family)

| Member |
|---|
| `S7200` / `Logo0BA8` / `S7200Smart` / `S7300` / `S7400` / `S71200` / `S71500` |

## Building

Open `S7ClassicDriver.sln` in Visual Studio 2017+ and build; or from the command line:

```
MSBuild S7ClassicDriver.sln /p:Configuration=Debug
```

All demo projects reference the prebuilt assemblies in `Lib\`.

## Test Demos

**Console** (`TestS7ClassicDriver.Console.exe`):

```
TestS7ClassicDriver.Console.exe <host> [s7pFile] [port=102] [cpu=S7300] [rack=0] [slot=2]
```

Connects to the PLC, loads the symbol tree from a STEP7 classic project (`*.s7p`), prints the top-level symbol groups, sample-reads up to 8 readable leaf variables, then disconnects. Read-only demo — write examples are shown as comments at the end of `Program.cs`. Classic S7comm does not fetch the symbol tree online, so provide a `*.s7p` project file for the offline tree.

**GUI** (`TestS7ClassicDriver.GUI.exe`): enter host/port/rack/slot in the connection area -> load a STEP7 classic project (`*.s7p`) -> pick variables in the tree (lazy expansion) -> single-point read/write. Driver logs are written to the log area through the injected ILogger.

## Development Status

⚠️ **Important Notice**
This project is currently in **active development and testing phase**.
**Do not deploy in production environments.**

## Source Access

_Research authorization available upon request._