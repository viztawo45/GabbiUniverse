param([string]$AssetPath = (Join-Path $PSScriptRoot 'Assets'))

$ErrorActionPreference = 'Stop'
$voice = New-Object -ComObject SAPI.SpVoice
$voices = $voice.GetVoices('Gender=Female;Language=409')
if ($voices.Count -eq 0) {
    throw 'Install a female US English Windows desktop speech voice to regenerate narration.'
}
$voice.Voice = $voices.Item(0)
$voice.Rate = -2

$worlds = Get-Content -LiteralPath (Join-Path $AssetPath 'worlds.json') -Raw | ConvertFrom-Json

foreach ($world in $worlds) {
    $name = switch ($world.name) {
        'Haumea'   { 'How MAY uh' }
        'Makemake' { 'MAH keh MAH keh' }
        default    { $world.name }
    }
    $path = Join-Path $AssetPath ($world.name.ToLowerInvariant() + '.wav')
    $stream = New-Object -ComObject SAPI.SpFileStream
    $stream.Open($path, 3, $false)
    try {
        $voice.AudioOutputStream = $stream
        [void]$voice.Speak("$name. $($world.fact)")
    }
    finally {

        $stream.Close()
    }
}

