# Geometry Arena 日本語化MOD

[Geometry Arena](https://store.steampowered.com/app/1255650/) v1.1.0 を日本語で遊べるようにする非公式MODです。

## 導入

1. [Releases](../../releases) から `GeometryArenaJP-Installer.exe` をダウンロード
2. ダブルクリックして `1` を押す

Steam から入れていれば、ゲームの場所は自動で見つかります。
起動すると日本語になります。

元に戻すときは、同じEXEを実行して `2` を押してください。
インストーラは書き換える前にバックアップを取ります。
Steam の「ファイルの整合性を確認」やゲーム更新でも元に戻るので、そのときはもう一度実行してください。

### 途中で出る画面

**「WindowsによってPCが保護されました」**：**詳細情報** を押して **実行** を選びます。
署名されていない個人製のEXEなので出ます。

**管理者権限の確認**：**はい** を選びます。
Steam が `C:\Program Files (x86)` にある場合に出ます。
右クリックして「管理者として実行」する必要はありません。

**ゲームが見つからない**：ゲームのフォルダを貼り付けます。
Steam の「管理」から「ローカルファイルを閲覧」で開くフォルダです。
それでも進まないときは `GeometryArenaJP-Installer.exe --diagnose` で状態を確認できます。

## 日本語化の範囲

日本語は中国語の枠を上書きしています。
英語表示はそのまま残るので、ゲーム内の言語切り替えで英語に戻せます。

- **翻訳済み**：UI、クラス、スキル、強化、ルーン、図鑑、チュートリアルの1430箇所
- **未翻訳**：更新履歴と、制作スタッフの人名
- **フォント**：埋め込みフォントを Noto Sans JP に差し替え、漢字を日本語字形に

訳文は `<ゲームフォルダ>\JapaneseMod\japanese.json` を編集して再起動すれば変わります。
インストーラを実行し直すと新しい訳文に置き換わり、編集していたファイルは `japanese.json.bak` に残ります。

## ビルド

MOD本体がゲームの Unity アセンブリを参照するので、ゲームを入れた環境が必要です。

```powershell
.\build.ps1
```

`dist\GeometryArenaJP-Installer.exe` ができます。

翻訳は `translation/parts/` を編集して `python translation/tools.py build` で反映します。
説明文に混ざる `fac0pa` や `upType3Name` は実行時に数値へ置き換わるので、訳文から落とさないでください。

## ライセンス

MODのコードと翻訳は MIT です。
同梱フォントは SIL Open Font License 1.1 です。
詳細は [LICENSE](LICENSE) と [THIRD-PARTY.md](THIRD-PARTY.md) にあります。

Geometry Arena は 011 Games の作品です。
このMODは非公式で、ゲーム本体のファイルは同梱していません。
