param(
    [ValidateSet('x64', 'x86')][string]$Platform = 'x64',
    [switch]$NoBuild,
    [switch]$InjectButtonOnly,
    [switch]$ModuleDetectionOnly
)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$outputDirectory = Join-Path $projectRoot "bin\$Platform\Release"
$workingDirectory = Join-Path $projectRoot "obj\ui-regression-data\$Platform"
$diagnosticExe = Join-Path $workingDirectory '.ui-regression.exe'
$diagnosticConfig = "$diagnosticExe.config"
$placementFile = Join-Path $workingDirectory 'window-placement.txt'
$testAssembly = Join-Path $workingDirectory "Zenbeau_Injector_$Platform.exe"
$compilerDirectory = if ($Platform -eq 'x64') { 'Framework64' } else { 'Framework' }
$compiler = Join-Path $env:WINDIR "Microsoft.NET\$compilerDirectory\v4.0.30319\csc.exe"
$probeFiles = @()
$probeProcesses = @()
$probeStop = $null

Push-Location $projectRoot
try {
    if (!$NoBuild) {
        $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
        $msbuild = & $vswhere -latest -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
        if (!$msbuild) { throw 'Visual Studio MSBuild was not found.' }
        & $msbuild Zenbeau-Injector.csproj /p:Configuration=Release "/p:Platform=$Platform" /p:GenerateResourceMSBuildArchitecture=x86 /p:UseSharedCompilation=false /verbosity:minimal /nologo /nr:false
        if ($LASTEXITCODE -ne 0) { throw 'Build failed. Close the running injector or use -NoBuild with an existing build.' }
    }
    New-Item -ItemType Directory -Path $workingDirectory -Force | Out-Null
    Copy-Item -LiteralPath App.config -Destination $diagnosticConfig
    Copy-Item -LiteralPath "$outputDirectory\Zenbeau_Injector_$Platform.exe" -Destination $testAssembly
    & $compiler /nologo /target:exe "/platform:$Platform" "/out:$diagnosticExe" /win32manifest:app.manifest /win32icon:logo1.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll "/r:$outputDirectory\Zenbeau_Injector_$Platform.exe" Tests\UiRegression.cs
    if ($LASTEXITCODE -ne 0) { throw 'UI regression compilation failed.' }
    $probeEventName = 'Local\InjectorArchitectureTest-' + [Guid]::NewGuid().ToString('N')
    $probeStop = [System.Threading.EventWaitHandle]::new($false, [System.Threading.EventResetMode]::ManualReset, $probeEventName)
    foreach ($probePlatform in @('x86', 'x64')) {
        $probeExe = Join-Path $workingDirectory ".architecture-probe-$probePlatform.exe"
        $probeFiles += $probeExe
        & $compiler /nologo /target:exe "/platform:$probePlatform" "/out:$probeExe" Tests\ArchitectureProbe.cs
        if ($LASTEXITCODE -ne 0) { throw 'Architecture probe compilation failed.' }
        $probeProcesses += Start-Process -FilePath $probeExe -ArgumentList $probeEventName -WindowStyle Hidden -PassThru
    }
    Push-Location $workingDirectory
    try {
        # Exercise a separate injector window; never load the user's config.txt.
        if ($ModuleDetectionOnly) { & $diagnosticExe $probeProcesses[0].Id $probeProcesses[1].Id module-detection }
        elseif ($InjectButtonOnly) { & $diagnosticExe $probeProcesses[0].Id $probeProcesses[1].Id inject-button }
        else { & $diagnosticExe $probeProcesses[0].Id $probeProcesses[1].Id }
        if ($LASTEXITCODE -ne 0) { throw 'UI regression failed.' }
    } finally { Pop-Location }
} finally {
    if ($probeStop) {
        $probeStop.Set() | Out-Null
        foreach ($probeProcess in $probeProcesses) { $probeProcess.WaitForExit(5000) | Out-Null; $probeProcess.Dispose() }
        $probeStop.Dispose()
    }
    # Remove only these diagnostics, retaining the normal injector outputs.
    foreach ($file in (@($diagnosticExe, $diagnosticConfig, $testAssembly, $placementFile, (Join-Path $workingDirectory 'config.txt')) + $probeFiles)) {
        if (Test-Path -LiteralPath $file) { Remove-Item -LiteralPath $file }
    }
    Pop-Location
}
