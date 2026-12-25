[Back to the README](../README.md)

# Working on the package

## Tests

The EditMode tests are in `Tests/Editor`, the PlayMode tests in `Tests/Runtime`. Add `com.jakubslaby.chirp.console` to `testables` in the project's `Packages/manifest.json`. They expect the
`CHIRP` define and Chirp's Unity output to be registered. One test writes and deletes `chirp.console/test-only.value` in PlayerPrefs; the others use
storages in memory. While it is listed there, the tests' own entries, under `Chirp Tests`, are in the console too.

The generator's source is in `Generator~`, which Unity ignores, with tests of its own: `dotnet test Generator~/ConsoleGenerator.sln`, which needs the .NET 10 SDK. After an edit to it or to
`ConsoleNames.cs`, run `Generator~/build.sh` and commit the DLL. An EditMode test fails while the DLL is behind its source.

## The sample

`Samples~/Playground` is ignored by Unity where it lies. To change it, import it into a project from the Package Manager, edit the copy and copy it back,
with its `.meta` files. Every `csharp` block of the README and these pages is a piece of it.
