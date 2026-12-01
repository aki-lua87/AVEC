# 開発・配布

利用方法は[公開ドキュメント](https://aki-lua87.github.io/AVEC/)を参照してください。この文書はソースを編集・配布する方向けです。

## ソースの構成

- `Assets/aki_lua87/AVEC/`：Core、各機能、Connector、Extension、配布Prefab
- `Assets/aki_lua87/Editor/`：Release Builder
- `Assets/aki_lua87/Editor/DevTools/`：UnityMCPから呼ぶ開発用のレイアウト・アセット編集ツール（配布対象外）
- `website/`：公開ドキュメントサイト

SDK・外部プレイヤー・開発用デモは配布ソースに含みません。必要な依存を導入したWorldプロジェクトで、使用する機能とConnectorを`.meta`ごと同じパスへ配置します。UPMのGit URLから直接導入するパッケージではありません。

YTTLの内部構成・旧ファイルの整理手順は[拡張のREADME](Assets/aki_lua87/AVEC/Extensions/YttlTitles/README.md)を参照してください。公開サイトでは、配布パッケージを使った導入・操作を案内します。

## 互換性のために変えないもの

配布済みのシーン・利用者のコード・一部だけ更新した環境を壊さないため、次は変更しません。

- **名前空間・asmdef名**：`CommonVideoPlaylist`・`CommonGestureRemote`系と`AVEC`系が混在していますが、統一しません。利用者のAdapter・RemoteTarget、他パッケージのasmdef参照、`ConnectorDefinition`の型名文字列が依存しています。
- **asmdefを持たないConnector・Extension**：iwaSync3・VizVid・YamaPlayerのConnector、RTab・YTTLのExtensionは`Assembly-CSharp`でコンパイルします。プレイヤー側のasmdefの名前や有無が版で違っても動くようにするためです。
- **番号**：`RemoteActionIds`（GestureDataやPrefabに保存）と、`PlaylistResult`・`RemoteResult`の値は変えません。追加する時は新しい番号を使います。`PlaylistResult`と`RemoteResult`の0〜4と7は同じ値にそろえます。
- **`ConnectorDefinition.DisplayName`**：`PlaylistSetup.playerKind`に保存されます。変えると既存シーンが接続の修復対象になります。
- **`Connectors/Shared`**：KineL V3以外の各Connectorパッケージに同梱されます。プレイヤー別の処理はここに置き、旧Connectorが呼ぶ`int kind`の入口を残します。
- **ネットワークIDを持つオブジェクト**：アップロード済みのシーンは、オブジェクトごとに同期コンポーネントの構成を記録しています。既存のオブジェクトに同期するUdonBehaviourを追加・削除するとアップロードが止まるため、新しい同期処理は子オブジェクトに置きます（例：`PlaylistHistorySync`）。
- **動画行の再利用**：動画一覧は`videoPoolRows`の十数行を実行時に割り当て直します（`PlaylistRowPool`）。未移行のシーンのため、`videoImages`・`videoLabels`と1動画1行の処理は残します。行を削除する時は`PlaylistRowPool.ForgetNetworkIds`でシーンのNetwork ID記録も消します。削除したオブジェクトの記録が残ると、SDKのアップロード処理が`InvalidObject`で止まります。
- **パッケージの組み合わせ**：ConnectorとExtensionは、同じリリースのCoreで使う前提です。Coreへ追加したクラスに別パッケージから依存させる時は、公開サイトの更新手順の注意と合わせます。

## 配布パッケージを作る

Unityの **Tools > AVEC > Release Builder** を使います。

1. **配布準備**：必要なコンパイルと配布対象の保存を行います。
2. **配布検証**：依存関係・Prefab・Program配置などを確認します。
3. **UnityPackage と ZIP を作成**：対象Prefabにバージョン表示を埋め込み、パッケージを出力します。

開いている開発用シーンのバージョン表示が更新された場合は、シーンも保存してください。通常の編集ごとにパッケージを作る必要はありません。外部プレイヤー本体や動画データは配布対象に含めません。

## 更新時の回帰テスト

更新検証には末尾が `dev` の配布パッケージを使います。修正は直前の配布版からパッチを1つ進めます（`1.2.1 → 1.2.2dev`）。機能追加はマイナーを1つ進めてパッチを0にします（`1.2.1 → 1.3.0dev`）。Release Builderは検証用パッケージにその版を表示し、出力後に開発側のPrefabの表示を元に戻します。

検証用Worldプロジェクトを同じ依存関係・Unity・SDKで3つ用意し、経路ごとに独立させます。更新経路では旧版のパッケージを導入し、Prefabを配置してシーンを保存します。更新前にInspectorの値とPrefab overridesを記録し、旧版を削除せず検証版のパッケージで上書きします。実運用で事前作業が必要な版は利用者向けの更新手順に従い、実施内容を記録します。

| 経路 | `1.2.2dev` の検証元 | 確認する状態 |
| --- | --- | --- |
| 直前のパッチ版から更新 | `1.2.1` | 配置済みシーンと手動設定を保持する |
| 前マイナー系列から更新 | `1.1.2`（`1.1.x` の最新配布版） | 旧版のシーンとシリアライズ済み設定を読み込める |
| 新規導入 | AVEC未導入 | 配布パッケージだけで配置と接続ができる |

新しいマイナーの初版で更新元が重なる場合は、直前の配布版に加え、そこからさらに1つ前のマイナー系列の最新パッチ版を使います。たとえば `1.3.0dev` で最新の配布版が `1.2.1` なら、`1.2.1`・`1.1.2`・新規導入を確認します。

各経路で同じ項目を確認し、結果を「合格」「失敗」「未確認」で記録します。導入元・検証版・Unity・SDK・プレイヤーの版、対象Prefab、実施項目、差分やエラーの証拠を残します。

- **導入とコンパイル**。Coreと使用するConnector・Extensionがインポートでき、C#／UdonSharpのコンパイルが通る。Missing Script、壊れたProgram参照、Inspectorの参照切れがない。
- **配置と上書き**。通常・Compact・Tablet・Simple Screen同梱版と、使用する場合はRTabを確認する。設置済みインスタンスの位置・サイズ・フォント・配色・透明度、Prefab overrides、接続先や動画データが、予定した変更を除き保持される。
- **一覧と詳細**。サイドバー・見出し・一覧・下部操作バーが重ならず、一覧と詳細の表示範囲が揃う。詳細表示時に元の行やスクロールバーが見えず、長いタイトル・URL・ボタンが領域内に収まる。「戻る」で元の一覧とスクロール位置に戻る。
- **プレイヤー操作**。各経路で使用するプレイヤーに接続し、動画選択、再生、キュー追加、履歴、保存リスト、音量とリモコンのうち構成で有効な操作を確認する。編集時はボタンのイベントとUdonの接続を確認し、実際の操作はPlayモードまたはVRChatで手動確認する。

## GitHubへのリリース

1. 回帰テストの結果を確認し、Release Builderで末尾の `dev` を外した正式版を作ります。ZIP内のUnityPackageと `manifest.json` のSHA-256を照合し、検証版との内容差分が正式版へのバージョン表示更新だけであることを確認します。
2. `release/vX.Y.Z` ブランチに、配布物に対応するコード、Prefab、Udon Programと必要な文書をコミットします。ブランチをGitHubへpushし、`master` 向けのPull Requestをマージします。
3. `master` に入ったリリースのマージコミットに注釈付きタグ `vX.Y.Z` を付け、そのタグをGitHubへpushします。
4. GitHub Releasesでタグを選び、タイトルを `AVEC vX.Y.Z` とします。利用者向けの変更点と更新手順を記載し、`Release/AVEC/X.Y.Z/AVEC-X.Y.Z.zip` を添付します。タグのコミットと添付ZIPのSHA-256を確認してから、正式版を最新版として公開します。
5. 公開されたReleaseページのタグとZIPのダウンロード先を確認します。公開ドキュメントを変更した場合は、`master` へのマージで起動したGitHub Pagesのデプロイ結果も確認します。

## ドキュメントサイト

ローカル確認・ビルド・公開手順は[website/README.md](website/README.md)にまとめています。`master`へのpushでGitHub Pagesへ自動デプロイします。
