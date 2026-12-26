# XenoSteel ROADMAP v2

この文書は今後の開発順だけを扱う。旧[ROADMAP.md](ROADMAP.md)はこれまでの開発記録・仕様案として残し、今後の優先順位は本書を基準にする。現在の実装内容は[CURRENT_STATE.md](CURRENT_STATE.md)、敵AI・戦闘V1の具体仕様は[COMBAT_AND_INTEL_IMPLEMENTATION_PLAN.md](COMBAT_AND_INTEL_IMPLEMENTATION_PLAN.md)を参照する。

## 現在の優先順位（2026-12-25 改訂）

1. **戦闘演出基盤（Ver.1・タスク01実装済み）**　Battle_001で通常攻撃を1発動につき1回再生する。機体別の差し替え、武器・発生点・効果音、命中時のEffect実行、視界と入力の保護を実装。[開発記録と検証結果](DEVELOPMENT_LOG.md)と[制作手順と実画面での確認項目](COMBAT_PRESENTATION_GUIDE.md)を参照する。
2. **戦闘UI刷新（Ver.2・タスク02実装済み）**　Battle_001の操作機情報、4行のスキル、索敵図、Radarと行動終了、初期非表示の会話Prefabを整備。バッチPlay Modeで63項目成功。制作者がUnity上で移動、スキル使用、ターン終了を確認済み。
3. **日本語UIとカメラ中央寄せ（Ver.3・タスク03実装済み）**　日本語フォールバック、操作表示とスキル名、初回を含む味方ターンのカメラ移動を実装。制作者が日本語表示と中央寄せを確認済み。
4. **戦場マーカーと範囲表示（Ver.4・タスク04実装済み）**　機体の四隅と半透明のセル表示をVer.2の配色に統一。Battle_001で表示と既存判定の一致、切替と解除、敵の表示制限を確認。[画面記録](../../../Docs/Screenshots/Ver4)と[検証条件・調整手順](DEVELOPMENT_LOG.md)を参照する。
5. **最新アスターと共通リグ（Ver.5・タスク05）**　Battle_001の味方2機に制作済みのアスターを接続。URP/Litと共通GenericリグでIdle・Move・Destroyを使用する。[機体導入手順](MECH_IMPORT_GUIDE.md)と[共通リグ運用手順](HUMANOID_MECH_ANIMATION_GUIDE.md)を参照。
6. **アスターの近接攻撃演出（Ver.6・タスク06）**　専用クリップ、右腕の刀身、軌跡、被弾をBattle_001に接続。共通スキルの機体別演出設定と、効果音を後から登録できる構成を用意。[調整手順](COMBAT_PRESENTATION_GUIDE.md)と[検証結果](DEVELOPMENT_LOG.md)を参照。
7. **武器装着と攻撃エフェクトの共通化（Ver.7・タスク07）**　武器Prefabの握り・発生点を使い、内蔵型、手持ち型、銃口などの発光を同じ演出処理で接続。刀身Prefabと武器Prefabを個別に指定する。[制作と設定手順](COMBAT_PRESENTATION_GUIDE.md)と[検証結果](DEVELOPMENT_LOG.md)を参照。
   - **接続点の発生方向（Ver.7.1・タスク07.1）**　機体のBlade SocketとEffect Socket、武器のEffect Socketごとにローカル6方向を指定できる。
8. **移動・撃破エフェクト（Ver.8・タスク08）**　機体Prefabごとの発生点を使う移動演出と、機体消滅後も短時間残る撃破演出を実装。アスターには力場型を割り当て、バーニア型は汎用Prefabとして用意。[設定手順](MOVEMENT_AND_DESTRUCTION_EFFECTS_GUIDE.md)と[検証結果](DEVELOPMENT_LOG.md)を参照。
9. **戦場ライティング（Ver.9・タスク09）**　Battle_001に斜光とソフトシャドウ、グラデーション環境光、空の反射、シーン専用のVolumeを設定。別マップでも標準のLight・Lighting・Volumeから調整できる。[戦場のライティング調整手順](BATTLE_LIGHTING_GUIDE.md)と[開発記録](DEVELOPMENT_LOG.md)を参照。
   - **視界フィルターと機体照明（Ver.9.1・タスク09.1）**　視界用ライトを地形・建物へ限定し、操作中の味方の視界外を半透明のセル表示で示す。ライトとフィルターは個別に調整できる。[Inspectorの設定と新マップへの適用](BATTLE_LIGHTING_GUIDE.md#視界用ライトと視界フィルター)
10. **汎用射撃演出と複数攻撃モーション（Ver.10・タスク10）**　共通Attack Slotでスキルごとのクリップを切り替え、Beam・Projectile・連射を既存戦闘経路に接続。実用例はアスターのBNライフル。[設定手順](COMBAT_PRESENTATION_GUIDE.md#射撃兵装を追加する)と[開発記録](DEVELOPMENT_LOG.md)を参照。
    - **攻撃演出中の機体方向（Ver.10.1・タスク10.1）**　選択した視認対象またはセルの水平角へ外観を一時的に回転させる。SimpleMotionにも同じ方向を使用する。[確認手順](COMBAT_PRESENTATION_GUIDE.md#攻撃演出中の向きを確認する)
11. **ShellVeilと複数兵装（Ver.11・タスク11）**　Battle_001に敵2機を配置。左右の交互連射、右手の実体ナイフ、専用Moveと推進6基を接続した。AIと勝敗遷移を隔離Play Modeで確認。機体性能と弾・発光素材は暫定。[装着と発射の設定](COMBAT_PRESENTATION_GUIDE.md#shellveilと複数装備の設定)・[検証記録](DEVELOPMENT_LOG.md#ver11開発タスク11shellveilの導入と複数兵装対応)
12. **初任務の完成**　出撃から勝敗・ステージ遷移までを通して遊び、敵配置、難易度、演出テンポを調整する。
    - **キャラクター会話UIの基盤（Ver.12.1・タスク12.1）**　Ver.2の会話Prefabで話者・台詞・任意画像をデータ順に再生。戦闘開始・ターン進行との連携は次の候補。[単体確認と設定手順](DEVELOPMENT_LOG.md#ver121開発タスク121キャラクター会話uiの基盤)
    - **マップ制作環境（Ver.13／13.1）**　セル生成手順と障害物の一括編集を整備。Sceneビューで非表示セルを直接選択し、ブラシで連続編集できる。実画面での操作、初任務用地形との位置合わせと実戦確認が残る。[戦闘マップ制作ガイド](BATTLE_MAP_GUIDE.md)

通信傍受・妨害や詳細な情報戦、警戒は保留。既存の視界・Radar・AI判断は維持する。通信コード、CSV、仕様書、旧工程は再開時の資料として保存する。以下の旧工程番号や依頼文は現在の着手順を示さない。

### タスク01着手時の実装確認（更新前の状態）

Battle_001はPlayer1 UnitとEnemy Unitを各2体使用する。Unit範囲攻撃は対象ごとに演出とCommandを呼び、Cell/Noneは演出を通らない。敵Prefabには演出コンポーネントがあるがAbilityの参照が空。アスターの攻撃ClipにはEventがなく、既存のOnAttackTimingはログのみ。TBSFのHumanExecuteAbilityはCommandの完了を待たず、後処理で選択状態を戻す。これらを考慮して発動単位で入力と効果時刻を管理する。

---

## 旧計画の履歴

### 開発方針

- 通信システムを先に単独で作るのではなく、敵AIの行動と情報パケットを成立させてからプレイヤー向けログへつなぐ。
- 現行の戦闘、ターン順、Skill/Effect、視界、Radar領域表示を基盤として使う。
- 敵AIの性格はpilotに割り当てる少数の行動タイプで表す。タイプごとの大量の重みや独自スコア式を増やさない。
- 旧ROADMAPの未完了チェック項目は再評価前の案を含む。そこに書かれているだけで現行の実装要件とはみなさない。

## 現在の基盤（完了済み）

- 機動力順のユニットターン、移動、Skill/Effect実行、勝敗・ステージ遷移。
- 全ユニットターン開始時の視界/Radar走査。
- 陣営ごとの情報Managerと、対象を識別しない敵側Radar領域packetの保持。
- 敵AIのVisual/Radar/LastKnownを分けた移動判断と、Visual確認情報に基づく攻撃候補選択。
- PilotDataから参照するAI行動タイプ、移動/攻撃Action、敵側Visual/Radar情報packet、試作通信ManagerとCSV台詞ローダー。

この基盤の存在は、敵間パケット連携、傍受ログまで完成したことを意味しない。

## 戦闘V1 開発工程

### 1. Pilot別AI行動タイプ

**状態: 実装済み**

PilotDataから以下の3タイプを選択でき、既存Behaviour Tree/Actionへ接続済み。

- **Recon（哨戒・偵察）**: 未観測セルを優先して探索/接近移動する。共通の攻撃Actionにも参加し、条件を満たすスキルを使う。既存の全ユニットセンサー走査が敵共有情報を更新する。専用イベントパケットは工程2で追加する。
- **Sniper（待ち伏せ・狙撃）**: 現在の実装では移動せず、Visualで確認した攻撃可能対象を攻撃する。これは最終仕様ではない。警戒実装時に通常移動を許可し、3タイプ中で最も警戒を選びやすくする。
- **Assault（突撃・エース）**: Visual確認対象へ攻撃可能なら攻撃し、そうでなければ接近する。

一般敵の攻撃Actionは使用可能なUnit対象のDamage Skillを予測ダメージで比較し、最良Skillを70%で選択する。別の有効Skillがあれば残り30%をそれらへ均等配分する。強敵/ネームド用の評価基準は専用ActionNodeとして別工程で追加できる。

Inspectorでpilotにタイプを割り当てられる。動作確認はUnity Editor上で実施する。

### 2. 敵側情報パケット共有

**状態: 実装済み**

Visual接触は対象と確認座標を持つ`TARGET_FOUND` packet、Radar接触は対象参照を持たない領域/精度packetとして敵共有Managerに記録し、後続AIの移動Actionが最新packetを参照する。同一Radar領域/精度の再走査は同じpacketを更新する。Visual情報とRadar領域は3ラウンド更新がなければ期限切れとする。匿名Radar領域は対象撃破時に個別削除せず期限切れさせる。

完了条件: 一体が得たVisual/Radar情報を別の敵AIが利用でき、Radar packetから探知対象のID/正確な位置を知ることがなく、期限切れ情報を使わない。

### 3. プレイヤー情報ログ・傍受表示

**状態: 仕様書・実装プロンプト準備済み。実装未着手**

味方ユニットごとの情報差分を記録し、プレイヤー向けログUIへ表示する。敵パケットは傍受成功後だけログに出す。CSV/PilotDataの台詞経路を一本化し、Battleシーンへ配線する。

完了条件: 変化しない味方情報は繰り返し表示されず、非視認情報から正確な座標が漏れず、未傍受の敵通信がプレイヤー側に現れない。敵ターン中はログUIを更新しない。

注意: 傍受成功の発動条件は現在未確定。既存の成立処理がなければ成功イベントの受け口までを作り、射程・確率・コスト・専用ボタン等を独自に決めない。

### 4. 戦闘V1統合確認

**状態: 未着手（前工程完了後）**

全Battleシーン、再戦初期化、敵味方の情報境界、Radar表示、ログ表示を通して確認する。各工程のUnity Editor手動確認項目は[COMBAT_AND_INTEL_IMPLEMENTATION_PLAN.md](COMBAT_AND_INTEL_IMPLEMENTATION_PLAN.md)と実装プロンプトに従う。

## 戦闘V1以降

以下は戦闘V1の完了条件に含めず、個別仕様を決めてから優先順位をつける。

1. **警戒/オーバーウォッチ**: 専用UI、反応イベント、使用Skill、射程、回数、解除、AP/ターン終了を先に確定する。実装時にSniperの移動抑制を外し、通常移動を許しながら3タイプで最も警戒を選びやすくする。
2. **ジャミング/通信妨害**: 発信、送達、読み取りのどこを遮断するか、範囲・持続・解除を定義する。
3. **追加AIタイプと分隊行動**: Support/Commander、救援要請、挟撃を実際のAIが実行できる単位で追加する。
4. **出撃準備・進行メタゲーム**: 母艦ハブ、惑星/スポット選択、4機編成と自由配置。
5. **成長・永続化**: 経験値、レベル、Skill解放、編成/機体状態のセーブ。
6. **任務・演出拡張**: 天候による視界、調査/回収目標、増援/砲撃、会話イベント、専用演出。

## 実装依頼の入口

- **戦闘V1のAI・情報共有・ログをまとめて実装する:** [COMBAT_AND_INTEL_IMPLEMENTATION_PROMPT.md](COMBAT_AND_INTEL_IMPLEMENTATION_PROMPT.md)
- **ログ機能だけを実装する:** [COMMUNICATION_LOG_IMPLEMENTATION_PROMPT.md](COMMUNICATION_LOG_IMPLEMENTATION_PROMPT.md)。ただし、AIタイプと敵パケット共有の先行工程が未完了なら先に完了させる。
- **仕様詳細と工程ゲート:** [COMBAT_AND_INTEL_IMPLEMENTATION_PLAN.md](COMBAT_AND_INTEL_IMPLEMENTATION_PLAN.md)

## 変更範囲の共通ルール

- ゲーム実装は`Assets/XenoSteel`内で行い、TBSF/TBSFrameworkは参照のみとする。
- Example/Tutorial/Sampleは実ゲーム機能に数えない。
- 現状文書より現行コードとUnityアセットを優先し、差異があれば実装前に記録する。
