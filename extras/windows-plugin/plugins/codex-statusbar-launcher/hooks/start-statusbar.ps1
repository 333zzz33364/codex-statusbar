$ErrorActionPreference = 'Stop'

try {
    $pluginRoot = Split-Path -Parent $PSScriptRoot
    $config = Get-Content -LiteralPath (Join-Path $pluginRoot 'launcher.json') -Encoding UTF8 -Raw |
        ConvertFrom-Json
    $directory = [Environment]::ExpandEnvironmentVariables([string]$config.statusbarDirectory)
    if (![IO.Path]::IsPathRooted($directory)) {
        throw 'Set statusbarDirectory in launcher.json to an absolute installation path.'
    }

    $exe = Join-Path $directory 'CodexStatusbar.exe'
    $settings = Join-Path $directory 'settings.json'
    if (!(Test-Path -LiteralPath $exe -PathType Leaf) -or
        !(Test-Path -LiteralPath $settings -PathType Leaf)) {
        throw "The local CodexStatusbar installation is incomplete: $directory"
    }

    $running = Get-Process -Name CodexStatusbar -ErrorAction SilentlyContinue |
        Where-Object { $_.Path -eq $exe }
    if ($running) {
        exit 0
    }

    $logs = Join-Path $env:PLUGIN_DATA 'launch-logs'
    New-Item -ItemType Directory -Path $logs -Force | Out-Null
    $launch = @{
        FilePath = $exe
        WorkingDirectory = $directory
        WindowStyle = 'Hidden'
        ArgumentList = '--background --settings "' + $settings + '"'
        RedirectStandardOutput = Join-Path $logs "launch-$PID.out.log"
        RedirectStandardError = Join-Path $logs "launch-$PID.err.log"
    }
    Start-Process @launch
} catch {
    [Console]::Error.WriteLine($_.Exception.Message)
    exit 1
}
