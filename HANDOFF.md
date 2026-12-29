# トンビ Unity v2 起動確認（2026-11-03 日本時間）

## 対象

このフォルダ `tonbi_unity_v2` が添付ZIP由来のゲーム。親フォルダの別実装とは混ぜない。
Unity 6000.3.26f1 / Built-in Render Pipeline。

## 起動方法

1. Unity Hubでこのフォルダを開く。
2. `Tonbi > Open Game and Play`、または上部の▶を押す。
3. ゲーム画面の「スタート」を押す。WASD/矢印で飛行、Spaceで急降下、F/Shiftで羽ばたき。

`Assets/Scenes/TonbiPlayable.unity` が保存済みゲームシーン。
`TonbiStartup.cs` がEditor起動・再コンパイル後にこのシーンをPlay開始シーンへ指定する。
Untitledなど別の空シーンを開いていても、Play時には保存済みのゲームを読み込む。

## 原因と確認結果

- 元の画面はMain CameraとDirectional LightだけのUntitledシーンだった。
- 再生中の `Tonbi > Build Playable Scene` は `EditorSceneManager.NewScene` の例外になっていた。
- ゲームシーン、マテリアル、独立した障害物コンポーネントが保存された状態を確認。
- Editorログで保存シーン再読込の検証成功を確認：missing=0、humans=18、buildings=50、trees=64、thermals=5、materials=OK。
- 実画面でタイトル・トンビ・海岸・スタートボタンを確認。
- 実画面でプレイ中の残り82秒、SCORE 560、飛行中のトンビと急降下/羽ばたきボタンを確認。
- 追加した `TonbiStartup.cs` はEditor上でコンパイル成功し、起動メニューの追加を確認。

## 未確認

iPhone実機、WebGLビルド、GitHub公開、90秒完走、再挑戦の一巡はこの起動修正では未確認。
UI経由の操作確認とコード経由の検証を混同しない。画面上の得点だけで各入力方式の全項目を検証済みにしない。

## 2026-11-03 夜 トコトコ歩行・魚キャッチ・人体なめらか化（コード変更のみ／未コンパイル）
- 原因: 屋上は CoastalEnvironment.MakeBuilding が roof+0.8m のパラペット板を描いているのに、止まる高さが roof+0.75(体の中心)で、直立ポーズの尻尾・足が屋根にめり込んでいた。
- 修正: BuildingObstacle.top(=roof+parapet)を床面に。HawkModel.WalkGait で足裏(かかと/つま先)の最低点を計算し、BirdController.StandOffset で接地。
- 屋上・砂浜でニワトリ風トコトコ歩き(左ドラッグ=前進/旋回、急降下ボタン=砂浜ダッシュ／屋上は奇襲、羽ばたき=離陸、屋根の端から歩き出ると滑空)。砂浜への着地は低空でスティックを下に引く。
- 新規 FishSchool.cs（実行時生成・シーン再生成不要）: 海面の魚(イワシ/アジ/サバ/マダイ)。低空で近づくとジャンプ。海面スレスレ or 空中キャッチ(+150)。HUDに魚マーカー、結果に魚数。
- MeshKit.SmoothMode + HumanFactory: リング断面を単調3次補間＋分割数アップで体を滑らかに。**人物は保存シーンに焼き込み済みなので反映には Tonbi > Upgrade Coast and Audio の実行が必要**。
- SVG: プロジェクト内にSVGは存在せず、人物はMeshKitのコード生成。
- Editor/CoastalChecks.cs に屋根/砂浜接地チェックを追加。バックアップ: Backups/BeforeWalkFish20261103
- 未確認: Unityコンパイル(Hubに tonbi_unity_v2 が未登録でGUI操作が必要だった)、実機、WebGL再ビルド。

## 2026-11-03 夜(2) 通し番号107 / ライバルカラス・リアル車・車道の観光客・リアル島・スマホUI
- **通し番号は 107**（010ではない）。Hub表示名・フォルダ名は「107 tonbi」。ゲーム名は「トンビ急降下」。
- 魚を約1/3に小型化（0.4〜0.85m、ぴちゃっと跳ねる水しぶき）。
- 新規 CarFactory.cs: ロフト車体・ガラス室・ホイール/リム・ライト・バンパー・ミラー・ナンバー(セダン/SUV/コンパクト/バン、8色)。
- 新規 RoadLife.cs（実行時生成・シーン再生成不要）: 走行車12台(歩行者の前でブレーキ)＋路肩駐車5台、車道を歩く観光客10人、ライバルのカラス2羽(RivalCrow)。
  - カラス: 空を旋回→食べ物を持つ人に急降下して先に横取り(「カラスに横取りされた！」)→逃走。逃走中に足で触れると奪い返し+260。近づくと突かれる(HP-1、14秒クールダウン)。
- 新規 IslandBuilder.cs: 遠くの江の島風の島。フラクタル地形(台地・断崖)、岩/砂/泡の汀線、針葉樹・広葉樹の森(約760本)、岩礁、海辺の建物。**保存シーンに焼き込み済み**(Upgrade実行済み)。
- スマホUI: 鳴く/音ボタンを44px以上に拡大、タイトルの操作説明をタッチ/キーボードで出し分け＋着陸・歩行の説明を追加。Webテンプレートはモバイルでキャンバス全面表示。
- WebGL: メニュー Tonbi > Build WebGL (トンビ急降下)（圧縮オフ・出力 Builds/Web）。公開は gh-pages ブランチ。
- Coast Checks: 全PASS(NaN頂点チェック追加)。車・観光客・カラスはEditor再生で目視確認は一部のみ(島とタイトルは確認済み)。実機スマホ未確認。

---

# 2026-12-29 自然の狩り追加（富士山・魚影・ノネズミ・ガ・水着の大人）

作業ブランチ：`feature/day107-nature`（ローカルのみ。未コミット・未push・未公開）

## 追加・変更
- 新規 `Assets/Scripts/NatureLife.cs`：富士山（旧Fujiは非表示）、里山、ネズミ10、ガ10、魚影7群、水着の大人10人（捕獲対象外）
- 新規 `Assets/Scripts/Editor/NatureChecks.cs`（メニュー `Tonbi/Nature Check`）
- 新規 `Assets/Resources/TonbiShaders/Painted.shader`
- 新規 `Assets/Resources/Models/` D107_{Man30,Woman30,Man50,Woman50}.fbx と _tex.png、Mountain_Mouse / Mountain_Hawkmoth / Sea_Fish .fbx
- 変更 GameManager.cs / FishSchool.cs / BirdController.cs（北の飛行範囲を430へ）/ GameHud.cs
- Builds/Web/index.html：公開版で手で足していたスマホ用のstyle行を戻した（ビルドし直すたびに必要）

## 得点
急降下中だけ捕獲・1回だけ。魚影100 / ネズミ150 / ガ50（速度・コンボ加算あり）、時間+2秒（上限99）。

## 検証
- PASS：Nature Check（急降下なし0点 / あり得点 / 2回目0点。魚・ネズミ・ガ）
- PASS：Run Coast Checks 全項目（Verification/COAST_QA.md）
- PASS：WebGLビルド errors=0（Tonbi/Build WebGL メニュー。引き継ぎ書の TitanBuildWeb.Build とは別）
- PASS：ローカルHTTP＋ヘッドレスChromium（iPhone 13のUA・390x844）で起動、開始、飛行、エラー表示なし
- PASS：WebGL版で時間切れまで進み、結果画面にネズミ・ガ・魚影の数が出る（無操作なので0）
- PASS：画面確認（水着の大人・魚影・里山・富士山の雪）
- NOT_TESTED：iPhone実機、指2本の操作、性能（fps）、音の聞こえ方、手で操作しての狩り

## 既知の点
- Woman30の腰に少しふくらみ、水着の継ぎ目が少し見える
- 近くで見ると魚の3Dモデルが丸っこい
- 子どもの水着の見本からは3Dを作っていない（大人4人のみ）

## 戻し方
- スクリプト：`Backups/BeforeNature20261229.tar.gz`
- 旧Webビルド：`Backups/WebBeforeNature/`
- 公開版：gh-pages 823b9d1（今回は触っていない）

## 公開記録（2026-12-29 09時台）
- タイタンの承認後に公開。gh-pages 823b9d1 → 7405aab（戻すときは 823b9d1 の内容を新しいコミットで戻す）
- ソース：GitHubブランチ `feature/day107-nature`（c46d92e、`107 tonbi/` 配下）。main は未変更
- 公開URLの Web.data がビルドと一致、タイトル画面の起動を確認
- このMacのローカルブランチは未コミットのまま（次に作業するときは `git fetch` してから）
- 未確認：iPhone実機
