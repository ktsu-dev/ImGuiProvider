## v2.1.8-pre.1 (prerelease)

Changes since v2.1.7:

- Bump Polyfill from 12.1.0 to 12.2.0 (dependabot[bot])
- Pin ktsu SDKs to one version (github-actions[bot])

## v2.1.7 (patch)

Changes since v2.1.6:

- Merge remote-tracking branch 'refs/remotes/origin/main' into claude/imguiprovider-74-backend-init-tracking ([@matt-edmondson](https://github.com/matt-edmondson))
- Merge main into claude/imguiprovider-74-backend-init-tracking (Claude)
- Shut down only backends the context initialized, and roll back a partial InitializeBackends [patch] (Claude)

## v2.1.6 (patch)

Changes since v2.1.5:

- Make the context current while its backends initialize [patch] (Claude)

## v2.1.6-pre.1 (prerelease)

Changes since v2.1.5:

- Bump the ktsu group with 9 updates (dependabot[bot])

## v2.1.5 (patch)

Changes since v2.1.4:

- Add a backend to a context only once [patch] (Claude)
- Create AddImGuiBackend backends before the context, so the container shuts them down first [patch] (Claude)

## v2.1.5-pre.1 (prerelease)

Changes since v2.1.4:

- Bump Polyfill from 12.0.0 to 12.1.0 (dependabot[bot])

## v2.1.4 (patch)

Changes since v2.1.3:

- Drop the unneeded unsafe modifier from two colour tests (IDE0380) (Claude)
- Pass LabelText's value to RenderTextClipped without computing an end pointer (Claude)
- [patch] Draw text longer than 3 KB in every provider text method (Claude)
- Point the backends at their own context for frames and shutdown [patch] (Claude)
- Throw for a missing font file or a size ImGui rejects [patch] (Claude)
- Read the default font without building the atlas [patch] (Claude)
- Load every setting from an INI with non-ASCII names when given its length [patch] (Claude)

## v2.1.4-pre.1 (prerelease)

Changes since v2.1.3:

- Bump the ktsu group with 9 updates (dependabot[bot])

## v2.1.3 (patch)

Changes since v2.1.2:

- ci: call the shared Update SDKs workflow instead of the inline script (#117) (matt-edmondson)

## v2.1.2 (patch)

Changes since v2.1.1:

- Keep the DI container dependency in the test project ([@ImmortalWhiteIsBack](https://github.com/ImmortalWhiteIsBack))

## v2.1.2-pre.4 (prerelease)

Changes since v2.1.2-pre.3:

- Bump the microsoft group with 2 updates (dependabot[bot])

## v2.1.2-pre.3 (prerelease)

Changes since v2.1.2-pre.2:

- Bump Polyfill from 11.4.5 to 12.0.0 (dependabot[bot])

## v2.1.2-pre.2 (prerelease)

Changes since v2.1.2-pre.1:

- Bump the ktsu group with 9 updates (dependabot[bot])

## v2.1.2-pre.1 (prerelease)

Changes since v2.1.1:

- Bump ktsu.Sdk and 8 others (dependabot[bot])
- Bump MSTest.Sdk from 4.5.2 to 4.5.3 (dependabot[bot])

## v2.1.1 (patch)

Changes since v2.1.0:

- Build the font atlas in BuildFontAtlas, and report whether it was built [patch] (#97) (matt-edmondson)
- Shut a context's backends down with that context current on Dispose [patch] (#99) (matt-edmondson)

## v2.1.0 (minor)

Changes since v2.0.0:

- Register a backend once per container, so every service type resolves the same instance [patch] (#92) (matt-edmondson)
- Pass the item count and the height separately in Combo and ListBox [patch] (#93) (matt-edmondson)
- Fill the available width with a ProgressBar given no size [minor] (#94) (matt-edmondson)
- Return the default font from GetDefaultFont, not the current one [patch] (#98) (matt-edmondson)
- Throw ObjectDisposedException from ImGuiContext after Dispose [patch] (#103) (matt-edmondson)
- Shut an initialized backend down when RemoveBackend detaches it [patch] (#104) (matt-edmondson)
- Give the font atlas its own copy of AddFontFromMemoryTTF data [patch] (#90) (matt-edmondson)
- [patch] Stop ImGuiContext disposing the shared provider and its backends (#87) (matt-edmondson)
- [patch] Draw a pushed font at its own size instead of the current one (#86) (matt-edmondson)
- [patch] Resolve a registered backend as IPlatformBackend or IRendererBackend (#85) (matt-edmondson)
- Regenerate CompatibilitySuppressions.xml after the Polyfill 11.4.5 bump [patch] (#84) (matt-edmondson)
- [patch] Draw provider text verbatim instead of as a printf format (Claude)

## v2.0.1 (patch)

Changes since v2.0.0:

- [patch] Draw provider text verbatim instead of as a printf format (Claude)

## v2.0.1-pre.2 (prerelease)

Changes since v2.0.1-pre.1:

- Bump MSTest.Sdk from 4.4.1 to 4.5.1 (dependabot[bot])

## v2.0.1-pre.1 (prerelease)

Changes since v2.0.0:

- Bump Polyfill from 11.4.1 to 11.4.3 (dependabot[bot])

## v2.0.0 (major)

Changes since v1.0.0:

- Exercise both AddFont methods against native ImGui (Claude)
- Take glyph ranges as 32-bit ImWchar in the font API [major] (Claude)
- Move CI onto the shared ci-shared.yml pipeline (Claude)
- Use Array.TrueForAll in the Image tests (Claude)
- Honour tintCol and borderCol in Image() (Claude)
- Merge remote-tracking branch 'origin/main' into fix/55-columns-border-flags (Claude)
- Cover Columns' keep, replace and end paths (Claude)
- Word the native-test note so it holds for tests that run a frame (Claude)
- Honour every ImGuiOldColumnFlags value in Columns(strId, count, flags) (Claude)
- Return the native ImGuiIO pointer from GetIO (Claude)
- Gate Dependabot auto-merge on CI actually being green (Claude)
- ci: adopt the consolidated .NET workflow [patch] (Claude)
- ci: make the SonarQube quality gate opt in [patch] (matt-edmondson)
- ci: adopt the unified dotnet workflow [patch] (matt-edmondson)
- chore: store icon.png in LFS as .gitattributes declares (matt-edmondson)
- docs: scope build badge to the default branch (matt-edmondson)
- docs: correct README, DESCRIPTION and TAGS metadata (matt-edmondson)
- Stop Update SDKs failing when there is nothing to update (matt-edmondson)
- Fix ktsu.Sdk 2.26+ analyzer errors: add InternalsVisibleTo for test project (KTSU0002), PrivateAssets="all" on Polyfill (KTSU0007) [patch] (matt-edmondson)
- Sync .github\workflows\dotnet.yml (KtsuTools)
- Sync .editorconfig (KtsuTools)
- Sync global.json (KtsuTools)
- Sync .github\workflows\dotnet.yml (KtsuTools)
- chore: update ktsu.Sdk to 2.21.1 [patch] (matt-edmondson)
- fix: remove unnecessary unsafe modifiers from HexaNet provider methods (matt-edmondson)
- chore: remove unused SourceLink package versions (matt-edmondson)
- chore: remove SourceLink package references from ImGuiProvider (matt-edmondson)
- Add TAGS.md with NuGet package tags (matt-edmondson)
- Sync .github\workflows\dotnet.yml (KtsuTools)
- Remove legacy build scripts (matt-edmondson)
- docs: update documentation for clarity and add testing instructions (matt-edmondson)
- chore: add API compat suppression file for Polyfill multi-targeting (matt-edmondson)
- test: add ImGuiContext lifecycle tests with Moq (matt-edmondson)
- test: add ServiceCollectionExtensions DI registration tests (matt-edmondson)
- feat: add MSTest project with Moq for unit testing (matt-edmondson)
- chore: remove examples from library (examples are in README) (matt-edmondson)
- chore: remove unused package versions from Directory.Packages.props (matt-edmondson)
- fix: use standard ktsu.Sdk pattern in csproj to fix build (matt-edmondson)
- Add CLAUDE.md for project guidance and architecture overview (matt-edmondson)
- Remove .github\workflows\project.yml (matt-edmondson)

## v1.3.1 (patch)

Changes since v1.3.0:

- Move CI onto the shared ci-shared.yml pipeline (Claude)

## v1.3.0 (minor)

Changes since v1.2.0:

- Use Array.TrueForAll in the Image tests (Claude)
- Honour tintCol and borderCol in Image() (Claude)

## v1.2.0 (minor)

Changes since v1.1.0:

- Merge remote-tracking branch 'origin/main' into fix/55-columns-border-flags (Claude)
- Cover Columns' keep, replace and end paths (Claude)
- Word the native-test note so it holds for tests that run a frame (Claude)
- Honour every ImGuiOldColumnFlags value in Columns(strId, count, flags) (Claude)
- Return the native ImGuiIO pointer from GetIO (Claude)
- Gate Dependabot auto-merge on CI actually being green (Claude)
- ci: adopt the consolidated .NET workflow [patch] (Claude)
- ci: make the SonarQube quality gate opt in [patch] (matt-edmondson)
- ci: adopt the unified dotnet workflow [patch] (matt-edmondson)
- chore: store icon.png in LFS as .gitattributes declares (matt-edmondson)
- docs: scope build badge to the default branch (matt-edmondson)
- docs: correct README, DESCRIPTION and TAGS metadata (matt-edmondson)
- Stop Update SDKs failing when there is nothing to update (matt-edmondson)
- Fix ktsu.Sdk 2.26+ analyzer errors: add InternalsVisibleTo for test project (KTSU0002), PrivateAssets="all" on Polyfill (KTSU0007) [patch] (matt-edmondson)
- Sync .github\workflows\dotnet.yml (KtsuTools)
- Sync .editorconfig (KtsuTools)
- Sync global.json (KtsuTools)
- Sync .github\workflows\dotnet.yml (KtsuTools)
- chore: update ktsu.Sdk to 2.21.1 [patch] (matt-edmondson)

## v1.1.36 (patch)

Changes since v1.1.35:

- Word the native-test note so it holds for tests that run a frame (Claude)
- Return the native ImGuiIO pointer from GetIO (Claude)

## v1.1.35 (patch)

Changes since v1.1.34:

- Bump Polyfill from 11.3.0 to 11.4.0 (dependabot[bot])
- Bump Moq from 4.20.72 to 4.21.0 (dependabot[bot])

## v1.1.34 (patch)

Changes since v1.1.33:

- Bump the ktsu group with 9 updates (dependabot[bot])

## v1.1.33 (patch)

Changes since v1.1.32:

- Bump the ktsu group with 9 updates (dependabot[bot])

## v1.1.32 (patch)

Changes since v1.1.31:

- Bump the ktsu group with 9 updates (dependabot[bot])

## v1.1.31 (patch)

Changes since v1.1.30:

- Bump the ktsu group with 9 updates (dependabot[bot])

## v1.1.30 (patch)

Changes since v1.1.29:

- Bump MSTest.Sdk from 4.4.0 to 4.4.1 (dependabot[bot])
- Bump the ktsu group with 9 updates (dependabot[bot])

## v1.1.29 (patch)

Changes since v1.1.28:

- Gate Dependabot auto-merge on CI actually being green (Claude)

## v1.1.28 (patch)

Changes since v1.1.27:

- Bump the ktsu group with 9 updates (dependabot[bot])

## v1.1.27 (patch)

Changes since v1.1.26:

- ci: adopt the consolidated .NET workflow [patch] (Claude)

## v1.1.26 (patch)

Changes since v1.1.25:

- Bump Polyfill from 11.2.0 to 11.3.0 (dependabot[bot])

## v1.1.25 (patch)

Changes since v1.1.24:

- Bump the microsoft group with 2 updates (dependabot[bot])

## v1.1.24 (patch)

No significant changes detected since v1.1.23.

## v1.1.23 (patch)

Changes since v1.1.22:

- ci: make the SonarQube quality gate opt in [patch] (matt-edmondson)
- ci: adopt the unified dotnet workflow [patch] (matt-edmondson)

## v1.1.22 (patch)

No significant changes detected since v1.1.21.

## v1.1.21 (patch)

Changes since v1.1.20:

- Bump the ktsu group with 9 updates (dependabot[bot])

## v1.1.20 (patch)

Changes since v1.1.19:

- Bump the ktsu group with 9 updates (dependabot[bot])

## v1.1.19 (patch)

Changes since v1.1.18:

- Bump the ktsu group with 9 updates (dependabot[bot])

## v1.1.18 (patch)

Changes since v1.1.17:

- chore: store icon.png in LFS as .gitattributes declares (matt-edmondson)
- docs: scope build badge to the default branch (matt-edmondson)
- docs: correct README, DESCRIPTION and TAGS metadata (matt-edmondson)

## v1.1.17 (patch)

Changes since v1.1.16:

- Stop Update SDKs failing when there is nothing to update (matt-edmondson)

## v1.1.16 (patch)

Changes since v1.1.15:

- Fix ktsu.Sdk 2.26+ analyzer errors: add InternalsVisibleTo for test project (KTSU0002), PrivateAssets="all" on Polyfill (KTSU0007) [patch] (matt-edmondson)
- Sync .github\workflows\dotnet.yml (KtsuTools)
- Sync .editorconfig (KtsuTools)
- Sync global.json (KtsuTools)
- Sync .github\workflows\dotnet.yml (KtsuTools)

## v1.1.15 (patch)

Changes since v1.1.14:

- Bump the microsoft group with 2 updates (dependabot[bot])

## v1.1.14 (patch)

Changes since v1.1.13:

- chore: update ktsu.Sdk to 2.21.1 [patch] (matt-edmondson)

## v1.1.13 (patch)

Changes since v1.1.12:

- Sync .github\workflows\dotnet.yml (ktsu[bot])
- Sync global.json (ktsu[bot])

## v1.1.12 (patch)

Changes since v1.1.11:

- Bump the ktsu group with 8 updates (dependabot[bot])

## v1.1.11 (patch)

Changes since v1.1.10:

- Sync .github\workflows\update-sdks.yml (ktsu[bot])
- Sync .github\workflows\dotnet.yml (ktsu[bot])
- Sync .github\workflows\dependabot-merge.yml (ktsu[bot])
- Sync .gitattributes (ktsu[bot])

## v1.1.10 (patch)

Changes since v1.1.9:

- Bump MSTest.Sdk from 4.3.2 to 4.3.3 (dependabot[bot])

## v1.1.9 (patch)

Changes since v1.1.8:

- Bump the ktsu group with 8 updates (dependabot[bot])

## v1.1.8 (patch)

Changes since v1.1.7:

- Bump Polyfill from 10.11.2 to 11.0.1 (dependabot[bot])

## v1.1.7 (patch)

Changes since v1.1.6:

- Bump the microsoft group with 2 updates (dependabot[bot])

## v1.1.6 (patch)

Changes since v1.1.5:

- Bump MSTest.Sdk from 4.3.0 to 4.3.2 (dependabot[bot])

## v1.1.5 (patch)

Changes since v1.1.4:

- Bump MSTest.Sdk from 4.2.3 to 4.3.0 (dependabot[bot])

## v1.1.4 (patch)

Changes since v1.1.3:

- Bump the ktsu group with 8 updates (dependabot[bot])

## v1.1.3 (patch)

Changes since v1.1.2:

- Bump Polyfill from 10.11.1 to 10.11.2 (dependabot[bot])

## v1.1.2 (patch)

Changes since v1.1.1:

- Bump Polyfill from 10.11.0 to 10.11.1 (dependabot[bot])
- Bump the ktsu group with 8 updates (dependabot[bot])

## v1.1.1 (patch)

Changes since v1.1.0:

- Merge remote-tracking branch 'refs/remotes/origin/main' (ktsu[bot])
- Sync .github\workflows\dotnet.yml (ktsu[bot])
- Sync global.json (ktsu[bot])

## v1.1.0 (minor)

Changes since v1.0.0:

- fix: remove unnecessary unsafe modifiers from HexaNet provider methods (matt-edmondson)
- chore: remove unused SourceLink package versions (matt-edmondson)
- chore: remove SourceLink package references from ImGuiProvider (matt-edmondson)
- Add TAGS.md with NuGet package tags (matt-edmondson)
- Sync .github\workflows\dotnet.yml (KtsuTools)
- Remove legacy build scripts (matt-edmondson)
- docs: update documentation for clarity and add testing instructions (matt-edmondson)
- chore: add API compat suppression file for Polyfill multi-targeting (matt-edmondson)
- test: add ImGuiContext lifecycle tests with Moq (matt-edmondson)
- test: add ServiceCollectionExtensions DI registration tests (matt-edmondson)
- feat: add MSTest project with Moq for unit testing (matt-edmondson)
- chore: remove examples from library (examples are in README) (matt-edmondson)
- chore: remove unused package versions from Directory.Packages.props (matt-edmondson)
- fix: use standard ktsu.Sdk pattern in csproj to fix build (matt-edmondson)
- Add CLAUDE.md for project guidance and architecture overview (matt-edmondson)
- Remove .github\workflows\project.yml (matt-edmondson)

## v1.0.6-pre.1 (prerelease)

Changes since v1.0.5:

- Sync .github\workflows\dotnet.yml (KtsuTools)

## v1.0.5 (patch)

Changes since v1.0.4:

- Merge remote-tracking branch 'refs/remotes/origin/main' (ktsu[bot])
- Sync .github\workflows\dotnet.yml (ktsu[bot])
- Sync .github\workflows\dotnet.yml (ktsu[bot])
- Sync .github\workflows\dotnet.yml (ktsu[bot])
- Sync .github\workflows\dotnet.yml (ktsu[bot])

## v1.0.5-pre.1 (prerelease)

Changes since v1.0.4:

- Sync .github\workflows\dotnet.yml (ktsu[bot])
- Sync .github\workflows\dotnet.yml (ktsu[bot])
- Sync .github\workflows\dotnet.yml (ktsu[bot])

## v1.0.4 (patch)

Changes since v1.0.3:

- Remove legacy build scripts (matt-edmondson)

## v1.0.3 (patch)

Changes since v1.0.2:

- Merge remote-tracking branch 'refs/remotes/origin/main' (ktsu[bot])
- Sync .github\workflows\dotnet.yml (ktsu[bot])
- Sync global.json (ktsu[bot])

## v1.0.2 (patch)

Changes since v1.0.1:

- docs: update documentation for clarity and add testing instructions (matt-edmondson)

## v1.0.1 (patch)

Changes since v1.0.0:

- chore: add API compat suppression file for Polyfill multi-targeting (matt-edmondson)
- test: add ImGuiContext lifecycle tests with Moq (matt-edmondson)
- test: add ServiceCollectionExtensions DI registration tests (matt-edmondson)
- feat: add MSTest project with Moq for unit testing (matt-edmondson)
- chore: remove examples from library (examples are in README) (matt-edmondson)
- chore: remove unused package versions from Directory.Packages.props (matt-edmondson)
- fix: use standard ktsu.Sdk pattern in csproj to fix build (matt-edmondson)
- Add CLAUDE.md for project guidance and architecture overview (matt-edmondson)
- Remove .github\workflows\project.yml (matt-edmondson)

## v1.0.0 (major)

- Update Microsoft.Extensions.DependencyInjection packages to version 9.0.7 in Directory.Packages.props for improved dependency management. (matt-edmondson)
- Add drawing API methods to IImGuiProvider and HexaNetImGuiProvider for low-level rendering operations. Implemented methods for drawing lines, rectangles, circles, triangles, and text, enhancing the rendering capabilities of the library. (matt-edmondson)
- Implement Image and ImageButton methods in HexaNetImGuiProvider with default parameter handling and appropriate overloads for ImGui usage. Enhance functionality by creating ImTextureRef from textureId and setting default values for UV coordinates, tint, and background colors. (matt-edmondson)
- Refactor HexaNetImGuiProvider to enhance context management and expand window handling capabilities. Updated methods to utilize new ImGuiContextPtr and added overloads for window creation with flags. Introduced additional methods for child windows and improved documentation for existing methods in IImGuiProvider interface. (matt-edmondson)
- Update ImGuiProvider library with new dependencies, improved context management, and added README documentation. Updated Hexa.NET.ImGui version to 2.2.8.4, introduced Microsoft.Extensions.DependencyInjection packages, and removed obsolete backend implementations. Added examples for basic and advanced usage. (matt-edmondson)
- Initial implementation of ImGuiProvider library, including core interfaces, context management, and backend implementations for Hexa.NET. Added project and solution files for Visual Studio, along with dependency injection support for ImGui services and OpenGL/GLFW backends. (matt-edmondson)
- Initial commit: Add project structure with essential configuration files, including .editorconfig, .gitattributes, .gitignore, and CI/CD workflows. Introduce PowerShell build automation module (PSBuild) and related scripts for .NET applications. Include licensing, authorship, and changelog files for project documentation. (matt-edmondson)

