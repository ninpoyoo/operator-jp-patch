# The Operator 非公式日本語化パッチ

Steam 版「[The Operator](https://store.steampowered.com/app/1771980/)」を日本語で遊べるようにする、非公式のパッチです。

- 設定で「日本語」を選んだときだけ日本語になります(他の言語はそのまま)
- ゲーム本体のファイルは書き換えません。いつでも元に戻せます
- ゲームに元から入っている公式の日本語訳はそのまま使い、それ以外は AI(Claude)で翻訳したうえで、通しでプレイしながら確認・修正しています

開発元・販売元(Bureau 81、indienova)とは関係ありません。公式 Discord で開発チームに確認し、翻訳パッチの配布を了承いただいています(2026年12月)。**このパッチについて、開発元・販売元に問い合わせないでください。**

## ダウンロード

[Releases](https://github.com/ninpoyoo/operator-jp-patch/releases/latest) から `OperatorJP_v〇〇.zip` をダウンロードしてください。

## 入れ方

1. zip をどこかに展開する(デスクトップなど)
2. ゲームを終了しておく
3. `install.bat` をダブルクリックする
   - ゲームの場所は自動で探します。見つからないときは場所を聞かれるので、Steam でゲームを右クリック → 管理 → ローカルファイルを閲覧 で開いたフォルダの場所を貼り付けてください
   - 「Windows によって PC が保護されました」と出たら、「詳細情報」→「実行」を押してください
4. ゲームを起動し、設定 → 言語 → 日本語 を選ぶ

## 外し方

1. ゲームの設定 → 言語 を English などに戻しておく
2. ゲームを終了する
3. `uninstall.bat` をダブルクリックする

Steam でゲームを右クリック → プロパティ → インストール済みファイル →「ゲームファイルの整合性を確認」でも元に戻ります。

## しくみ

- MOD の土台「[BepInEx](https://github.com/BepInEx/BepInEx)」の上で、2 つのプラグインが動きます
  - **JaLocalize**: ゲームが元から持っている日本語の設定に訳文を入れる
  - **FontFix**: 日本語の文字を Windows の游ゴシック(無ければメイリオ等)で補い、句読点の位置と禁則処理を日本語向けに直す
- 「Secure: TRUE」や電話の「Answer」「Hold」などは、あえて英語のままにしています。人名は英語表記に統一しています

## 注意

- Windows の Steam 版でのみ確認しています
- ゲームがアップデートされると、一部が英語に戻ることがあります
- ウイルス対策ソフトが `install.bat` や BepInEx を止めることがあります。このページのソースコードと、[BepInEx の公式配布物](https://github.com/BepInEx/BepInEx/releases)をそのまま同梱しています

## 不具合の報告

[Issues](https://github.com/ninpoyoo/operator-jp-patch/issues) に書いてください。ゲームのフォルダにある `BepInEx\LogOutput.log` を添えてもらえると助かります。ネタバレになる内容は、タイトルに「ネタバレ」と書いてください。

## ソースコード

- `plugin/` … プラグインのソースコード(C#、.NET SDK でビルド。`*.csproj` の `GameDir` をゲームの場所に合わせてください)
- `package/` … 配布用 zip に入れるインストール用スクリプトと説明書
- 訳文(`ja_terms.json`)は配布用 zip にのみ入っています

## ライセンス

- このリポジトリのコード: [MIT License](LICENSE)
- 同梱の BepInEx: MIT License([licenses/LICENSE_BepInEx.txt](licenses/LICENSE_BepInEx.txt))
- 同梱の UnityDoorstop: GNU LGPL v2.1([licenses/LICENSE_UnityDoorstop.txt](licenses/LICENSE_UnityDoorstop.txt))
- 「The Operator」とゲーム内のテキストの権利は Bureau 81 に帰属します
