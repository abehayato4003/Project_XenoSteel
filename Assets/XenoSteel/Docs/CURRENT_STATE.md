# 現在実装されている機能

> 調査基準: `XenoSteel/Scripts`、`XenoSteel/Data`、シーン・Prefabの構成を確認した結果。ROADMAPとGameDesign/FolderCompositionは方向性や予定の把握に使い、実装済み判定は現行コードとUnityアセットを基準にした。TBSF配下のExample/Tutorial/Sampleはゲーム機能として数えていない。

- TBSFのグリッド、ユニット、移動、入力、Ability/Behaviour Treeなどを基盤にした3D戦術戦闘。Battleシーンとユニット、セル、UI Prefabが存在する。
- 全ユニットを機動力の降順（同値はUnitID順）で並べ、1体ずつ行動させるラウンド制。死亡ユニットを順序から除き、ラウンドごとに順序を再構成する。
- ScriptableObjectによる機体、パイロット、Skill、AI Type、Stage、戦闘演出データ。機体のHP/EN/装甲/機動力/移動力/攻撃/地形適応/サイズ、索敵・レーダー・ステルス値を保持する。PilotDataはHP/EN/装甲/機動力倍率を持つが、現行の合算StatsではHP/EN/装甲/機動力のみ倍率反映。
- TBSF移動力への機体データ接続、ターン順・機体ステータス・ユニット情報・Skill選択・ターン終了・レーダーUI、ダメージポップアップ。
- Skillの対象種別はUnit/Cell/None、攻撃形状はCircle/Line、ユニット対象方式はSingle/AllInRange。Cell対象はAllInRangeのみで、選択セルを中心に`cellTargetRange`を適用する。LineのみWidthを使う。EN検証、対象算出、効果適用がある。
- 視界セル計算、敵味方の可視化、Fog/Light/Overlay、レーダー探知と精度、敵情報の確認済み/最終位置保持、戦術マップの味方・敵・最終確認マーカー。
- ステージ選択、StageDataによる次ステージ接続、PlayerPrefsによるステージクリア・解放状態、敵全滅/味方敗北条件と結果処理。
- マップ上でSimpleMotionまたはAnimatorの攻撃モーションを1発動1回再生する。機体別の差し替え、武器、攻撃・被弾エフェクト、効果音と効果時刻を設定できる。[制作手順と確認項目](COMBAT_PRESENTATION_GUIDE.md)を参照。
- Ver.10では1機体で複数の攻撃クリップを切り替えられる。発動するPresentation DataのClipを機体ごとの実行時Override Controllerへ設定する。射撃はBeam・直進Projectileを選択でき、Shot Count／Intervalで演出上の連射を構成する。既存のWeapon Socket・Grip・Effect Socketと被弾点を使用し、初弾と既存Skill Effectを同期する。Battle_001のアスターの4枠目に制作者のBNライフルを接続した。[設定・検証手順](COMBAT_PRESENTATION_GUIDE.md#射撃兵装を追加する)
- Ver.10.1では攻撃演出の間だけVisual Rootが選択した視認対象または選択セルの水平角に向く。SimpleMotionの前進は外観の正面に沿う。演出終了・中断時に元の外観姿勢へ戻り、通常の4方向とグリッド上の位置を保つ。
- 機体ごとの移動エフェクトと撃破エフェクトを設定できる。アスター2機はChestThrusterから力場を展開し、敵機の移動エフェクトは空欄。汎用のバーニアPrefabも用意する。[Inspectorの設定と追加手順](MOVEMENT_AND_DESTRUCTION_EFFECTS_GUIDE.md)を参照。

# 主要システム構成

- `Scripts/Core`: Initiative/UnitStatsの初期化、機動力順TurnResolver、Stage選択・進行・結果、カメラ。
- `Scripts/Units` と `Data/Units`: 機体/パイロット/Skillデータ、ステータス合成、移動力接続、向き、Skill選択UI。
- `Scripts/Combat` と `Scripts/Combat/Effects`: Skill発動・対象選択、ダメージ計算、演出、Effect基盤と具体Effect。
- `Scripts/AI`: TBSF Behaviour Tree向けの攻撃/移動Action、AI Type別行動切替、敵通信データと台詞CSVローダー。
- `Scripts/Infomation`（フォルダ名の綴りを含む）と `Scripts/Map`: 視界、レーダー、敵情報の共有・寿命管理、戦術マップ表示。
- `Scripts/Core` / `Conditions`: 勝敗条件とステージ進行。
- `Scenes`, `Prefabs`, `Data`: 実際のゲームに接続するUnityアセット。エディタ上のシーン参照・Inspector配線が必要な構成で、コードだけで全機能が自動起動する設計ではない。

# 戦闘フロー

1. BattleシーンでTBSF GridControllerがユニット・セル・Abilityを初期化し、XenoSteelUnitInitializer/XenoSteelInitiativeが機体データ、Stats、移動力を接続する。
2. TurnResolverが生存ユニットを機動力順に整列し、味方・敵双方の視界とレーダー情報を更新して現在ユニットを設定。ステータス、Skill、レーダー、ターン順UIを更新する。
3. ユニットは移動、通常のTBSF行動、またはXenoSteel Skill選択を行う。Unit/Cell対象Skillは射程内の有効セルを`MarkAsReachable`で表示する。選択可能セルにカーソルを置くと専用の赤色`MarkAsSkillTarget`を表示し、通常の青いハイライトを維持する。Cell対象ではカーソル位置を中心に`cellTargetRange`も赤く表示する。None対象は確認UIから実行する。
4. Unit対象はCircle/LineとSingle/AllInRange、Cell対象は選択セル中心の円形範囲で対象を確定する。共通経路でEN消費とAPのCommandを発動ごとに1回処理し、指定時刻に各対象のEffectを実行する。空のCellはセルのみ、Noneは対象なしのContextで各1回。演出終了後に次のターンへ進み、GameEnded時には進めない。
5. ラウンド中の敗北/全滅条件を監視し、GameEnded時にプレイヤー勝利ならステージをクリア扱いにしてStageSelectへ戻す。

# AIシステム

敵の行動実行はTBSF Behaviour Treeを基盤とし、TBSF標準AIPlayerを継承したXenoSteel独自プレイヤーと攻撃・移動Action Nodeを用意している。独自Playerはターン/ゲーム終了時のキャンセル例外を処理する。攻撃ノードはEN、射程、対象条件、DamageEffect、予測ダメージを確認し、使用可能なUnit対象Skillごとに最良の攻撃候補を比較する。通常は予測ダメージが最大のSkillを選び、使用可能な別Skillがある場合は30%で別Skill（複数なら均等）を選ぶ。予測は現在位置をVisual確認済みの敵に限り、範囲攻撃でも未確認敵を数えない。Cell/None対象やダメージ効果のないSkillは攻撃候補外。PilotDataからRecon/Sniper/Assaultを選べる。Reconも有効な攻撃機会ではSkillを使う。Sniperは現状移動せず、確認済み対象を攻撃する。警戒実装時に通常移動を許可し、最も警戒を選びやすくする予定。Assaultは確認済み対象に攻撃可能なら攻撃し、そうでなければ接近する。移動ノードはVisual確認座標、Radar領域、LastKnown履歴を確度別に評価する。Radar精度に応じて接近先を選び、敵情報がない場合は探索する。UnitData.skillsがnull/空の場合は既存どおり移動Actionが早期終了する。

`XenoSteelAIDecision`は行動・思考状態・目標セル/ユニット・情報源を保持し、移動ノードのLastDecisionに記録する。AI TypeはPilotData上の3値enum。旧数値Personality ScriptableObjectとデータは削除済み。敵通信Managerは敵ごとの最新通信を保持し、PilotDialogueDatabaseはCSVからPilotId/Category別台詞を取得できる。AI判断・傍受・ゲーム画面に一貫して結合された完成済み会話システムとは確認できない。

# Effectシステム

`SkillData.effects`に`XenoSteelEffect`派生クラスを設定し、実行時にユーザー、対象/セル、GridController、TurnResolver、InformationManager、ラウンドを`XenoSteelEffectContext`経由で渡す枠組みがある。現行の具体実装は少なくとも`XenoSteelDamageEffect`と`XenoSteelRadarEffect`。DamageEffectはStatsベースでダメージを算出しHealthを変更、撃破したプレイヤーユニットの敵軍情報を消去し、被攻撃イベントを発火する。RadarEffectはレーダー情報を更新し、敵マーカーを更新する。UnitのAllInRangeは抽出された敵それぞれにEffectを実行し、Cellは選択セル中心の`cellTargetRange`内の敵それぞれに実行する。該当敵がいないCell範囲ではセルを対象とするEffect Contextを一度実行する。Noneは対象なしContextで実行する。

効果はUnit/Cell/NoneのSkill経路から呼ばれる。ただしPlayer/Enemy共通の全効果カテゴリ、警戒/反撃/通信妨害/傍受等が完成した汎用Effectライブラリではない。

# 情報共有システム

味方側`XenoSteelInformationManager`と敵軍側`XenoSteelEnemyInformationManager`が情報を保持する。視界システムが現在の可視対象を更新し、レーダーはrangeとaccuracy-stealth差を使って検出・精度を決める。プレイヤー側Radar情報は実位置を内部保持する一方、戦術マップでは精度に応じた円形領域として表示する。敵側はVisual情報を対象別packetとして保持し、Radar情報は対象Unit参照を含まない匿名領域packetとして保持する。敵AI移動は最新packet群を読み、Radar領域/精度から探索・接近先を選ぶ。全ユニットの視界/Radar走査は各ユニットのターン開始時に行う。Visual/Radar packetは3ラウンド更新がなければ期限切れとなる。撃破時は対象を識別しているVisual情報を消し、匿名Radar領域は期限切れまで残す。手動レーダーAbilityおよびRadar Effectからも更新できる。

敵AI移動は敵軍情報ハブを参照し、Radar領域を目標範囲として使う。敵側Visual情報は全敵ユニットの視界に対象が含まれるかでConfirmed/LastKnownを更新する。通信・情報戦の全機能（敵通信の傍受、妨害による情報欠落、警戒状態によるセンサー変化）は未完成。視界/探知のルールと、描画・シーン配線の実際の組み合わせはステージ設定にも依存する。

# 実装済みだがROADMAPに記載されていない機能

- 敵AIが使用可能なSkillを予測ダメージで評価し、最良Skillを基本に選ぶ処理。別の使用可能Skillを選ぶ確率を30%にする。
- 未確認領域を探索する移動と、敵情報源・確度を保持したAI判断データ。
- 戦術マップの全体表示、ユニット中央寄せ、味方/確認敵/LastKnownマーカー更新。
- 敵通信の最新データ格納Managerと、CSV台詞の引用符・カンマを扱うローダー。なお存在だけで統合完成とは見なさない。
- PilotDataからAI Type（Recon/Sniper/Assault）を割り当てる処理。

# ROADMAPにあるが未実装の機能

現行コードに明確な実装を確認できないもの（ROADMAPのチェック状態も参考にした）。

- PilotAbilityの設計・パイロット固有アビリティ設定・戦闘中適用。
- 警戒/オーバーウォッチ状態、ステルス/レーダー範囲の一時変化、解除条件。
- 被弾時確率反撃、死亡時レーダー付与、警戒効果、通信妨害・通信傍受の各Effect。
- 編成・出撃選択、経験値/レベル/成長/Skill解放、ユニット編成・成長を含むセーブ/ロード。
- Timeline専用戦闘演出、Special演出、カットイン、曲射や誘導、アスターのビームサーベル・BNライフル以外の専用攻撃アニメーション、統一UIとバランス調整。
- Dialogue専用Scene、戦闘イベントからの会話の自動開始、戦闘前後遷移、StageFlowController。
- セルTriggerIDを起点にした戦闘中イベント、会話・増援・演出。
- ゲームデザインに列挙された調査地点、アイテム回収、任務目標の汎用システム。現行確認範囲では敵全滅/味方敗北が主な勝敗条件。

# 今後追加予定と思われる機能

GameDesignとROADMAPの記述から、パイロット能力、警戒/情報戦Effect、会話・イベント駆動のストーリー進行、編成と成長・永続セーブ、任務目標の拡張、戦闘演出/UIの強化が次の主要領域と考えられる。これは計画資料からの推定であり、現在の実装済み機能を意味しない。

# 技術的負債や問題点

- `XenoSteelTurnResolver.CreateTurnContext`はTurnOrderがnull/空、Indexが範囲外、対象要素がnullの場合にfallback playerと空Unit配列のContextを返す。空TurnOrder参照の既知問題はガード済み。
- AI移動Actionは`UnitData.skills`がnull/空だと早期終了するため、攻撃Skillを持たないユニットが探索・移動できない。攻撃能力と移動能力の前提が結合している。
- Cell SkillのEN不足発動、CellのTurnResolver null参照、Unit範囲攻撃の味方混入、Line幅の判定不一致、情報期限切れ未処理、空TurnOrder参照は修正済み。Unit AllInRangeは敵ユニットのみを対象とする。
- Unit対象の範囲攻撃でコマンドと演出を対象ごとに繰り返す問題は解消済み。命中時に死亡済み・Stats欠落のUnitはスキップする。発動時に消費したENは返却しない。
- Cell Skillは範囲内に敵がいない場合もEffectをセルContextで実行する。DamageEffect等が対象ユニットを必須とする場合は実質何も起きないが、セルを使うEffectでは有効な挙動となる。Effectごとの対象要件はデータ作成時に整合させる必要がある。
- `XenoSteelStageProgress.ResetStageProgress`が特定ID（STAGE_001/002）だけを消すため、追加ステージや任意IDを含む汎用リセットになっていない。
- パイロット補正はHP/EN/装甲/機動力に限られ、移動力・攻撃値・地形適応・サイズは機体データの値を使う。`XenoSteelUnitStats`のHPは現在値と最大値を分けておらず、戦闘中HPの状態管理は主にTBSF Unit側に委ねられている。
- `XenoUnitController`は空のStart/Updateだけの雛形。`Scripts/Infomation`の綴りや重複したPilotDialogueDatabase配置など、命名・配置の揺れがある。
- Effect実行、UI更新、情報Manager取得に`FindFirstObjectByType`を複数利用し、Inspector参照とシーン上のManager存在に依存する。未配置時にログ後終了する機能経路がある。
- Skill UIのスロット数は4固定だが、データ配列長との関係が明示的に制約/検証されていない。SkillDataEditor等エディタ拡張があるがデータ全体の整合性検証は限定的。
- GameDesign/FolderCompositionは一部、現在のフォルダ配置や機能範囲（ストーリー、イベント、セーブ等）より先の構想を含む。ROADMAPも最新とは限らず、本書の未実装判定はコード・アセットから確認できた範囲に限る。

---

## 調査対象と範囲

`XenoSteel/Docs/ROADMAP.md`、`GameDesign.md`、`FolderComposition.md`、XenoSteel配下のC#、ScriptableObject、Scene/Prefab構成を参照した。`TBSFramework`は依存先の把握に限って扱い、導入サンプル類をゲーム実装として数えていない。


## Ver.1　戦闘演出基盤（開発タスク01、2026-12-21）

実装コミット、主要ファイル、検証条件と残作業は[開発記録](DEVELOPMENT_LOG.md)を参照する。

### 実装済み

- XenoSteelAttackPresentationのOverridesは同一SkillData参照で照合し、機体別、SkillData.presentation、即時実行の順で解決する。武器・機体・被弾の接続点はTransform参照。生成物は演出ごとに片付ける。
- NormalMotionはAnimatorのBase Layer上の指定Clip、SimpleMotionは往復時間で進行率を求める。Impact Timeで全対象への適用を開始し、未到達でも終了時に一度だけ適用する。Animation Eventからは効果を呼ばない。アスターは既存のAttackTriggerと攻撃Clipを使い、命中時刻を0.5に設定。攻撃後は同じ待機Stateへ戻る。
- プレイヤーとAIはXenoSteelAttackAbilityの同じ発動処理を使う。AIが自律選択する候補は従来のUnit対象Damage Skillに限る。SkillExecutionStateで盤面・ターン終了を遮断し、スキル切り替えと手動Radarも防ぐ。敵ターンのキャンセル中に同期的に終了処理が走る場合の二重解放を修正。
- 表示可否は既存のVisibility設定と外観の表示状態で判断する。非表示の攻撃元の演出・音、非表示の対象への被弾表示・ダメージ数字を抑制する。範囲内の効果判定は変更しない。
- Battle_001で未接続だった3機のDamage Popup Canvasと味方1機の情報Managerを配線した。味方の情報Managerは初期化時にも未指定分を取得する。敵のEffectにはプレイヤーの情報Managerを渡さない。

### 確認結果

Unity 6000.0.41f1でBattle_001の一時コピーをバッチPlay Mode実行。最終実行で25件のチェックが成功した。テスト中に敵位置・HPを調整し、範囲版スキル、機体別演出、仮Prefabと音声を生成した。これらの試験用変更は元のシーン、性能データ、セーブには反映していない。

- 既存BeamSaberは約0.833秒のClipの進行率0.502付近で無装甲の敵に100ダメージ。EN40、APのCommand、被攻撃通知、ターン移行は各1回。操作連打・ターン終了・手動Radarの抑制とEN不足時の拒否を確認。
- Unit範囲版は敵2体に各1回、モーションとCommandは各1回。敵AIの攻撃、次ラウンド、演出なしのCellAttackとRadar_Test、演出ありの空Cell・None、Trigger誤記時の継続を確認。敵2体の同時撃破で勝利通知1回、追加ターンなし。進行保存とシーン遷移はテスト中のみ結果ハンドラーを無効にして除外。
- 仮素材で武器・刀身の表示と停止、音源生成、機体別の命中時刻、終了時の破棄を確認。非表示の攻撃元は演出なし、表示と非表示の敵が混在する場合は被弾Prefabが1個だけ生成された。片方の敵を遠方に配置してVisionManagerで視界を再計算した場合も、範囲攻撃は2体に命中し、追加のダメージ表示は1個だった。
- 既存のBattleCanvas/SkillDetailPanelにMissing Scriptあり。キーボードなしのバッチ環境でTBSFのGUIController.UpdateがKeyboard.currentを参照して例外を出したため、最終実行では検証用にシーン読込前に仮想キーボードを追加し例外なし。TBSFは未変更。

### 未実装・手動確認

本番用の武器・刀身・被弾・SEの制作、機体ごとの接続点の配線と見た目・聞こえ方の調整が残る。実画面で遮蔽、Radarと最終位置、連打、勝敗後の進行保存・遷移を確認する。専用戦闘シーン、Timeline、カットイン、撃破スロー、警戒、傍受・妨害、新属性・計算式、戦闘UI刷新は今回の対象外。

## Ver.2　戦闘UI刷新（開発タスク02、2026-12-21）

### 実装済み

- [Battle_001](../Scenes/Battle/Battle_001.unity)のBattleCanvasとTacticalMapCanvasはともに幅800基準。1920×1080では外周24px、左上の機体情報480×150px、右上のミニマップ310×310px、右下のスキル4行は幅500px・高さ50px・間隔6px。RadarとEnd Turnは一覧の上に配置。
- CurrentUnitPanelのReadoutは味方の機体名、パイロット、現在HP／最大HP、現在EN／最大ENとゲージを表示。ATK・DEFの参照は維持した。敵ターンはReadoutとスキルを隠し、操作ボタンを無効化する。
- [BattleSkillRow](../Prefabs/UI/BattleSkillRow.prefab)はUnitData.skillsの順にアイコン、名前、ENを表示。枠色でホバー、左端の琥珀色の線で選択、減光で使用不可を示す。空きは「-」。同じ行で解除、Noneのみ行内のOKで確定。旧SkillDetailPanelの参照切れコンポーネントはBattle_001から除去済み。
- ミニマップは既存セルと味方・視認敵・Radar領域・LastKnownを表示し、クリックで全体図、Xで復帰。縮尺を考慮して操作機に中央寄せする。左下の[BattleDialogue](../Prefabs/UI/BattleDialogue.prefab)は620×100px、初期非表示。話者名・本文の表示と非表示のみ。

### 検証と残作業

Unity 6000.0.41f1のバッチPlay Modeで63項目成功。ボタンと盤面のイベント、機体切替、各対象種別、ゲージ、手動Radar、索敵図、敵ターンと演出中の制限を確認。1920×1080と1280×720は検証用カメラとRenderTextureで描画し、外枠と行の位置を測定。実マウスでの操作、全体図のドラッグ・ズーム、日本語フォント、他シーンへの展開は未確認。会話進行、警戒、傍受・妨害は未実装。[開発記録](DEVELOPMENT_LOG.md)に試験条件とInspectorでの調整手順を記載。

## Ver.3　日本語UI対応とターン開始時のカメラ中央寄せ（開発タスク03、2026-12-22）

### 実装済み

- [Battle_001](../Scenes/Battle/Battle_001.unity)ではLiberationSans SDFを主書体に維持。TMP SettingsのFallback Font Assetsに制作者が登録したNotoSansCJKjp-Regular SDFを使用する。ボタンは「レーダー」「行動終了」、Noneスキル確定は「実行」。スキル5件の表示名を日本語化し、ASTER・Arkram・HP・EN、データの識別子、配色、レイアウトを維持した。
- Main Cameraの[SRPGCameraController](../Scripts/Core/CameraController.cs)がUnityGridController.TurnStartedを購読。初回を含む味方の行動開始時に、機体原点から1.2上の点を中央に置く。回転・視野角・現在の高さを保ち、SmoothDampで移動する。敵ターンでは自動移動を止め、移動中の機体を追わない。
- InspectorのCenter On Turn、Center Speed（上限30）、Focus Heightで調整できる。マップ端の中央寄せには手動のXZ制限を適用せず、範囲外からの手動操作ではさらに外側への移動だけを制限。盤面ドラッグ・ズームで中央寄せを中断する。全体図の表示中は盤面カメラを一時停止し、スキル実行中は移動を停止する。

### 検証と残作業

制作者がVer.2で移動、スキル使用、ターン終了を実画面で確認済み。Ver.3はUnityのバッチPlay Modeで101項目成功。日本語の字形、会話2行、長いスキル名、英数字の書体、初回・遠方・マップ端・ズーム後の中央寄せ、敵ターン、移動とスキル等を確認。Ver.3の実マウス操作、ビルド版、他シーンは未確認。多言語切替と会話制御は未実装。試験条件と調整手順は[開発記録](DEVELOPMENT_LOG.md)を参照。

## Ver.4　戦場マーカーと範囲表示の改善（開発タスク04、2026-12-22）

- 制作者がVer.3の日本語表示とターン開始時の中央寄せを確認済み。
- [Battle_001](../Scenes/Battle/Battle_001.unity)の操作機は琥珀、他の味方は象牙、視認できる敵は赤の四隅で示す。敵のマーカーは機体の表示許可に従い、敵移動中の表示専用状態ではクリックを受けない。
- 市街地セルの上面に、移動可能範囲と射程を半透明の青灰、経路とホバーを濃い青灰、攻撃対象と効果範囲を赤で表示。TBSFの既存イベントで[専用Material](../Art/Materials/Battlefield)を切り替える。判定・視界・Fog・索敵・AIの変更はない。
- UnityのバッチPlay Modeで味方の切替、501セルと既存判定の照合、スキル3種、表示解除、敵の可視性とVer.3の回帰を確認。実マウス、ビルド版や他シーン、全地形・ズーム段階での遮蔽とちらつきは未確認。[画面記録](../../../Docs/Screenshots/Ver4)と[検証条件・調整手順](DEVELOPMENT_LOG.md)を参照。

## Ver.5　最新アスターと共通リグの導入（開発タスク05、2026-12-22）

- [Battle_001](../Scenes/Battle/Battle_001.unity)の味方2機は [Player1 Unit](../Prefabs/Units/Player1%20Unit.prefab) 経由で制作済みの `Aster.fbx` とURP/LitのPBRマテリアルを使用する。Battle_001の依存関係から旧アスターPrefab・FBX・Controllerが外れたことを確認。旧アセットは試験シーンでの参照を含めて保管。
- 共通GenericリグのAnimatorでIdle・Move・Destroyを再生。提供されたIdleは固定姿勢のループ。移動と撃破のトリガーはTBSFの既存AnimationHighlighterから接続した。
- ビームサーベルは既存SimpleMotionを使用し、0.30秒の往復中に命中を適用。右手の `HandWeapon.r` と胴体の `Chest` を演出基盤の接続点に指定。新リグ用攻撃Clip、武器Prefab、刀身・被弾エフェクト、効果音は素材待ち。
- UnityのバッチPlay Modeで169項目成功。表示、PBR、姿勢と接地、移動・撃破、Unit・Cell・Noneスキル、ターン、視界・索敵、カメラ、UIを確認した。実入力、最終撃破からの結果保存とシーン遷移、ビルド、他シーンは未確認。[画面記録](../../../Docs/Screenshots/Ver5) ・ [検証条件と残作業](DEVELOPMENT_LOG.md#ver5最新アスターと共通リグの導入開発タスク05)
- 新機体を追加する場合は[モデルとPrefab](MECH_IMPORT_GUIDE.md)、[共通リグとアニメーション](HUMANOID_MECH_ANIMATION_GUIDE.md)を参照。


## Ver.6　アスターの近接攻撃演出（開発タスク06、2026-12-22）

- Battle_001の味方2機は、共通Animator ControllerのAttack状態とアスターのOverride Controllerで専用クリップを再生する。30本のGenericボーンパスが共通Idleと一致する。
- 機体別のOverridesで、`Blade.r` の発光する刀身、Tipの軌跡、相手側のHit Socketの発光と火花を指定。展開・収縮・軌跡・Impact Timeを演出データから、刀身の色・長さ・太さ・発光をPrefabから調整できる。共通SkillDataに射程2・EN40・威力100と簡易演出を保持する。
- Battle_001で射程1・2とも命中時のHP減少・火花・ダメージ表示の同期、EN消費、次ターンとIdle復帰を確認。視界外の敵には被弾エフェクトとダメージ数字が出ない。射程2では刀身と被弾点に見た目の間隔が残る。
- 効果音は未提供で設定欄のみ。制作者の実入力での確認、他ステージとビルド版は未確認。[演出調整](COMBAT_PRESENTATION_GUIDE.md) ・ [テスト結果](DEVELOPMENT_LOG.md) ・ [実行画面](../../../Docs/Screenshots/Ver6)


## Ver.7　武器装着と攻撃エフェクトの共通化（開発タスク07、2026-12-22）

- 武器PrefabのGrip Socketの位置・回転を機体のWeapon Socketに合わせる。空欄の場合はPrefabのルートを使う。接続点の各軸の倍率を生成時に補正し、武器・刀身・発光の寸法を保つ。
- 内蔵刀身、手持ちの柄と独立した刀身、武器の銃口エフェクト、武器なしの攻撃を共通の演出処理で扱う。武器・独立した刀身・攻撃エフェクトの表示区間を個別に設定できる。両方の刀身で同じ伸縮処理とTipの軌跡を使用する。
- アスターの既存Prefab・演出データで内蔵型の再生を確認。Battle_001で一時的な柄を使い、手持ち型、銃口の発光、Grip未指定時の挙動、視界外と素材欠落時の後処理を確認した。実際のライフルモデルや弾道演出は未実装。[制作手順](COMBAT_PRESENTATION_GUIDE.md) ・ [開発記録](DEVELOPMENT_LOG.md)


## Ver.7.1　接続点ごとのエフェクト発生方向の指定（開発タスク07.1、2026-12-22）

- 機体のBlade DirectionとEffect Direction、武器のEffect Directionで、発生元のローカル6方向から選べる。既定値は+Z。刀身Prefabを共有し、発生元ごとに別の軸を指定する。
- アスターの既存の内蔵刀身と独立したBlade Prefabの両方に適用する。軌跡は刀身とともに回転するTipに追従し、Gripは従来の手の装着点に合う。[Inspector操作](COMBAT_PRESENTATION_GUIDE.md)


## Ver.8　汎用移動・撃破エフェクト（開発タスク08、2026-12-23）

- Movement Effectsの各行でPrefab、ソケット、ソケット基準の6方向と位置補正、XYZ倍率、開始・停止時間を指定する。移動コマンド全体で同じエフェクトを使い、停止時に収束する。アスターには `ChestThruster` の+Yへ半透明の力場を設定。
- 撃破時は `MechExplosion` をソケットから生成する。視認できるアスターはDestroyの途中から、敵機は撃破時から再生する。爆発は発生位置で機体消滅後も再生し、寿命で破棄する。最後の撃破では勝敗を確定後に画面遷移を待機する。
- 調整箇所と検証範囲は[Inspector設定とPrefab追加](MOVEMENT_AND_DESTRUCTION_EFFECTS_GUIDE.md)および[開発記録](DEVELOPMENT_LOG.md)を参照。


## Ver.9　戦場ライティング（開発タスク09、2026-12-23）

- Battle_001の主光源、ソフトシャドウ、グラデーションの環境光、空だけを焼いたHDR反射をLightingとLightで設定する。アスターは既存のURP/Lit、Metallic/Smoothness、Normal、Emissionを使う。
- 戦闘カメラはシーン専用のVolume ProfileでNeutralトーンマッピング、控えめなBloom、色調とホワイトバランスを適用し、SMAAで輪郭を処理する。HUDと戦術マップはScreen Space - Overlayで描画する。
- 設定値の調整箇所と新マップへの複製手順は[戦場のライティング調整手順](BATTLE_LIGHTING_GUIDE.md)、比較画面と検証範囲は[開発記録](DEVELOPMENT_LOG.md)を参照。


## Ver.9.1　視界フィルターと機体照明（開発タスク09.1、2026-12-23）

- Battle_001のユニット用Point Lightは **Vision Terrain** のRendering Layerを持つ路面と建物を照らす。機体と装着武器はDefaultのまま、主光源や通常の演出用ライト、環境光と反射を受ける。
- 味方の既存視界で見えない四角セルの地表を、半透明のフィルターで表示する。移動中はセル到達ごと、ターン切り替えと視界更新時は既存の計算結果で更新する。敵ターンは直前の味方の視界を保持する。レーダーのみの情報は地表の表示に使わない。
- ライトとフィルターの調整や別マップへの適用は[ライティング調整手順](BATTLE_LIGHTING_GUIDE.md#視界用ライトと視界フィルター)を参照。


## Ver.11　ShellVeilの導入と複数兵装対応（開発タスク11）

- Battle_001の敵2機は [ShellVeil](../Prefabs/Units/ShellVeil.prefab)。既存AIと初期配置を使い、[UnitData](../Data/Units/UnitData/ShellVeil.asset) は旧敵の性能を仮採用。パイロットは [ShellVeilPilot](../Data/Units/PilotData/ShellVeilPilot.asset) のAssaultを使用。制作者が保存した [MaeveMP](../Data/Units/Skills/MaeveMP.asset) と [CombatKnife](../Data/Units/Skills/CombatKnife.asset) を機体別の演出に接続した。
- 同じ銃を両手に装着して右左交互に計6発。近接では右手に実体ナイフを装着する。専用の移動クリップと胸・脚の6基の推進演出を使用する。[複数装備の設定](COMBAT_PRESENTATION_GUIDE.md#shellveilと複数装備の設定)・[移動の調整](MOVEMENT_AND_DESTRUCTION_EFFECTS_GUIDE.md#shellveilの6口を調整する)
- 隔離Play Modeで56項目成功。AIの両技、EN・被弾回数、交互・同時、非表示時の生成制御、アスターの両武器、勝敗後のステージ選択復帰を確認。仮の発光・着弾素材、握りと機体サイズの最終判断、初任務の難易度調整が残る。[試験条件と実行画面](DEVELOPMENT_LOG.md#ver11開発タスク11shellveilの導入と複数兵装対応)

## Ver.12.1　キャラクター会話UIの基盤（開発タスク12.1）

- [BattleDialogue](../Prefabs/UI/BattleDialogue.prefab) の `XenoSteelDialoguePanel.Play(DialogueData)` で先頭の台詞を表示。会話枠を左クリックすると次の台詞へ進み、最終行へのクリックで閉じる。画像のない行は既存の文字幅を使う。
- [仮会話](../Data/Story/TealAndRay.asset) はティールとレイの2行。戦闘開始・ターン進行との連携は未実装。[データの作成・単体確認](DEVELOPMENT_LOG.md#ver121開発タスク121キャラクター会話uiの基盤)

## Ver.13　マップ制作環境の整備

- [Battle Grid](../Editor/BattleGridWindow.cs) で選択した空きセルの障害物を一括設定・解除できる。Sceneビューの色分けとUndo／Redoに対応。生成には既存のTBSF Grid Helperを空シーンで使用する。
- [戦闘マップ制作ガイド](BATTLE_MAP_GUIDE.md) に独立した3D地形と判定用グリッドの合わせ方、初期配置、勝敗・視界の設定を記載。隔離Edit Modeで一括変更・参照保護・Undoを確認。新マップの実機操作と通しプレイは未確認。


## Ver.13.1　Sceneビューからのマップ編集

- [Battle Grid](../Editor/BattleGridWindow.cs) でCell Managerを指定し「Sceneビューで編集」をオンにすると、非表示のSquareも直接選択できる。障害物・通行可能の両ブラシはクリックと連続ドラッグに対応し、ユニット参照のあるセルを保護する。
- 隔離Edit Modeで上面判定、複数選択、ブラシ、ドラッグ単位のUndo／Redoを確認。実際のSceneビューでの入力、枠の見え方、視点操作との併用は未確認。[操作と確認手順](BATTLE_MAP_GUIDE.md)

# 次の開発方針

[ROADMAPv2.md](ROADMAPv2.md)に従い、戦闘演出の実素材調整、ビジュアル、初任務の完成を優先する。プレイヤー情報・傍受ログを含む詳細な情報戦は一時保留。[旧戦闘V1計画](COMBAT_AND_INTEL_IMPLEMENTATION_PLAN.md)、通信コード、既存の仕様書は再開用に保存する。
