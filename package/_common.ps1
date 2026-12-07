# install.ps1 / uninstall.ps1 で共通に使う処理

$GameExe = "OPERATOR.exe"
$GameFolder = "Project OPERATOR"

# Steam のライブラリフォルダからゲームの場所を探す。見つからなければ $null
function Find-GameDir {
    $libraries = @()
    $steam = (Get-ItemProperty "HKCU:\Software\Valve\Steam" -ErrorAction SilentlyContinue).SteamPath
    if ($steam) {
        $steam = $steam -replace '/', '\'
        $libraries += $steam
        $vdf = Join-Path $steam "steamapps\libraryfolders.vdf"
        if (Test-Path $vdf) {
            foreach ($m in [regex]::Matches((Get-Content $vdf -Raw), '"path"\s+"([^"]+)"')) {
                $libraries += $m.Groups[1].Value -replace '\\\\', '\'
            }
        }
    }
    foreach ($lib in $libraries | Select-Object -Unique) {
        $dir = Join-Path $lib "steamapps\common\$GameFolder"
        if (Test-Path (Join-Path $dir $GameExe)) { return $dir }
    }
    return $null
}

# 自動で見つからなければ、場所を入力してもらう
function Resolve-GameDir([string]$GameDir) {
    if ($GameDir -and (Test-Path (Join-Path $GameDir $GameExe))) { return $GameDir }
    $found = Find-GameDir
    if ($found) { return $found }
    Write-Host "ゲームのフォルダが見つかりませんでした。"
    Write-Host "Steam でゲームを右クリック → 管理 → ローカルファイルを閲覧 で開いたフォルダの場所を貼り付けてください。"
    while ($true) {
        $answer = (Read-Host "フォルダの場所").Trim('"', ' ')
        if ($answer -and (Test-Path (Join-Path $answer $GameExe))) { return $answer }
        Write-Host "そのフォルダに $GameExe がありません。もう一度入力してください。"
    }
}

function Assert-GameNotRunning([string]$Game) {
    $exe = Join-Path $Game $GameExe
    while (Get-Process OPERATOR -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }) {
        Read-Host "ゲームが起動しています。ゲームを終了してから Enter を押してください"
    }
}
