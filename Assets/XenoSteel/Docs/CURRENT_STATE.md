# 現在実装されている機能

> 調査基準: `XenoSteel/Scripts`、`XenoSteel/Data`、シーン・Prefabの構成を確認した結果。ROADMAPとGameDesign/FolderCompositionは方向性や予定の把握に使い、実装済み判定は現行コードとUnityアセットを基準にした。TBSF配下のExample/Tutorial/Sampleはゲーム機能として数えていない。

- TBSFのグリッド、ユニット、移動、入力、Ability/Behaviour Treeなどを基盤にした3D戦術戦闘。Battleシーンとユニット、セル、UI Prefabが存在する。
- 全ユニットを機動力の降順（同値はUnitID順）で並べ、1体ずつ行動させるラウンド制。死亡ユニットを順序から除き、ラウンドごとに順序を再構成する。
- ScriptableObjectによる機体、パイロット、Skill、AI Type、Stage、戦闘演出データ。機体のHP/EN/装甲/機動力/移動力/攻撃/地形適応/サイズ、索敵・レーダー・ステルス値を保持する。PilotDataはHP/EN/装甲/機動力倍率を持つが、現行の合算StatsではHP/EN/装甲/機動力のみ倍率反映。
- TBSF移動力への機体データ接続、ターン順・機体ステータス・ユニット情報・Skill選択・ターン終了・レーダーUI、ダメージポップアップ。
- Skillの対象種別はUnit/Cell/None、攻撃形状はCircle/Line、ユニット対象方式はSingle/AllInRange。Cell対象はAllInRangeのみで、選択セルを中心に`cellTargetRange`を適用する。LineのみWidthを使う。EN検証、対象算出、効果適用がある。
- 視界セル計算、敵味方の可視化、Fog/Light/Overlay、レーダー探知と精度、敵情報の確認済み/最終位置保持、戦術マップの味方・敵・最終確認マーカー。
- ステージ選択、StageDataによる次ステージ接続、PlayerPrefsによるステージクリア・解放状態、敵全滅/味方敗北条件と結果処理。
- 画面上の攻撃演出としてSimpleMotionとAnimatorトリガー再生の経路がある。専用Timeline/大規模な特別演出が完成した状態ではない。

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
4. Unit対象はCircle/LineとSingle/AllInRangeで敵を解決する。Cell対象は選択セルを中心とした円形範囲内の敵全員にSkill Effectsを実行する。None対象は対象なしのEffect Contextで実行する。各経路でENを検証・消費し、APを処理してターンを終了する。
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
- Timeline専用戦闘演出、Special演出、専用攻撃アニメ/カットインの一連の完成形、統一UIとバランス調整。
- Dialogue専用Scene、イベントデータ駆動の会話、戦闘前後遷移、StageFlowController。
- セルTriggerIDを起点にした戦闘中イベント、会話・増援・演出。
- ゲームデザインに列挙された調査地点、アイテム回収、任務目標の汎用システム。現行確認範囲では敵全滅/味方敗北が主な勝敗条件。

# 今後追加予定と思われる機能

GameDesignとROADMAPの記述から、パイロット能力、警戒/情報戦Effect、会話・イベント駆動のストーリー進行、編成と成長・永続セーブ、任務目標の拡張、戦闘演出/UIの強化が次の主要領域と考えられる。これは計画資料からの推定であり、現在の実装済み機能を意味しない。

# 技術的負債や問題点

- `XenoSteelTurnResolver.CreateTurnContext`はTurnOrderがnull/空、Indexが範囲外、対象要素がnullの場合にfallback playerと空Unit配列のContextを返す。空TurnOrder参照の既知問題はガード済み。
- AI移動Actionは`UnitData.skills`がnull/空だと早期終了するため、攻撃Skillを持たないユニットが探索・移動できない。攻撃能力と移動能力の前提が結合している。
- Cell SkillのEN不足発動、CellのTurnResolver null参照、Unit範囲攻撃の味方混入、Line幅の判定不一致、情報期限切れ未処理、空TurnOrder参照は修正済み。Unit AllInRangeは敵ユニットのみを対象とする。
- Unit対象の範囲攻撃では対象ごとに攻撃コマンド・演出を実行し、ENを対象処理前に一度消費する。対象のStats欠落などで一部対象がスキップされた場合でも消費済みENは戻らず、複数対象処理の部分適用・コスト仕様は明示的な設計確認余地がある。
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


# 次の開発方針

現行コード、戦闘V1の範囲、実装依存順は[COMBAT_AND_INTEL_IMPLEMENTATION_PLAN.md](COMBAT_AND_INTEL_IMPLEMENTATION_PLAN.md)を参照する。PilotDataのAI Typeと敵側Visual/Radar情報packetは実装済み。次工程はプレイヤー向け情報/傍受ログ。旧ROADMAPにあるHitAndRun/Commanderの細かな重み付け案は、現時点の確定仕様ではない。
