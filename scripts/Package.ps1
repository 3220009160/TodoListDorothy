$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$packageDirectory = Join-Path $projectRoot 'artifacts\packages'
New-Item -ItemType Directory -Path $packageDirectory -Force | Out-Null
$portableRoot = Join-Path $projectRoot 'dist\TodoListDorothy'
if (!(Test-Path -LiteralPath (Join-Path $portableRoot 'DesktopTodo.exe'))) { throw '请先运行 Build.ps1。' }
if (Test-Path -LiteralPath (Join-Path $portableRoot 'Data')) { throw '构建目录含有任务数据，停止打包，避免公开私人任务。请使用未运行过的干净构建目录。' }
$version = ([Version][Diagnostics.FileVersionInfo]::GetVersionInfo((Join-Path $portableRoot 'DesktopTodo.exe')).FileVersion).ToString(3)
$portableZip = Join-Path $packageDirectory ('TodoListDorothy-' + $version + '-portable.zip')
Compress-Archive -LiteralPath $portableRoot -DestinationPath $portableZip -Force
$sourceStage = Join-Path $projectRoot ('artifacts\source-' + [Guid]::NewGuid().ToString('N'))
$sourceRoot = Join-Path $sourceStage 'TodoListDorothy'
try {
    New-Item -ItemType Directory -Path $sourceRoot -Force | Out-Null
    foreach($name in @('src','assets','scripts','tests','.vscode','.gitignore','README.md','LICENSE','THIRD-PARTY-NOTICES.txt','TodoListDorothy.csproj')) {
        Copy-Item -LiteralPath (Join-Path $projectRoot $name) -Destination $sourceRoot -Recurse
    }
    $sourceZip = Join-Path $packageDirectory ('TodoListDorothy-' + $version + '-source.zip')
    Compress-Archive -LiteralPath $sourceRoot -DestinationPath $sourceZip -Force
} finally {
    $stagePath = [IO.Path]::GetFullPath($sourceStage)
    $artifactRoot = [IO.Path]::GetFullPath((Join-Path $projectRoot 'artifacts')) + [IO.Path]::DirectorySeparatorChar
    if (!$stagePath.StartsWith($artifactRoot,[StringComparison]::OrdinalIgnoreCase)) { throw '临时目录超出项目范围。' }
    if (Test-Path -LiteralPath $stagePath) { Remove-Item -LiteralPath $stagePath -Recurse -Force }
}
Get-ChildItem -LiteralPath $packageDirectory -File | Where-Object {
    $_.Name -match '^TodoListDorothy-\d+\.\d+\.\d+-(portable|source)\.zip$' -and $_.FullName -notin @($portableZip,$sourceZip)
} | ForEach-Object { Remove-Item -LiteralPath $_.FullName -Force }
Get-Item -LiteralPath $portableZip,$sourceZip | Select-Object FullName,Length
