# The Operator 日本語パッチ v{VERSION} アンインストール
param([string]$GameDir = "")
$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
. (Join-Path $here "_common.ps1")

Write-Host "The Operator 日本語パッチをアンインストールします。"
$game = Resolve-GameDir $GameDir
Write-Host "ゲームのフォルダ: $game"
Assert-GameNotRunning $game

$record = Join-Path $game "BepInEx\opjp\installed.txt"
if (-not (Test-Path $record)) {
    Write-Host "このパッチはインストールされていないようです($record がありません)。"
    exit 1
}
$lines = Get-Content $record -Encoding UTF8
$oursBepInEx = $lines -contains "#bepinex=ours"
foreach ($rel in $lines | Where-Object { $_ -and -not $_.StartsWith("#") }) {
    $path = Join-Path $game $rel
    if (Test-Path $path) { Remove-Item $path -Force }
}
Remove-Item $record -Force
foreach ($dir in "BepInEx\plugins\JaLocalize", "BepInEx\plugins\FontFix", "BepInEx\opjp") {
    $path = Join-Path $game $dir
    if (Test-Path $path) { Remove-Item $path -Recurse -Force }
}

# パッチが入れた BepInEx は、他の MOD が残っていなければ丸ごと消す
if ($oursBepInEx) {
    $plugins = Join-Path $game "BepInEx\plugins"
    $others = if (Test-Path $plugins) { @(Get-ChildItem $plugins -Recurse -File) } else { @() }
    if ($others.Count -eq 0) {
        Remove-Item (Join-Path $game "BepInEx") -Recurse -Force
    } else {
        Write-Host "他の MOD が BepInEx\plugins に残っているので、BepInEx は残しました。"
    }
}

Write-Host "アンインストールしました。"
Write-Host "ゲームの言語が日本語のままになっている場合は、設定 → 言語 で選び直してください。"
