# Geometry Arena 日本語化MOD

[Geometry Arena](https://store.steampowered.com/app/1255650/) v1.1.0 を日本語で遊べるようにするMODです。
UI、クラス、スキル、強化、ルーン、図鑑、チュートリアルを翻訳し、フォントも日本語字形に差し替えます。

## 導入

1. [Releases](../../releases) から `GeometryArenaJP-Installer.exe` をダウンロードします
2. ダブルクリックして `1` を押します

以上です。ゲームは自動で見つかります。起動すると日本語になります。

Windows が「WindowsによってPCが保護されました」と出したら、**詳細情報** を押して
**実行** を選んでください。署名されていない個人製のEXEなので出ます。

Steam を既定の `C:\Program Files (x86)\Steam` に入れている場合、ゲームの書き換えに
管理者権限が要ることがあります。その場合は導入する項目を選んだあとで確認画面が出るので
**はい** を押してください。右クリックして「管理者として実行」する必要はありません。

### 元に戻す

同じEXEをもう一度実行して `2` を押します。バックアップから完全に復元します。

Steam の「ファイルの整合性を確認」やゲーム本体の更新でも元に戻ります。
その場合はインストーラをもう一度実行してください。

## 何をするMODか

日本語は中国語の枠を上書きする形で入っています。英語表示はそのまま残るので、
ゲーム内の言語切り替えで英語との行き来ができます。

| 対象 | 内容 |
|---|---|
| 翻訳 | 1430箇所。UI、クラス、スキル、強化、ルーン、図鑑、チュートリアル |
| フォント | 埋め込みの Source Han Sans CN を Noto Sans JP に差し替え |
| 未翻訳 | 更新履歴、制作スタッフの人名、中国ストア向けデモ限定の文 |

更新履歴を訳していないのは、英語版でも大半が中国語のまま放置されているためです。
中国語のまま残る箇所は Microsoft YaHei へのフォールバックで表示されます。

訳文は `<ゲームフォルダ>\JapaneseMod\japanese.json` を直接編集して再起動すれば反映されます。

## 仕組み

BepInEx は使っていません。この環境では Doorstop がDLLとして読み込まれるところまでは進むのに、
Mono へのフックが成立せず Preloader が一度も起動しませんでした。
代わりに Mono.Cecil で `Assembly-CSharp.dll` に3か所の呼び出しを注入しています。

| 注入先 | 呼び出すもの | 役割 |
|---|---|---|
| `AssetManager.Awake` の先頭 | `Loader.Init` | データ資産の文字列を差し替える |
| `Panel_WordsFromDeveloper.UpdateLanguage` の末尾 | `Loader.OnDeveloperPanel` | 開発者からの手紙を差し替える |
| `MainCanvas.Start` の末尾 | `Loader.OnMainCanvas` | シーン内の固定ラベルを差し替える |

`Loader.Init` はゲームのデータ資産をリフレクションで走査し、翻訳可能な文字列を5268箇所集めます。
UI文字列は言語ごとに別アセットなので2つを並行して辿り、強化やルーンの文字列は
言語で添字を引く `string[]` なので添字1（中国語）を書き換えます。

日本語を中国語枠に入れているので、CJK向けの文字サイズ調整とランキング画面の列間隔が
そのまま流用されます。一方でタイトルロゴは中国語版が選ばれてしまうため、
ローダーが英語版のロゴを指すよう差し替えます。

### フォント

ゲームには Source Han Sans CN の OTF が Regular と Bold の2つ埋め込まれています。
これを Noto Sans JP に差し替えます。両者は同一設計で地域ごとの字形だけが違うため、
見た目の印象を変えずに直・画・骨・今・令 などが日本語の形になります。

差し替えは長さを変えずに行います。フォントデータは末尾をゼロで埋めて元と同じ長さにし、
フォント名は同じ18バイトの別名に置き換えます。こうするとアセットファイル内の
オフセットが一切動かないので、2箇所を上書きするだけで済みます。

置き換え後のフォント名 `Microsoft YaHei UI` は、埋め込みフォントに無い文字を
Unity が探しに行くフォールバック先として使われます。未翻訳の更新履歴に残る
簡体字専用の308文字がこれで表示されます。

縦方向のメトリクスは Source Han Sans CN と同じ値に上書きしています。
Unity は行の高さをここから算出するので、揃えないとレイアウトがずれます。

### うまくいかないとき

コマンドプロンプトから `--diagnose` を付けて実行すると、インストーラから見えている状態が出ます。
不具合報告にはこの出力を添えてください。

```
GeometryArenaJP-Installer.exe --diagnose
```

## 開発

ビルドにはゲーム本体が必要です。MOD本体がゲームの Unity アセンブリを参照するためです。

```powershell
.\build.ps1
```

`dist\GeometryArenaJP-Installer.exe` ができます。ゲームは自動で見つかりますが、
`-GameDir` で明示もできます。フォントを作り直さない場合は `-SkipFonts` を付けます。

フォントの生成には Windows の `C:\Windows\Fonts\NotoSansJP-VF.ttf` と
`pip install fonttools` が必要です。

### 構成

| パス | 内容 |
|---|---|
| `Loader.cs` `Collector.cs` `Json.cs` | ゲーム内で動くMOD本体 |
| `Installer/` | 単体EXEインストーラ。コード注入とフォント差し替えを行う |
| `fonts/build_fonts.py` | 配布用フォントの生成 |
| `translation/parts/*.json` | 翻訳の元データ。区分ごとに分割 |
| `translation/tools.py` | 検証とビルド。`check` `build` `show` |

### 翻訳を直す

`translation/parts/` を編集してから `python translation/tools.py build` を実行すると、
`Installer/assets/japanese.json` が更新されます。
環境変数 `GEOMETRY_ARENA_DIR` を設定しておくと、ゲーム側にも同時に書き出します。

強化やスキルの説明文には、実行時に数値へ置き換わるトークンが埋まっています
（`fac0pa`、`upType3Name`、`sLaserWidth`、`rng`、`skb` など）。単純な文字列置換なので、
訳文から落とすとその数値が表示されなくなります。

`python translation/tools.py check` がこれを検査しますが、照合には
ゲームの原文が要ります。`<ゲームフォルダ>\JapaneseMod\` に `dump.enabled` という空ファイルを
置いて起動すると `dump.json` が書き出されるので、更新履歴を除いたものを
`translation/work.json` として保存してください。原文はこのリポジトリには含めていません。

## ライセンス

MODのコードと翻訳は MIT ライセンスです。[LICENSE](LICENSE) を参照してください。

同梱するフォントは Noto Sans JP を可変フォントから切り出して改変したもので、
SIL Open Font License 1.1 です。[fonts/OFL.txt](fonts/OFL.txt) と
[THIRD-PARTY.md](THIRD-PARTY.md) を参照してください。

Geometry Arena は 011 Games の作品です。このMODは非公式で、開発元とは関係ありません。
ゲーム本体のファイルは同梱していません。
