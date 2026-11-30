
$content = Get-Content -Path "ReleaseNotes.md"

# Erste Zeile suchen, die mit "Version" beginnt
$versionLine = $content | Where-Object { $_ -match '^* ' } | Select-Object -First 1

# Version extrahieren (zweites Wort)
$version = ($versionLine -split '\s+')[1]

Write-Host "==================="
Write-Host "  Version: $version"
Write-Host "==================="

# dotnet workload install macos
dotnet tool install --global CycloneDX
dotnet-CycloneDX .\ModbusExplorer.sln -ed -t -o ModbusExplorer -sv $version  

Write-Host "Build for Windows"
dotnet publish ModbusExplorer\ModbusExplorer.csproj -c Release -f net10.0 -r win-x64     --self-contained -p:IsWebConfigTransformDisabled=true -p:AssemblyVersion=$version -p:Version=$version -p:PublishSingleFile=true -p:PublishReadyToRun=true
dotnet publish ModbusExplorer\ModbusExplorer.csproj -c Release -f net10.0 -r win-arm64   --self-contained -p:IsWebConfigTransformDisabled=true -p:AssemblyVersion=$version -p:Version=$version -p:PublishSingleFile=true -p:PublishReadyToRun=true

Write-Host "Build for Linux"
dotnet publish ModbusExplorer\ModbusExplorer.csproj -c Release -f net10.0 -r linux-x64   --self-contained -p:IsWebConfigTransformDisabled=true -p:AssemblyVersion=$version -p:Version=$version -p:PublishSingleFile=true -p:PublishReadyToRun=true
dotnet publish ModbusExplorer\ModbusExplorer.csproj -c Release -f net10.0 -r linux-arm   --self-contained -p:IsWebConfigTransformDisabled=true -p:AssemblyVersion=$version -p:Version=$version -p:PublishSingleFile=true -p:PublishReadyToRun=true
dotnet publish ModbusExplorer\ModbusExplorer.csproj -c Release -f net10.0 -r linux-arm64 --self-contained -p:IsWebConfigTransformDisabled=true -p:AssemblyVersion=$version -p:Version=$version -p:PublishSingleFile=true -p:PublishReadyToRun=true

Write-Host "Build for MacOS"
dotnet publish ModbusExplorer\ModbusExplorer.csproj -c Release -f net10.0 -r osx-x64   --self-contained -p:UseAppHost=true -p:ServerGarbageCollection=false -p:IsWebConfigTransformDisabled=true -p:AssemblyVersion=$version -p:Version=$version -p:PublishReadyToRun=true
dotnet publish ModbusExplorer\ModbusExplorer.csproj -c Release -f net10.0 -r osx-arm64 --self-contained -p:UseAppHost=true -p:ServerGarbageCollection=false -p:IsWebConfigTransformDisabled=true -p:AssemblyVersion=$version -p:Version=$version -p:PublishReadyToRun=true

Remove-Item -Path "ModbusExplorer\bin\Release\net10.0\win-x64\publish\*.pdb" -Force -ErrorAction SilentlyContinue
Remove-Item -Path "ModbusExplorer\bin\Release\net10.0\win-arm64\publish\*.pdb" -Force -ErrorAction SilentlyContinue

Remove-Item -Path "ModbusExplorer\bin\Release\net10.0\linux-x64\publish\*.pdb" -Force -ErrorAction SilentlyContinue
Remove-Item -Path "ModbusExplorer\bin\Release\net10.0\linux-arm\publish\*.pdb" -Force -ErrorAction SilentlyContinue
Remove-Item -Path "ModbusExplorer\bin\Release\net10.0\linux-arm64\publish\*.pdb" -Force -ErrorAction SilentlyContinue

Remove-Item -Path "ModbusExplorer\bin\Release\net10.0\osx-x64\publish\*.pdb" -Force -ErrorAction SilentlyContinue
Remove-Item -Path "ModbusExplorer\bin\Release\net10.0\osx-arm64\publish\*.pdb" -Force -ErrorAction SilentlyContinue

Write-Host "Pack for Windows"
Add-Type -AssemblyName System.IO.Compression.FileSystem
Compress-Archive -Path ModbusExplorer\bin\Release\net10.0\win-x64\publish\* -DestinationPath ModbusExplorer-Windows-x64.zip -Force
Compress-Archive -Path ModbusExplorer\bin\Release\net10.0\win-arm64\publish\* -DestinationPath ModbusExplorer-Windows-arm64.zip -Force

Write-Host "Pack for Linux"
./pack 'ModbusExplorer\bin\Release\net10.0\linux-x64\publish' 'ModbusExplorer-Linux-x64.zip'
./pack 'ModbusExplorer\bin\Release\net10.0\linux-arm\publish' 'ModbusExplorer-Linux-arm32.zip'
./pack 'ModbusExplorer\bin\Release\net10.0\linux-arm64\publish' 'ModbusExplorer-Linux-arm64.zip'

Write-Host "Pack for MacOS"
$macBundleDir = ".\MacOS\ModbusExplorer.app\Contents\MacOS"
$plistPath = ".\MacOS\ModbusExplorer.app\Contents\Info.plist"
New-Item -ItemType Directory -Force -Path $macBundleDir | Out-Null

function Set-MacArchitecturePriority([string]$arch) {
    $utf8 = New-Object System.Text.UTF8Encoding $false
    $fullPath = (Resolve-Path -LiteralPath $plistPath).Path
    $plist = [System.IO.File]::ReadAllText($fullPath)
    $updated = [regex]::Replace(
        $plist,
        '(?s)(<key>LSArchitecturePriority</key>\s*<array>\s*<string>)[^<]+(</string>\s*</array>)',
        { param($m) $m.Groups[1].Value + $arch + $m.Groups[2].Value }
    )
    [System.IO.File]::WriteAllText($fullPath, $updated, $utf8)
}

Remove-Item -Path "$macBundleDir\*" -Recurse -Force -ErrorAction SilentlyContinue
Copy-Item -Path ".\ModbusExplorer\bin\Release\net10.0\osx-x64\publish\*" -Destination $macBundleDir -Recurse -Force
Set-MacArchitecturePriority 'x86_64'
./pack 'MacOS' 'ModbusExplorer-osx-x64.zip'

Remove-Item -Path "$macBundleDir\*" -Recurse -Force -ErrorAction SilentlyContinue
Copy-Item -Path ".\ModbusExplorer\bin\Release\net10.0\osx-arm64\publish\*" -Destination $macBundleDir -Recurse -Force
Set-MacArchitecturePriority 'arm64'
./pack 'MacOS' 'ModbusExplorer-osx-arm64.zip'

Start-Sleep -Seconds 2

Write-Host "Copy to GlobalTemp"
Remove-Item -Path "\\SCHRANK\Public\GlobalTemp\ModbusExplorer\*.*" -Recurse -Force
Move-Item -Path "*.zip" -Destination "\\SCHRANK\Public\GlobalTemp\ModbusExplorer"

Write-Host "Done."
