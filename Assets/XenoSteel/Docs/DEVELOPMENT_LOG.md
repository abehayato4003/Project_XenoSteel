# 残光のスペギル（Project_XenoSteel）開発記録

実装タスクごとの変更と検証結果を時系列で追記する。引き継ぎ時には[開発ルール](../../../AGENTS.md)、[現在の実装状態](CURRENT_STATE.md)、[ゲーム設計](GameDesign.md)、[開発計画](ROADMAPv2.md)も参照する。

## Ver.1　戦闘演出基盤の整備（開発タスク01）

- **実装日**　2026-12-21
- **実装コミット**　`f4ed336e77badf4b358d476dda91851e8dcbe359`（`ver1`）
- **環境**　Unity 6000.0.41f1、URP、TBSF
- **基準シーン**　[Battle_001.unity](../Scenes/Battle/Battle_001.unity)
- **進捗**　マップ上の通常戦闘の演出基盤を実装済み。本番素材の制作・配線、画面と音の最終調整は未完了。

### 開発目的

同じスキル性能を共有する機体に、異なる攻撃モーションや武器、エフェクト、効果音を割り当てられるようにする。機体を追加するたびにC#を変更せず、制作者がBlenderとUnityで素材と設定を追加できる構成にする。

### 実装内容

- `XenoSteelAttackPresentation` の `Overrides` で、SkillDataの参照ごとに機体専用の演出を設定する。専用設定が空なら `SkillData.presentation` を使用し、両方とも空なら即時に効果を適用する。
- NormalMotionはAnimatorのBase Layerにある指定Clipの正規化時間、SimpleMotionは往復時間の進行率を使う。武器の表示・非表示、攻撃エフェクトの生成・停止、効果音、命中時の被弾表示を設定できる。接続点には機体や武器のTransformを使い、終了時に生成物を破棄する。
- プレイヤーと敵AIの発動処理を共通化した。演出中は盤面入力、スキル切り替え、手動Radar、ターン終了を遮断する。敵ターンのキャンセル時に同じ処理を二重に解放する問題も修正した。
- アスターの攻撃後は同じ待機Stateへ戻る。Battle_001で未接続だった3機のダメージ表示用Canvasと味方1機の情報Managerを配線した。

### 変更した主要ファイル

下表のパスは `Assets/XenoSteel/` を基準とする。

| 役割 | ファイル |
| --- | --- |
| 演出データとアスターの設定 | [Data/Units/XenoSteelCombatPresentationData.cs](../Data/Units/XenoSteelCombatPresentationData.cs)、[Data/Units/PresentationData/BeamSaber.asset](../Data/Units/PresentationData/BeamSaber.asset)、[Prefabs/Units/Mechs/AsterController.controller](../Prefabs/Units/Mechs/AsterController.controller) |
| 発動と演出 | [Scripts/Combat/XenoSteelAttackAbility.cs](../Scripts/Combat/XenoSteelAttackAbility.cs)、[XenoSteelAttackCommand.cs](../Scripts/Combat/XenoSteelAttackCommand.cs)、[XenoSteelAttackPresentation.cs](../Scripts/Combat/XenoSteelAttackPresentation.cs)、[XenoSteelWeaponSocket.cs](../Scripts/Combat/XenoSteelWeaponSocket.cs) |
| 被弾と視界 | [Scripts/Combat/Effects/XenoSteelDamageEffect.cs](../Scripts/Combat/Effects/XenoSteelDamageEffect.cs)、[Scripts/Combat/UI/XenoSteelDamagePopupReceiver.cs](../Scripts/Combat/UI/XenoSteelDamagePopupReceiver.cs)、[Scripts/Infomation/XenoSteelUnitVisibility.cs](../Scripts/Infomation/XenoSteelUnitVisibility.cs) |
| 敵AIと入力 | [Scripts/AI/XenoSteelAIAttackActionNode.cs](../Scripts/AI/XenoSteelAIAttackActionNode.cs)、[XenoSteelAIPlayer.cs](../Scripts/AI/XenoSteelAIPlayer.cs)、[Scripts/Ability/XenoSteelRadarAbility.cs](../Scripts/Ability/XenoSteelRadarAbility.cs)、[Scripts/Units/XenoSteelSkillSelectionUI.cs](../Scripts/Units/XenoSteelSkillSelectionUI.cs) |
| シーンと資料 | [Scenes/Battle/Battle_001.unity](../Scenes/Battle/Battle_001.unity)、[制作手順書](COMBAT_PRESENTATION_GUIDE.md)、[CURRENT_STATE.md](CURRENT_STATE.md)、[ROADMAPv2.md](ROADMAPv2.md) |

### 仕様上の変更点

- Unit範囲攻撃では、従来は対象ごとに呼んでいた攻撃モーションとAP用Commandを発動ごとに1回にまとめた。EN消費は1回。対象ごとに既存のEffect一式を適用する。
- CellとNoneも同じ演出経路を通る。空のCellではセルのみのContext、Noneでは対象なしのContextで各1回実行する。敵AIが自律選択する候補は従来どおりUnit対象のダメージスキルに限る。
- 命中時刻は演出データの `Impact Time` に一本化した。Animation Eventから効果は呼ばない。ClipやTriggerの不足、早期終了時にも未適用の効果を1回実行する。
- 非表示の攻撃元の演出・音と、非表示の対象の被弾エフェクト・ダメージ数字を抑制する。範囲内の対象判定やダメージ計算式は維持した。

### 実施したテストと結果

Ver.1実装時にBattle_001の一時コピーをUnityのヘッドレス環境でPlay Mode実行し、最終実行の**25件のチェックが成功**した。テスト用に敵位置とHPを調整し、範囲版スキル、仮Prefab、音声を使用した。一時的なテスト設定は本編に保存していない。

| 確認済みの項目 | 結果 |
| --- | --- |
| アスターの既存ビームサーベル | 約0.833秒のClipでImpact Timeを0.5に設定。進行率約0.502で無装甲の敵に100ダメージ。EN40の消費、AP用Command、被攻撃通知、ターン移行は各1回。 |
| 入力とコスト | 発動中の再入力、ターン終了、手動Radarを抑制。EN不足時は発動しなかった。 |
| Unit範囲攻撃と視界 | 敵2体に各1回命中し、モーションとCommandは各1回。片方を視界外に配置して視界を再計算した場合、追加のダメージ数字は1個。非表示の攻撃元の演出も抑制。 |
| Cell・Noneと設定不足 | 演出なしのCellAttackとRadar_Testが動作。Radarは範囲10、精度4で実行。演出ありの空CellとNoneでは各Contextを1回処理。Trigger誤記時も進行。 |
| 機体別演出と仮素材 | 0.6秒のSimpleMotionで指定した進行率0.65付近、約0.39秒で命中。武器・刀身の表示と停止、音源生成、視認対象のみの被弾表示、終了後の破棄を確認。 |
| AI、ターン、勝利 | 敵AIの攻撃と次ラウンドへの進行を確認。敵2体の同時撃破では勝利通知が1回発生し、追加のターン移行はなかった。 |

**未確認**　本番素材の見た目・聞こえ方、実画面での遮蔽・Radar・最終確認位置表示、実機入力による連打、敗北時の挙動、進行保存とステージ選択への遷移。勝利通知のテストでは保存と遷移を避けるため、結果ハンドラーを一時的に無効化した。

### 既知の問題

- Battle_001の `BattleCanvas/SkillDetailPanel` に既存のMissing Scriptがある。参照先の特定と復旧は未対応。
- キーボードのないバッチ環境ではTBSFの `GUIController.Update` が `Keyboard.current` の参照で例外を出した。最終テストではシーン読み込み前に検証用の仮想キーボードを追加した。TBSFのコードは変更していない。

### 制作者が行う手動作業

1. Blenderでグリップを原点にしたサーベルの柄を作成し、手の握り位置、刀身の起点、被弾位置をボーンやEmptyで用意する。Unity側の空GameObjectでも接続点を設定できる。
2. Unityで武器Prefab、URP用の刀身・軌跡・火花、起動・振り・命中の音声を用意する。機体のWeapon Socket、Effect Socket、Hit Socketと、武器のXenoSteelWeaponSocketを配線する。
3. アスターの `AttackTrigger` と既存Clipを使い、実際の接触に合わせてImpact Timeを調整する。Battle_001で上記の未確認項目を確認する。具体的な設定値と操作手順は[戦闘演出の制作手順](COMBAT_PRESENTATION_GUIDE.md)を参照する。

### 次の開発候補

アスターの実素材を使った演出調整、敵機での共通スキルの再利用確認、初任務の通しプレイと難易度・テンポの調整。通信傍受・通信妨害は保留。次のタスクは制作者の指示を受けて開始する。
