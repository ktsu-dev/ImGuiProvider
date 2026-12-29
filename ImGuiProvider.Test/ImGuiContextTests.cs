// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ImGuiProvider.Test;

using ImGuiProvider.Extensions;
using ImGuiProvider.Interfaces;
using ImGuiProvider.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

/// <summary>
/// Tests for <see cref="ImGuiContext"/> lifecycle management.
/// All tests use Moq to mock IImGuiProvider and IImGuiBackend,
/// avoiding any native ImGui library dependencies.
/// </summary>
[TestClass]
public class ImGuiContextTests
{
	private Mock<IImGuiProvider> _mockProvider = null!;

	[TestInitialize]
	public void Setup() => _mockProvider = new Mock<IImGuiProvider>();

	[TestMethod]
	public void Constructor_ThrowsOnNullProvider() =>
		Assert.ThrowsExactly<ArgumentNullException>(() => new ImGuiContext(null!));

	[TestMethod]
	public void IsInitialized_FalseByDefault()
	{
		using ImGuiContext context = new(_mockProvider.Object);
		Assert.IsFalse(context.IsInitialized);
	}

	[TestMethod]
	public void Initialize_CreatesContextViaProvider()
	{
		nint fakeContext = 0x1234;
		_mockProvider.Setup(p => p.CreateContext()).Returns(fakeContext);

		using ImGuiContext context = new(_mockProvider.Object);
		bool result = context.Initialize();

		Assert.IsTrue(result);
		Assert.IsTrue(context.IsInitialized);
		_mockProvider.Verify(p => p.CreateContext(), Times.Once);
		_mockProvider.Verify(p => p.SetCurrentContext(fakeContext), Times.Once);
	}

	[TestMethod]
	public void Initialize_ReturnsFalseWhenProviderReturnsZero()
	{
		_mockProvider.Setup(p => p.CreateContext()).Returns(nint.Zero);

		using ImGuiContext context = new(_mockProvider.Object);
		bool result = context.Initialize();

		Assert.IsFalse(result);
		Assert.IsFalse(context.IsInitialized);
	}

	[TestMethod]
	public void Initialize_ReturnsTrueIfAlreadyInitialized()
	{
		nint fakeContext = 0x1234;
		_mockProvider.Setup(p => p.CreateContext()).Returns(fakeContext);

		using ImGuiContext context = new(_mockProvider.Object);
		context.Initialize();
		bool result = context.Initialize();

		Assert.IsTrue(result);
		_mockProvider.Verify(p => p.CreateContext(), Times.Once);
	}

	[TestMethod]
	public void AddBackend_SetsContextOnBackendWhenInitialized()
	{
		nint fakeContext = 0x1234;
		_mockProvider.Setup(p => p.CreateContext()).Returns(fakeContext);
		Mock<IImGuiBackend> mockBackend = new();

		using ImGuiContext context = new(_mockProvider.Object);
		context.Initialize();
		context.AddBackend(mockBackend.Object);

		mockBackend.Verify(b => b.SetCurrentContext(fakeContext), Times.Once);
	}

	[TestMethod]
	public void AddBackend_SameBackendTwice_RunsItOncePerCall()
	{
		nint fakeContext = 0x1234;
		_mockProvider.Setup(p => p.CreateContext()).Returns(fakeContext);
		Mock<IPlatformBackend> combined = new();
		IRendererBackend asRenderer = combined.As<IRendererBackend>().Object;
		Assert.AreSame<IImGuiBackend>(combined.Object, asRenderer);
		combined.Setup(b => b.Initialize()).Returns(true);

		ImGuiContext context = new(_mockProvider.Object);
		context.Initialize();
		context.AddBackend(combined.Object);
		context.AddBackend(asRenderer);
		Assert.IsTrue(context.InitializeBackends());
		context.BeginFrame();
		context.EndFrame();
		context.Dispose();

		combined.Verify(b => b.Initialize(), Times.Once);
		combined.Verify(b => b.NewFrame(), Times.Once);
		combined.Verify(b => b.RenderDrawData(It.IsAny<nint>()), Times.Once);
		combined.Verify(b => b.Shutdown(), Times.Once);
	}

	[TestMethod]
	public void RemoveBackend_AfterAddingItTwice_LeavesItUncalled()
	{
		nint fakeContext = 0x1234;
		_mockProvider.Setup(p => p.CreateContext()).Returns(fakeContext);
		Mock<IImGuiBackend> backend = new();
		backend.Setup(b => b.Initialize()).Returns(true);

		ImGuiContext context = new(_mockProvider.Object);
		context.Initialize();
		context.AddBackend(backend.Object);
		context.AddBackend(backend.Object);
		Assert.IsTrue(context.InitializeBackends());
		context.RemoveBackend(backend.Object);
		backend.Invocations.Clear();

		context.BeginFrame();
		context.EndFrame();
		context.Dispose();

		backend.Verify(b => b.NewFrame(), Times.Never);
		backend.Verify(b => b.RenderDrawData(It.IsAny<nint>()), Times.Never);
		backend.Verify(b => b.Shutdown(), Times.Never);
	}

	[TestMethod]
	public void AddBackend_ThrowsOnNull()
	{
		using ImGuiContext context = new(_mockProvider.Object);
		Assert.ThrowsExactly<ArgumentNullException>(() => context.AddBackend(null!));
	}

	[TestMethod]
	public void AddBackend_DoesNotSetContextWhenNotInitialized()
	{
		Mock<IImGuiBackend> mockBackend = new();

		using ImGuiContext context = new(_mockProvider.Object);
		context.AddBackend(mockBackend.Object);

		mockBackend.Verify(b => b.SetCurrentContext(It.IsAny<nint>()), Times.Never);
	}

	[TestMethod]
	public void InitializeBackends_CallsInitializeOnAllBackends()
	{
		nint fakeContext = 0x1234;
		_mockProvider.Setup(p => p.CreateContext()).Returns(fakeContext);
		Mock<IImGuiBackend> backend1 = new();
		Mock<IImGuiBackend> backend2 = new();
		backend1.Setup(b => b.Initialize()).Returns(true);
		backend2.Setup(b => b.Initialize()).Returns(true);

		using ImGuiContext context = new(_mockProvider.Object);
		context.Initialize();
		context.AddBackend(backend1.Object);
		context.AddBackend(backend2.Object);
		bool result = context.InitializeBackends();

		Assert.IsTrue(result);
		backend1.Verify(b => b.Initialize(), Times.Once);
		backend2.Verify(b => b.Initialize(), Times.Once);
	}

	[TestMethod]
	public void InitializeBackends_ReturnsFalseIfAnyFails()
	{
		nint fakeContext = 0x1234;
		_mockProvider.Setup(p => p.CreateContext()).Returns(fakeContext);
		Mock<IImGuiBackend> backend1 = new();
		Mock<IImGuiBackend> backend2 = new();
		backend1.Setup(b => b.Initialize()).Returns(true);
		backend2.Setup(b => b.Initialize()).Returns(false);

		using ImGuiContext context = new(_mockProvider.Object);
		context.Initialize();
		context.AddBackend(backend1.Object);
		context.AddBackend(backend2.Object);
		bool result = context.InitializeBackends();

		Assert.IsFalse(result);
	}

	[TestMethod]
	public void InitializeBackends_WithNoBackends_ReturnsTrue()
	{
		using ImGuiContext context = new(_mockProvider.Object);
		bool result = context.InitializeBackends();

		Assert.IsTrue(result);
	}

	[TestMethod]
	public void BeginFrame_ThrowsIfNotInitialized()
	{
		using ImGuiContext context = new(_mockProvider.Object);
		Assert.ThrowsExactly<InvalidOperationException>(context.BeginFrame);
	}

	[TestMethod]
	public void BeginFrame_CallsBackendsBeforeProvider()
	{
		nint fakeContext = 0x1234;
		_mockProvider.Setup(p => p.CreateContext()).Returns(fakeContext);
		Mock<IImGuiBackend> mockBackend = new();
		int callOrder = 0;
		int backendNewFrameOrder = 0;
		int providerNewFrameOrder = 0;
		mockBackend.Setup(b => b.NewFrame()).Callback(() => backendNewFrameOrder = ++callOrder);
		_mockProvider.Setup(p => p.NewFrame()).Callback(() => providerNewFrameOrder = ++callOrder);

		using ImGuiContext context = new(_mockProvider.Object);
		context.Initialize();
		context.AddBackend(mockBackend.Object);
		context.BeginFrame();

		Assert.IsTrue(backendNewFrameOrder < providerNewFrameOrder,
			"Backend.NewFrame must be called before Provider.NewFrame");
	}

	[TestMethod]
	public void BeginFrame_SetsCurrentContext()
	{
		nint fakeContext = 0x1234;
		_mockProvider.Setup(p => p.CreateContext()).Returns(fakeContext);

		using ImGuiContext context = new(_mockProvider.Object);
		context.Initialize();
		_mockProvider.Invocations.Clear();
		context.BeginFrame();

		_mockProvider.Verify(p => p.SetCurrentContext(fakeContext), Times.Once);
	}

	[TestMethod]
	public void EndFrame_ThrowsIfNotInitialized()
	{
		using ImGuiContext context = new(_mockProvider.Object);
		Assert.ThrowsExactly<InvalidOperationException>(context.EndFrame);
	}

	[TestMethod]
	public void EndFrame_CallsRenderAndDrawData()
	{
		nint fakeContext = 0x1234;
		nint fakeDrawData = 0x5678;
		_mockProvider.Setup(p => p.CreateContext()).Returns(fakeContext);
		_mockProvider.Setup(p => p.GetDrawData()).Returns(fakeDrawData);
		Mock<IImGuiBackend> mockBackend = new();

		using ImGuiContext context = new(_mockProvider.Object);
		context.Initialize();
		context.AddBackend(mockBackend.Object);
		context.EndFrame();

		_mockProvider.Verify(p => p.Render(), Times.Once);
		_mockProvider.Verify(p => p.GetDrawData(), Times.Once);
		mockBackend.Verify(b => b.RenderDrawData(fakeDrawData), Times.Once);
		_mockProvider.Verify(p => p.UpdatePlatformWindows(), Times.Once);
		_mockProvider.Verify(p => p.RenderPlatformWindowsDefault(), Times.Once);
	}

	[TestMethod]
	public void Dispose_ShutsDownBackendsWithoutDisposingWhatItDoesNotOwn()
	{
		nint fakeContext = 0x1234;
		_mockProvider.Setup(p => p.CreateContext()).Returns(fakeContext);
		Mock<IImGuiBackend> mockBackend = new();
		mockBackend.Setup(b => b.Initialize()).Returns(true);

		ImGuiContext context = new(_mockProvider.Object);
		context.Initialize();
		context.AddBackend(mockBackend.Object);
		Assert.IsTrue(context.InitializeBackends());
		context.Dispose();

		mockBackend.Verify(b => b.Shutdown(), Times.Once);
		mockBackend.Verify(b => b.Dispose(), Times.Never);
		_mockProvider.Verify(p => p.DestroyContext(fakeContext), Times.Once);
		_mockProvider.Verify(p => p.Dispose(), Times.Never);
	}

	[TestMethod]
	public void Dispose_OfOneContextLeavesTheSharedProviderToTheContainer()
	{
		_mockProvider.Setup(p => p.CreateContext()).Returns(0x1234);
		ServiceCollection services = new();
		services.AddImGui(_ => _mockProvider.Object);

		using (ServiceProvider container = services.BuildServiceProvider())
		{
			ImGuiContext first = container.GetRequiredService<ImGuiContext>();
			ImGuiContext second = container.GetRequiredService<ImGuiContext>();
			Assert.AreNotSame(first, second);

			first.Initialize();
			first.Dispose();

			_mockProvider.Verify(p => p.Dispose(), Times.Never);
		}

		_mockProvider.Verify(p => p.Dispose(), Times.Once);
	}

	[TestMethod]
	public void Dispose_OfTheContainerDisposesEachBackendOnce()
	{
		Mock<IImGuiBackend> mockBackend = new();
		mockBackend.Setup(b => b.Initialize()).Returns(true);
		ServiceCollection services = new();
		services.AddImGui(_ => _mockProvider.Object);
		services.AddTransient(_ => mockBackend.Object);

		using (ServiceProvider container = services.BuildServiceProvider())
		{
			ImGuiContext context = container.GetRequiredService<ImGuiContext>();
			context.AddBackend(container.GetRequiredService<IImGuiBackend>());
			Assert.IsTrue(context.InitializeBackends());
			context.Dispose();

			mockBackend.Verify(b => b.Shutdown(), Times.Once);
			mockBackend.Verify(b => b.Dispose(), Times.Never);
		}

		mockBackend.Verify(b => b.Dispose(), Times.Once);
	}

	[TestMethod]
	public void Dispose_DoesNotShutDownABackendThatNeverInitialized()
	{
		_mockProvider.Setup(p => p.CreateContext()).Returns(0x1234);
		Mock<IImGuiBackend> neverInitialized = new();

		ImGuiContext context = new(_mockProvider.Object);
		context.Initialize();
		context.AddBackend(neverInitialized.Object);
		context.Dispose();

		neverInitialized.Verify(b => b.Shutdown(), Times.Never);
	}

	[TestMethod]
	public void InitializeBackends_WhenOneFails_ShutsDownTheOnesItInitializedInReverseOrder()
	{
		_mockProvider.Setup(p => p.CreateContext()).Returns(0x1234);
		List<string> calls = [];
		Mock<IImGuiBackend> platform = RecordingMock("platform", initializes: true, calls);
		Mock<IImGuiBackend> renderer = RecordingMock("renderer", initializes: true, calls);
		Mock<IImGuiBackend> failing = RecordingMock("failing", initializes: false, calls);
		Mock<IImGuiBackend> later = RecordingMock("later", initializes: true, calls);

		ImGuiContext context = new(_mockProvider.Object);
		context.Initialize();
		context.AddBackend(platform.Object);
		context.AddBackend(renderer.Object);
		context.AddBackend(failing.Object);
		context.AddBackend(later.Object);

		Assert.IsFalse(context.InitializeBackends());
		Assert.AreSequenceEqual(
			new List<string>
			{
				"platform.Initialize", "renderer.Initialize", "failing.Initialize",
				"renderer.Shutdown", "platform.Shutdown",
			},
			calls);

		calls.Clear();
		context.Dispose();

		Assert.IsEmpty(calls, $"Dispose shut down backends the failed initialization had already rolled back: {string.Join(", ", calls)}");
	}

	[TestMethod]
	public void InitializeBackends_CalledAgain_InitializesOnlyBackendsAddedSince()
	{
		_mockProvider.Setup(p => p.CreateContext()).Returns(0x1234);
		List<string> calls = [];
		Mock<IImGuiBackend> first = RecordingMock("first", initializes: true, calls);
		Mock<IImGuiBackend> second = RecordingMock("second", initializes: true, calls);

		ImGuiContext context = new(_mockProvider.Object);
		context.Initialize();
		context.AddBackend(first.Object);
		Assert.IsTrue(context.InitializeBackends());
		Assert.IsTrue(context.InitializeBackends());
		context.AddBackend(second.Object);
		Assert.IsTrue(context.InitializeBackends());
		context.Dispose();

		Assert.AreSequenceEqual(
			new List<string> { "first.Initialize", "second.Initialize", "first.Shutdown", "second.Shutdown" },
			calls);
	}

	private static Mock<IImGuiBackend> RecordingMock(string name, bool initializes, List<string> calls)
	{
		Mock<IImGuiBackend> backend = new();
		backend.Setup(b => b.Initialize()).Returns(() =>
		{
			calls.Add($"{name}.Initialize");
			return initializes;
		});
		backend.Setup(b => b.Shutdown()).Callback(() => calls.Add($"{name}.Shutdown"));
		return backend;
	}

	[TestMethod]
	public void Dispose_OfTheContainerShutsBackendsDownBeforeDisposingThem()
	{
		// The README resolves the context before the backends. The container disposes in reverse
		// order of creation, so it used to dispose the backends first and the context then shut
		// down backends that were already disposed (#120).
		_mockProvider.Setup(p => p.CreateContext()).Returns(0x1234);
		List<string> events = [];
		ServiceCollection services = new();
		services.AddImGui(_ => _mockProvider.Object);
		services.AddImGuiBackend(_ => new RecordingPlatformBackend("platform", events));
		services.AddImGuiBackend(_ => new RecordingRendererBackend("renderer", events));

		using (ServiceProvider container = services.BuildServiceProvider())
		{
			ImGuiContext context = container.GetRequiredService<ImGuiContext>();
			context.Initialize();
			context.AddBackend(container.GetRequiredService<IPlatformBackend>());
			context.AddBackend(container.GetRequiredService<IRendererBackend>());
			Assert.IsTrue(context.InitializeBackends());
		}

		string[] names = ["platform", "renderer"];
		foreach (string name in names)
		{
			int shutdown = events.IndexOf($"{name}.Shutdown");
			Assert.IsGreaterThanOrEqualTo(0, shutdown, $"{name} was not shut down before it was disposed: {string.Join(", ", events)}");
			int disposed = events.IndexOf($"{name}.Dispose");
			Assert.IsGreaterThanOrEqualTo(0, disposed, $"{name} was never disposed");
			Assert.IsLessThan(disposed, shutdown, $"{name} was shut down after it was disposed: {string.Join(", ", events)}");
		}
	}

	[TestMethod]
	public void Resolving_TheContextLeavesTransientBackendsUncreated()
	{
		int created = 0;
		ServiceCollection services = new();
		services.AddImGui(_ => _mockProvider.Object);
		services.AddTransient<IImGuiBackend>(_ =>
		{
			created++;
			return new RecordingPlatformBackend("transient", []);
		});

		using ServiceProvider container = services.BuildServiceProvider();
		_ = container.GetRequiredService<ImGuiContext>();

		Assert.AreEqual(0, created);
	}

	[TestMethod]
	public void Dispose_SafeToCallTwice()
	{
		nint fakeContext = 0x1234;
		_mockProvider.Setup(p => p.CreateContext()).Returns(fakeContext);

		ImGuiContext context = new(_mockProvider.Object);
		context.Initialize();
		context.Dispose();
		context.Dispose();

		_mockProvider.Verify(p => p.DestroyContext(fakeContext), Times.Once);
		_mockProvider.Verify(p => p.Dispose(), Times.Never);
	}

	/// <summary>
	/// Two contexts on one shared provider, as with two windows. Before ktsu-dev/ImGuiProvider#71
	/// disposing A shut A's backends down while B was current, so they tore down B's backend state.
	/// </summary>
	[TestMethod]
	public void Dispose_ShutsBackendsDownWithItsOwnContextCurrent_AndLeavesTheOtherCurrent()
	{
		nint a = 0x1000;
		nint b = 0x2000;
		nint current = nint.Zero;
		_mockProvider.SetupSequence(p => p.CreateContext()).Returns(a).Returns(b);
		_mockProvider.Setup(p => p.GetCurrentContext()).Returns(() => current);
		_mockProvider.Setup(p => p.SetCurrentContext(It.IsAny<nint>())).Callback<nint>(c => current = c);
		_mockProvider.Setup(p => p.DestroyContext(It.IsAny<nint>())).Callback<nint>(c =>
		{
			if (current == c)
			{
				current = nint.Zero;
			}
		});

		List<nint> currentAtShutdown = [];
		Mock<IImGuiBackend> backendOfA = new();
		backendOfA.Setup(x => x.Initialize()).Returns(true);
		backendOfA.Setup(x => x.Shutdown()).Callback(() => currentAtShutdown.Add(current));

		ImGuiContext contextA = new(_mockProvider.Object);
		using ImGuiContext contextB = new(_mockProvider.Object);
		contextA.Initialize();
		contextA.AddBackend(backendOfA.Object);
		Assert.IsTrue(contextA.InitializeBackends());
		contextB.Initialize();
		Assert.AreEqual(b, current);

		contextA.Dispose();

		Assert.AreSequenceEqual(new List<nint> { a }, currentAtShutdown, "A's backend shut down against another context.");
		Assert.AreEqual(b, current, "B is no longer current after disposing A.");
		_mockProvider.Verify(p => p.DestroyContext(a), Times.Once);
	}

	/// <summary>
	/// Two contexts on one shared provider, with B initialized last. Before ktsu-dev/ImGuiProvider#100
	/// A's backends initialized against whichever context was current, so they attached to B's io.
	/// </summary>
	[TestMethod]
	public void InitializeBackends_InitializesWithItsOwnContextCurrent_AndLeavesTheOtherCurrent()
	{
		nint a = 0x1000;
		nint b = 0x2000;
		nint current = nint.Zero;
		_mockProvider.SetupSequence(p => p.CreateContext()).Returns(a).Returns(b);
		_mockProvider.Setup(p => p.GetCurrentContext()).Returns(() => current);
		_mockProvider.Setup(p => p.SetCurrentContext(It.IsAny<nint>())).Callback<nint>(c => current = c);

		List<nint> currentAtInitialize = [];
		Mock<IImGuiBackend> platformOfA = new();
		platformOfA.Setup(x => x.Initialize()).Callback(() => currentAtInitialize.Add(current)).Returns(true);
		Mock<IImGuiBackend> rendererOfA = new();
		rendererOfA.Setup(x => x.Initialize()).Callback(() => currentAtInitialize.Add(current)).Returns(true);

		using ImGuiContext contextA = new(_mockProvider.Object);
		using ImGuiContext contextB = new(_mockProvider.Object);
		contextA.Initialize();
		contextA.AddBackend(platformOfA.Object);
		contextA.AddBackend(rendererOfA.Object);
		contextB.Initialize();
		Assert.AreEqual(b, current);

		Assert.IsTrue(contextA.InitializeBackends());

		Assert.AreSequenceEqual(new List<nint> { a, a }, currentAtInitialize, "A's backends initialized against another context.");
		Assert.AreEqual(b, current, "B is no longer current after initializing A's backends.");
	}

	/// <summary>
	/// A backend that fails to initialize still leaves the previously current context current.
	/// </summary>
	[TestMethod]
	public void InitializeBackends_WhenABackendFails_LeavesTheOtherContextCurrent()
	{
		nint a = 0x1000;
		nint b = 0x2000;
		nint current = nint.Zero;
		_mockProvider.SetupSequence(p => p.CreateContext()).Returns(a).Returns(b);
		_mockProvider.Setup(p => p.GetCurrentContext()).Returns(() => current);
		_mockProvider.Setup(p => p.SetCurrentContext(It.IsAny<nint>())).Callback<nint>(c => current = c);

		nint currentAtInitialize = nint.Zero;
		Mock<IImGuiBackend> backendOfA = new();
		backendOfA.Setup(x => x.Initialize()).Callback(() => currentAtInitialize = current).Returns(false);

		using ImGuiContext contextA = new(_mockProvider.Object);
		using ImGuiContext contextB = new(_mockProvider.Object);
		contextA.Initialize();
		contextA.AddBackend(backendOfA.Object);
		contextB.Initialize();

		Assert.IsFalse(contextA.InitializeBackends());

		Assert.AreEqual(a, currentAtInitialize);
		Assert.AreEqual(b, current);
	}

	[TestMethod]
	public void InitializeBackends_WhenABackendFails_RollsBackWithItsOwnContextAndRestoresTheOther()
	{
		nint a = 0x1000;
		nint b = 0x2000;
		nint current = nint.Zero;
		_mockProvider.SetupSequence(p => p.CreateContext()).Returns(a).Returns(b);
		_mockProvider.Setup(p => p.GetCurrentContext()).Returns(() => current);
		_mockProvider.Setup(p => p.SetCurrentContext(It.IsAny<nint>())).Callback<nint>(c => current = c);

		nint currentAtShutdown = nint.Zero;
		Mock<IImGuiBackend> initialized = new();
		initialized.Setup(x => x.Initialize()).Returns(true);
		initialized.Setup(x => x.Shutdown()).Callback(() => currentAtShutdown = current);
		Mock<IImGuiBackend> failing = new();
		failing.Setup(x => x.Initialize()).Returns(false);

		using ImGuiContext contextA = new(_mockProvider.Object);
		using ImGuiContext contextB = new(_mockProvider.Object);
		contextA.Initialize();
		contextA.AddBackend(initialized.Object);
		contextA.AddBackend(failing.Object);
		contextB.Initialize();

		Assert.IsFalse(contextA.InitializeBackends());

		Assert.AreEqual(a, currentAtShutdown);
		Assert.AreEqual(b, current);
		initialized.Verify(x => x.Shutdown(), Times.Once);
		failing.Verify(x => x.Shutdown(), Times.Never);
	}

	/// <summary>
	/// Two contexts on one provider whose backends share one native module, which, like the
	/// Hexa.NET.ImGui backends, has a single current context of its own that
	/// <see cref="IImGuiBackend.SetCurrentContext"/> sets. Before ktsu-dev/ImGuiProvider#110 only
	/// InitializeBackends and RemoveBackend pointed the backends at their context, so after B was
	/// initialized A's frames and A's shutdown ran against B.
	/// </summary>
	private sealed class TwoContextsSharingABackendModule
	{
		public const nint A = 0x1000;
		public const nint B = 0x2000;

		public nint ProviderCurrent { get; private set; }
		public nint BackendModuleCurrent { get; private set; }
		public List<(string Call, nint Context)> CallsOfA { get; } = [];
		public ImGuiContext ContextA { get; }
		public ImGuiContext ContextB { get; }

		public TwoContextsSharingABackendModule(Mock<IImGuiProvider> provider)
		{
			provider.SetupSequence(p => p.CreateContext()).Returns(A).Returns(B);
			provider.Setup(p => p.GetCurrentContext()).Returns(() => ProviderCurrent);
			provider.Setup(p => p.SetCurrentContext(It.IsAny<nint>())).Callback<nint>(c => ProviderCurrent = c);
			provider.Setup(p => p.DestroyContext(It.IsAny<nint>())).Callback<nint>(c =>
			{
				if (ProviderCurrent == c)
				{
					ProviderCurrent = nint.Zero;
				}
			});

			ContextA = new(provider.Object);
			ContextB = new(provider.Object);
			ContextA.Initialize();
			ContextA.AddBackend(Backend(recordCalls: true));
			Assert.IsTrue(ContextA.InitializeBackends());
			ContextB.Initialize();
			ContextB.AddBackend(Backend(recordCalls: false));
			Assert.IsTrue(ContextB.InitializeBackends());
			Assert.AreEqual(B, BackendModuleCurrent);
			CallsOfA.Clear();
		}

		private IImGuiBackend Backend(bool recordCalls)
		{
			Mock<IImGuiBackend> backend = new();
			backend.Setup(x => x.SetCurrentContext(It.IsAny<nint>())).Callback<nint>(c => BackendModuleCurrent = c);
			backend.Setup(x => x.Initialize()).Returns(true);
			if (recordCalls)
			{
				backend.Setup(x => x.NewFrame()).Callback(() => CallsOfA.Add((nameof(IImGuiBackend.NewFrame), BackendModuleCurrent)));
				backend.Setup(x => x.RenderDrawData(It.IsAny<nint>())).Callback(() => CallsOfA.Add((nameof(IImGuiBackend.RenderDrawData), BackendModuleCurrent)));
				backend.Setup(x => x.Shutdown()).Callback(() => CallsOfA.Add((nameof(IImGuiBackend.Shutdown), BackendModuleCurrent)));
			}

			return backend.Object;
		}
	}

	[TestMethod]
	public void Frame_OnAContextAfterAnotherInitializedItsBackends_RunsTheBackendsAgainstItsOwnContext()
	{
		TwoContextsSharingABackendModule setup = new(_mockProvider);

		setup.ContextA.BeginFrame();
		setup.ContextA.EndFrame();

		Assert.AreSequenceEqual(
			new List<(string, nint)>
			{
				(nameof(IImGuiBackend.NewFrame), TwoContextsSharingABackendModule.A),
				(nameof(IImGuiBackend.RenderDrawData), TwoContextsSharingABackendModule.A),
			},
			setup.CallsOfA,
			"A's backend ran against another context.");
	}

	[TestMethod]
	public void Dispose_ShutsBackendsDownAgainstItsOwnContext_AndLeavesNoneOnTheDestroyedContext()
	{
		TwoContextsSharingABackendModule setup = new(_mockProvider);

		setup.ContextA.Dispose();

		Assert.AreSequenceEqual(
			new List<(string, nint)> { (nameof(IImGuiBackend.Shutdown), TwoContextsSharingABackendModule.A) },
			setup.CallsOfA,
			"A's backend shut down against another context.");
		Assert.AreEqual(TwoContextsSharingABackendModule.B, setup.BackendModuleCurrent, "The backends were left on A's destroyed context.");
		Assert.AreEqual(TwoContextsSharingABackendModule.B, setup.ProviderCurrent);

		setup.ContextB.Dispose();

		Assert.AreEqual(nint.Zero, setup.BackendModuleCurrent, "The backends were left on B's destroyed context.");
	}

	[TestMethod]
	public void Dispose_OfTheContextTheBackendsLastPointedAt_LeavesNoneOnIt()
	{
		TwoContextsSharingABackendModule setup = new(_mockProvider);
		setup.ContextA.BeginFrame();
		setup.ContextA.EndFrame();

		setup.ContextB.Dispose();
		setup.ContextA.Dispose();

		Assert.AreEqual(nint.Zero, setup.BackendModuleCurrent, "The backends were left on a destroyed context.");
		Assert.AreEqual(TwoContextsSharingABackendModule.A, setup.CallsOfA[^1].Context, "A's backend shut down against another context.");
	}

	/// <summary>
	/// Disposing the context that is already current leaves no context current, as destroying it does.
	/// </summary>
	[TestMethod]
	public void Dispose_OfTheCurrentContext_DoesNotRestoreIt()
	{
		nint a = 0x1000;
		nint current = nint.Zero;
		_mockProvider.Setup(p => p.CreateContext()).Returns(a);
		_mockProvider.Setup(p => p.GetCurrentContext()).Returns(() => current);
		_mockProvider.Setup(p => p.SetCurrentContext(It.IsAny<nint>())).Callback<nint>(c => current = c);
		_mockProvider.Setup(p => p.DestroyContext(It.IsAny<nint>())).Callback<nint>(c =>
		{
			if (current == c)
			{
				current = nint.Zero;
			}
		});

		ImGuiContext context = new(_mockProvider.Object);
		context.Initialize();
		context.Dispose();

		Assert.AreEqual(nint.Zero, current);
	}

	[TestMethod]
	public void Initialize_AfterDisposeThrowsAndCreatesNoSecondContext()
	{
		_mockProvider.Setup(p => p.CreateContext()).Returns(0x1234);

		ImGuiContext context = new(_mockProvider.Object);
		context.Initialize();
		context.Dispose();

		Assert.ThrowsExactly<ObjectDisposedException>(() => context.Initialize());
		_mockProvider.Verify(p => p.CreateContext(), Times.Once);
		Assert.IsFalse(context.IsInitialized);
	}

	[TestMethod]
	public void Initialize_AfterDisposeOfAnUninitializedContextThrows()
	{
		ImGuiContext context = new(_mockProvider.Object);
		context.Dispose();

		Assert.ThrowsExactly<ObjectDisposedException>(() => context.Initialize());
		_mockProvider.Verify(p => p.CreateContext(), Times.Never);
	}

	[TestMethod]
	public void LifecycleMethods_AfterDisposeThrowObjectDisposedException()
	{
		_mockProvider.Setup(p => p.CreateContext()).Returns(0x1234);
		Mock<IImGuiBackend> backend = new();

		ImGuiContext context = new(_mockProvider.Object);
		context.Initialize();
		context.Dispose();

		Assert.ThrowsExactly<ObjectDisposedException>(() => context.AddBackend(backend.Object));
		Assert.ThrowsExactly<ObjectDisposedException>(() => context.InitializeBackends());
		Assert.ThrowsExactly<ObjectDisposedException>(context.BeginFrame);
		Assert.ThrowsExactly<ObjectDisposedException>(context.EndFrame);
		backend.Verify(b => b.SetCurrentContext(It.IsAny<nint>()), Times.Never);
		backend.Verify(b => b.Initialize(), Times.Never);
	}

	[TestMethod]
	public void RemoveBackend_RemovesFromList()
	{
		nint fakeContext = 0x1234;
		_mockProvider.Setup(p => p.CreateContext()).Returns(fakeContext);
		Mock<IImGuiBackend> mockBackend = new();
		mockBackend.Setup(b => b.Initialize()).Returns(true);

		using ImGuiContext context = new(_mockProvider.Object);
		context.Initialize();
		context.AddBackend(mockBackend.Object);
		context.RemoveBackend(mockBackend.Object);
		context.InitializeBackends();

		mockBackend.Verify(b => b.Initialize(), Times.Never);
	}

	[TestMethod]
	public void RemoveBackend_ShutsDownAnInitializedBackendOnceWithTheContextCurrent()
	{
		nint fakeContext = 0x1234;
		_mockProvider.Setup(p => p.CreateContext()).Returns(fakeContext);
		Mock<IImGuiBackend> mockBackend = new();
		mockBackend.Setup(b => b.Initialize()).Returns(true);

		ImGuiContext context = new(_mockProvider.Object);
		context.Initialize();
		context.AddBackend(mockBackend.Object);
		Assert.IsTrue(context.InitializeBackends());

		_mockProvider.Invocations.Clear();
		context.RemoveBackend(mockBackend.Object);

		mockBackend.Verify(b => b.Shutdown(), Times.Once);
		_mockProvider.Verify(p => p.SetCurrentContext(fakeContext), Times.Once);
		mockBackend.Verify(b => b.Dispose(), Times.Never);

		context.Dispose();

		mockBackend.Verify(b => b.Shutdown(), Times.Once);
		mockBackend.Verify(b => b.Dispose(), Times.Never);
	}

	[TestMethod]
	public void RemoveBackend_DoesNotShutDownABackendThatNeverInitialized()
	{
		nint fakeContext = 0x1234;
		_mockProvider.Setup(p => p.CreateContext()).Returns(fakeContext);
		Mock<IImGuiBackend> mockBackend = new();

		using ImGuiContext context = new(_mockProvider.Object);
		context.Initialize();
		context.AddBackend(mockBackend.Object);
		context.RemoveBackend(mockBackend.Object);

		mockBackend.Verify(b => b.Shutdown(), Times.Never);
	}

	[TestMethod]
	public void RemoveBackend_DoesNotShutDownABackendWhoseInitializeFailed()
	{
		Mock<IImGuiBackend> mockBackend = new();
		mockBackend.Setup(b => b.Initialize()).Returns(false);

		using ImGuiContext context = new(_mockProvider.Object);
		context.AddBackend(mockBackend.Object);
		Assert.IsFalse(context.InitializeBackends());
		context.RemoveBackend(mockBackend.Object);

		mockBackend.Verify(b => b.Shutdown(), Times.Never);
	}

	[TestMethod]
	public void RemoveBackend_RemovesOnlyTheRequestedInstance()
	{
		Mock<IImGuiBackend> first = new();
		Mock<IImGuiBackend> second = new();
		first.Setup(b => b.Equals(second.Object)).Returns(true);
		second.Setup(b => b.Equals(first.Object)).Returns(true);
		first.Setup(b => b.Initialize()).Returns(true);
		second.Setup(b => b.Initialize()).Returns(true);
		Assert.AreNotSame(first.Object, second.Object);
		Assert.IsTrue(first.Object.Equals(second.Object));

		_mockProvider.Setup(p => p.CreateContext()).Returns(0x1234);
		using ImGuiContext context = new(_mockProvider.Object);
		Assert.IsTrue(context.Initialize());
		context.AddBackend(first.Object);
		context.AddBackend(second.Object);
		Assert.IsTrue(context.InitializeBackends());
		context.RemoveBackend(second.Object);
		context.BeginFrame();
		context.EndFrame();

		first.Verify(b => b.NewFrame(), Times.Once);
		second.Verify(b => b.NewFrame(), Times.Never);
		first.Verify(b => b.Shutdown(), Times.Never);
		second.Verify(b => b.Shutdown(), Times.Once);
	}

	[TestMethod]
	public void RemoveBackend_OfABackendNotInTheContextDoesNothing()
	{
		Mock<IImGuiBackend> added = new();
		added.Setup(b => b.Initialize()).Returns(true);
		Mock<IImGuiBackend> stranger = new();

		using ImGuiContext context = new(_mockProvider.Object);
		context.AddBackend(added.Object);
		context.InitializeBackends();
		context.RemoveBackend(stranger.Object);

		stranger.Verify(b => b.Shutdown(), Times.Never);
		added.Verify(b => b.Shutdown(), Times.Never);
	}

	[TestMethod]
	public void RemoveBackend_NullDoesNotThrow()
	{
		using ImGuiContext context = new(_mockProvider.Object);
		context.RemoveBackend(null!);
	}
	private class RecordingBackend(string name, List<string> events) : IImGuiBackend
	{
		private bool _disposed;

		public string Name => name;
		public bool Initialize() => true;
		public void Shutdown() => events.Add(_disposed ? $"{name}.Shutdown(after dispose)" : $"{name}.Shutdown");
		public void NewFrame() { }
		public void RenderDrawData(nint drawData) { }
		public void SetCurrentContext(nint context) { }

		public void Dispose()
		{
			if (!_disposed)
			{
				_disposed = true;
				events.Add($"{name}.Dispose");
			}
		}
	}

	private sealed class RecordingPlatformBackend(string name, List<string> events) : RecordingBackend(name, events), IPlatformBackend
	{
		public void ProcessEvents() { }
	}

	private sealed class RecordingRendererBackend(string name, List<string> events) : RecordingBackend(name, events), IRendererBackend
	{
		public bool CreateDeviceObjects() => true;
		public void InvalidateDeviceObjects() { }
	}
}
