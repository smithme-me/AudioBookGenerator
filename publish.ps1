<#
  Publishes the app and the command line program for this OS to artifacts/publish/AudioBookGenerator.
#>
#requires -Version 7

$ErrorActionPreference = 'Stop'

# Native AOT does not build for another OS.
$rid = [Runtime.InteropServices.RuntimeInformation]::RuntimeIdentifier

$path = $env:PATH
Push-Location $PSScriptRoot
try {
    # Native AOT finds the linker with vswhere, which only a developer prompt has in its path.
    if ($IsWindows) {
        $env:PATH += ";${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer"
    }

    foreach ($project in 'App', 'Cli') {
        dotnet publish "src/AudioBookGenerator.$project" -r $rid -c Release -o artifacts/publish/AudioBookGenerator
        if ($LASTEXITCODE) { exit $LASTEXITCODE }
    }
}
finally {
    Pop-Location
    $env:PATH = $path
}
