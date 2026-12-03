# Dashboard.Tests\Dashboard.Tests.csproj

[← Back to the assessment index](../../assessment.md)

## Project Info

- **Current Target Framework:** net8.0
- **Proposed Target Framework:** net10.0
- **SDK-style**: True
- **Project Kind:** DotNetCoreApp
- **Dependencies**: 0
- **Dependants**: 0
- **Number of Files**: 18
- **Number of Files with Incidents**: 4
- **Lines of Code**: 2646
- **Estimated LOC to modify**: 12+ (at least 0,5% of the project)

## Dependency Graph

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart TB
    subgraph current["Dashboard.Tests.csproj"]
        MAIN["<b>📦&nbsp;Dashboard.Tests.csproj</b><br/><small>net8.0</small>"]
        click MAIN "../projects/Dashboard.Tests.md"
    end

```

## API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 0 | High - Require code changes |
| 🟡 Source Incompatible | 0 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 12 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 3365 |  |
| ***Total APIs Analyzed*** | ***3377*** |  |

## NuGet Package Issues

| Package | Current Version | Suggested Version | Severity | Issue |
| :--- | :---: | :---: | :---: | :--- |
| MSTest.TestAdapter | 3.1.1 | — | 🔵 Optional | NuGet package is deprecated |
| MSTest.TestFramework | 3.1.1 | — | 🔵 Optional | NuGet package is deprecated |
| System.Net.Http | 4.3.4 | — | 🔴 Mandatory | NuGet package functionality is included with framework reference |
| System.Text.RegularExpressions | 4.3.1 | — | 🔴 Mandatory | NuGet package functionality is included with framework reference |

Every project affected by these packages, and the versions the repository settles on: [aggregate NuGet packages](../nuget/aggregate-packages.md).

