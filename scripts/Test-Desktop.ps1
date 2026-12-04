param([switch]$ScrollOnly,[switch]$LanguageOnly)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$frameworkRoot = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$runRoot = Join-Path $projectRoot ('artifacts\desktop-test-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $runRoot -Force | Out-Null
$testExe = Join-Path $runRoot 'DesktopIntegration.exe'
$testSource = Join-Path $projectRoot 'tests\DesktopIntegration.cs'
try {
& (Join-Path $frameworkRoot 'csc.exe') /nologo /target:exe ('/win32manifest:'+(Join-Path $projectRoot 'src\app.manifest')) ('/out:'+$testExe) ('/r:'+(Join-Path $frameworkRoot 'System.Drawing.dll')) ('/r:'+(Join-Path $frameworkRoot 'System.Windows.Forms.dll')) ('/r:'+(Join-Path $frameworkRoot 'WPF\WindowsBase.dll')) ('/r:'+(Join-Path $frameworkRoot 'WPF\UIAutomationClient.dll')) ('/r:'+(Join-Path $frameworkRoot 'WPF\UIAutomationTypes.dll')) $testSource
if($LASTEXITCODE -ne 0) { throw '桌面测试编译失败。' }
$dataPath = Join-Path $runRoot 'Data'
$reportPath = Join-Path $projectRoot 'artifacts\desktop-integration.txt'
$testArguments = @((Join-Path $projectRoot 'dist\TodoListDorothy\DesktopTodo.exe'),$dataPath,$reportPath)
if($ScrollOnly) { $testArguments += '--scroll-only' }
if($LanguageOnly) { $testArguments += '--language-only' }
& $testExe @testArguments
$testExit = $LASTEXITCODE
Get-Content -LiteralPath $reportPath
if($testExit -ne 0) { throw '桌面集成测试失败。' }
} finally {
    $runPath = [IO.Path]::GetFullPath($runRoot)
    $artifactRoot = [IO.Path]::GetFullPath((Join-Path $projectRoot 'artifacts')) + [IO.Path]::DirectorySeparatorChar
    if (!$runPath.StartsWith($artifactRoot,[StringComparison]::OrdinalIgnoreCase)) { throw '测试目录超出项目范围。' }
    if (Test-Path -LiteralPath $runPath) { Remove-Item -LiteralPath $runPath -Recurse -Force }
}
