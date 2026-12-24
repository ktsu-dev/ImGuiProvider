# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

ImGuiProvider is a .NET library that provides a dependency injection abstraction layer over ImGui implementations. It wraps the Hexa.NET.ImGui library behind interfaces (`IImGuiProvider`, `IImGuiBackend`) so consuming applications can swap ImGui backends without changing application code.

Part of the [ktsu.dev](https://ktsu.dev) ecosystem. Uses the standard two-`<Sdk>` element pattern (`Microsoft.NET.Sdk` + `ktsu.Sdk`).

## Build Commands

```bash
# Build
dotnet build

# Build release
dotnet build --configuration Release

# Run tests
dotnet test

# Pack for NuGet
dotnet pack --configuration Release --output ./staging
```

## Testing

The test project (`ImGuiProvider.Test/`) uses MSTest and Moq. Tests target .NET 10.0 only.

Most tests use Moq mocks for `IImGuiProvider` and `IImGuiBackend` instead of resolving real implementations. DI registration tests use service descriptor inspection (`services.FirstOrDefault(d => d.ServiceType == ...)`) rather than `GetRequiredService<T>()` to avoid triggering native library loading.

`HexaNetImGuiProviderTests` is the exception: it runs `HexaNetImGuiProvider` against the native cimgui library, because pointer marshalling bugs are invisible to a mock. Each test creates and destroys its own context, uses no backend, and carries a timeout in case the native load stalls.

```bash
# Run all tests
dotnet test

# Run specific test
dotnet test --filter "FullyQualifiedName~ImGuiContextTests.Initialize_CreatesContextViaProvider"
```

## Architecture

### Layer Structure

```
Extensions/ServiceCollectionExtensions.cs  <- DI registration entry point
Services/ImGuiContext.cs                   <- Context lifecycle manager
Interfaces/IImGuiProvider.cs               <- 160+ method ImGui API surface
Interfaces/IImGuiBackend.cs                <- Backend abstraction (3 interfaces)
Implementations/HexaNet/HexaNetImGuiProvider.cs <- Hexa.NET.ImGui wrapper
```

### Key Interfaces

- **`IImGuiProvider`** (2200+ lines) - Complete ImGui API abstraction covering windows, widgets, drawing, tables, tabs, docking, layout, clipboard, viewports. Uses `nint` for pointers and `System.Numerics` vectors.
- **`IImGuiBackend`** - Base backend interface (Initialize, Shutdown, NewFrame, RenderDrawData)
- **`IPlatformBackend`** extends `IImGuiBackend` - Adds `ProcessEvents()` for input/windowing (e.g., GLFW)
- **`IRendererBackend`** extends `IImGuiBackend` - Adds `CreateDeviceObjects()`/`InvalidateDeviceObjects()` for graphics APIs (e.g., OpenGL3)

### DI Registration

`ServiceCollectionExtensions.AddImGui()` registers `HexaNetImGuiProvider` as singleton `IImGuiProvider` and `ImGuiContext` as transient. The context is built by a factory that first creates every backend registered with `AddImGuiBackend` (each also registers a private `RegisteredBackend` record for this), because the container disposes in reverse order of creation: a context created before its backends was disposed after them and shut down backends that were already disposed (#120). Generic overloads (`AddImGui<TProvider>()`) and factory overloads allow custom providers. `AddImGuiBackend<T>()` (and its factory overload) registers a backend as a **singleton**, and forwards `IImGuiBackend`, plus `IPlatformBackend`/`IRendererBackend` when `T` implements them, to that one instance. A backend is stateful and the context initializes only the instances it is given, so a backend that is both platform and renderer must resolve to one object under every service type (#91). The container owns disposal and calls `Dispose` once per service type the backend was resolved as, so a backend's `Dispose` must tolerate repeated calls.

### Frame Lifecycle

`ImGuiContext` orchestrates the render loop:
1. `Initialize()` - creates ImGui context via provider
2. `AddBackend()` - registers platform/renderer backends
3. `InitializeBackends()` - initializes the backends not yet initialized. If one fails, the ones this context initialized are shut down again in reverse order and it returns false (#74)
4. `BeginFrame()` - sets context, calls `NewFrame()` on backends then provider
5. `EndFrame()` - calls `Render()`, gets draw data, renders via backends, updates platform windows
6. `Dispose()` - shuts down the backends this context initialized (never one that didn't initialize) and destroys the native context. It does not dispose the provider or the backends: the provider is a singleton shared by every context, and the container owns both

### Unsafe Code

`AllowUnsafeBlocks` is enabled. The `HexaNetImGuiProvider` performs pointer operations and type casting for ImGui interop. Methods accepting `nint` parameters represent native pointers to ImGui structs.

## Key Dependencies

- **Hexa.NET.ImGui** (2.2.9) - Core ImGui bindings
- **Microsoft.Extensions.DependencyInjection.Abstractions** (11.0.1) - DI registrations; tests use the full container package
- **Polyfill** (9.7.7) - Cross-framework compatibility (provides `Ensure.NotNull()`)
- **Moq** (4.20.72) - Test mocking (test project only)
- Central Package Management via `Directory.Packages.props`

## Project-Specific Conventions

- Uses `Ensure.NotNull()` from Polyfill instead of `ArgumentNullException.ThrowIfNull()` (enforced by KTSU0003/KTSU0004 analyzers)
- Target frameworks: `net10.0;net9.0;net8.0` (Hexa.NET.ImGui doesn't support older frameworks)
- API compatibility suppression file (`CompatibilitySuppressions.xml`) handles Polyfill type differences across target frameworks

## Adding a New Backend Implementation

1. Create a class implementing `IPlatformBackend` or `IRendererBackend`
2. Implement `Initialize()`, `Shutdown()`, `NewFrame()`, `RenderDrawData(nint)`
3. Register via `services.AddImGuiBackend<YourBackend>()`

## Adding a New Provider Implementation

1. Create a class implementing `IImGuiProvider` (all 160+ methods)
2. Register via `services.AddImGui<YourProvider>()` or the factory overload
