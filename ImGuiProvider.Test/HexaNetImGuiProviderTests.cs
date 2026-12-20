// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ImGuiProvider.Test;

using System.Numerics;
using Hexa.NET.ImGui;
using ImGuiProvider.Implementations.HexaNet;
using ImGuiProvider.Interfaces;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Tests that run <see cref="HexaNetImGuiProvider"/> against the native cimgui library,
/// covering the pointer and argument marshalling that a mocked provider cannot observe.
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class HexaNetImGuiProviderTests
{
	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public unsafe void GetIO_ReturnsNativeIOHandle()
	{
		using HexaNetImGuiProvider provider = new();
		nint context = provider.CreateContext();
		try
		{
			provider.SetCurrentContext(context);
			nint expected = (nint)ImGui.GetIO().Handle;

			Assert.AreEqual(expected, provider.GetIO());
		}
		finally
		{
			provider.DestroyContext(context);
		}
	}

	/// <summary>
	/// The natural .NET call: a managed <c>byte[]</c> pinned only for the call. The atlas must not
	/// keep pointing at that buffer, and must not free it when the context is destroyed: before
	/// ktsu-dev/ImGuiProvider#63 the default config let ImGui take ownership of GC memory, so it read
	/// the buffer after it was unpinned and the process aborted with <c>free(): invalid pointer</c>
	/// on <see cref="IImGuiProvider.DestroyContext"/>.
	/// </summary>
	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public void AddFontFromMemoryTTF_DefaultConfig_CopiesTheCallersBuffer() =>
		AssertFontDataIsAtlasOwnedCopy(fontCfg: 0);

	/// <summary>
	/// The same contract holds when the caller supplies a config, whatever that config says about
	/// ownership: the caller's buffer only has to live for the call.
	/// </summary>
	/// <param name="ownedByAtlas">The caller's <see cref="ImFontConfig.FontDataOwnedByAtlas"/>.</param>
	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	[DataRow(true)]
	[DataRow(false)]
	public unsafe void AddFontFromMemoryTTF_CallerConfig_CopiesTheCallersBuffer(bool ownedByAtlas)
	{
		ImFontConfigPtr config = ImGui.ImFontConfig();
		try
		{
			config.FontDataOwnedByAtlas = ownedByAtlas;
			AssertFontDataIsAtlasOwnedCopy((nint)config.Handle);
			Assert.AreEqual(ownedByAtlas, config.FontDataOwnedByAtlas, "The caller's config was modified.");
		}
		finally
		{
			config.Destroy();
		}
	}

	/// <summary>
	/// Before ktsu-dev/ImGuiProvider#118 a missing font file reached ImGui, whose assertion aborted
	/// the test host with no managed exception to catch.
	/// </summary>
	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public unsafe void AddFontFromFileTTF_MissingFile_ThrowsAndAddsNoFont()
	{
		string missing = Path.Combine(AppContext.BaseDirectory, "Fonts", "DoesNotExist.ttf");

		AssertRefusedWithoutAddingAFont<FileNotFoundException>(provider => provider.AddFontFromFileTTF(missing, 16f));
	}

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public unsafe void AddFontFromFileTTF_EmptyPath_ThrowsAndAddsNoFont() =>
		AssertRefusedWithoutAddingAFont<ArgumentException>(provider => provider.AddFontFromFileTTF(string.Empty, 16f));

	/// <summary>
	/// Before ktsu-dev/ImGuiProvider#118 a size ImGui rejects aborted the test host through its
	/// assertion, and a negative size reached <c>MemAlloc</c> and the copy before that.
	/// </summary>
	/// <param name="fontDataSize">The size passed with a buffer that really is that large, when positive.</param>
	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	[DataRow(0)]
	[DataRow(100)]
	[DataRow(-1)]
	public void AddFontFromMemoryTTF_SizeImGuiRejects_ThrowsAndAddsNoFont(int fontDataSize)
	{
		byte[] data = new byte[Math.Max(fontDataSize, 1)];

		AssertRefusedWithoutAddingAFont<ArgumentOutOfRangeException>(provider => AddFontFromMemory(provider, data, fontDataSize));
	}

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public void AddFontFromMemoryTTF_NullData_ThrowsAndAddsNoFont() =>
		AssertRefusedWithoutAddingAFont<ArgumentNullException>(provider => AddFontFromMemory(provider, null, 1000));

	private static unsafe void AddFontFromMemory(HexaNetImGuiProvider provider, byte[]? data, int fontDataSize)
	{
		fixed (byte* p = data)
		{
			provider.AddFontFromMemoryTTF(p, fontDataSize, 16f);
		}
	}

	private static void AssertRefusedWithoutAddingAFont<TException>(Action<HexaNetImGuiProvider> addFont)
		where TException : Exception
	{
		using HexaNetImGuiProvider provider = new();
		nint context = provider.CreateContext();
		try
		{
			provider.SetCurrentContext(context);

			Assert.ThrowsExactly<TException>(() => addFont(provider));
			Assert.AreEqual(0, ImGui.GetIO().Fonts.Sources.Size, "A font source was added.");
		}
		finally
		{
			provider.DestroyContext(context);
		}
	}

	private static unsafe void AssertFontDataIsAtlasOwnedCopy(nint fontCfg)
	{
		byte[] ttf = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fonts", "ProggyClean.ttf"));
		byte[] original = (byte[])ttf.Clone();

		using HexaNetImGuiProvider provider = new();
		nint context = provider.CreateContext();
		try
		{
			provider.SetCurrentContext(context);

			nint font;
			nint callerAddress;
			fixed (byte* data = ttf)
			{
				callerAddress = (nint)data;
				font = provider.AddFontFromMemoryTTF(data, ttf.Length, 13f, fontCfg);
			}

			Assert.AreNotEqual(0, font, "The font was not added.");

			// Once the call returns the caller is free to reuse its buffer.
			Array.Clear(ttf);

			ImFontAtlasPtr atlas = ImGui.GetIO().Fonts;
			ImFontConfig source = atlas.Sources[atlas.Sources.Size - 1];

			Assert.AreNotEqual(callerAddress, (nint)source.FontData, "The atlas kept a pointer into the caller's buffer.");
			Assert.AreNotEqual(0, source.FontDataOwnedByAtlas, "The atlas does not own the copy it was given.");
			Assert.AreEqual(original.Length, source.FontDataSize);
			Assert.IsTrue(
				new ReadOnlySpan<byte>(source.FontData, source.FontDataSize).SequenceEqual(original),
				"The atlas copy does not hold the caller's font data.");
		}
		finally
		{
			// Before the fix this freed GC memory and aborted the test host.
			provider.DestroyContext(context);
		}
	}

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public void Columns_DefaultFlags_DrawsBorders() =>
		Assert.AreEqual(ImGuiOldColumnFlags.None, ColumnsFlagsAfter(provider => provider.Columns("c", 2)));

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public void Columns_NoBorderFlag_HidesBorders() =>
		Assert.AreEqual(ImGuiOldColumnFlags.NoBorder, ColumnsFlagsAfter(provider => provider.Columns("c", 2, (int)ImGuiOldColumnFlags.NoBorder)));

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public void Columns_PassesEveryFlagThrough()
	{
		ImGuiOldColumnFlags flags = ImGuiOldColumnFlags.NoResize | ImGuiOldColumnFlags.NoPreserveWidths;

		Assert.AreEqual(flags, ColumnsFlagsAfter(provider => provider.Columns("c", 2, (int)flags)));
	}

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public void Columns_RepeatedWithSameFlags_KeepsCurrentSet() =>
		Assert.AreEqual(ImGuiOldColumnFlags.NoBorder, ColumnsFlagsAfter(provider =>
		{
			provider.Columns("c", 2, (int)ImGuiOldColumnFlags.NoBorder);
			provider.Columns("c", 2, (int)ImGuiOldColumnFlags.NoBorder);
		}));

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public void Columns_ChangedFlags_ReplacesCurrentSet() =>
		Assert.AreEqual(ImGuiOldColumnFlags.None, ColumnsFlagsAfter(provider =>
		{
			provider.Columns("c", 2, (int)ImGuiOldColumnFlags.NoBorder);
			provider.Columns("c", 2);
		}));

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public void Columns_CountOfOne_EndsCurrentSet() =>
		Assert.IsNull(ColumnsFlagsAfter(provider =>
		{
			provider.Columns("c", 2);
			provider.Columns("c", 1);
		}));

	/// <summary>
	/// Without a size the bar fills the available width, as native <c>ImGui::ProgressBar</c> does.
	/// Before ktsu-dev/ImGuiProvider#70 the provider passed (0, 0), which is the default item width.
	/// </summary>
	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public void ProgressBar_WithoutSize_FillsTheAvailableWidth()
	{
		(float actual, float expected) = ProgressBarWidth(
			provider => provider.ProgressBar(0.5f),
			() => ImGui.GetContentRegionAvail().X);

		Assert.AreEqual(expected, actual);
	}

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public void ProgressBar_WithoutSize_WithOverlay_FillsTheAvailableWidth()
	{
		(float actual, float expected) = ProgressBarWidth(
			provider => provider.ProgressBar(0.5f, overlay: "half"),
			() => ImGui.GetContentRegionAvail().X);

		Assert.AreEqual(expected, actual);
	}

	/// <summary>
	/// An explicit zero width still means the default item width.
	/// </summary>
	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public void ProgressBar_WithZeroSize_TakesTheItemWidth()
	{
		(float actual, float expected) = ProgressBarWidth(
			provider => provider.ProgressBar(0.5f, Vector2.Zero),
			ImGui.CalcItemWidth);

		Assert.AreEqual(expected, actual);
	}

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public void ProgressBar_WithSize_TakesThatWidth()
	{
		(float actual, float expected) = ProgressBarWidth(
			provider => provider.ProgressBar(0.5f, new Vector2(123, 0)),
			() => 123f);

		Assert.AreEqual(expected, actual);
	}

	/// <summary>
	/// Draws a progress bar in a sized window and returns its width, with the width
	/// <paramref name="expected"/> reads just before it is drawn.
	/// </summary>
	private static (float Actual, float Expected) ProgressBarWidth(Action<HexaNetImGuiProvider> draw, Func<float> expected)
	{
		using HexaNetImGuiProvider provider = new();
		nint context = provider.CreateContext();
		try
		{
			provider.SetCurrentContext(context);
			ImGuiIOPtr io = ImGui.GetIO();
			io.DisplaySize = new Vector2(800, 600);
			io.DeltaTime = 1f / 60f;
			io.BackendFlags |= ImGuiBackendFlags.RendererHasTextures;

			provider.NewFrame();
			ImGui.SetNextWindowSize(new Vector2(400, 300));
			provider.Begin("window");
			float expectedWidth = expected();
			draw(provider);
			float actualWidth = ImGui.GetItemRectSize().X;
			provider.EndWindow();
			provider.EndFrame();

			return (actualWidth, expectedWidth);
		}
		finally
		{
			provider.DestroyContext(context);
		}
	}

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public void Image_WithoutTint_DrawsUntinted()
	{
		uint[] colours = ImageVertexColoursAfter(provider => provider.Image(1, new Vector2(32, 32)));

		Assert.IsNotEmpty(colours);
		Assert.IsTrue(Array.TrueForAll(colours, colour => colour == ImGui.ColorConvertFloat4ToU32(Vector4.One)));
	}

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public void Image_WithTint_DrawsTinted()
	{
		Vector4 red = new(1, 0, 0, 1);

		uint[] colours = ImageVertexColoursAfter(provider => provider.Image(1, new Vector2(32, 32), tintCol: red));

		Assert.IsNotEmpty(colours);
		Assert.IsTrue(Array.TrueForAll(colours, colour => colour == ImGui.ColorConvertFloat4ToU32(red)));
	}

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public void Image_WithTintAndUvs_DrawsTinted()
	{
		Vector4 red = new(1, 0, 0, 1);

		uint[] colours = ImageVertexColoursAfter(provider =>
			provider.Image(1, new Vector2(32, 32), new Vector2(0.25f, 0.25f), new Vector2(0.75f, 0.75f), red));

		Assert.IsNotEmpty(colours);
		Assert.IsTrue(Array.TrueForAll(colours, colour => colour == ImGui.ColorConvertFloat4ToU32(red)));
	}

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public void Image_WithBorderColour_DrawsABorderInThatColour()
	{
		Vector4 green = new(0, 1, 0, 1);

		uint[] colours = ImageVertexColoursAfter(provider => provider.Image(1, new Vector2(32, 32), borderCol: green));

		Assert.Contains(ImGui.ColorConvertFloat4ToU32(green), colours);
	}

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public void Image_WithBorderColour_RestoresTheStyle()
	{
		Vector4 green = new(0, 1, 0, 1);
		uint border = ImGui.ColorConvertFloat4ToU32(green);

		uint[] colours = ImageVertexColoursAfter(provider =>
		{
			provider.Image(1, new Vector2(32, 32), borderCol: green);
			provider.Image(1, new Vector2(32, 32));
		});

		// The second image is drawn after the first one's border, so none of its vertices can be green.
		int lastBorderVertex = Array.LastIndexOf(colours, border);
		Assert.IsTrue(lastBorderVertex >= 0);
		Assert.IsTrue(colours.Skip(lastBorderVertex + 1).Any());
		Assert.IsFalse(colours.Skip(lastBorderVertex + 1).Contains(border));
	}

	/// <summary>
	/// The array overloads must pass the array's length as the item count. Before
	/// ktsu-dev/ImGuiProvider#73 the default height of -1 was passed as the count, so the popup
	/// listed none of the items and the user could not pick one.
	/// </summary>
	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public void Combo_Default_ListsEveryItem()
	{
		(float actual, float expected) = ComboPopupContentHeight(itemCount: 3, popupMaxHeightInItems: -1);

		Assert.AreEqual(expected, actual);
	}

	/// <summary>
	/// A popup height is a height, not a count: a popup shorter than its items still lists them all
	/// and scrolls, and a taller one does not read past the array.
	/// </summary>
	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	[DataRow(10, 3)]
	[DataRow(2, 8)]
	public void Combo_WithPopupHeight_ListsEveryItem(int itemCount, int popupMaxHeightInItems)
	{
		(float actual, float expected) = ComboPopupContentHeight(itemCount, popupMaxHeightInItems);

		Assert.AreEqual(expected, actual);
	}

	/// <summary>
	/// Opens the popup of a combo of <paramref name="itemCount"/> items for two frames. Returns the
	/// height of the content the popup laid out, and the height of <paramref name="itemCount"/> rows.
	/// </summary>
	private static (float Actual, float Expected) ComboPopupContentHeight(int itemCount, int popupMaxHeightInItems)
	{
		string[] items = [.. Enumerable.Range(0, itemCount).Select(i => $"Item {i}")];

		using HexaNetImGuiProvider provider = new();
		nint context = provider.CreateContext();
		try
		{
			provider.SetCurrentContext(context);
			ImGuiIOPtr io = ImGui.GetIO();
			io.DisplaySize = new Vector2(800, 600);
			io.DeltaTime = 1f / 60f;
			io.BackendFlags |= ImGuiBackendFlags.RendererHasTextures;

			float actual = 0;
			float expected = 0;
			for (int frame = 0; frame < 2; frame++)
			{
				provider.NewFrame();
				provider.Begin("window");
				if (frame == 0)
				{
					ImGuiP.OpenPopupEx(ImGuiP.ImHashStr("##ComboPopup", 0, ImGui.GetID("combo")), ImGuiPopupFlags.None);
				}

				int current = 0;
				provider.Combo("combo", ref current, items, popupMaxHeightInItems);

				// A window's content size is measured from what it laid out in the previous frame.
				ImGuiWindowPtr popup = ImGuiP.FindWindowByName("##Combo_00");
				Assert.IsFalse(popup.IsNull, "The combo's popup was not opened.");
				actual = popup.ContentSize.Y;
				ImGuiStylePtr style = ImGui.GetStyle();
				expected = (itemCount * ImGui.GetFontSize()) + ((itemCount - 1) * style.ItemSpacing.Y);

				provider.EndWindow();
				provider.EndFrame();
			}

			return (actual, expected);
		}
		finally
		{
			provider.DestroyContext(context);
		}
	}

	/// <summary>
	/// The default height shows up to seven items, as native ImGui does for the item count it is given.
	/// </summary>
	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	[DataRow(3, 3)]
	[DataRow(10, 7)]
	public void ListBox_DefaultHeight_FitsTheItems(int itemCount, int expectedRows)
	{
		(float actual, float expected) = ListBoxHeight(itemCount, heightInItems: -1, expectedRows);

		Assert.AreEqual(expected, actual);
	}

	/// <summary>
	/// An explicit height is a height, not a count: a list taller than its items keeps its height and
	/// does not read past the array, and a shorter one is a scrolling view of every item.
	/// </summary>
	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	[DataRow(2, 8)]
	[DataRow(10, 3)]
	public void ListBox_WithHeight_UsesItAsTheHeight(int itemCount, int heightInItems)
	{
		(float actual, float expected) = ListBoxHeight(itemCount, heightInItems, heightInItems);

		Assert.AreEqual(expected, actual);
	}

	/// <summary>
	/// Draws a list box of <paramref name="itemCount"/> items in a real frame. Returns its frame height,
	/// and the height native <c>ImGui::ListBox</c> gives a list of <paramref name="expectedRows"/> rows.
	/// </summary>
	private static (float Actual, float Expected) ListBoxHeight(int itemCount, int heightInItems, int expectedRows)
	{
		string[] items = [.. Enumerable.Range(0, itemCount).Select(i => $"Item {i}")];
		float actual = 0;
		float expected = 0;
		RenderedVertexCount(provider =>
		{
			int current = 0;
			provider.ListBox("list", ref current, items, heightInItems);
			actual = ImGui.GetItemRectSize().Y;
			expected = MathF.Floor((ImGui.GetTextLineHeightWithSpacing() * (expectedRows + 0.25f)) + (ImGui.GetStyle().FramePadding.Y * 2f));
		});

		return (actual, expected);
	}

	/// <summary>
	/// Native ImGui reads glyph ranges as <c>ImWchar</c>, which the Hexa binding builds 32 bits wide.
	/// A provider parameter of a narrower element type can only be passed on by reinterpreting the
	/// pointer, so native code reads each pair of 16-bit entries as one code point and runs past the
	/// end of the caller's buffer looking for the terminator.
	/// </summary>
	[TestMethod]
	[DataRow(nameof(IImGuiProvider.AddFontFromFileTTF))]
	[DataRow(nameof(IImGuiProvider.AddFontFromMemoryTTF))]
	public void AddFont_GlyphRangesMatchNativeImWcharWidth(string method)
	{
		Type provided = GlyphRangesElementType(typeof(IImGuiProvider).GetMethod(method)!);

		Type[] native = [.. typeof(ImFontAtlasPtr).GetMethods()
			.Where(m => m.Name == method)
			.Select(m => m.GetParameters().LastOrDefault())
			.Where(p => p is { Name: "glyphRanges" } && p.ParameterType.IsPointer)
			.Select(p => p!.ParameterType.GetElementType()!)
			.Distinct()];

		Assert.HasCount(1, native, $"Hexa's {method} overloads disagree on the glyph range type");
		Assert.AreEqual(native[0], provided, $"{method} glyph ranges must use the native ImWchar width");
		Assert.AreEqual(
			typeof(HexaNetImGuiProvider).GetMethod(method)!.GetParameters().Last().ParameterType,
			typeof(IImGuiProvider).GetMethod(method)!.GetParameters().Last().ParameterType);
	}

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public unsafe void AddFontFromMemoryTTF_PassesGlyphRangesThrough()
	{
		byte[] ttf = Convert.FromBase64String(GlyphRangeTestFont);
		uint[] ranges = [0x0020, 0x0041, 0];

		AssertGlyphRangesReachTheAtlas(ranges, (provider, glyphRanges) =>
		{
			// The atlas owns and frees the font data, so it has to come from ImGui's allocator.
			byte* data = (byte*)ImGui.MemAlloc((nuint)ttf.Length);
			ttf.CopyTo(new Span<byte>(data, ttf.Length));
			return provider.AddFontFromMemoryTTF(data, ttf.Length, 16f, glyphRanges: glyphRanges);
		});
	}

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public unsafe void AddFontFromFileTTF_PassesGlyphRangesThrough()
	{
		string path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.ttf");
		File.WriteAllBytes(path, Convert.FromBase64String(GlyphRangeTestFont));
		try
		{
			uint[] ranges = [0x0020, 0x0041, 0];

			AssertGlyphRangesReachTheAtlas(ranges, (provider, glyphRanges) =>
				provider.AddFontFromFileTTF(path, 16f, glyphRanges: glyphRanges));
		}
		finally
		{
			File.Delete(path);
		}
	}

	/// <summary>
	/// A 680-byte TrueType font holding only <c>.notdef</c>, space and <c>A</c>, generated for these tests.
	/// </summary>
	private const string GlyphRangeTestFont =
		"AAEAAAAKAIAAAwAgT1MvMkT/RP0AAAEoAAAAYGNtYXAAdABcAAABkAAAADxnbHlmTjxOOgAAAdQAAAA0aGVhZC8zHsIAAACsAAAANmhoZWEFegH2AAAA5AAAACRobXR4AlgAyAAAAYgAAAAIbG9jYQANACcAAAHMAAAACG1heHAABQAGAAABCAAAACBuYW1lPKGBaQAAAggAAAB1cG9zdAAIACQAAAKAAAAAKAABAAAAAQAAlrguml8PPPUAAwPoAAAAAObibZMAAAAA5uJtkwBkAAAB9AK8AAAAAwACAAAAAAAAAAEAAAMg/zgAAAJYAGQAZAH0AAEAAAAAAAAAAAAAAAAAAAABAAEAAAADAAQAAQAAAAAAAgAAAAAAAAAAAAAAAAAAAAAAAwJYAZAABQAEAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABAAAAAAAAAAAAAAAAPz8/PwAAACAAQQMgAAAAAAMgAMgAAAAAAAAAAAAAAAAAAAAgAAACWABkAAAAZAAAAAIAAAADAAAAFAADAAEAAAAUAAQAKAAAAAYABAABAAIAIABB//8AAAAgAEH////h/8EAAQAAAAAAAAAAAA0ADQAaAAEAZAAAAfQCvAADAAAzESERZAGQArz9RAAAAQBkAAAB9AK8AAMAADMRIRFkAZACvP1EAAAAAAQANgABAAAAAAABAA4AAAABAAAAAAACAAcADgADAAEECQABABwAFQADAAEECQACAA4AMUdseXBoUmFuZ2VUZXN0UmVndWxhcgBHAGwAeQBwAGgAUgBhAG4AZwBlAFQAZQBzAHQAUgBlAGcAdQBsAGEAcgAAAAACAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAMAAAADACQ=";

	private unsafe delegate nint AddFont(HexaNetImGuiProvider provider, uint* glyphRanges);

	/// <summary>
	/// Adds a font with <paramref name="ranges"/> and asserts the atlas holds the caller's buffer
	/// and reads the same 32-bit code points back from it.
	/// </summary>
	private static unsafe void AssertGlyphRangesReachTheAtlas(uint[] ranges, AddFont addFont)
	{
		using HexaNetImGuiProvider provider = new();
		nint context = provider.CreateContext();
		fixed (uint* glyphRanges = ranges)
		{
			try
			{
				provider.SetCurrentContext(context);

				ImFontPtr font = new((ImFont*)addFont(provider, glyphRanges));
				Assert.IsFalse(font.IsNull, "The font was not added");

				uint* stored = font.Sources[0].GlyphRanges;
				Assert.AreEqual((nint)glyphRanges, (nint)stored);
				for (int i = 0; i < ranges.Length; i++)
				{
					Assert.AreEqual(ranges[i], stored[i], $"Glyph range entry {i}");
				}
			}
			finally
			{
				provider.DestroyContext(context);
			}
		}
	}

	private static Type GlyphRangesElementType(System.Reflection.MethodInfo method)
	{
		System.Reflection.ParameterInfo parameter = method.GetParameters().Single(p => p.Name == "glyphRanges");
		Assert.IsTrue(parameter.ParameterType.IsPointer, $"{method.Name}: glyphRanges is not a pointer");
		return parameter.ParameterType.GetElementType()!;
	}

	/// <summary>
	/// Text containing <c>%</c> conversions, a literal <c>%%</c>, and a run of <c>%s</c> that reads
	/// pointers from varargs that were never passed when treated as a format.
	/// </summary>
	public static IEnumerable<object[]> PercentTexts =>
	[
		["Progress: 50%d done"],
		["100%% sure"],
		["%s%s%s%s%s%s%s%s"],
	];

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	[DynamicData(nameof(PercentTexts))]
	public void Text_DrawsPercentVerbatim(string text) =>
		AssertDrawnVerbatim(text, (provider, t) => provider.Text(t));

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	[DynamicData(nameof(PercentTexts))]
	public void TextColored_DrawsPercentVerbatim(string text) =>
		AssertDrawnVerbatim(text, (provider, t) => provider.TextColored(Vector4.One, t));

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	[DynamicData(nameof(PercentTexts))]
	public void TextDisabled_DrawsPercentVerbatim(string text) =>
		AssertDrawnVerbatim(text, (provider, t) => provider.TextDisabled(t));

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	[DynamicData(nameof(PercentTexts))]
	public void TextWrapped_DrawsPercentVerbatim(string text) =>
		AssertDrawnVerbatim(text, (provider, t) => provider.TextWrapped(t));

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	[DynamicData(nameof(PercentTexts))]
	public void BulletText_DrawsPercentVerbatim(string text) =>
		AssertDrawnVerbatim(text, (provider, t) => provider.BulletText(t));

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	[DynamicData(nameof(PercentTexts))]
	public void LabelText_DrawsPercentVerbatim(string text) =>
		AssertDrawnVerbatim(text, (provider, t) => provider.LabelText("label", t));

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	[DynamicData(nameof(PercentTexts))]
	public void SetTooltip_DrawsPercentVerbatim(string text) =>
		AssertDrawnVerbatim(text, (provider, t) => provider.SetTooltip(t));

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	[DynamicData(nameof(PercentTexts))]
	public void TreeNode_DrawsPercentVerbatim(string text) =>
		AssertDrawnVerbatim(text, (provider, t) =>
		{
			if (provider.TreeNode("node", t))
			{
				provider.TreePop();
			}
		});

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	[DynamicData(nameof(PercentTexts))]
	public void TreeNodeExtended_DrawsPercentVerbatim(string text) =>
		AssertDrawnVerbatim(text, (provider, t) =>
		{
			if (provider.TreeNodeExtended("node", 0, t))
			{
				provider.TreePop();
			}
		});

	/// <summary>
	/// Every text method, each drawing one string. Before ktsu-dev/ImGuiProvider#89 all but
	/// <see cref="IImGuiProvider.Text"/> went through cimgui's printf-style entry points, which format
	/// into ImGui's 3072-byte temporary buffer and silently drop the rest.
	/// </summary>
	public static IEnumerable<object[]> TextMethods =>
	[
		["Text"],
		["TextColored"],
		["TextDisabled"],
		["TextWrapped"],
		["BulletText"],
		["LabelText"],
		["SetTooltip"],
		["TreeNode"],
		["TreeNodePtr"],
		["TreeNodeExtended"],
		["TreeNodeExtendedPtr"],
	];

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	[DynamicData(nameof(TextMethods))]
	public void TextMethod_DrawsTextLongerThanImGuisTempBuffer(string method)
	{
		const int lineLength = 99;
		const int longLines = 40;
		const int shortLines = 20;
		string line = new string('x', lineLength) + "\n";
		string longText = string.Concat(Enumerable.Repeat(line, longLines));
		string shortText = string.Concat(Enumerable.Repeat(line, shortLines));
		Assert.IsGreaterThan(3072, longText.Length, "The long text must not fit ImGui's temporary buffer.");
		Assert.IsLessThan(3072, shortText.Length, "The short text must fit ImGui's temporary buffer.");

		Action<HexaNetImGuiProvider, string> draw = TextMethodDraw(method);
		int longVertices = RenderedVertexCountInLargeWindow(provider => draw(provider, longText));
		int shortVertices = RenderedVertexCountInLargeWindow(provider => draw(provider, shortText));

		// Each 'x' is one quad of four vertices, so the extra lines must add exactly their glyphs.
		Assert.AreEqual((longLines - shortLines) * lineLength * 4, longVertices - shortVertices);
	}

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public void TextWrapped_WrapsAtTheWindowEdge()
	{
		string text = string.Join(' ', Enumerable.Repeat("word", 200));

		Assert.IsGreaterThan(
			ItemHeight(provider => provider.Text(text)),
			ItemHeight(provider => provider.TextWrapped(text)));
	}

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public void TextWrapped_KeepsAnActiveWrapPosition()
	{
		string text = string.Join(' ', Enumerable.Repeat("word", 40));

		float narrow = ItemHeight(provider =>
		{
			ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + 100);
			provider.TextWrapped(text);
			ImGui.PopTextWrapPos();
		});

		Assert.IsGreaterThan(ItemHeight(provider => provider.TextWrapped(text)), narrow);
	}

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public void TextColored_DrawsInTheGivenColourAndRestoresTheStyle()
	{
		Vector4 red = new(1, 0, 0, 1);
		uint expected = ImGui.ColorConvertFloat4ToU32(red);
		uint[] colours = ImageVertexColoursAfter(provider =>
		{
			Vector4 before = ImGui.GetStyle().Colors[(int)ImGuiCol.Text];
			provider.TextColored(red, "x");
			Assert.AreEqual(before, ImGui.GetStyle().Colors[(int)ImGuiCol.Text], "The text colour was not restored.");
		});

		Assert.IsNotEmpty(colours);
		Assert.IsTrue(colours.All(c => c == expected), "The text was not drawn in the given colour.");
	}

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public void TextDisabled_DrawsInTheDisabledColour()
	{
		uint expected = 0;
		uint[] colours = ImageVertexColoursAfter(provider =>
		{
			expected = ImGui.GetColorU32(ImGuiCol.TextDisabled);
			provider.TextDisabled("x");
		});

		Assert.IsNotEmpty(colours);
		Assert.IsTrue(colours.All(c => c == expected), "The text was not drawn in the disabled colour.");
	}

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public void TreeNode_WithId_IsKeyedByTheIdNotTheText()
	{
		bool openedA = false;
		bool openedB = false;
		RenderedVertexCountInLargeWindow(provider =>
		{
			ImGui.GetStateStorage().SetInt(ImGui.GetID("node"), 1);
			openedA = provider.TreeNode("node", "first label");
			if (openedA)
			{
				provider.TreePop();
			}

			openedB = provider.TreeNodeExtended("node", 0, "second label");
			if (openedB)
			{
				provider.TreePop();
			}
		});

		Assert.IsTrue(openedA, "TreeNode did not use the id's open state.");
		Assert.IsTrue(openedB, "TreeNodeExtended did not use the id's open state.");
	}

	private static unsafe Action<HexaNetImGuiProvider, string> TextMethodDraw(string method)
	{
		static void Node(bool open)
		{
			if (open)
			{
				ImGui.TreePop();
			}
		}

		return method switch
		{
			"Text" => (p, t) => p.Text(t),
			"TextColored" => (p, t) => p.TextColored(Vector4.One, t),
			"TextDisabled" => (p, t) => p.TextDisabled(t),
			"TextWrapped" => (p, t) => p.TextWrapped(t),
			"BulletText" => (p, t) => p.BulletText(t),
			"LabelText" => (p, t) => p.LabelText("label", t),
			"SetTooltip" => (p, t) => p.SetTooltip(t),
			"TreeNode" => (p, t) => Node(p.TreeNode("node", t)),
			"TreeNodePtr" => (p, t) => Node(p.TreeNode((void*)1, t)),
			"TreeNodeExtended" => (p, t) => Node(p.TreeNodeExtended("node", 0, t)),
			"TreeNodeExtendedPtr" => (p, t) => Node(p.TreeNodeExtended((void*)1, 0, t)),
			_ => throw new ArgumentOutOfRangeException(nameof(method), method, null),
		};
	}

	/// <summary>
	/// Runs <paramref name="draw"/> for two frames in a window large enough that nothing it draws is
	/// clipped, and returns how many vertices the second frame rendered. The second frame lets an
	/// auto-sized window such as a tooltip appear.
	/// </summary>
	private static int RenderedVertexCountInLargeWindow(Action<HexaNetImGuiProvider> draw)
	{
		using HexaNetImGuiProvider provider = new();
		nint context = provider.CreateContext();
		try
		{
			provider.SetCurrentContext(context);
			ImGuiIOPtr io = ImGui.GetIO();
			io.DisplaySize = new Vector2(4000, 4000);
			io.DeltaTime = 1f / 60f;
			io.BackendFlags |= ImGuiBackendFlags.RendererHasTextures;

			int vertices = 0;
			for (int frame = 0; frame < 2; frame++)
			{
				provider.NewFrame();
				ImGui.SetNextWindowPos(Vector2.Zero);
				ImGui.SetNextWindowSize(new Vector2(1800, 1800));
				provider.Begin("window");
				draw(provider);
				provider.EndWindow();
				ImGui.Render();
				vertices = ImGui.GetDrawData().TotalVtxCount;
			}

			return vertices;
		}
		finally
		{
			provider.DestroyContext(context);
		}
	}

	/// <summary>
	/// Runs one frame in a 400 pixel wide window and returns the height of the last item <paramref name="draw"/> submitted.
	/// </summary>
	private static float ItemHeight(Action<HexaNetImGuiProvider> draw)
	{
		using HexaNetImGuiProvider provider = new();
		nint context = provider.CreateContext();
		try
		{
			provider.SetCurrentContext(context);
			ImGuiIOPtr io = ImGui.GetIO();
			io.DisplaySize = new Vector2(800, 600);
			io.DeltaTime = 1f / 60f;
			io.BackendFlags |= ImGuiBackendFlags.RendererHasTextures;

			provider.NewFrame();
			ImGui.SetNextWindowSize(new Vector2(400, 400));
			provider.Begin("window");
			draw(provider);
			float height = ImGui.GetItemRectSize().Y;
			provider.EndWindow();
			ImGui.Render();

			return height;
		}
		finally
		{
			provider.DestroyContext(context);
		}
	}

	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public unsafe void PushFont_DrawsThePushedFontAtItsOwnSize()
	{
		using HexaNetImGuiProvider provider = new();
		nint context = provider.CreateContext();
		ImFontConfigPtr bigConfig = ImGui.ImFontConfig();
		try
		{
			provider.SetCurrentContext(context);
			ImGuiIOPtr io = ImGui.GetIO();
			io.DisplaySize = new Vector2(800, 600);
			io.DeltaTime = 1f / 60f;
			io.BackendFlags |= ImGuiBackendFlags.RendererHasTextures;

			provider.AddFontDefault();
			bigConfig.SizePixels = 30f;
			nint big = provider.AddFontDefault((nint)bigConfig.Handle);

			provider.NewFrame();
			provider.Begin("window");
			Assert.AreEqual(13f, ImGui.GetFontSize());

			provider.PushFont(big);
			Assert.AreEqual(30f, ImGui.GetFontSize());
			Assert.AreEqual(30f, provider.GetTextLineHeight());

			provider.PopFont();
			Assert.AreEqual(13f, ImGui.GetFontSize());

			provider.EndWindow();
			ImGui.Render();
		}
		finally
		{
			bigConfig.Destroy();
			provider.DestroyContext(context);
		}
	}

	/// <summary>
	/// Before ktsu-dev/ImGuiProvider#96 <see cref="IImGuiProvider.GetDefaultFont"/> returned the
	/// current font: zero before the first frame, and the pushed font inside a PushFont scope, so
	/// pushing the default font back did nothing.
	/// </summary>
	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public unsafe void GetDefaultFont_IsTheFirstFont_BeforeTheFirstFrameAndInsideAPushFontScope()
	{
		using HexaNetImGuiProvider provider = new();
		nint context = provider.CreateContext();
		ImFontConfigPtr bigConfig = ImGui.ImFontConfig();
		try
		{
			provider.SetCurrentContext(context);
			ImGuiIOPtr io = ImGui.GetIO();
			io.DisplaySize = new Vector2(800, 600);
			io.DeltaTime = 1f / 60f;
			io.BackendFlags |= ImGuiBackendFlags.RendererHasTextures;

			nint small = provider.AddFontDefault();
			bigConfig.SizePixels = 30f;
			nint big = provider.AddFontDefault((nint)bigConfig.Handle);

			Assert.AreEqual(small, provider.GetDefaultFont(), "Before the first frame.");

			provider.NewFrame();
			provider.Begin("window");
			provider.PushFont(big);

			Assert.AreEqual(small, provider.GetDefaultFont(), "Inside a PushFont scope.");

			provider.PushFont(provider.GetDefaultFont());
			Assert.AreEqual(13f, ImGui.GetFontSize(), "Pushing the default font back did not restore it.");

			provider.PopFont();
			provider.PopFont();
			provider.EndWindow();
			ImGui.Render();
		}
		finally
		{
			bigConfig.Destroy();
			provider.DestroyContext(context);
		}
	}

	/// <summary>
	/// Before ktsu-dev/ImGuiProvider#111 <see cref="IImGuiProvider.GetDefaultFont"/> called
	/// <c>ImGuiP.GetDefaultFont()</c>, which builds the atlas and adds ProggyClean when it holds no
	/// font yet. Asking for the default font before loading the app's font then made ProggyClean
	/// the font every window drew in.
	/// </summary>
	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public unsafe void GetDefaultFont_OnAFreshContext_ReturnsZeroAndAddsNoFont()
	{
		using HexaNetImGuiProvider provider = new();
		nint context = provider.CreateContext();
		try
		{
			provider.SetCurrentContext(context);
			ImGuiIOPtr io = ImGui.GetIO();
			io.DisplaySize = new Vector2(800, 600);
			io.DeltaTime = 1f / 60f;
			io.BackendFlags |= ImGuiBackendFlags.RendererHasTextures;

			Assert.AreEqual(0, provider.GetDefaultFont(), "A context with no font has no default font.");
			Assert.AreEqual(0, io.Fonts.Fonts.Size, "Asking for the default font added one.");

			ImFontConfigPtr config = ImGui.ImFontConfig();
			nint appFont;
			try
			{
				config.SizePixels = 20f;
				appFont = provider.AddFontDefault((nint)config.Handle);
			}
			finally
			{
				config.Destroy();
			}

			Assert.AreEqual(appFont, provider.GetDefaultFont(), "The first font added is the default.");

			provider.NewFrame();
			provider.Begin("window");
			Assert.AreEqual(appFont, (nint)ImGui.GetFont().Handle, "The font added after the call is not the frame's font.");
			Assert.AreEqual(20f, ImGui.GetFontSize());
			provider.EndWindow();
			ImGui.Render();
		}
		finally
		{
			provider.DestroyContext(context);
		}
	}

	/// <summary>
	/// An explicit <c>io.FontDefault</c> wins over the first font in the atlas.
	/// </summary>
	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public unsafe void GetDefaultFont_HonoursIOFontDefault()
	{
		using HexaNetImGuiProvider provider = new();
		nint context = provider.CreateContext();
		ImFontConfigPtr bigConfig = ImGui.ImFontConfig();
		try
		{
			provider.SetCurrentContext(context);
			provider.AddFontDefault();
			bigConfig.SizePixels = 30f;
			nint big = provider.AddFontDefault((nint)bigConfig.Handle);
			ImGui.GetIO().FontDefault = new ImFontPtr((ImFont*)big);

			Assert.AreEqual(big, provider.GetDefaultFont());
		}
		finally
		{
			bigConfig.Destroy();
			provider.DestroyContext(context);
		}
	}

	/// <summary>
	/// A backend without <see cref="ImGuiBackendFlags.RendererHasTextures"/> has to build the atlas
	/// before the first frame. Before ktsu-dev/ImGuiProvider#95 <see cref="IImGuiProvider.BuildFontAtlas"/>
	/// returned true without building anything, and the next <see cref="IImGuiProvider.NewFrame"/>
	/// aborted the process on ImGui's "font atlas is not built" assertion.
	/// </summary>
	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public void BuildFontAtlas_WithoutRendererHasTextures_BuildsTheAtlas() =>
		AssertBuildFontAtlasBuildsTheAtlas(ImGuiBackendFlags.None);

	/// <summary>
	/// Building up front is also harmless for a backend that lets ImGui build the atlas lazily.
	/// </summary>
	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public void BuildFontAtlas_WithRendererHasTextures_BuildsTheAtlas() =>
		AssertBuildFontAtlasBuildsTheAtlas(ImGuiBackendFlags.RendererHasTextures);

	private static void AssertBuildFontAtlasBuildsTheAtlas(ImGuiBackendFlags backendFlags)
	{
		using HexaNetImGuiProvider provider = new();
		nint context = provider.CreateContext();
		try
		{
			provider.SetCurrentContext(context);
			ImGuiIOPtr io = ImGui.GetIO();
			io.DisplaySize = new Vector2(800, 600);
			io.DeltaTime = 1f / 60f;
			io.BackendFlags |= backendFlags;

			provider.AddFontDefault();

			Assert.IsTrue(provider.BuildFontAtlas(), "BuildFontAtlas reported failure.");

			// Asserted before NewFrame: with an unbuilt atlas and no RendererHasTextures, NewFrame
			// aborts the test host instead of failing the test.
			Assert.IsTrue(io.Fonts.TexIsBuilt, "BuildFontAtlas returned true without building the atlas.");

			provider.NewFrame();
			provider.Begin("window");
			provider.Text("text");
			provider.EndWindow();
			ImGui.Render();
		}
		finally
		{
			provider.DestroyContext(context);
		}
	}

	/// <summary>
	/// Asserts that <paramref name="draw"/> draws <paramref name="text"/> with as many glyphs as a
	/// placeholder of the same shape, which holds only when every <c>%</c> is drawn as itself rather
	/// than expanded, collapsed or crashed on as a printf conversion.
	/// </summary>
	private static void AssertDrawnVerbatim(string text, Action<HexaNetImGuiProvider, string> draw)
	{
		string placeholder = new([.. text.Select(c => char.IsWhiteSpace(c) ? c : 'x')]);

		Assert.AreEqual(
			RenderedVertexCount(provider => draw(provider, placeholder)),
			RenderedVertexCount(provider => draw(provider, text)));
	}

	/// <summary>
	/// Runs one frame inside a window and returns how many vertices the whole frame rendered.
	/// </summary>
	private static int RenderedVertexCount(Action<HexaNetImGuiProvider> draw)
	{
		using HexaNetImGuiProvider provider = new();
		nint context = provider.CreateContext();
		try
		{
			provider.SetCurrentContext(context);
			ImGuiIOPtr io = ImGui.GetIO();
			io.DisplaySize = new Vector2(800, 600);
			io.DeltaTime = 1f / 60f;
			io.BackendFlags |= ImGuiBackendFlags.RendererHasTextures;

			provider.NewFrame();
			provider.Begin("window");
			draw(provider);
			provider.EndWindow();
			ImGui.Render();

			return ImGui.GetDrawData().TotalVtxCount;
		}
		finally
		{
			provider.DestroyContext(context);
		}
	}

	/// <summary>
	/// Runs one frame and returns the colours of the vertices <paramref name="draw"/> added to the window.
	/// </summary>
	private static unsafe uint[] ImageVertexColoursAfter(Action<HexaNetImGuiProvider> draw)
	{
		using HexaNetImGuiProvider provider = new();
		nint context = provider.CreateContext();
		try
		{
			provider.SetCurrentContext(context);
			ImGuiIOPtr io = ImGui.GetIO();
			io.DisplaySize = new Vector2(800, 600);
			io.DeltaTime = 1f / 60f;
			io.BackendFlags |= ImGuiBackendFlags.RendererHasTextures;

			provider.NewFrame();
			provider.Begin("window");
			ImDrawListPtr drawList = ImGui.GetWindowDrawList();
			int before = drawList.VtxBuffer.Size;
			draw(provider);
			uint[] colours = new uint[drawList.VtxBuffer.Size - before];
			for (int i = 0; i < colours.Length; i++)
			{
				colours[i] = drawList.VtxBuffer.Data[before + i].Col;
			}

			provider.EndWindow();
			provider.EndFrame();

			return colours;
		}
		finally
		{
			provider.DestroyContext(context);
		}
	}

	/// <summary>
	/// Runs <paramref name="columns"/> inside a window in a real frame, and returns the flags of the
	/// columns set it left current, or <see langword="null"/> when it left none.
	/// </summary>
	private static unsafe ImGuiOldColumnFlags? ColumnsFlagsAfter(Action<HexaNetImGuiProvider> columns)
	{
		using HexaNetImGuiProvider provider = new();
		nint context = provider.CreateContext();
		try
		{
			provider.SetCurrentContext(context);
			ImGuiIOPtr io = ImGui.GetIO();
			io.DisplaySize = new Vector2(800, 600);
			io.DeltaTime = 1f / 60f;
			io.BackendFlags |= ImGuiBackendFlags.RendererHasTextures;

			provider.NewFrame();
			provider.Begin("window");
			columns(provider);
			ImGuiOldColumns* current = ImGuiP.GetCurrentWindow().DC.CurrentColumns;
			ImGuiOldColumnFlags? flags = current == null ? null : current->Flags;
			provider.Columns(1);
			provider.EndWindow();
			provider.EndFrame();

			return flags;
		}
		finally
		{
			provider.DestroyContext(context);
		}
	}
	/// <summary>
	/// A .NET caller passes the string's length, a UTF-16 char count. Before
	/// ktsu-dev/ImGuiProvider#119 it reached cimgui as a UTF-8 byte count, which is smaller when the
	/// INI holds non-ASCII names, so ImGui parsed a truncated buffer and lost the trailing settings.
	/// </summary>
	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public void LoadIniSettingsFromMemory_NonAsciiNamesWithCharCount_KeepsTrailingSettings()
	{
		const string Other = "[Window][Other]\nPos=300,300\nSize=200,100\n";

		// Each of these 30 CJK chars is 3 UTF-8 bytes, so a char count falls 60 bytes short: more
		// than the whole "Other" section.
		const string ini = "[Window][設定パネル設定パネル設定パネル設定パネル設定パネル設定パネル]\nPos=10,10\nSize=200,100\n\n" +
			"[Window][Café]\nPos=20,20\nSize=200,100\n\n" +
			Other;

		Assert.IsTrue(System.Text.Encoding.UTF8.GetByteCount(ini) - ini.Length > Other.Length, "The char count must fall short of the whole last section to exercise the bug.");
		StringAssert.Contains(LoadThenSaveIni(provider => provider.LoadIniSettingsFromMemory(ini, (nuint)ini.Length)), "[Window][Other]\nPos=300,300");
	}

	/// <summary>
	/// A size shorter than the string loads only that many chars.
	/// </summary>
	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	public void LoadIniSettingsFromMemory_SizeShorterThanData_LoadsOnlyThatPrefix()
	{
		const string first = "[Window][Café]\nPos=20,20\nSize=200,100\n\n";
		const string ini = first + "[Window][Other]\nPos=300,300\nSize=200,100\n";

		string saved = LoadThenSaveIni(provider => provider.LoadIniSettingsFromMemory(ini, (nuint)first.Length));

		StringAssert.Contains(saved, "Pos=20,20");
		Assert.IsFalse(saved.Contains("[Window][Other]", StringComparison.Ordinal), saved);
	}

	/// <summary>
	/// A size of zero, or one past the end of the string, loads the whole string.
	/// </summary>
	/// <param name="extra">How far past the string's length the size is, or -1 for zero.</param>
	[TestMethod]
	[Timeout(30000, CooperativeCancellation = true)]
	[DataRow(-1)]
	[DataRow(0)]
	[DataRow(100)]
	public void LoadIniSettingsFromMemory_ZeroOrLongSize_LoadsEverything(int extra)
	{
		const string ini = "[Window][Café]\nPos=20,20\nSize=200,100\n\n" +
			"[Window][Other]\nPos=300,300\nSize=200,100\n";
		nuint size = extra < 0 ? 0 : (nuint)(ini.Length + extra);

		StringAssert.Contains(LoadThenSaveIni(provider => provider.LoadIniSettingsFromMemory(ini, size)), "[Window][Other]\nPos=300,300");
	}

	private static unsafe string LoadThenSaveIni(Action<HexaNetImGuiProvider> load)
	{
		using HexaNetImGuiProvider provider = new();
		nint context = provider.CreateContext();
		try
		{
			provider.SetCurrentContext(context);
			load(provider);
			return provider.SaveIniSettingsToMemory();
		}
		finally
		{
			provider.DestroyContext(context);
		}
	}
}
