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

## ドキュメントサイト

ローカル確認・ビルド・公開手順は[website/README.md](website/README.md)にまとめています。`master`へのpushでGitHub Pagesへ自動デプロイします。
