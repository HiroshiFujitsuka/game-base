# Game Base 開発ルール

## プロジェクト概要
- Unity 6000.3 向けの汎用的なゲームの土台部分（UPMパッケージ / Gitサブモジュール形式）。
- 複数のプロジェクトから再利用されるため、特定のゲームロジックやプロジェクト固有の `Assets/` への依存は禁止する。

## ディレクトリ構成と名前空間（厳守）
各レイヤーの役割と名前空間を厳密に守ること。
また、**各レイヤーの直下にはファイルを直接置かず、必ず機能名のサブフォルダ（例: `Runtime/Audio/`）を作成してその中に配置すること。**

- `Runtime/<機能名>/`
  - 用途: ゲーム実行時（本番ビルド含む）に動作する。
  - 名前空間: `GameBase.<機能名>`
- `Editor/<機能名>/`
  - 用途: カスタムインスペクターやエディタ拡張（必要な場合のみ作成）。
  - 名前空間: `GameBase.Editor.<機能名>`
  - 注意: インスペクター拡張時は衝突を避けるため `: UnityEditor.Editor` と明記する。
- `Debug/<機能名>/`
  - 用途: 開発ビルド・エディタ上でのみ動作するデバッグ用スクリプト、および**開発用プロジェクトでの動作確認用テストシーン（`.unity`）**。
  - 名前空間: `GameBase.Debug.<機能名>`
  - 注意: 名前空間 `Debug` が `UnityEngine.Debug` と衝突するため、ログ出力などを行う際は `UnityEngine.Debug.Log(...)` のようにフルパスで記述するか、`namespace` の波括弧内に `using Debug = UnityEngine.Debug;` を定義すること（ファイル冒頭に定義しても `GameBase.Debug` 名前空間が優先され、コンパイルエラーになる）。
  - 構成: 機能ごとに**動作確認用のテストシーン（例: `<機能名>Test.unity`）**と**デバッグ操作用スクリプト（例: `<機能名>Debugger.cs`）**をセットで作成する。
- `Tests/Editor/<機能名>/`
  - 用途: Unity Test FrameworkのEditModeテスト。
  - 名前空間: `GameBase.Tests.Editor.<機能名>`
  - 注意: 鍵などの秘密情報はテスト専用の値を使う。ファイルを作るテストは一時フォルダに書き込み、終了後に削除する。

## アセンブリ定義（`.asmdef`）
- 機能名のサブフォルダごとに `.asmdef` を作成し、そのサブフォルダの直下に置く。ファイル名とアセンブリ名は一致させる。

| 配置先 | アセンブリ名 | 必須の設定 |
| --- | --- | --- |
| `Runtime/<機能名>/` | `Personal.GameBase.Runtime.<機能名>` | なし |
| `Editor/<機能名>/` | `Personal.GameBase.Editor.<機能名>` | `"includePlatforms": ["Editor"]` |
| `Debug/<機能名>/` | `Personal.GameBase.Debug.<機能名>` | `"defineConstraints": ["UNITY_EDITOR \|\| DEVELOPMENT_BUILD"]` |
| `Tests/Editor/<機能名>/` | `Personal.GameBase.Tests.Editor.<機能名>` | `"includePlatforms": ["Editor"]`、`"defineConstraints": ["UNITY_INCLUDE_TESTS"]` |

- `Debug` はフォルダ名だけでは本番ビルドから除外されないため、上記の `defineConstraints` を必ず指定すること。

## 依存関係のルール（ビルドエラー防止）
- **単方向依存の徹底**: `Editor` と `Debug` は `Runtime` を参照してよいが、**`Runtime` から `Editor` や `Debug` を参照することは絶対に禁止**（本番ビルド時にコンパイルエラーになるため）。
- `Tests` は `Runtime` と `Editor` を参照してよいが、他のレイヤーから `Tests` を参照しないこと。
- サブモジュール外の `Assets/` 配下にあるスクリプトやアセットを直接参照しないこと。
- **外部アセット・外部パッケージは使用しない**:
  - `UniTask`、`DOTween` などのサードパーティ製アセットやパッケージに依存しないこと。
  - Unity本体の機能と Unity公式パッケージ（uGUI、TextMeshPro 等）は使用可能とする。
  - Unity公式パッケージの機能を新しく利用する際は、該当する `.asmdef` の `references` にそのアセンブリを追加し、そのパッケージを `package.json` の `dependencies` にも必ず記載すること。

## コーディング規約（Microsoft公式 C# コーディング規則準拠）
Microsoft標準の C# Coding Conventions に、Unity 6000.3 で使える C# 9 の範囲で従うこと。C# 10 以降の構文（ファイルスコープ名前空間 `namespace X;` など）は使用しない。以下の記述と Microsoft の規約が異なる場合は、以下の記述を優先する。

- **ドキュメントコメント（必須）**:
  - すべてのクラス、構造体、インターフェース、列挙型、および `public` / `protected` メンバー（メソッド、プロパティ、定数など）には、必ず日本語でXMLドキュメントコメント（`/// <summary> ... /// </summary>`）を記述すること。
  - 引数や戻り値があるメソッドには、必要に応じて `/// <param>` や `/// <returns>` も記述する。
- **レイアウト・波括弧（Allmanスタイル）**:
  - クラス、名前空間、メソッド、`if`、`for`、`foreach` などの開始波括弧 `{` と終了波括弧 `}` は、必ず新しい行に単独で配置する。
  - 1行の `if` 文であっても波括弧 `{}` を省略しない。
  - インデントはスペース4つを使用する。
- **命名規則**:
  - クラス・構造体・列挙型・メソッド・プロパティ・定数（`const`）: `PascalCase`
  - `private` インスタンスフィールド（`[SerializeField]` 含む）: `_camelCase`（先頭にアンダースコア）
  - `private static` フィールド: `s_camelCase`（先頭に `s_`）
  - ローカル変数・メソッド引数: `camelCase`
  - インターフェース: `IPascalCase`（先頭に `I`）
- **型と修飾子**:
  - 右辺から型が明確に判別できる場合は `var` を使用する（例: `var list = new List<int>();`）。不明瞭な場合（メソッドの戻り値など）は明示的な型名を書く。
  - クラスやメンバーのアクセス修飾子（`public`, `private` 等）は省略せず常に明示する。
  - Unityのインスペクターに公開する変数は `public` フィールドではなく `[SerializeField] private` を使用し、外部公開が必要な場合はプロパティを定義する。
- **エラーの扱い**:
  - `Runtime` 内のエラーケース（未初期化、引数不正、IDが見つからない等）は、警告ログではなく例外をスローする。
  - `Editor` と `Debug` では、例外をスローしなくてもよい。
  - 呼び出し元へ例外を伝えられない非同期処理の失敗など、スローできない場合は `LogError` を使ってよい。
- **`sealed` 属性**:
  - 継承する予定のないクラス（ネストしたクラスを含む）には `sealed` を付ける。
  - 継承する必要が出たら、そのときに `sealed` を外す。
- **パフォーマンス配慮**:
  - `Update()` などの毎フレーム処理内での `GetComponent` 呼び出しやメモリアロケーション（GC Alloc）を避ける。
  - 非同期処理では `async void` を避け、コルーチンまたは `UnityEngine.Awaitable` と `CancellationToken`（`destroyCancellationToken` 等）を適切に使用する。

## Unity固有のファイル管理ルール
- **`.meta` ファイルの扱い**:
  - Claude Code上で新規 `.cs` ファイルやフォルダを作成した場合、`unity` CLI が使えるときは `unity command script recompile` でUnityエディタに取り込ませ、`.meta` ファイルが生成されたことを確認する。使えないときは、ユーザーにUnityエディタへのフォーカスを促すこと。
  - 既存のファイルやフォルダをリネーム・移動・削除する際は、対になる `.meta` ファイルも必ず同時に操作すること（GUID消失による `Missing Script` 防止のため）。
- **テストシーンの作成ルール**:
  - Claude Code上で `.unity` ファイルを直接テキスト生成するとYAML形式の破損やGUID不整合が起きやすいため、テストシーンが必要な場合は、**空のシーンファイルをコピーして作成するか、ユーザーにUnityエディタ上で `Debug/<機能名>/` 内に新規シーンを作成するよう案内し、シーン内に配置すべきUI階層とコンポーネント設定を明示すること**。
- **ドキュメント更新**:
  - 新しい機能を追加・変更した際は、`README.md` の機能一覧や使い方の記載もあわせて更新すること。
