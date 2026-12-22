$ErrorActionPreference = "Stop"
$project = Join-Path $PSScriptRoot "KeyFlow\KeyFlow.csproj"
$publish = Join-Path $PSScriptRoot "release"
Write-Host "Building KeyFlow for Windows x64..." -ForegroundColor Cyan
dotnet --info
if (Test-Path $publish) { Remove-Item $publish -Recurse -Force }
dotnet restore $project
dotnet publish $project -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -o $publish
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }
Write-Host "Done: $publish\KeyFlow.exe" -ForegroundColor Green
