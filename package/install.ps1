# The Operator 日本語パッチ v{VERSION} インストール
param([string]$GameDir = "")
$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
. (Join-Path $here "_common.ps1")
$src = Join-Path $here "files"

Write-Host "The Operator 日本語パッチ v{VERSION} をインストールします。"
$game = Resolve-GameDir $GameDir
Write-Host "ゲームのフォルダ: $game"
Assert-GameNotRunning $game

# 既に BepInEx が入っている(他の MOD を使っている)なら、BepInEx は上書きせずプラグインと訳文だけ入れる
$hadBepInEx = Test-Path (Join-Path $game "BepInEx\core\BepInEx.dll")
$files = Get-ChildItem $src -Recurse -File -Force | ForEach-Object { $_.FullName.Substring($src.Length + 1) }
if ($hadBepInEx) {
    Write-Host "BepInEx は既に入っているので、そのまま使います。"
    $files = $files | Where-Object { $_ -like "BepInEx\plugins\*" -or $_ -like "BepInEx\opjp\*" }
}

foreach ($rel in $files) {
    $dest = Join-Path $game $rel
    New-Item -ItemType Directory -Force (Split-Path $dest) | Out-Null
    Copy-Item (Join-Path $src $rel) $dest -Force
}

# アンインストール用に、入れたファイルの一覧を残す
$record = Join-Path $game "BepInEx\opjp\installed.txt"
$mode = if ($hadBepInEx) { "existing" } else { "ours" }
$lines = @("#version={VERSION}", "#bepinex=$mode") + $files
[IO.File]::WriteAllLines($record, $lines, (New-Object Text.UTF8Encoding $false))

Write-Host ""
if (-not (Test-Path (Join-Path $game "BepInEx\opjp\ja_terms.json"))) {
    Write-Host "注意: このパッチには訳文(ja_terms.json)が入っていません。訳文を BepInEx\opjp に置いてください。"
}
Write-Host "インストールしました。"
Write-Host "ゲームを起動し、設定 → 言語 → 日本語 を選んでください。"
