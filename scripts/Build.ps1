param([switch]$Test)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$frameworkRoot = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (!(Test-Path -LiteralPath $frameworkRoot)) { $frameworkRoot = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319' }
$compiler = Join-Path $frameworkRoot 'csc.exe'
if (!(Test-Path -LiteralPath $compiler)) { throw '需要 Windows 的 .NET Framework 4.8 开发环境（系统编译器）。' }
$outputDirectory = Join-Path $projectRoot 'dist\TodoListDorothy'
New-Item -ItemType Directory -Path $outputDirectory -Force | Out-Null
$iconPath = Join-Path $projectRoot 'assets\TodoListDorothyIcon.ico'
if (!(Test-Path -LiteralPath $iconPath)) { throw '缺少随源码提供的 assets\TodoListDorothyIcon.ico。' }
$references = @('System.dll','System.Core.dll','System.Runtime.Serialization.dll','System.Xaml.dll','System.Windows.Forms.dll','System.Drawing.dll') | ForEach-Object { '/r:' + (Join-Path $frameworkRoot $_) }
$references += @('WindowsBase.dll','PresentationCore.dll','PresentationFramework.dll') | ForEach-Object { '/r:' + (Join-Path $frameworkRoot ('WPF\' + $_)) }
$sources = @(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'src') -Filter '*.cs' | Select-Object -ExpandProperty FullName)
$arguments = @('/nologo','/optimize+','/target:winexe','/platform:anycpu','/utf8output',('/out:' + (Join-Path $outputDirectory 'DesktopTodo.exe')),('/win32manifest:' + (Join-Path $projectRoot 'src\app.manifest')),('/win32icon:'+$iconPath),('/resource:' + (Join-Path $projectRoot 'src\View.xaml') + ',DesktopTodo.View.xaml')) + $references + $sources
& $compiler @arguments
if ($LASTEXITCODE -ne 0) { throw '编译失败。' }
Copy-Item -LiteralPath (Join-Path $projectRoot 'src\App.config') -Destination (Join-Path $outputDirectory 'DesktopTodo.exe.config') -Force
$fontOutput = Join-Path $outputDirectory 'assets\fonts'
New-Item -ItemType Directory -Path $fontOutput -Force | Out-Null
Get-ChildItem -LiteralPath (Join-Path $projectRoot 'assets\fonts') -File | Copy-Item -Destination $fontOutput -Force
foreach ($name in @('README.md','LICENSE','THIRD-PARTY-NOTICES.txt')) {
    if (Test-Path -LiteralPath (Join-Path $projectRoot $name)) { Copy-Item -LiteralPath (Join-Path $projectRoot $name) -Destination $outputDirectory -Force }
}
if ($Test) {
    $testDir = Join-Path $projectRoot 'artifacts'
    New-Item -ItemType Directory -Path $testDir -Force | Out-Null
    $testArgs = @('/nologo','/target:exe',('/out:'+(Join-Path $testDir 'StorageTests.exe')),('/r:'+(Join-Path $frameworkRoot 'System.Runtime.Serialization.dll')),('/r:'+(Join-Path $frameworkRoot 'System.Core.dll')),(Join-Path $projectRoot 'src\Models.cs'),(Join-Path $projectRoot 'src\Strings.cs'),(Join-Path $projectRoot 'src\ColorMath.cs'),(Join-Path $projectRoot 'src\StateStore.cs'),(Join-Path $projectRoot 'tests\StorageTests.cs'))
    & $compiler @testArgs
    if ($LASTEXITCODE -ne 0) { throw '测试编译失败。' }
    try {
        & (Join-Path $testDir 'StorageTests.exe')
        if ($LASTEXITCODE -ne 0) { throw '存储测试失败。' }
    } finally { Remove-Item -LiteralPath (Join-Path $testDir 'StorageTests.exe') -Force }
}
Write-Output ('Built: ' + (Join-Path $outputDirectory 'DesktopTodo.exe'))
