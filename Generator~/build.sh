#!/usr/bin/env bash
# Builds the generator and copies its DLL to where Unity loads it from. Run it after every edit to the generator, and commit the DLL with the edit.
#
# The DLL carries a hash of the sources it was built from, which GeneratorDllTests (EditMode) computes again. The hash is taken over the contents only,
# in the order of the files' paths and without carriage returns, so it is the same on every machine. Keep the two in step.
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")"

sources() {
	{
		find Generator -type f \( -name '*.cs' -o -name '*.csproj' \) -not -path '*/bin/*' -not -path '*/obj/*'
		echo ../Runtime/Commands/ConsoleNames.cs
	} | LC_ALL=C sort
}

sha256() {
	if command -v sha256sum >/dev/null; then sha256sum; else shasum -a 256; fi
}

hash="$(sources | while IFS= read -r file; do tr -d '\r' <"$file"; done | sha256 | cut -d ' ' -f 1)"

dotnet build Generator/Generator.csproj -c Release --nologo -v quiet -p:InformationalVersion="1.0.0+src.$hash"
cp Generator/bin/Release/netstandard2.0/WhiteSparrow.Logging.Console.Generator.dll ../Runtime/Commands/Generator/
echo "Built from sources $hash"
