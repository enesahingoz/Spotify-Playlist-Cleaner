param(
    [switch]$Test
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$fw = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$csc = Join-Path $fw "csc.exe"
$wpf = Join-Path $fw "WPF"

if (-not (Test-Path $csc)) {
    throw "csc.exe bulunamadı: $csc"
}

$refs = @(
    "/r:$fw\System.dll",
    "/r:$fw\System.Core.dll",
    "/r:$fw\System.Net.Http.dll",
    "/r:$fw\System.Security.dll",
    "/r:$fw\System.Web.Extensions.dll",
    "/r:$fw\System.Xaml.dll",
    "/r:$wpf\WindowsBase.dll",
    "/r:$wpf\PresentationCore.dll",
    "/r:$wpf\PresentationFramework.dll"
)

$srcFiles = @(
    (Join-Path $root "src\Localization.cs"),
    (Join-Path $root "src\Models.cs"),
    (Join-Path $root "src\ConfigStore.cs"),
    (Join-Path $root "src\SpotifyAuthService.cs"),
    (Join-Path $root "src\SpotifyApiClient.cs"),
    (Join-Path $root "src\Dialogs.cs"),
    (Join-Path $root "src\MainWindowController.cs"),
    (Join-Path $root "src\Program.cs")
)

$xamlPath = Join-Path $root "src\MainWindow.xaml"
$outExe = Join-Path $root "SpotifyPlaylistCleaner.exe"

Write-Host "SpotifyPlaylistCleaner.exe derleniyor..." -ForegroundColor Cyan
$compileArgs = @(
    "/nologo",
    "/target:winexe",
    "/platform:anycpu",
    "/optimize+",
    "/codepage:65001",
    "/utf8output",
    "/out:$outExe",
    "/resource:$xamlPath,MainWindow.xaml"
) + $refs + $srcFiles

& $csc @compileArgs
if ($LASTEXITCODE -ne 0) {
    throw "SpotifyPlaylistCleaner.exe derleme hatası (exit code $LASTEXITCODE)"
}
Write-Host "Basariyla derlendi: $outExe" -ForegroundColor Green

if ($Test) {
    $testExe = Join-Path $root "tests\SpotifyPlaylistCleanerTests.exe"
    $testSrcFiles = @(
        (Join-Path $root "src\Localization.cs"),
        (Join-Path $root "src\Models.cs"),
        (Join-Path $root "src\ConfigStore.cs"),
        (Join-Path $root "src\SpotifyAuthService.cs"),
        (Join-Path $root "src\SpotifyApiClient.cs"),
        (Join-Path $root "src\Dialogs.cs"),
        (Join-Path $root "src\MainWindowController.cs"),
        (Join-Path $root "tests\SpotifyManagerTests.cs")
    )

    Write-Host "Testler derleniyor..." -ForegroundColor Cyan
    $testArgs = @(
        "/nologo",
        "/target:exe",
        "/platform:anycpu",
        "/codepage:65001",
        "/utf8output",
        "/out:$testExe",
        "/resource:$xamlPath,MainWindow.xaml"
    ) + $refs + $testSrcFiles

    & $csc @testArgs
    if ($LASTEXITCODE -ne 0) {
        throw "Test derleme hatası (exit code $LASTEXITCODE)"
    }

    Write-Host "Testler calistiriliyor..." -ForegroundColor Cyan
    & $testExe
    if ($LASTEXITCODE -ne 0) {
        throw "Bazi testler basarisiz oldu (exit code $LASTEXITCODE)"
    }
}
