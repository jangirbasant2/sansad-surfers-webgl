param([Parameter(Mandatory = $true)][string]$OutputDirectory)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Speech
[System.IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
$lines = @(
    "Dosto, platform ne humein surprise de diya!",
    "Chai bach gayi, yatra baaki hai!",
    "Express ka elan! Ab sambhal ke jana!"
)
for ($index = 0; $index -lt $lines.Count; $index++) {
    $speaker = New-Object System.Speech.Synthesis.SpeechSynthesizer
    try {
        $speaker.Rate = 1
        $speaker.Volume = 85
        $speaker.SetOutputToWaveFile((Join-Path $OutputDirectory ("voice_" + $index + ".wav")))
        $speaker.Speak($lines[$index])
        $speaker.SetOutputToNull()
    } finally {
        $speaker.Dispose()
    }
}
