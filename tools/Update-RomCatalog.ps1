# Metadata only: no game ROMs. Pin matches the EmulatorJS 4.2.3 core documented in README.
$ErrorActionPreference = 'Stop'
$source = 'https://raw.githubusercontent.com/libretro/mame2003-plus-libretro/3a72dae/metadata/mame2003-plus.xml'
$xml = [xml](Invoke-WebRequest $source).Content
$byName = @{}
foreach ($game in $xml.mame.game) { $byName[[string]$game.name] = $game }
$entries = @($xml.mame.game | Where-Object { $_.runnable -ne 'no' } | ForEach-Object {
    $game = $_
    $roms = @($game.rom)
    $parent = $byName[[string]$game.romof]
    if ($parent -and $parent.runnable -eq 'no') { $roms += @($parent.rom) }
    $defaultBios = @($game.biosset + $parent.biosset | Where-Object { $_.default -eq 'yes' } | ForEach-Object { [string]$_.name })
    $required = @($roms | Where-Object { $_ -and (-not $_.bios -or $defaultBios -contains [string]$_.bios) })
    @{
        Name = [string]$game.name
        Title = [string]$game.description
        Blocked = ($null -ne $game.disk -or $game.driver.status -eq 'preliminary' -or @($required | Where-Object { $_.status -eq 'nodump' }).Count -gt 0)
        Roms = @($required | Where-Object { $_.crc } | ForEach-Object {
            @{ Name = [string]$_.name; Size = [long]$_.size; Crc = [Convert]::ToUInt32($_.crc,16) }
        })
    }
})
$json = ConvertTo-Json -InputObject $entries -Depth 6 -Compress
$path = Join-Path $PSScriptRoot '../src/BEAM.Web/Data/mame2003-plus.json.gz'
$output = [IO.File]::Create($path)
try {
    $gzip = [IO.Compression.GZipStream]::new($output,[IO.Compression.CompressionLevel]::Optimal)
    try { $bytes = [Text.Encoding]::UTF8.GetBytes($json); $gzip.Write($bytes,0,$bytes.Length) }
    finally { $gzip.Dispose() }
} finally { $output.Dispose() }
Write-Output "Generated metadata for $($entries.Count) arcade sets."
