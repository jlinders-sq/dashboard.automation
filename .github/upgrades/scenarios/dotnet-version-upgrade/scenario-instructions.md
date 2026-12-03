# .NET Version Upgrade

## Preferences
- **Flow Mode**: Guided
- **Target Framework**: .NET 10 (net10.0)

## Source Control
- **Source Branch**: master
- **Working Branch**: modernize/dotnet-version-upgrade-20261203
- **Commit Strategy**: Manual
- **Branch Sync**: Disabled

## Decisions
- **Upgrade Strategy**: All-at-Once
- **Unsupported Packages**: Resolve Inline

## Upgrade Options

### Strategy
- Upgrade Strategy: All-at-Once

### Compatibility
- Unsupported Packages: Resolve Inline (2 incompatible packages)

## Strategy
**Selected**: All-at-Once
**Rationale**: The assessment identifies one low-difficulty SDK-style `net8.0` project with no project dependencies.

### Execution Constraints
- Upgrade all project changes together in one atomic pass; do not introduce tiered or phased work.
- Verify .NET 10 SDK availability and `global.json` compatibility before upgrading.
- Resolve package findings inline, including removal of framework-included packages and updates for deprecated MSTest packages.
- Build the whole solution and run the applicable existing test suite after the atomic changes.
