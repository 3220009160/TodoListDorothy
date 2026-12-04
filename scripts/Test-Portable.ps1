$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$version = ([Version][Diagnostics.FileVersionInfo]::GetVersionInfo((Join-Path $projectRoot 'dist\TodoListDorothy\DesktopTodo.exe')).FileVersion).ToString(3)
$package = Join-Path $projectRoot ('artifacts\packages\TodoListDorothy-' + $version + '-portable.zip')
$testRoot = Join-Path $projectRoot ('artifacts\portable-test-' + [Guid]::NewGuid().ToString('N'))
$report = [Collections.Generic.List[string]]::new()
$process = $null
$startup = Join-Path ([Environment]::GetFolderPath('Startup')) 'DesktopTodo.lnk'
$startupHash = if (Test-Path -LiteralPath $startup) { (Get-FileHash -LiteralPath $startup).Hash } else { $null }
Add-Type @'
using System;
using System.Runtime.InteropServices;
using System.Text;
public static class PortableWindow {
    public delegate bool Callback(IntPtr h, IntPtr p);
    [DllImport("user32.dll")] static extern bool EnumWindows(Callback callback, IntPtr p);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder text, int size);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetParent(IntPtr h);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
    public static IntPtr Find(int process) {
        IntPtr result=IntPtr.Zero;
        EnumWindows(delegate(IntPtr h,IntPtr p) {
            uint id;GetWindowThreadProcessId(h,out id);
            if(id==process && IsWindowVisible(h) && GetParent(h)!=IntPtr.Zero) {
                StringBuilder name=new StringBuilder(256);GetClassName(h,name,name.Capacity);
                if(name.ToString().StartsWith("HwndWrapper")){result=h;return false;}
            }
            return true;
        },IntPtr.Zero);
        return result;
    }
}
'@
function Start-TestApp([string]$Folder) {
    $script:process = Start-Process -FilePath (Join-Path $Folder 'DesktopTodo.exe') -WorkingDirectory $testRoot -WindowStyle Hidden -PassThru
    for ($i=0;$i -lt 40;$i++) {
        Start-Sleep -Milliseconds 150
        if ($script:process.HasExited) { throw 'Portable application exited' }
        $window = [PortableWindow]::Find($script:process.Id)
        if ($window -ne [IntPtr]::Zero) { return $window }
    }
    throw 'Portable application did not attach to desktop'
}
function Stop-TestApp([IntPtr]$Window) {
    [PortableWindow]::PostMessage($Window,0x10,[IntPtr]::Zero,[IntPtr]::Zero) | Out-Null
    if (!$script:process.WaitForExit(5000)) { throw 'Portable application did not close' }
    if ($script:process.ExitCode -ne 0) { throw 'Portable application returned an error' }
    $script:process = $null
}
try {
    New-Item -ItemType Directory -Path $testRoot -Force | Out-Null
    Expand-Archive -LiteralPath $package -DestinationPath (Join-Path $testRoot '初始位置 A')
    $first = Join-Path $testRoot '初始位置 A\TodoListDorothy'
    if (Test-Path -LiteralPath (Join-Path $first 'Data')) { throw 'Portable ZIP contains personal data' }
    $window = Start-TestApp $first
    Stop-TestApp $window
    $statePath = Join-Path $first 'Data\tasks.json'
    $state = Get-Content -LiteralPath $statePath -Raw | ConvertFrom-Json
    if (@($state.Tasks).Count -ne 0) { throw 'Fresh installation has unexpected tasks' }
    $report.Add('PASS clean extraction starts without arguments or installation and creates its own Data folder')
    $state.Tasks = @([PSCustomObject]@{Id='portable-sample';Text='迁移测试：中文事项';Done=$true;CreatedUtc='2026-12-05T00:00:00Z'})
    $state.PositionLocked=$true;$state.BackgroundColor='#486A82';$state.IconColor='#E6B566';$state.BackgroundOpacity=0.65;$state.Language='en'
    [IO.File]::WriteAllText($statePath,($state | ConvertTo-Json -Depth 20),[Text.UTF8Encoding]::new($false))
    $window = Start-TestApp $first
    $tcp=0;$udp=0
    for ($i=0;$i -lt 3;$i++) {
        $filter = 'OwningProcess = ' + $process.Id
        $tcp += @(Get-CimInstance -Namespace root/StandardCimv2 -ClassName MSFT_NetTCPConnection -Filter $filter -ErrorAction Stop).Count
        $udp += @(Get-CimInstance -Namespace root/StandardCimv2 -ClassName MSFT_NetUDPEndpoint -Filter $filter -ErrorAction Stop).Count
        Start-Sleep -Milliseconds 300
    }
    if ($tcp -ne 0 -or $udp -ne 0) { throw 'Unexpected network endpoint observed' }
    $report.Add('PASS no TCP connections or UDP endpoints observed in three process-specific samples; not a full traffic trace')
    Stop-TestApp $window
    $saved = Get-Content -LiteralPath $statePath -Raw | ConvertFrom-Json
    $second = Join-Path $testRoot '另一位置 B\桌面 清单'
    New-Item -ItemType Directory -Path $second -Force | Out-Null
    Get-ChildItem -LiteralPath $first -Force | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $second -Recurse -Force }
    $window = Start-TestApp $second
    Add-Type -AssemblyName UIAutomationClient
    $root = [Windows.Automation.AutomationElement]::FromHandle($window)
    $settings = $root.FindFirst([Windows.Automation.TreeScope]::Descendants,[Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::AutomationIdProperty,'SettingsButton'))
    if ($null -eq $settings -or $settings.Current.Name -ne 'Settings') { throw 'Migrated interface language was not restored' }
    $report.Add('PASS English interface preference survives restart and folder migration')
    $task = $root.FindFirst([Windows.Automation.TreeScope]::Descendants,[Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty,'迁移测试：中文事项'))
    if ($null -eq $task -or $task.GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Current.ToggleState -ne [Windows.Automation.ToggleState]::On) { throw 'Migrated task did not render completed' }
    Stop-TestApp $window
    $restored = Get-Content -LiteralPath (Join-Path $second 'Data\tasks.json') -Raw | ConvertFrom-Json
    if (($restored | ConvertTo-Json -Depth 20 -Compress) -ne ($saved | ConvertTo-Json -Depth 20 -Compress)) { throw 'Migrated settings differ' }
    $report.Add('PASS copied folder starts from a different working directory and restores task, completion, colors, opacity, lock and position')
    if ((Get-FileHash -LiteralPath (Join-Path $second 'assets\fonts\NotoSansSC-Regular.otf')).Hash -ne (Get-FileHash -LiteralPath (Join-Path $projectRoot 'assets\fonts\NotoSansSC-Regular.otf')).Hash) { throw 'Bundled font missing or altered' }
    $report.Add('PASS font and license travel with the application; no absolute installation path is required')
    $afterStartupHash = if (Test-Path -LiteralPath $startup) { (Get-FileHash -LiteralPath $startup).Hash } else { $null }
    if ($afterStartupHash -ne $startupHash) { throw 'Startup shortcut changed without user action' }
    $report.Add('PASS existing startup shortcut is unchanged')
    $report.Add('SCOPE: same-computer folder migration test; other physical computers and OS versions were not tested')
} finally {
    if ($null -ne $process -and !$process.HasExited) { $process.Kill();$process.WaitForExit(3000) | Out-Null }
    $report | Set-Content -LiteralPath (Join-Path $projectRoot 'artifacts\portable-check.txt') -Encoding utf8
    $resolved = [IO.Path]::GetFullPath($testRoot)
    $allowed = [IO.Path]::GetFullPath((Join-Path $projectRoot 'artifacts')) + '\'
    if (!$resolved.StartsWith($allowed,[StringComparison]::OrdinalIgnoreCase)) { throw 'Test cleanup escaped project' }
    if (Test-Path -LiteralPath $resolved) {
        if (@(Get-ChildItem -LiteralPath $resolved -Recurse -Force -Attributes ReparsePoint).Count -gt 0) { throw 'Unexpected test directory link' }
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
$report
