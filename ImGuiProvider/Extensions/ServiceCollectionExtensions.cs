// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ImGuiProvider.Extensions;

using ImGuiProvider.Implementations.HexaNet;
using ImGuiProvider.Interfaces;
using ImGuiProvider.Services;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Extension methods for registering ImGui services with dependency injection containers
/// </summary>
public static class ServiceCollectionExtensions
{
	/// <summary>
	/// Adds ImGui services using Hexa.NET.ImGui implementation
	/// </summary>
	/// <param name="services">The service collection</param>
	/// <returns>The service collection for chaining</returns>
	public static IServiceCollection AddImGui(this IServiceCollection services)
	{
		services.AddSingleton<IImGuiProvider, HexaNetImGuiProvider>();
		services.AddTransient(CreateContext);

		return services;
	}

	/// <summary>
	/// Adds ImGui services with custom provider
	/// </summary>
	/// <typeparam name="TProvider">The provider implementation type</typeparam>
	/// <param name="services">The service collection</param>
	/// <returns>The service collection for chaining</returns>
	public static IServiceCollection AddImGui<TProvider>(this IServiceCollection services)
		where TProvider : class, IImGuiProvider
	{
		services.AddSingleton<IImGuiProvider, TProvider>();
		services.AddTransient(CreateContext);

		return services;
	}

	/// <summary>
	/// Adds ImGui services with factory for custom configuration
	/// </summary>
	/// <param name="services">The service collection</param>
	/// <param name="factory">Factory function to create the provider</param>
	/// <returns>The service collection for chaining</returns>
	public static IServiceCollection AddImGui(
		this IServiceCollection services,
		Func<IServiceProvider, IImGuiProvider> factory)
	{
		services.AddSingleton(factory);
		services.AddTransient(CreateContext);

		return services;
	}

	/// <summary>
	/// Creates a context after every backend registered with <c>AddImGuiBackend</c>. The container
	/// disposes what it created in reverse order of creation, so a context created before its
	/// backends was disposed after them, and then shut down backends that were already disposed
	/// (#120). Creating the backends first makes the container dispose the context first, which
	/// shuts the backends down while they are still alive. Only the singletons registered with
	/// <c>AddImGuiBackend</c> are created here: a backend registered some other way, such as a
	/// transient one, is left to its own registration, since resolving it would build an instance
	/// nobody uses.
	/// </summary>
	private static ImGuiContext CreateContext(IServiceProvider serviceProvider)
	{
		foreach (RegisteredBackend registered in serviceProvider.GetServices<RegisteredBackend>())
		{
			_ = registered.Backend;
		}

		return new ImGuiContext(serviceProvider.GetRequiredService<IImGuiProvider>());
	}

	/// <summary>
	/// Records a backend registered with <c>AddImGuiBackend</c>, so <see cref="CreateContext"/> can
	/// create it before the context.
	/// </summary>
	private sealed class RegisteredBackend(IImGuiBackend backend)
	{
		public IImGuiBackend Backend { get; } = backend;
	}

	/// <summary>
	/// Adds a custom backend as a singleton. The backend can be resolved as <typeparamref name="TBackend"/>, as
	/// <see cref="IImGuiBackend"/>, and as <see cref="IPlatformBackend"/> and/or <see cref="IRendererBackend"/>
	/// when it implements them, and every one of those resolves to the same instance.
	/// </summary>
	/// <typeparam name="TBackend">The backend implementation type</typeparam>
	/// <param name="services">The service collection</param>
	/// <returns>The service collection for chaining</returns>
	public static IServiceCollection AddImGuiBackend<TBackend>(this IServiceCollection services)
		where TBackend : class, IImGuiBackend
	{
		services.AddSingleton<TBackend>();
		AddBackendForwards<TBackend>(services);

		return services;
	}

	/// <summary>
	/// Adds a custom backend with factory, as a singleton: the factory runs once per container. The backend
	/// can be resolved as <typeparamref name="TBackend"/>, as <see cref="IImGuiBackend"/>, and as
	/// <see cref="IPlatformBackend"/> and/or <see cref="IRendererBackend"/> when <typeparamref name="TBackend"/>
	/// implements them, and every one of those resolves to the same instance.
	/// </summary>
	/// <typeparam name="TBackend">The backend interface type</typeparam>
	/// <param name="services">The service collection</param>
	/// <param name="factory">Factory function to create the backend</param>
	/// <returns>The service collection for chaining</returns>
	public static IServiceCollection AddImGuiBackend<TBackend>(
		this IServiceCollection services,
		Func<IServiceProvider, TBackend> factory)
		where TBackend : class, IImGuiBackend
	{
		services.AddSingleton(factory);
		AddBackendForwards<TBackend>(services);

		return services;
	}

	/// <summary>
	/// Forwards each backend interface that <typeparamref name="TBackend"/> implements to the
	/// <typeparamref name="TBackend"/> registration. An interface that is <typeparamref name="TBackend"/>
	/// itself is already registered, and forwarding it to itself would recurse on resolution.
	/// A backend is stateful (a native window, a graphics device, ImGui's backend user data), and the
	/// context initializes only the instances it is given, so every forward must resolve the one
	/// <typeparamref name="TBackend"/> instance rather than build another.
	/// </summary>
	private static void AddBackendForwards<TBackend>(IServiceCollection services)
		where TBackend : class, IImGuiBackend
	{
		services.AddSingleton(serviceProvider => new RegisteredBackend(serviceProvider.GetRequiredService<TBackend>()));

		if (typeof(TBackend) != typeof(IImGuiBackend))
		{
			services.AddSingleton<IImGuiBackend>(serviceProvider => serviceProvider.GetRequiredService<TBackend>());
		}

		if (typeof(TBackend) != typeof(IPlatformBackend) && typeof(IPlatformBackend).IsAssignableFrom(typeof(TBackend)))
		{
			services.AddSingleton(serviceProvider => (IPlatformBackend)serviceProvider.GetRequiredService<TBackend>());
		}

		if (typeof(TBackend) != typeof(IRendererBackend) && typeof(IRendererBackend).IsAssignableFrom(typeof(TBackend)))
		{
			services.AddSingleton(serviceProvider => (IRendererBackend)serviceProvider.GetRequiredService<TBackend>());
		}
	}
}
