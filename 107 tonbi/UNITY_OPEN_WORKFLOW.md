# Unityデータを確認して、次回も開ける状態で保存する手順

目的: 「内容チェック。Unityで開いて」「今後も開けるように保存して」と依頼された際の作業を再利用する。

この文書は再利用手順の保存であり、個人スキルへのインストールは未完了。スキル保存先への書込が拒否され、代替の個人スキル保存先への接続も失敗したため、登録成功とは扱わない。利用可能になった環境で個人スキルとして登録する。

## 1. 対象と原本を確定する
- 会話中の訂正を優先し、Day番号やカレントディレクトリだけで作品を決めない。
- ZIPは一覧を先に確認し、完全なUnity Project、Assetsのみ、Webビルドを見分ける。
- 添付や保存済みファイルが見えているなら、読取・取出しを試す前に再添付を要求しない。
- 既存の改造版と原本が違う場合、依頼された原本を別フォルダでプロジェクト化する。既存Assetsや.metaを混ぜない。

## 2. Unity用に整える
- AGENTS.mdと上位の制作規則、対象のREADME・HANDOFFを先に読む。
- ProjectSettings/ProjectVersion.txtから必要な完全版番号を確認する。
- Assetsだけなら、同版・同描画方式・同入力方式の検証済み設定から必要なPackages・ProjectSettingsを補う。LibraryやTempはコピーしない。
- Editorの実際のインストール場所を確認する。/Applications配下と決めつけない。
- 起動中のUnityとプロジェクトを確認し、同じプロジェクトを二重起動しない。

## 3. 開いて確認する
- 利用可能な専用API/CLIを優先する。CLIがライセンスや書込制限で止まったら原因を記録し、Unity Hubによる通常のGUI起動を試す。
- Hubの「追加→ディスクから加える」でプロジェクトルートを登録する。選んだパスとEditor版を画面で確認する。
- CUAは最新状態から操作する。Macのパス選択は「フォルダへ移動」でsetValue後の値を確認してから確定する。
- 空シーンで再生されていたら停止し、必要なSceneBuilderを編集モードで実行する。
- コンパイルエラーと実行時例外を分け、必要最小限を修正する。見た目やゲーム内容を勝手に全面変更しない。

## 4. 次回開ける状態を保存する
- プレイ用.unityシーンをディスクに保存し、EditorBuildSettingsに登録する。
- シーンに保存するMonoBehaviourはクラス名に一致する.csファイルに置く。複数クラスのファイル内にある別名コンポーネントの保存参照を検査する。
- Editorでnew Materialしたものを使う場合、必要な材質を.matとして保存する。メモリ上だけの材質参照で完了にしない。
- Assetsと.metaをセットで保管し、GUIDを手で作り直さない。
- 保存したシーンを再読込し、Missing Script / Missing Material、Manager・Camera・Birdの参照、主要オブジェクト数を確認する。
- タイトル→開始まで実際に再生する。実機・通しプレイ・Web公開の未確認を区別する。
- READMEに次回の「Hubの名前→Editor版→シーン→Play→開始操作」を書き、HANDOFFに確認日・変更・未確認を残す。

## 5. 報告する
- 対象作品、Unity起動、コンパイル、保存・再読込、次回の開き方を短く報告する。
- 開発用ファイルの保存を、Web公開や個人スキルの登録と同一視しない。
- スキル保存を依頼された場合は、個人スキルの正規保存先に作成・検証・登録する。実際に登録確認できた時だけ「インストール済み」と報告する。

## このMacで確認した値（2026-11-03）
- Project: tonbi_unity_v2（この文書が置かれたフォルダ）
- Editor: /Volumes/開発用SSD/開発データ/Unity/Editors/6000.3.26f1/Unity.app
- Hub: 起動中は /Users/gosho/Desktop/Unity Hub.app。/Applicationsにも同bundle IDのHubがあり、bundle ID指定は曖昧になった。起動中の実パスで選択する。
- Scene: Assets/Scenes/TonbiPlayable.unity
- 保存検査ログ: missing=0, humans=18, buildings=50, trees=64, thermals=5, materials=OK
