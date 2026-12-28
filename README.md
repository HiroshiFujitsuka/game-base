# game--framework
Unity開発用の汎用フレームワーク

## 機能一覧

| 機能 | 名前空間 | 概要 |
| --- | --- | --- |
| シーン遷移 | `GameBase.SceneTransition` | シーン遷移、フェード演出の差し込み、遷移履歴、前のシーンへの復帰 |
| カメラスタック | `GameBase.CameraStack` | URPのカメラスタックをpriority順に自動で積み直す |
| サウンド | `GameBase.Audio` | BGMのクロスフェード再生（Addressables）、SEのチャンネルプール再生、IDで引くカタログ |
| ローカライズ補助 | `GameBase.Localization` | Unity公式Localizationの `LocalizeStringEvent` に変数を登録する拡張メソッド |
| データ保護 | `GameBase.DataProtection` | `byte[]` の暗号化と改ざん検知、バックアップ付きのセーブデータ保存 |

## 動作確認用のブートシーン
`Debug/Boot/DebugBoot` を再生すると、確認用シーンの一覧がスクロールビューに表示され、ボタンで遷移できます。アプリを終了するボタンもあります（エディタでは再生を止めます）。Scene Listの先頭に置いてDevelopment Buildでビルドすると、実機でも確認するシーンを選べます。

一覧にシーンを追加するには、`BootDebugger` の `Scene Names` にシーン名を追加し、そのシーンをScene Listにも登録します。Scene Listにないシーンのボタンは押せません。

## シーン遷移

### 使い方
Unityシーンごとに次の4つをゲーム側で実装し、各UnityシーンをBuild ProfilesのScene Listに追加します。

```csharp
public class TitleArg : ISceneArg
{
}

// Unityシーンのルートオブジェクトに1つ配置し、シーン内オブジェクトへの参照を持たせる（子オブジェクトは検索されない）
public class TitleView : SceneRootViewBase
{
}

public class TitleController : SceneControllerBase<TitleArg, TitleView>
{
    public TitleController(TitleView view) : base(view)
    {
    }

    public override IEnumerator Initialize(TitleArg arg)
    {
        yield break;
    }
}

public class TitleScene : SceneBase<TitleArg, TitleView>
{
    public TitleScene(TitleArg arg) : base(arg)
    {
    }

    // Unityシーン名と一致させる
    public override string SceneName => "Title";

    protected override ISceneController<TitleArg, TitleView> CreateController(TitleView view)
    {
        return new TitleController(view);
    }
}
```

```csharp
SceneTransitionManager.Instance.ChangeScene(new TitleScene(new TitleArg()));
SceneTransitionManager.Instance.Back();
```

### 遷移の順序
1. フェードアウト
2. 現在のシーンの `SceneEnd`
3. 前のUnityシーンの破棄
4. 未使用リソースの破棄（`Resources.UnloadUnusedAssets`）
5. 次のUnityシーンの読み込み（Additive）
6. 次のシーンの `Initialize`
7. フェードイン
8. 次のシーンの `SceneStart`

Unityシーンは加算で読み込みます。破棄するのはマネージャーが読み込んだ直前のUnityシーンだけなので、最初の遷移を呼び出したシーン（`SceneTransitionManager` やフェーダーなどを置く常駐シーン）は残ります。常駐シーンにカメラを置く場合は、各シーンとの重複に注意してください。Viewの取得はシーン名（`SceneName`）で行います。

遷移中の `ChangeScene` / `Back` は無視され、`false` が返ります。`SceneStart` からは次の遷移を開始できます。遷移先のUnityシーンをBuild ProfilesのScene Listに追加していない場合は、`ArgumentException` が発生します。

遷移の途中で例外が発生した場合は、例外をログに出力して遷移中の状態を解除し、次の `ChangeScene` / `Back` を受け付けます。現在のシーンの `SceneEnd` が失敗したなど、現在のシーンが切り替わる前の失敗では、履歴も遷移前に戻ります。切り替わった後の失敗では、遷移先が現在のシーンのまま残ります。`Back` で戻れるのは、遷移前のシーンが履歴に残っている場合だけです（例: A → B → C から B へ遷移して B の初期化に失敗すると、B と C は履歴から削除済みなので、戻り先は A になります）。常駐シーンを別名にしておいてください（同名のシーンが複数あると、名前でViewを取得できません）。

#### 失敗の通知
遷移の途中で例外が発生すると、`SceneTransitionManager.TransitionFailed` イベントで `SceneTransitionError` が通知されます。ゲーム側で購読して、メッセージの表示や特定の画面への強制遷移に使えます。

```csharp
SceneTransitionManager.Instance.TransitionFailed += error =>
{
    ShowMessage($"画面遷移に失敗しました: {error.Exception.Message}");
    // 失敗した遷移先が現在のシーンのまま残るため、ChangeScene が履歴へ記録した後に履歴を消す。
    // 先に消すと、失敗したシーンが履歴に残り、Back で同じ失敗を繰り返す。
    if (SceneTransitionManager.Instance.ChangeScene(new TitleScene(new TitleArg())))
    {
        SceneTransitionManager.Instance.ClearHistory();
    }
};
```

- `SceneTransitionError` には、例外（`Exception`）、失敗した段階（`Stage`: `FadeOut` / `SceneEnd` / `LoadScene` / `Initialize` / `FadeIn`）、遷移元（`FromScene`）、遷移先（`ToScene`）が入ります。
- 通知は、画面を元に戻し、遷移中の状態を解除した後に行われます。そのため、ハンドラーの中で `ChangeScene` を呼んで別のシーンへ遷移できます。
- ハンドラーの中で始めた遷移がさらに失敗した場合は、通知が繰り返されないよう、エラーログだけを出力して通知は省略します。
- ハンドラーが例外を投げても、他のハンドラーへの通知や遷移の状態には影響しません（例外はログに出力されます）。
- 失敗した時点で止めたコルーチン（`Initialize` や `FadeOut` / `FadeIn` の入れ子）は破棄されるため、その中の `try` / `finally` は実行されます。最後まで進めたコルーチンと、遷移の途中で `SceneTransitionManager` が破棄された場合に残っているコルーチンも、同様に破棄されます。
- フェーダーの `FadeIn()` が復帰処理の中で例外を投げても、遷移中の状態は解除され、通知も行われます。
- `SceneEnd` が失敗したシーンでは、次の遷移（強制遷移を含む）で `SceneEnd` を再度呼びません。
- `SceneStart` の例外は遷移の失敗として扱わず、通知の対象外です（遷移はすでに完了しているため、ログへの出力のみ）。必要ならゲーム側で `SceneStart` の中で `try` / `catch` してください。

### 遷移履歴
- 履歴には `IScene` のインスタンスを保持します。戻ると同じパラメータで初期化し直され、コントローラーは作り直されます。
- 遷移先と同じ `SceneName` が履歴にある場合、そこから現在のシーンまでの履歴を削除します。
  例: A → B → C から B へ遷移すると、履歴は A のみになります。
- ロード画面など戻り先にしないシーンは `IHistoryExcludedScene` を実装します（`SceneBase` と併用できます）。そのシーンから遷移しても履歴に追加されません。
  例: A → ロード画面 → B と遷移して戻ると、A に戻ります。

### フェード演出
フェードの見た目はプロジェクトごとに `ISceneFader` を実装し、最初の遷移の前に `SetFader` で設定します。未設定の場合は演出なしで遷移します。フェーダーはシーンをまたいで破棄されないオブジェクトにしてください。

実装例は `Debug/SceneTransition/CanvasSceneFader.cs`（黒の全画面フェード）です。Debugは本番ビルドに含まれないため、使う場合はゲーム側へコピーしてください。

### 動作確認
`Debug/SceneTransition/` の4つのシーン（`SceneTransitionTest`、`SceneTransitionTestA` / `B` / `C`）をScene Listに追加し、`SceneTransitionTest` を再生して画面上のボタンで操作します。`SceneTransitionTest` は常駐シーンとして残り、A / B / C が加算で入れ替わります。

## カメラスタック

Universal Render Pipeline（URP）が必要です。

### シーン構成

| シーン | カメラ | 内容 | 遷移時 |
| --- | --- | --- | --- |
| Base | Baseカメラのみ | `CameraStackRoot` | 破棄しない |
| Overlay | Overlayカメラ | ダイアログやフェードなど | 破棄しない |
| ゲーム | Overlayカメラ | 3DオブジェクトやUI | 入れ替わる |

Baseシーンから起動し、OverlayシーンをAdditiveで読み込んでから、`SceneTransitionManager` でゲームシーンへ遷移します。

### 使い方
1. Baseカメラに `CameraStackRoot` をアタッチします（1つだけ置きます）。
2. 各Overlayカメラに `StackedCamera` をアタッチし、`Priority` を設定します。

どちらのコンポーネントも、インスペクターの `Camera` に対象のカメラを指定します。エディタでアタッチすると同じオブジェクトのカメラが自動で入ります。未設定の場合はエラーを出力し、スタックに反映しません。実行中の `AddComponent` で追加する使い方には対応していません。

カメラの `Render Type` はコンポーネントが実行時に設定します。`Priority` の小さい順に描画し、大きいほど手前に表示します。同じ値の場合は後に有効になったカメラが手前になる（実行中に `Priority` を変えて同じ値になった場合も、有効になった順で決まる）ため、前後関係が必要なカメラには別の値を設定してください。

`StackedCamera` が有効・無効になった場合（シーンの読み込み・破棄を含む）はスタックを自動で積み直すため、画面遷移時の呼び出しは不要です。実行中に `Priority` を変えた場合も積み直します。積み直しは描画の直前にまとめて行うので、同じフレームで複数のカメラが増減しても1回です。スタックの内容は `CameraStackRoot` が管理するので、インスペクターや別のスクリプトで追加したカメラは積み直し時に外れます。

### カメラを置くときの注意
- 各カメラの `Culling Mask` を分けてください。重なっていると、別のカメラ向けのオブジェクトも描画されます。
- UIをスタックの順に重ねるには、CanvasのRender Modeを `Screen Space - Camera` にして、対象のカメラを指定します。`Screen Space - Overlay` のCanvasは、すべてのカメラより手前に表示されます。
- `AudioListener` は常駐するBaseカメラに置き、ゲームシーンのカメラには置かないでください。

### 動作確認
`Debug/CameraStack/` の4つのシーン（`CameraStackTest`、`CameraStackTestOverlay`、`CameraStackTestA` / `B`）をScene Listに追加し、`CameraStackTest` を再生します。画面左に現在のスタックが表示され、ボタンでゲームシーンA / Bを切り替えられます。

## サウンド

Addressablesを使用します（パッケージの依存に含まれます）。音源・カタログ・プレハブ・シーンはゲーム側で用意します。

### 構成

| クラス | 役割 |
| --- | --- |
| `Sound` | 配置型シングルトン。ゲーム側が呼ぶstatic APIの入口 |
| `BgmPlayer` | AudioSource2つでBGMをクロスフェード再生。再生のたびにAddressablesから読み込み、鳴り終えたら解放する |
| `SePlayer` | AudioSourceのプールでSEを再生。同じクリップの同時再生数・間隔の制限と、優先度による差し替えを行う |
| `BgmCatalog` / `SeCatalog` | IDと音源を対応付けるScriptableObject（`Create > GameBase > Audio`）。BGMは `AssetReferenceT<AudioClip>`、SEは `AudioClip` |
| `AudioCatalogLoader` | 有効な間だけカタログを `Sound` に登録する。同じカタログを複数のLoaderが登録しても、すべて無効になるまで残る |
| `SeHandle` | 再生中のSEを指すハンドル。`StopSe` で止める |

### セットアップ
1. SEチャンネル用のプレハブを作ります。`AudioSource` だけを持つGameObjectをプレハブにし、減衰カーブ・距離・Output（ミキサーのグループ）などをここで設定します。再生時に上書きされるのは clip / volume / pitch / loop / spatialBlend / 位置だけです。
2. 破棄されない常駐シーンに、`Sound`、`BgmPlayer`、`SePlayer` を配置します。`Sound` の `Bgm Player` と `Se Player` に参照を設定し、`SePlayer` の `Channel Prefab` に手順1のプレハブを設定します（未設定だと起動時に例外が発生します）。あわせて、全シーンで共通のカタログを設定した `AudioCatalogLoader` も置きます。
3. 各ステージのシーンに、そのステージ用のカタログを設定した `AudioCatalogLoader` を置きます。同じIDが複数のカタログにある場合は、後から登録されたものが優先されます。
4. `Sound` は常駐シーンに置かれ、`AudioCatalogLoader` のあるシーンより先に存在する必要があります（`Sound` が `-100`、Loader が `-90` の実行順です）。

```csharp
Sound.PlayBgm("title");
Sound.StopBgm(0.5f);

Sound.PlaySe("click");
Sound.PlaySeAt("explosion", transform.position);

SeHandle handle = Sound.PlaySeLoop("engine");
Sound.StopSe(handle);
Sound.StopAllSe();

Sound.BgmVolume = 0.5f;
Sound.SeVolume = 0.8f;
```

`Sound` が存在しない場合や、IDがカタログに見つからない場合は、例外を投げます（それぞれ `InvalidOperationException`、`KeyNotFoundException`）。`AudioCatalogLoader` も、有効になったときに `Sound` が存在しなければ `InvalidOperationException` を投げます。同じクリップの制限などでSEを再生しなかった場合は、`default` のハンドルを返します。

### BGM
- `AudioClip` を **Addressables** に登録します。グループは **Pack Separately**、圧縮は **LZ4** にします。
- 読み込みが終わるまでフェードは始まらず、その間は前の曲が鳴り続けます。読み込みに失敗した場合はエラーを出し、前の曲はそのままで、同じ曲をもう一度 `PlayBgm` できます。
- 同じ曲が再生中または読み込み中の `PlayBgm` は無視します。
- 読み込み中に別の `PlayBgm` / `StopBgm` を呼ぶと、読み込み中の曲だけ取り消します。
- 最終音量は「フェードの重み × 曲ごとの音量 × `BgmVolume`」です。
- 既知の制限: クロスフェードの途中で別の曲に切り替えると、フェードアウト中の曲はその場で打ち切られます。

### SE
- チャンネル数（既定16）、同じクリップの最大同時再生数 `Max Per Clip`（既定3）、同じクリップの最小間隔 `Min Interval`（既定0.05秒）は `SePlayer` で設定します。
- 空きがない場合は、優先度が同じか低いSEのうち、最も優先度が低く古いもの（ループ以外）を差し替えます。該当がなければ再生しません。
- 鳴り終えたSEは `AudioSource.clip` の参照を外します。終了予定時刻に達したときだけ走査し、待つSEがないときは `Update` を止めます。
- 再生処理ではGCアロケートを発生させません。

### インポート設定
- BGM: **Streaming** または **Compressed In Memory**
- 短いSE: **Decompress On Load**
- 3DのSE: **Force To Mono**

### シーンのアンロード後
加算ロードでステージをアンロードした後は、`Resources.UnloadUnusedAssets()` を呼んでください。カタログから参照していたSEのクリップが、参照が外れても残り続けることを防げます。

### 動作確認
`Debug/Audio/AudioTest` を再生します。画面左のボタンで、BGMのクロスフェード・停止、SEの再生・ループ・停止、音量の変更を確認できます。

- 確認用の音源（`Debug/Audio/Clips/`）、カタログ（`DebugBgmCatalog` / `DebugSeCatalog`）、SEチャンネル用プレハブ（`SeChannel`）は用意済みです。ID は BGM が `bgm1` / `bgm2`、SE が `se1`（クリック）/ `se2`（爆発）/ `se3`（ループ向け）です。
- BGMの再生にはAddressablesの設定が必要です。開発用プロジェクトで初めて使うときは、`Window > Asset Management > Addressables > Groups` で設定を作成し、`Debug/Audio/Clips/DebugBgm1.wav` と `DebugBgm2.wav` を Addressables グループに登録してください。設定はプロジェクト側（`Assets/AddressableAssetsData/`）に作られ、パッケージには含まれません。

## ローカライズ補助

Unity公式のLocalizationパッケージ（1.5系）を使用します（パッケージの依存に含まれます）。言語の保持、表示の切り替え、保存は公式パッケージの機能を使います。翻訳データとLocale設定はゲーム側で用意します。

### 使い方
`LocalizeStringEvent.SetVariable` で、Smart Stringの変数を登録します（同名があれば置き換えます）。登録しただけでは表示に反映されないため、最後に `RefreshString()` を呼びます。`name` か `value` に `null` を渡すと `ArgumentNullException` が発生し、登録済みの変数は変わりません。

```csharp
// beforeName と afterName は LocalizedString などの IVariable
message
    .SetVariable("from", beforeName)
    .SetVariable("to", afterName)
    .RefreshString();
```

### 動作確認
`Debug/Localization/LocalizationTest` を再生します。画面左のボタンで、変数の差し替え、`RefreshString()` による反映、日本語と英語の切り替えを確認できます。

- 確認用のLocale（`Debug/Localization/Locales/`）とString Table（`Debug/Localization/Tables/` の `GameBaseDebug`）は用意済みです。
- Localization SettingsとAddressablesの設定はプロジェクト側に必要で、パッケージには含まれません。開発用プロジェクトで初めて使うときは、`Edit > Project Settings > Localization` でLocalization Settingsを作成してください。LocaleやString Tableが一覧に出ない場合は、`Debug/Localization/` を右クリックして `Reimport` してください。

## データ保護

入出力はすべて `byte[]` です。シリアライズの方法はゲーム側で自由に選べます。

| クラス | 役割 |
| --- | --- |
| `SecretKey` | 分割した2つの値をXORで合成し、32バイトの秘密鍵を作る |
| `DataEncryptor` | AES-256-CBCで暗号化し、HMAC-SHA256で改ざんを検知する。エディタ拡張からも呼び出せる |
| `SaveDataStorage` | 暗号化したセーブデータをファイルに保存し、読み込む |

### 秘密鍵の準備
1. `Tools > GameBase > 秘密鍵の生成` を開き、「新しい鍵を生成」を押します。
2. 表示された2つの値を、ゲーム側の別々の場所に置きます。

鍵を変えると、以前の鍵で暗号化したデータは復号できません。値はウィンドウを閉じると失われるため、必ず控えてください。

鍵はゲーム本体に含まれるため、解析すれば取り出せます。データの閲覧や書き換えを難しくするための仕組みで、完全に防ぐものではありません。正しく暗号化された古いセーブファイルへの差し替えも検知できません。

### 使い方

```csharp
byte[] secretKey = SecretKey.Combine(
    Convert.FromBase64String(KeyPartA),
    Convert.FromBase64String(KeyPartB));
var encryptor = new DataEncryptor(secretKey);

// 暗号化と復号
byte[] encrypted = encryptor.Encrypt("item", data);
try
{
    byte[] decrypted = encryptor.Decrypt("item", encrypted);
}
catch (DataDecryptionException)
{
    // 破損、改ざん、鍵やデータ名の不一致
}

// セーブデータ
var storage = new SaveDataStorage(Application.persistentDataPath, encryptor);
storage.Save("player", data);

SaveDataLoadResult result = storage.Load("player");
switch (result.Status)
{
    case SaveDataLoadStatus.Success:
    case SaveDataLoadStatus.RestoredFromBackup:
        Apply(result.Data);
        break;
    case SaveDataLoadStatus.NotFound:
        StartNewGame();
        break;
    case SaveDataLoadStatus.Corrupted:
        ShowCorruptedMessage();
        break;
}
```

鍵はデータ名ごとに別のものを導出するため、復号には暗号化したときと同じデータ名が必要です。

### 暗号化データの形式

| 識別子 `GBDP` + バージョン | IV | 暗号文 | HMAC |
| --- | --- | --- | --- |
| 4 + 1バイト | 16バイト | 16バイトの倍数 | 32バイト |

HMACの対象は、識別子から暗号文までの全体です。

### セーブファイル
- 本体は `<データ名>.sav`、1つ前に保存した内容は `<データ名>.sav.bak` です。データ名はファイル名に使える文字にしてください。Windowsでは、大文字と小文字だけが違うデータ名は同じファイルになります。
- 保存時は `<データ名>.sav.tmp` に書き込んでから本体と置き換えます。本体が壊れているときは、正常なバックアップを上書きしません。
- バックアップから復元しても、次に保存するまでファイルは書き換えません。
- 書き込みに失敗した場合は、`IOException` などの例外が発生します。読み込みでも、権限の不足などで本体を開けず、バックアップからも復元できない場合は、「破損・改ざん」とは区別して例外が発生します。

### テスト
`Window > General > Test Runner` の `EditMode` で、`Personal.GameBase.Tests.Editor.DataProtection` を実行します。

パッケージを `Packages/` の中に置いている場合（Gitサブモジュールなど）は、そのまま一覧に表示されます。Git URLやローカルパスでインストールした場合は、先にプロジェクトの `Packages/manifest.json` に次の設定を追加し、Unityを開き直してください。

```json
"testables": ["com.personal.game-base"]
```

### 動作確認
`Debug/DataProtection/DataProtectionTest` を再生します。画面左のボタンで、保存、読み込み、本体やバックアップを壊したときの復元を確認できます。「ブートシーンに戻る」で `DebugBoot` へ遷移します（Scene Listへの登録が必要です）。

実機で確認するときは、Scene Listの先頭に `DebugBoot`、その後に `DataProtectionTest` を登録し、Scripting BackendをIL2CPPにして、Development Buildを有効にしてビルドしてください（Debugは通常のビルドに含まれません）。保存後にゲームを再起動し、読み込めることを確認します。
