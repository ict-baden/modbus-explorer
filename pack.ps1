param(
    [Parameter(Mandatory = $true)]
    [string]$SourceFolder,

    [Parameter(Mandatory = $true)]
    [string]$ZipName
)

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

# Unix S_IFREG | mode, stored in the high 16 bits of ZIP external attributes.
$UnixFileTypeRegular = 0x8000
$UnixMode644 = 0x1A4
$UnixMode755 = 0x1ED
$ExecutableExtensions = @('.dylib', '.so', '.sh')

function Get-UnixExternalAttributes([System.IO.FileInfo]$file) {
    $mode = $UnixMode644
    $ext = $file.Extension.ToLowerInvariant()
    if ([string]::IsNullOrEmpty($ext) -or $ExecutableExtensions -contains $ext) {
        $mode = $UnixMode755
    }
    return ($UnixFileTypeRegular -bor $mode) -shl 16
}

# System.IO.Compression always writes VersionMadeBy as the current OS (Windows = 0).
# unzip/ditto on Unix ignore permission bits unless the host OS is Unix (3).
function Set-ZipUnixHostOs([string]$zipFilePath) {
    $fs = [System.IO.File]::Open($zipFilePath, [System.IO.FileMode]::Open, [System.IO.FileAccess]::ReadWrite, [System.IO.FileShare]::None)
    try {
        $length = $fs.Length
        $searchLen = [int][Math]::Min($length, 65557)
        $fs.Seek($length - $searchLen, [System.IO.SeekOrigin]::Begin) | Out-Null
        $tail = New-Object byte[] $searchLen
        [void]$fs.Read($tail, 0, $searchLen)

        $eocdInTail = -1
        for ($i = $tail.Length - 22; $i -ge 0; $i--) {
            if ($tail[$i] -ne 0x50 -or $tail[$i + 1] -ne 0x4B -or $tail[$i + 2] -ne 0x05 -or $tail[$i + 3] -ne 0x06) {
                continue
            }
            $commentLen = [BitConverter]::ToUInt16($tail, $i + 20)
            $eocdFileOffset = $length - $searchLen + $i
            if ($eocdFileOffset + 22 + $commentLen -eq $length) {
                $eocdInTail = $i
                break
            }
        }
        if ($eocdInTail -lt 0) {
            throw "ZIP end of central directory not found in $zipFilePath"
        }

        $entryCount = [BitConverter]::ToUInt16($tail, $eocdInTail + 10)
        $cdOffset = [uint64][BitConverter]::ToUInt32($tail, $eocdInTail + 16)

        if ($entryCount -eq [uint16]::MaxValue -or $cdOffset -eq [uint32]::MaxValue) {
            $locatorOffset = $length - $searchLen + $eocdInTail - 20
            if ($locatorOffset -lt 0) {
                throw "ZIP64 locator missing in $zipFilePath"
            }
            $fs.Seek($locatorOffset, [System.IO.SeekOrigin]::Begin) | Out-Null
            $locator = New-Object byte[] 20
            [void]$fs.Read($locator, 0, 20)
            if ($locator[0] -ne 0x50 -or $locator[1] -ne 0x4B -or $locator[2] -ne 0x06 -or $locator[3] -ne 0x07) {
                throw "ZIP64 locator signature missing in $zipFilePath"
            }
            $zip64EocdOffset = [BitConverter]::ToUInt64($locator, 8)
            $fs.Seek($zip64EocdOffset, [System.IO.SeekOrigin]::Begin) | Out-Null
            $zip64Eocd = New-Object byte[] 56
            [void]$fs.Read($zip64Eocd, 0, 56)
            $entryCount = [BitConverter]::ToUInt64($zip64Eocd, 32)
            $cdOffset = [BitConverter]::ToUInt64($zip64Eocd, 48)
        }

        $header = New-Object byte[] 46
        $fs.Seek($cdOffset, [System.IO.SeekOrigin]::Begin) | Out-Null
        for ($n = 0; $n -lt $entryCount; $n++) {
            $entryStart = $fs.Position
            [void]$fs.Read($header, 0, 46)
            if ($header[0] -ne 0x50 -or $header[1] -ne 0x4B -or $header[2] -ne 0x01 -or $header[3] -ne 0x02) {
                throw "Invalid ZIP central directory signature in $zipFilePath"
            }

            $fs.Seek($entryStart + 5, [System.IO.SeekOrigin]::Begin) | Out-Null
            $fs.WriteByte(3) # Unix

            $nameLen = [BitConverter]::ToUInt16($header, 28)
            $extraLen = [BitConverter]::ToUInt16($header, 30)
            $commentLen = [BitConverter]::ToUInt16($header, 32)
            $fs.Seek($entryStart + 46 + $nameLen + $extraLen + $commentLen, [System.IO.SeekOrigin]::Begin) | Out-Null
        }
    }
    finally {
        $fs.Dispose()
    }
}

$ZipPath = Join-Path (Resolve-Path -LiteralPath '.').Path $ZipName

if (Test-Path $ZipPath) { Remove-Item $ZipPath -Force }

$zip = $null
$created = $false
try {
    $zip = [System.IO.Compression.ZipFile]::Open($ZipPath, [System.IO.Compression.ZipArchiveMode]::Create)

    $sourceFolderFull = (Resolve-Path -LiteralPath $SourceFolder).Path

    Get-ChildItem -LiteralPath $SourceFolder -Recurse -File | ForEach-Object {
        $relativePath = $_.FullName.Substring($sourceFolderFull.Length + 1) -replace '\\', '/'

        $entry = [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
            $zip, $_.FullName, $relativePath
        )
        $entry.ExternalAttributes = Get-UnixExternalAttributes $_
    }
    $created = $true
}
finally {
    if ($null -ne $zip) {
        $zip.Dispose()
    }
}

if ($created) {
    Set-ZipUnixHostOs $ZipPath
}
