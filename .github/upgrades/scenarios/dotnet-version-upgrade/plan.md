# .NET Version Upgrade Plan

## Overview

**Target**: Upgrade `Dashboard.Tests` from `net8.0` to `net10.0`.
**Scope**: One SDK-style test project, 2,646 LOC, with no project dependencies.

### Selected Strategy
**All-at-Once** — All projects upgraded simultaneously in a single operation.
**Rationale**: The assessment identifies one low-difficulty `net8.0` project with no project dependencies.

## Upgrade Options

| Option | Selected | Why |
|--------|----------|-----|
| Upgrade Strategy | All-at-Once | The solution contains one SDK-style project and no project dependencies, making an atomic upgrade appropriate. |
| Unsupported Packages | Resolve Inline | The assessment flags two framework-included packages for removal and provides an update path for the two deprecated MSTest packages. |

## Tasks

### 01-upgrade-dashboard-tests: Upgrade Dashboard.Tests to .NET 10

Upgrade the sole project, `Dashboard.Tests/Dashboard.Tests.csproj`, from `net8.0` to `net10.0` in one atomic pass. Verify the .NET 10 SDK and `global.json` compatibility as part of the task. Resolve the assessed package findings within this work: remove `System.Net.Http` and `System.Text.RegularExpressions`, whose functionality is supplied by the framework, and update `MSTest.TestAdapter` and `MSTest.TestFramework` from 3.1.1 to the assessed 4.5.3 version.

Review the 12 reported behavioral API notices for applicability while addressing any resulting build or test issues. The assessment calls out `Uri` behavior in `StepDefinitions/Consultant.cs` (lines 526 and 618), `Pages/settingsPage.cs` (line 45), and `Hooks/LocalNpmApplication.cs` (line 42), as well as `ProcessStartInfo.Environment` in `Hooks/LocalNpmApplication.cs` (line 65). These notices are advisory; make behavioral changes only where investigation shows they are needed to preserve expected behavior.

**Done when**: `Dashboard.Tests` targets `net10.0`; the assessed package findings are resolved; the whole solution builds successfully; the applicable existing test suite passes; and the behavioral API notices have been reviewed for applicability.
