// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ImGuiProvider.Services;

using ImGuiProvider.Interfaces;

/// <summary>
/// Manages ImGui context lifecycle and provides high-level operations
/// </summary>
/// <remarks>
/// The context owns only the native ImGui context it creates. It does not own the
/// <see cref="IImGuiProvider"/> it is given or the backends added to it: the provider is shared by
/// every context resolved from one container, and both are disposed by whoever created them, which
/// is the DI container when they come from <c>AddImGui</c> and <c>AddImGuiBackend</c>.
/// </remarks>
public class ImGuiContext(IImGuiProvider provider) : IDisposable
{
	[System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA2213:Disposable fields should be disposed", Justification = "The provider is shared by every context and owned by whoever created it, usually the DI container")]
	private readonly IImGuiProvider _provider = Ensure.NotNull(provider);
	private readonly List<IImGuiBackend> _backends = [];
	private readonly HashSet<IImGuiBackend> _initializedBackends = new(ReferenceEqualityComparer.Instance);
	private bool _disposed;

	/// <summary>
	/// Gets the underlying ImGui context handle
	/// </summary>
	public nint Context { get; private set; }

	/// <summary>
	/// Gets whether the context has been initialized
	/// </summary>
	public bool IsInitialized => Context != nint.Zero;

	/// <summary>
	/// Initialize the ImGui context
	/// </summary>
	/// <returns>True if initialization was successful</returns>
	/// <exception cref="ObjectDisposedException">The context has been disposed.</exception>
	public bool Initialize()
	{
		ObjectDisposedException.ThrowIf(_disposed, this);

		if (Context != nint.Zero)
		{
			return true; // Already initialized
		}

		Context = _provider.CreateContext();
		if (Context == nint.Zero)
		{
			return false;
		}

		_provider.SetCurrentContext(Context);
		return true;
	}

	/// <summary>
	/// Add a backend to this context
	/// </summary>
	/// <remarks>
	/// Adding a backend that this context already holds does nothing. A backend that is both a
	/// platform and a renderer backend is one object, resolved once as <see cref="IPlatformBackend"/>
	/// and once as <see cref="IRendererBackend"/>, and it must be initialized, run each frame and
	/// shut down once, not once per service type it was added under.
	/// </remarks>
	/// <param name="backend">Backend to add</param>
	/// <exception cref="ObjectDisposedException">The context has been disposed.</exception>
	public void AddBackend(IImGuiBackend backend)
	{
		ObjectDisposedException.ThrowIf(_disposed, this);

		Ensure.NotNull(backend);

		if (_backends.Contains(backend, ReferenceEqualityComparer.Instance))
		{
			return;
		}

		_backends.Add(backend);

		if (Context != nint.Zero)
		{
			backend.SetCurrentContext(Context);
		}
	}

	/// <summary>
	/// Remove a backend from this context, shutting it down first if this context initialized it
	/// </summary>
	/// <remarks>
	/// A backend that <see cref="InitializeBackends"/> initialized leaves state on the native
	/// context, which Dear ImGui asserts is gone when the context is destroyed. Removing such a
	/// backend therefore calls <see cref="IImGuiBackend.Shutdown"/> on it, with this context
	/// current, so a later <see cref="Dispose()"/> or a replacement backend's initialization
	/// does not fail. The backend is not disposed: its owner, usually the DI container, disposes it.
	/// </remarks>
	/// <param name="backend">Backend to remove</param>
	public void RemoveBackend(IImGuiBackend backend)
	{
		if (backend is null)
		{
			return;
		}

		int index = _backends.FindIndex(item => ReferenceEquals(item, backend));
		if (index < 0)
		{
			return;
		}

		_backends.RemoveAt(index);
		if (_initializedBackends.Remove(backend))
		{
			if (Context != nint.Zero)
			{
				_provider.SetCurrentContext(Context);
				backend.SetCurrentContext(Context);
			}

			backend.Shutdown();
		}
	}

	/// <summary>
	/// Initialize all backends
	/// </summary>
	/// <remarks>
	/// A backend this context already initialized is not initialized again, so calling this a
	/// second time initializes only backends added since. If a backend fails to initialize, the
	/// backends this context initialized are shut down again, in reverse order, and none is left
	/// initialized (#74). Stock Dear ImGui backends assert when initialized twice or shut down
	/// without a successful initialization, so neither happens here.
	///
	/// Backends initialize through the current ImGui context, so this context is made current while
	/// they do. Otherwise, with several contexts on the shared provider, a backend attached itself to
	/// whichever context was current, such as another window's (#100). Whichever context was current
	/// before is current again afterwards, whether or not every backend initialized.
	/// </remarks>
	/// <returns>True if all backends initialized successfully</returns>
	/// <exception cref="ObjectDisposedException">The context has been disposed.</exception>
	public bool InitializeBackends()
	{
		ObjectDisposedException.ThrowIf(_disposed, this);

		if (Context == nint.Zero)
		{
			return InitializeEachBackend();
		}

		nint previous = _provider.GetCurrentContext();
		_provider.SetCurrentContext(Context);
		try
		{
			return InitializeEachBackend();
		}
		finally
		{
			if (previous != Context)
			{
				_provider.SetCurrentContext(previous);
			}
		}
	}

	private bool InitializeEachBackend()
	{
		foreach (IImGuiBackend backend in _backends)
		{
			if (_initializedBackends.Contains(backend))
			{
				continue;
			}

			if (Context != nint.Zero)
			{
				backend.SetCurrentContext(Context);
			}

			if (!backend.Initialize())
			{
				ShutDownInitializedBackends();
				return false;
			}

			_initializedBackends.Add(backend);
		}
		return true;
	}

	/// <summary>
	/// Shuts down every backend this context initialized, in reverse order of addition, with this
	/// context current, and forgets that they were initialized. The backends stay attached.
	/// </summary>
	private void ShutDownInitializedBackends()
	{
		if (Context != nint.Zero && _initializedBackends.Count > 0)
		{
			_provider.SetCurrentContext(Context);
		}

		for (int i = _backends.Count - 1; i >= 0; i--)
		{
			IImGuiBackend backend = _backends[i];
			if (!_initializedBackends.Remove(backend))
			{
				continue;
			}

			if (Context != nint.Zero)
			{
				backend.SetCurrentContext(Context);
			}

			backend.Shutdown();
		}
	}

	/// <summary>
	/// Begin a new ImGui frame
	/// </summary>
	/// <exception cref="ObjectDisposedException">The context has been disposed.</exception>
	public void BeginFrame()
	{
		ObjectDisposedException.ThrowIf(_disposed, this);

		if (Context == nint.Zero)
		{
			throw new InvalidOperationException("Context not initialized");
		}

		_provider.SetCurrentContext(Context);

		// Call NewFrame on all backends first. Each is pointed at this context first: a backend's
		// native module has a current context of its own, which another context may have moved (#110).
		foreach (IImGuiBackend backend in _backends)
		{
			backend.SetCurrentContext(Context);
			backend.NewFrame();
		}

		// Then call ImGui NewFrame
		_provider.NewFrame();
	}

	/// <summary>
	/// End the current ImGui frame and render
	/// </summary>
	/// <exception cref="ObjectDisposedException">The context has been disposed.</exception>
	public void EndFrame()
	{
		ObjectDisposedException.ThrowIf(_disposed, this);

		if (Context == nint.Zero)
		{
			throw new InvalidOperationException("Context not initialized");
		}

		_provider.SetCurrentContext(Context);
		_provider.Render();

		nint drawData = _provider.GetDrawData();

		// Render with all backends
		foreach (IImGuiBackend backend in _backends)
		{
			backend.SetCurrentContext(Context);
			backend.RenderDrawData(drawData);
		}

		// Handle multi-viewport rendering
		_provider.UpdatePlatformWindows();
		_provider.RenderPlatformWindowsDefault();
	}

	/// <summary>
	/// Shuts down the attached backends and destroys the native ImGui context. The provider and
	/// the backends are not disposed; their owner disposes them.
	/// </summary>
	public void Dispose()
	{
		Dispose(disposing: true);
		GC.SuppressFinalize(this);
	}

	/// <inheritdoc/>
	protected virtual void Dispose(bool disposing)
	{
		if (!_disposed)
		{
			if (disposing)
			{
				ShutdownBackendsAndDestroyContext();
			}

			_disposed = true;
		}
	}

	/// <summary>
	/// Shuts the backends down and destroys the native context, with this context current.
	/// Backends shut down through the current ImGui context, like BeginFrame and EndFrame talk to
	/// it, so disposing this context while another one on the shared provider was current used to
	/// tear down that one's backend state. Whichever other context was current is current again
	/// afterwards. A backend's native module has a current context of its own, so each backend is
	/// pointed at this context to shut down, and then at that other context, or at none, so that
	/// no backend is left on the destroyed one (#110).
	/// </summary>
	private void ShutdownBackendsAndDestroyContext()
	{
		nint destroyed = Context;
		nint previous = nint.Zero;
		if (destroyed != nint.Zero)
		{
			previous = _provider.GetCurrentContext();
			_provider.SetCurrentContext(destroyed);
		}

		// Detach the backends. They are not disposed: their owner, usually the DI container,
		// disposes them, and disposing them here as well disposed each one twice.
		nint restored = previous != destroyed ? previous : nint.Zero;
		List<IImGuiBackend> detached = [.. _backends];
		// Only backends this context initialized are shut down: a backend that never initialized,
		// or whose Initialize failed, has nothing to shut down, and stock ImGui backends assert (#74).
		foreach (IImGuiBackend backend in detached)
		{
			if (!_initializedBackends.Contains(backend))
			{
				continue;
			}

			if (destroyed != nint.Zero)
			{
				backend.SetCurrentContext(destroyed);
			}

			backend.Shutdown();
		}
		_backends.Clear();
		_initializedBackends.Clear();

		if (destroyed == nint.Zero)
		{
			return;
		}

		foreach (IImGuiBackend backend in detached)
		{
			backend.SetCurrentContext(restored);
		}

		// Destroy the native context, which is the only thing this object created. The provider
		// is not disposed: it is shared by every context resolved from one container, so
		// disposing it here broke every other live context.
		_provider.DestroyContext(destroyed);
		Context = nint.Zero;

		if (previous != nint.Zero && previous != destroyed)
		{
			_provider.SetCurrentContext(previous);
		}
	}
}
