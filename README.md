# Geometry Arena 日本語化MOD

[Geometry Arena](https://store.steampowered.com/app/1255650/) v1.1.0 を日本語で遊べるようにする非公式MODです。

## 導入

1. [Releases](../../releases) から `GeometryArenaJP-Installer.exe` をダウンロード
2. ダブルクリックして `1` を押す

以上です。ゲームの場所は自動で見つかります。起動すると日本語になります。

元に戻すときは、同じEXEをもう一度実行して `2` を押してください。

### 出るかもしれない画面

**「WindowsによってPCが保護されました」** → **詳細情報** を押して **実行**。
署名されていない個人製のEXEなので出ます。

**管理者権限の確認** → **はい**。
Steam が `C:\Program Files (x86)` にある場合に出ます。右クリックして「管理者として実行」する必要はありません。

**ゲームが見つからない** → 表示に従ってゲームのフォルダを貼り付けてください。
Steamの「管理」→「ローカルファイルを閲覧」で開くフォルダです。

## 概要

日本語は中国語の枠を上書きする形で入れています。英語表示はそのまま残るので、
ゲーム内の言語切り替えで英語に戻せます。

- UI、クラス、スキル、強化、ルーン、図鑑、チュートリアルを翻訳しています（1430箇所）
- 埋め込みフォントを Noto Sans JP に差し替えて、漢字を日本語字形にしています
- 更新履歴と制作スタッフの人名は未翻訳です

インストーラは書き換える前に必ずバックアップを取ります。Steamの「ファイルの整合性を確認」
やゲーム更新でも元に戻るので、その場合はもう一度インストーラを実行してください。

訳文は `<ゲームフォルダ>\JapaneseMod\japanese.json` を直接編集して再起動すれば反映されます。

## ビルド

ゲーム本体が必要です。MOD本体がゲームの Unity アセンブリを参照するためです。

```powershell
.\build.ps1
```

`dist\GeometryArenaJP-Installer.exe` ができます。

翻訳を直すときは `translation/parts/` を編集して `python translation/tools.py build` を実行します。
強化やスキルの説明文には実行時に数値へ置き換わるトークン（`fac0pa`、`upType3Name` など）が
埋まっているので、訳文から落とさないでください。

うまく動かないときは `.\GeometryArenaJP-Installer.exe --diagnose` で状態を確認できます。

## ライセンス

MODのコードと翻訳は MIT です。同梱フォントは SIL Open Font License 1.1 です。
[LICENSE](LICENSE) と [THIRD-PARTY.md](THIRD-PARTY.md) を参照してください。

Geometry Arena は 011 Games の作品です。このMODは非公式で、ゲーム本体のファイルは同梱していません。
