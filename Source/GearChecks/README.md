Run the gear regression checks against the installed RimWorld 1.7 assemblies:

```powershell
dotnet run --project Source/GearChecks/GearChecks.csproj -c Release -p:RimWorldVersion=1.7
```

Fixtures and test exports stay in this project's normal `bin` output. The checks cover draft compatibility, weapon pools, equipment validation, specific implant quantities, provider dependencies, native XML patch application, apparel colors, export transactions, window bounds, template eligibility, detached menu samples, and apparel layer display data. They do not exercise portrait rendering or the interactive editor in a running game.

Export file checks cover malformed unrelated metadata, strict destination ownership, runtime version declarations, and rejection of external directory junctions and cycles. Windows must allow junction creation inside the test output. File symlink coverage prints an explicit skip when the OS does not grant symlink creation privileges.

The six assembly, Harmony installation, metadata, and package-loader smoke checks are included here. These supersede the historical `Release-20261012/Smoke` executable, whose dual-version export assertion predates runtime-specific export metadata.

Facial Animation checks load the installed native render, animation, and eye controllers. They verify removal from menu previews and native component lookup caches, normal-head eligibility, preservation of unrelated components and ordinary pawns, redressing/recreation, and safe empty component lists. Races without facial components are also covered. These checks do not exercise GPU rendering or the interactive editor. Missing Facial Animation installations print an explicit skip. Inspected assembly: Workshop 1635901197, `1.6/Assemblies/FacialAnimation.dll`, SHA-256 `0EB7476730ED538F8A2568F8612F2F15441C9B73A6524C20B70142364C248B71`. Existing decompiled references were consulted; no decompiled code is included in the exporter.

When Big and Small is installed, the checks also load its real assembly and exercise its body-type postfix, graphics selection, body/head scaling hooks, cache entry points, preview cleanup, and main-menu behavior before and after a game cache has existed. Missing installations print an explicit skip. GPU drawing and the complete interactive mod stack still require an in-game check.

The inspected integration reference is Workshop 2925432336 (`RedMattis.BetterPrerequisites`), `1.6/Base/Assemblies/BigAndSmall.dll`, SHA-256 `C774509634B817DDC5207F80752D37CAF2814A059FBE2CD90E8698AA2B2D560B`, as loaded by the installed 1.7 game. Relevant cache, graphics, and rendering methods were inspected with the shared ILSpy installation; no decompiled source is bundled in the project.
