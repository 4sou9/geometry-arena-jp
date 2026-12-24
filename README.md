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

### 導入すると変わるもの

ゲームのファイルで書き換えるのは次の2つだけです。書き換える前に、同じ場所へ `.jpbak` を付けたバックアップを作ります。

| ファイル | 変更 |
|---|---|
| `Geometry Arena_Data\Managed\Assembly-CSharp.dll` | MODを読み込む処理を追加 |
| `Geometry Arena_Data\sharedassets0.assets` | 埋め込みフォントを差し替え |

追加するのは `Managed\GeometryArenaJP.dll` と `JapaneseMod` フォルダです。
インストーラもMODも通信はせず、セーブデータやSteamの設定には触りません。
`2` で元に戻すと、書き換えたファイルを復元し、追加したファイルも消します。

### ダウンロードしたファイルの確認

署名のない個人製のEXEなので、本物かどうかは次の方法で確かめられます。

PowerShell で次を実行し、出た値をリリースページの SHA-256 と見比べます。同じなら、公開しているファイルそのものです。

```powershell
Get-FileHash .\GeometryArenaJP-Installer.exe
```

`SHA256SUMS.txt` が付いているリリースのEXEは、このリポジトリのソースから [GitHub Actions](.github/workflows/release.yml) で作っています。
[GitHub CLI](https://cli.github.com/) があれば、それも確かめられます。

```powershell
gh attestation verify GeometryArenaJP-Installer.exe --repo 4sou9/geometry-arena-jp
```

自分で[ビルド](#ビルド)して使うこともできます。

### 途中で出る画面

**「WindowsによってPCが保護されました」**：署名がなく、ダウンロード数の少ないEXEに出る警告です。
上の方法で確認し、納得できたら **詳細情報** から **実行** を選びます。
「スマート アプリ コントロール」が有効なPCでは、実行を選べずにブロックされることがあります。このMODのためだけに無効にすることは勧めません。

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

.NET SDK（8以降）と Python が必要です。ゲームは要りません。

```powershell
pip install -r fonts/requirements.txt
.\build.ps1
```

`dist\GeometryArenaJP-Installer.exe` ができます。
フォントは初回に Google Fonts から取得し、ハッシュを照合します。

MOD本体は、ゲームの Unity アセンブリの代わりに `stubs/` の宣言を参照します。
Unity の新しい機能を使うときは、そこに宣言を足してください。

翻訳は `translation/parts/` を編集して `python translation/tools.py build` で反映します。
説明文に混ざる `fac0pa` や `upType3Name` は実行時に数値へ置き換わるので、訳文から落とさないでください。

## ライセンス

MODのコードと翻訳は MIT です。
同梱フォントは SIL Open Font License 1.1 です。
詳細は [LICENSE](LICENSE) と [THIRD-PARTY.md](THIRD-PARTY.md) にあります。

Geometry Arena は 011 Games の作品です。
このMODは非公式で、ゲーム本体のファイルは同梱していません。
