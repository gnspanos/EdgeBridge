param([string]$Compiler,[string]$Destination=$PSScriptRoot)
$ErrorActionPreference='Stop'
if (!$Compiler) {
    $Compiler = Get-ChildItem -Path 'C:\Program Files*\Microsoft Visual Studio\*\*\MSBuild\Current\Bin\Roslyn\csc.exe' | Sort-Object FullName -Descending | Select-Object -First 1 -ExpandProperty FullName
}
if (!$Compiler) { throw 'Provide -Compiler with the path to Visual Studio Roslyn csc.exe.' }
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$client=Join-Path $PSScriptRoot 'Nefarius.ViGEm.Client.dll'
if (!(Test-Path -LiteralPath $client)) {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $package=Join-Path $PSScriptRoot 'nefarius.vigem.client.1.21.256.nupkg'
    Invoke-WebRequest -UseBasicParsing -Uri 'https://api.nuget.org/v3-flatcontainer/nefarius.vigem.client/1.21.256/nefarius.vigem.client.1.21.256.nupkg' -OutFile $package
    if ((Get-FileHash -LiteralPath $package).Hash -ne 'FF460031B33E0882CD1166FE2D072D0FE97578480C61ED85DCCFA6C930FDB55E') {throw 'Unexpected client package.'}
    $archive=[IO.Compression.ZipFile]::OpenRead($package)
    try {
        $entry=$archive.GetEntry('lib/netstandard2.0/Nefarius.ViGEm.Client.dll')
        [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,$client)
    } finally { $archive.Dispose() }
}
if ((Get-FileHash -LiteralPath $client).Hash -ne '4458301000B732D115521E99F9936F4EDB70D6CEB3036EF158715E0E6B8902E0') {throw 'Unexpected client DLL.'}
$refs=@('mscorlib','System','System.Core','System.Drawing','System.Windows.Forms','netstandard','System.Runtime') | ForEach-Object {"/reference:$framework\$_.dll"}
$files=@('Bridge','Dashboard','Main','Mapping','Usb','Xbox','Watcher') | ForEach-Object {Join-Path $PSScriptRoot "$_.cs"}
& $Compiler /nologo /noconfig /nostdlib+ /codepage:65001 /platform:x64 /optimize+ /target:winexe /deterministic /langversion:latest "/out:$Destination\EdgeBridge.exe" "/win32icon:$PSScriptRoot\EdgeBridge.ico" @refs "/reference:$client" "/resource:$client,Client.dll" "/resource:$PSScriptRoot\NOTICE.txt,NOTICE.txt" @files
if ($LASTEXITCODE) {throw 'App build failed.'}
& $Compiler /nologo /platform:x64 /codepage:65001 /optimize+ "/out:$PSScriptRoot\Probe.exe" "$PSScriptRoot\Usb.cs" "$PSScriptRoot\Mapping.cs" "$PSScriptRoot\Watcher.cs" "$PSScriptRoot\Test.cs"
if ($LASTEXITCODE) {throw 'Probe build failed.'}
& "$PSScriptRoot\Probe.exe"
if ($LASTEXITCODE) {throw 'Mapping test failed.'}
