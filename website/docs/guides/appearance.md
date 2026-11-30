---
title: 見た目の設定
description: テーマ、半透明表示、固定背景画像の設定方法。
---

import ThemeGallery from '@site/src/components/ThemeGallery';

プレイリスト設定の **Theme Asset** にテーマを指定し、プレイリストの配色と透明度を切り替えます。

## テーマを選ぶ

テーマは`Assets/aki_lua87/AVEC/Features/Playlist/Samples/Themes/`にあります。

<ThemeGallery />

テーマを選ぶと、Unity上のUIへ反映されます。

## 色はテーマで変更する

プレイリストの色は、テーマアセットで変更します。テーマアセットのInspectorで色を変えると、そのテーマを使うプレイリストへすぐ反映されます。

:::warning UIの色を直接変更しないでください
プレイリスト内のImage・Text・ButtonのColorをInspectorで直接変更しても、テーマの再適用で元に戻ります。テーマはテーマの変更時に加えて、Playモードの開始時とアップロード時にも再適用されます。
:::

配色を変えたい場合は、サンプルのテーマを複製して編集し、プレイリスト設定の **Theme Asset** に指定してください。

## テーマの色を適用しないオブジェクト

ロゴ画像や装飾などをプレイリスト内に追加すると、テーマの色で塗り替えられます。元の色のまま表示したい場合は、そのオブジェクトへ **Theme Ignore** を追加します。

1. 色を残したいオブジェクトを選びます。
2. Inspectorの **Add Component** から **AVEC > Playlist > Theme Ignore** を追加します。
3. ColorやButtonの色を設定します。

Theme Ignoreを追加したオブジェクトと、その子オブジェクトはテーマの色が適用されません。親に追加すると、子もまとめて対象外になります。

:::note
タブ・動画の行は、選択中かどうかでワールド内の色が切り替わります。この色はTheme Ignoreを追加しても切り替わります。
:::

## 透明度とボタンの反応

色のアルファ（A）が不透明度です。背景と一覧が重なる部分ではアルファが合成されます。

**Button Highlight Tint** と **Button Pressed Tint** は、ホバー・押下時にボタン色へ乗算する色です。

## 固定の背景画像を設定する

1. 背景画像をUnityへ入れ、Texture Typeを **Sprite (2D and UI)** にします。
2. プレイリストの既存の **Background** にあるImageへ、画像を **Source Image** として指定します。
3. **Image Type** を **Simple** にします。
4. **Background** に **Theme Ignore** を追加します（Add Component > **AVEC > Playlist > Theme Ignore**）。
5. 元画像の色で表示したい場合はColorを白にし、Aで透明度を調整します。
6. Prefabまたはシーンを保存します。

:::note Theme Ignoreを追加してください
Theme Ignoreがない場合、テーマの再適用でBackgroundの色がテーマの背景色に戻ります。
:::

テーマの変更と、Transform・フォント・動画データ・接続先の変更は別の作業です。既に調整したUIは、必要な項目だけを変更してください。
