# Bygning og udgivelse

GitHub Actions gendanner de låste afhængigheder, kører testene og bygger de selvstændige appfiler på macOS og Windows.

Ved en udgivelse bygges begge NuGet-pakker og appfilerne fra det samme versionstag. Eksempel for version 1.0.0:

```sh
dotnet restore --locked-mode
dotnet pack src/GedcomChecker.Core -c Release -p:Version=1.0.0 -o bin/pakker
dotnet pack src/GedcomChecker.Presentation -c Release -p:Version=1.0.0 -o bin/pakker
./scripts/byg-macos.sh
dotnet publish src/GedcomChecker.App -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=embedded -o bin/windows
```

Opret en GitHub-udgivelse med appfilerne og de to pakker. Versionstagget, NuGet-pakkerne og pakkekildens indhold skal være tilgængelige, før SlægtsAssistenten kan opdateres til versionen. Mac-pakken er lokalt signeret.

Pakkekilden kan læses uden adgangstoken fra `https://raw.githubusercontent.com/steentj/GedcomChecker/nuget/index.json`. Brug [NuGets filstruktur for pakkekilder](https://learn.microsoft.com/nuget/api/package-base-address-resource) på grenen `nuget`. Tilføj både `.nupkg` og pakkens `.nuspec` til den nye versions mappe. Føj versionen til pakkens `index.json`, og behold eksisterende versioners filer og kontrolsummer.
