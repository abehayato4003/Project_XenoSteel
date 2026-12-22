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

## Ver.2　戦闘UI刷新（開発タスク02）

- **実装日**　2026-12-21
- **対象**　Unity 6000.0.41f1、URP、TBSF、[Battle_001.unity](../Scenes/Battle/Battle_001.unity)
- **開発目的**　制作者指定の配色と配置で戦闘情報を整理し、スキル行と会話表示を再利用できるようにする。

### 実装内容と仕様上の変更点

- BattleCanvasとTacticalMapCanvasのCanvasScalerはともにScale With Screen Size、基準800×600、幅合わせ（Match 0）を維持。1920×1080では1単位が2.4px、1280×720では1.6px。外周10単位。パネルは #20201E、文字とHPは #EEE7D4、枠は #686760、ENは #6C929E、選択線は #E7A11C。
- 左上のReadoutはUnitDataとPilotData、Unit.Healthと合算Statsから更新。ATK・DEFとUnitIconは非表示で参照を保持。敵ターン中は親を残し、Readoutとスキル一覧を隠す。別機体のホバー情報は索敵図と操作ボタンの間に収めた。
- 右下の4行は共通Prefab。旧IconButton/Iconなどの階層名検索と拡大処理を廃止し、各部品をInspector参照に変更。ホバーは枠色、選択は左端の琥珀線、未装備・EN不足・AP不足・発動中は減光で区別。再クリックで解除し、NoneのOKは選択中の行だけに表示する。手動RadarとEnd Turnは一覧の上。既存の入力禁止に合わせてボタンも無効化する。
- 右上のミニマップは既存のセル・障害物・マーカー・精度・LastKnownを使用。縮小率0.68を中央寄せに反映し、全体図の移動量とズーム中心も縮尺に合わせた。装飾、マップの描画部分、ダメージ数字は入力を通す。ミニマップ本体と全体図のInputBlocker、操作ボタンは入力を受ける。
- 左下のBattleDialogueは初期非表示。ShowとHideだけを用意した。Battle_001の非表示の旧SkillDetailPanelに残っていたMissing Scriptは、参照フィールドのない欠落コンポーネントだけを除去。旧パネル自体は保持した。
- 戦闘判定、ダメージ計算、視界、AI、敵情報共有、通信関連、TBSF本体は変更していない。警戒、会話イベント制御、傍受、妨害は対象外。

### 変更した主要ファイル

パスの基準は `Assets/XenoSteel/`。

| 対象 | ファイル |
| --- | --- |
| 配置とPrefab | [Scenes/Battle/Battle_001.unity](../Scenes/Battle/Battle_001.unity)、[BattleSkillRow.prefab](../Prefabs/UI/BattleSkillRow.prefab)、[BattleDialogue.prefab](../Prefabs/UI/BattleDialogue.prefab)、[DamagePopup.prefab](../Prefabs/UI/DamagePopup.prefab) |
| 表示と入力 | [XenoSteelStatusUI.cs](../Scripts/UI/XenoSteelStatusUI.cs)、[XenoSteelUnitInfoUI.cs](../Scripts/UI/XenoSteelUnitInfoUI.cs)、[XenoSteelSkillSelectionUI.cs](../Scripts/Units/XenoSteelSkillSelectionUI.cs)、[XenoSteelSkillRow.cs](../Scripts/UI/XenoSteelSkillRow.cs)（旧XenoSteelSkillSlotPointerを置換）、[XenoSteelDialoguePanel.cs](../Scripts/UI/XenoSteelDialoguePanel.cs) |
| 操作・索敵図 | [XenoSteelEndTurnUI.cs](../Scripts/UI/XenoSteelEndTurnUI.cs)、[XenoSteelRadarUI.cs](../Scripts/Infomation/XenoSteelRadarUI.cs)、[XenoSteelTacticalMap.cs](../Scripts/Map/XenoSteelTacticalMap.cs) |
| 開発資料 | [CURRENT_STATE.md](CURRENT_STATE.md)、[ROADMAPv2.md](ROADMAPv2.md)、本記録 |

### 実施したテストと結果

Unityの別プロジェクトにコピーしてバッチPlay Modeで実行。コミット対象と、作業前からの未コミット差分を反映したローカル版で、各63項目成功、失敗0件。入力は検証用の仮想キーボード・マウスを補い、EventSystemのRaycastAllでボタン中央の対象を確認してPointerClickを送信。盤面はUnit・Cellのクリックイベントを呼んだ。

| 確認条件 | 結果 |
| --- | --- |
| 画面配置 | Overlayでの操作試験はバッチ既定の640×480。解像度別の描画時だけ両Canvasを検証用カメラに接続し、盤面込みと会話・None確認表示時をRenderTextureで確認。1920×1080で機体480×150、索敵図310角、一覧500×218、会話620×100、余白24。1280×720で余白16、倍率は前者の2/3。外枠の重なり・画面外への逸脱なし。4行の高さと間隔、画面端のホバー情報も確認。 |
| データと入力 | 味方2機目に機体名と4枠目を変えた一時データを割り当て、切替を確認。HPを100減らしてENを5にするとゲージが追従し全行が無効。回復後の選択、空き枠、ホバー、選択解除、NoneからCellへの変更、会話の初期非表示と試験文字列の表示を確認。 |
| 発動とターン | Radar_Testは選択だけでは消費せずOKでEN50消費。CellAttackは空きセルでEN50消費。敵ターンの制限と次ラウンドへの復帰を確認。敵の現在セルを射程内、HPを600に設定し、BeamSaberでHP500、使用者EN450→410。演出中の再入力・Radar・行動終了を遮断し、次機のEnd Turnで敵へ移行。 |
| 索敵図 | セル数、味方2機、操作機の中央寄せ、手動Radar使用後の無効化、全体図の開閉を確認。試験情報でVisualからLastKnownへの画像変更、Radar精度2と5で領域直径180と60（Content内の単位）、全体図への反映を確認。 |

試験用スクリプト、変更したHP・EN・敵位置・機体データ・探知情報、仮の会話文は本編に保存していない。新規の仮画像は使用せず、既存SkillDataのアイコンとLiberationSans SDFを使用。勝敗後の進行保存・シーン遷移は試験中に結果ハンドラーを無効化して除外した。

### 既知の問題・未確認

- 日本語対応のTMPフォントは未同梱。現行英字表示で確認した。長文は枠内で縮小・省略する。会話のページ送りは未実装。
- 実マウスでの連打、ドラッグ・ホイール、自然な視界変化による索敵情報の遷移、他のシーン、ビルド版は未確認。スキル一覧は先頭4枠のみ。旧テンプレートへの移植は行っていない。
- 作業前のローカル変更にあった3機のdamageCanvasと味方1機のinformationManagerの参照解除、ゲージFillのアンカー変更はコミットから除外した。両Canvasは制作者の指定で表示に戻した。ダメージ数字の表示は今回の63項目に含まない。

### 制作者が行う手動作業

1. UnityでBattle_001を開き直し、Gameビューを1920×1080、1280×720に切り替える。BattleCanvas/CurrentUnitPanel/ReadoutのTMP・Slider・Fill、RaderPanel/RaderButton（既存の綴り）、EndTurnButton、TacticalMapCanvas/TacticalMap/MiniMapPanelのRectTransformとImageを調整する。1920px基準の寸法を2.4で割って入力する。
2. Prefabs/UI/BattleSkillRowのXenoSteelSkillRowで通常枠色、ホバー色、無効時の透明度を調整。SelectionのImageで選択線を変更する。スキル画像はData/Units/Skillsの各SkillDataのIconへ設定。行の順番はBattleCanvas/SkillSelectPanelのRowsと機体のSkillsを確認する。
3. 日本語が必要になった時点で、利用許諾を確認した日本語フォントからTMP Font Assetを作成する。対象文字を収録するかDynamicに設定し、BattleDialogueのSpeaker・Body、BattleSkillRowのSkillName・Cost・確認文、シーンのReadout・UnitInfoPanel・各ボタンのTMPのFont Assetに指定する。会話Prefabを一時表示して日本語の欠字・改行を確認し、初期非表示に戻す。
4. 実マウスで各スキルの選択とキャンセル、None確定、演出中の連打、手動Radar、End Turn、ミニマップ→全体図→ドラッグ・ズーム→Xを試す。ローカルでダメージ数字が出ない場合は各機のXenoSteelDamagePopupReceiverのDamage CanvasにBattleCanvas/DamagePopupCanvasが割り当てられているか確認する。Blender作業は不要。

### 次の開発候補

制作者による実画面での確認、アスターの武器・斬撃・被弾・効果音の実素材調整、初任務の通しプレイ。今回の作業はタスク02まで。

## Ver.3　日本語UI対応とターン開始時のカメラ中央寄せ（開発タスク03）

- **実装日**　2026-12-22
- **開発目的**　Battle_001の英数字とレイアウトを維持しながら日本語を表示し、味方の行動開始時に操作機を見つけやすくする。
- **開始時点**　Ver.2は制作者がUnity上で移動、スキル使用、ターン終了を確認済み。日本語のOTFとTMP Font Assetは制作者が追加し、TMP SettingsのFallback Font Assetsに登録済みだった。

### 実装内容・仕様上の変更点

- 主書体はLiberationSans SDF。日本語はNoto Sans CJK JP RegularのDynamic SDF（2048角、Multi Atlas有効）を参照。OTF、SDF、Fallback参照、フォントの著作権表示とOFL 1.1を同梱した。機体名、パイロット名、HP・EN、配色、配置は維持。
- 手動Radarを「レーダー」、End Turnを「行動終了」、NoneのOKを「実行」に変更。スキルは下表のskillNameだけを変更。ファイル名、m_Name、GUID、アイコン、消費EN、効果、演出は維持した。

| Data/Units/Skills 内のアセット | 変更前 | 表示名 |
| --- | --- | --- |
| Aster_BeamSaber.asset | BeamSaber | ビームサーベル |
| Radar_Test.asset | Radar | レーダー |
| CellAttack.asset | CellSkill | 範囲攻撃 |
| Skill_TestMelee.asset | TestMelee | 近接攻撃 |
| Skill_TestRange.asset | BeanShot | 射撃 |

- XenoSteelTurnResolverのResolveStartとResolveTurnはいずれも操作機1体のTurnContextを返す。Main CameraのSRPGCameraControllerがOnEnableでUnityGridController.TurnStartedを購読し、初回のStartより先に準備する。プレイヤーと機体のPlayerNumberがともに0で、有効な生存機だけを対象にする。
- 注視点は開始時の機体座標にFocus Heightを加えた1点。カメラの前方向を逆にたどり、現在のカメラ高度と交わる位置へSmoothDampで移動する。角度・高さ・視野角を変えず、機体移動には追従しない。開始時の高さ4.69は手動の下限5より低いため、中央寄せのための高さ補正は行わない。
- マップ端では手動のXZ制限外にも中央寄せできる。手動操作は既存範囲を維持し、既に範囲外の軸は内側にだけ戻せる。次ターンでは直前の速度と目標を破棄し、敵には寄せない。手動ドラッグ・ズーム、撃破、スキル実行で中央寄せを中断。UI上からのドラッグとホイールを盤面に渡さず、全体図表示中は盤面カメラを停止する。
- ターン順、AI、ダメージ・視界判定、TBSF、通信・警戒は変更していない。多言語切替や会話イベント制御は対象外。

### 変更した主要ファイル

- [Battle_001.unity](../Scenes/Battle/Battle_001.unity)、[CameraController.cs](../Scripts/Core/CameraController.cs)、[BattleSkillRow.prefab](../Prefabs/UI/BattleSkillRow.prefab)、[Skillsの5件](../Data/Units/Skills/)
- [TMP Settings.asset](../../TextMesh%20Pro/Resources/TMP%20Settings.asset)、[Art/UI/Fonts](../Art/UI/Fonts/)のフォント、SDF、OFL.txtと関連する.meta
- [CURRENT_STATE.md](CURRENT_STATE.md)、[ROADMAPv2.md](ROADMAPv2.md)、本記録

### 実施したテストと結果

Unity 6000.0.41f1、URP、Battle_001の一時コピーでバッチPlay Modeを実行。コミット予定版と作業開始前の差分を含むローカル版で**各101項目成功、失敗0件**。検証用に時間刻みを1/60秒に固定した。

| 条件 | 確認結果 |
| --- | --- |
| 日本語表示 | TMPの文字情報から表示字形と使用フォントを検査。操作ボタン、全5スキル名、会話の話者と2行の本文はNoto、ASTER・HP・EN・数値はLiberationSansを使用。検査文字列に欠字なし。 |
| 表示領域 | 1920×1080と1280×720のRenderTextureに盤面とUIを描画。別途会話欄とNone確認を同時表示。「長距離広域高精度索敵レーダー」は自動縮小で全文が収まり、「実行」やENと重ならなかった。2回繰り返した文字列は枠内で省略。 |
| 初回・遠方・マップ端 | 初回の機体座標(2.5, 0, 2.5)、味方2機目を一時配置した(20.5, 0, 17.5)、端の試験座標(-0.5, 0, -2.5)で注視点のViewport座標は(0.500000, 0.500000)。遠方への移動は初フレーム約0.095単位。端でのカメラXZは約(-1.8382, -3.8382)。高さ4.69、回転、視野角60度を維持。 |
| 切替・入力 | 敵2機の行動中に自動移動なし。連続切替、中央寄せ無効、対象なし、HP0、全体図での一時停止と復帰、手動制限、ドラッグによる中断を確認。ズーム後の高さ約6.009を維持し、Focus Heightを0.3に変えた場合も中央に収まった。 |
| 戦闘の回帰 | ユニットとセルのクリックで(2, 2)から(0, 1)へ移動し、カメラが追従しないことを確認。Unit・Cell・None、選択解除・発動確認、演出中の入力制限、HP・EN、手動レーダー、索敵図の開閉・精度とLastKnown、行動終了が動作。ビームサーベルでEN450→410、敵HP600→500。 |

バッチのOverlayは640×480。解像度別の確認時だけ検証用カメラにCanvasを接続した。入力は必要に応じて仮想キーボードとマウスを補い、UIのレイキャストとクリックイベント、盤面イベントを使用。端や連続切替はターン通知の受信処理、手動移動は入力差分を受け取る計算処理を直接呼んだ。試験用の機体位置、HP・EN、装備、索敵情報、会話文、長い技名は本編に保存していない。新規仮画像は使用していない。結果ハンドラーを試験中のみ無効にし、勝敗後の進行保存・シーン遷移は除外した。

### 既知の問題・未確認

- 実マウスのドラッグ・ホイールと全体図の同時操作、全機体・全地形での遮蔽、ビルド版、他シーン、未使用の日本語全文字は未確認。極端に長い名称は既存の省略表示になる。注視点がカメラ以上の高さ、または視線が水平・上向きの場合は中央寄せを行わない。
- 作業前のローカル変更のうちPlayerTest_Dataのレーダー性能、Battle_001のユニット参照とゲージアンカー、TMP SettingsのActive Font Featuresはコミット対象から除外し、手元に残した。

### 制作者が行う手動作業

1. UnityでBattle_001を開き直す。Main CameraのSRPGCameraControllerでGrid ControllerがGridController、Full Map PanelがTacticalMapCanvas/TacticalMap/FullMapPanelを参照していることを確認。Center On Turnで有効化、Center Speedで最大速度（初期30）、Focus Heightで注視点の高さ（初期1.2）を調整する。Smooth Time（0.15）は手動移動にも影響する。
2. Gameビューで味方の行動を終了し、次の味方に移る速さ、敵ターン、ズーム後や端での見え方を確認。移動中にドラッグして手動へ戻せること、全体図を操作しても盤面カメラが動かないことを試す。
3. フォントの追加配線は不要。欠字があればProject SettingsのTextMesh Pro設定のFallback Font Assetsと、NotoSansCJKjp-Regular SDFのSource Font Fileを確認。BattleDialogueのSpeaker・BodyはPrefabモードで仮入力し、初期非表示と空欄に戻す。Blender作業は不要。

### 次の開発候補

制作者の実入力確認を踏まえたカメラ速度と注視点の調整、アスターの実素材調整、初任務の通しプレイ。今回はタスク03まで。

## Ver.4　戦場マーカーと範囲表示の改善（開発タスク04）

**実装日**　2026-12-22

### 開発目的

Battle_001の戦場表示をVer.2のUIに揃え、機体や地面を見ながら操作機、射程、効果範囲を読み取れるようにする。制作者がVer.3の日本語表示とカメラ中央寄せを確認済み。

### 実装内容と仕様上の変更点

- 操作機のMarkAsFriendlyとMarkAsSelectedを琥珀（#E7A11C）、他の味方を象牙（#EEE7D4）、表示を許可された敵を赤（#BC564B）にした。UnitHighLightのメッシュをPrefab側でQuadに差し替え、幅0.96の平面に細い四隅を描く。BoxColliderは従来の幅・奥行き1.2を維持した。
- 敵の印は初期非表示。XenoSteelUnitVisibilityが受け取った表示許可に従う。敵移動時の表示専用状態では視認できる機体に赤い印を残し、印のColliderを無効にする。レーダーや最終確認位置から戦場に印を出す処理はない。
- AsphaltからTile、FloorCity_Cell、RoadCity_Cellへ継承される上面のRangeOverlayに、移動と射程は青灰（#6C929E、α0.32）、経路とホバーは同色のα0.58、攻撃対象と効果範囲は赤（#BC564B、α0.53）を使用。セルのUnMarkは描画を停止する。機体上でのUnitスキルのホバーも、攻撃可能かつ描画許可のある対象でセルと同じ赤表示になる。
- TBSFのHighlighterを継承し、既存のMarkAsReachableやHighlighters/MarkAsSkillTargetから共有Materialを切り替える。セル上面から0.004離し、深度テストと深度バイアスを使用。セルの後に四隅を描き、発光・影・深度書き込みを使わない。セルの表示用QuadにColliderはない。
- TBSF本体、FBX、地面の共有Material、移動・射程・対象判定、ダメージ、AI、視界計算、Fog、索敵、通信、警戒、カメラ、UIは変更していない。

### 変更した主要ファイル

- [Player1 Unit](../Prefabs/Units/Player1%20Unit.prefab)、[Enemy Unit](../Prefabs/Units/Enemy%20Unit.prefab)、[Asphalt](../Prefabs/Cells/City/Asphalt.prefab)
- [専用Material 6点](../Art/Materials/Battlefield)、[BattlefieldOverlay.shader](../Shaders/BattlefieldOverlay.shader)、[BattlefieldHighlighter.cs](../Scripts/Combat/BattlefieldHighlighter.cs)と関連する.meta
- [XenoSteelAttackAbility.cs](../Scripts/Combat/XenoSteelAttackAbility.cs)、[XenoSteelUnitVisibility.cs](../Scripts/Infomation/XenoSteelUnitVisibility.cs)
- [現在の状態](CURRENT_STATE.md)、[開発計画](ROADMAPv2.md)、本記録、下記のPNG 3枚

### 実施したテストと結果

Unity 6000.0.41f1の作業用コピーで[Battle_001](../Scenes/Battle/Battle_001.unity)をバッチPlay Mode実行。Ver.3の変更前試験は101項目成功。コミット対象を反映した最終試験は**155項目成功、失敗0**。同じUI寸法の複数回測定も含む。

| 対象 | 結果 |
|---|---|
| マーカー | 味方2機の操作交代、選択・解除、敵ターン、次ラウンドで色を確認。4機のQuad、影設定、クリック幅、シェーダーのコンパイルを確認。 |
| セル | 全501セルを既存の判定結果と照合。移動17、範囲攻撃の射程17、プレビューは赤4と青灰13、ビームサーベルに切替後は青灰5。経路とホバー解除、選択解除、スキル実行後、赤い効果範囲を出したまま行動終了した後の消去を確認。 |
| 敵の表示 | 初期の敵2機は非表示。表示専用時の赤と入力無効、再表示時の入力復帰、視界外の対象イベントで赤くならないことを確認。敵を画面内に仮配置し、非表示の画像が通常時のPNGと同一のSHA-256になることを確認。敵ターン306フレームで機体と印の表示状態が一致し、敵へのカメラ移動なし。 |
| 戦闘とVer.3 | (2, 2)から(0, 1)への移動、Unit・Cell・Noneの実行、演出中の入力制限、HP・EN、行動終了、日本語、初回・遠方・端の中央寄せ、索敵図の開閉・LastKnown、手動レーダーを確認。Unit攻撃時のENは450→410、敵HPは600→500。 |

**画面記録**　[通常時](../../../Docs/Screenshots/Ver4/Normal.png) ・ [移動範囲](../../../Docs/Screenshots/Ver4/Move.png) ・ [範囲攻撃](../../../Docs/Screenshots/Ver4/Attack.png)

初回の味方ターンで、既存の手動ズーム処理で少し引いて同じ構図で撮影。検証用カメラにMain Cameraの設定・姿勢をコピーし、撮影中だけCanvasを接続して1920×1080に描画した。3枚とも敵の仮配置前。UIの寸法は1280×720でも測定した。

### 既知の問題・未確認

- 途中の試験でPrefab内のID重複を検出して修正した。撮影後のカメラ試験では初期高さ4.69と手動ズームの下限5の差により4件が失敗。下限への移動を独立に確認し、次のターンでその時点の高さが維持されることを再検証した。カメラ設定は従来どおり。
- UIと盤面のイベントを一時的なテストコードから呼び、必要時に仮想入力を使用した。可視・不可視の切替、攻撃、遠距離の中央寄せなどに一時的な敵位置・可視状態・HP・EN・装備・索敵情報を使用。本編への試験データ保存や新しい仮素材の追加はない。進行保存を避けるため試験中のみ結果ハンドラーを無効化し、勝敗後の遷移は除外した。
- 実マウスでの連続操作、全地形・全ズームでの遮蔽とちらつき、ビルド版、共通Prefabを使う他シーンは未確認。モデルや建物に隠れる部分の線は深度判定により見えなくなる。
- 作業開始時からあるTMP Settings、PlayerTest_Data、Battle_001のローカル差分は保持し、コミットから除外した。別途この3件も含むコピーで同じ試験を行い、155項目成功、失敗0。

### 制作者が行う手動作業

1. Unityで `Assets/XenoSteel/Scenes/Battle/Battle_001.unity` を開き直す。追加の配線とBlender作業は不要。Gameビューで味方を選択し、経路をホバーしてから「範囲攻撃」→「ビームサーベル」→再クリックで解除する。範囲攻撃のプレビュー中に「行動終了」し、印の交代と範囲の消去を確認する。
2. `Assets/XenoSteel/Art/Materials/Battlefield` でUnitActive、UnitAlly、UnitEnemyを選び、ColorのRGBとAで色と不透明度、Line Widthで太さ、Corner Lengthで腕の長さを調整する。CellReachable、CellPath、CellTargetはCorner Lengthを0に保ち、ColorのAで面、Cell Border Opacityで境界の不透明度を調整する。
3. 割当を変える場合はPlayer1 UnitとAsphaltのHighlighters配下にあるBattlefieldHighlighterのMaterialを確認する。AsphaltのUnMarkは空欄を保つ。敵はEnemy UnitのUnitHighLightのMesh RendererでUnitEnemyを変更する。UnitHighLightのScaleとColliderはクリック範囲に関わるので、線の調整にはMaterialを使う。
4. 建物沿いで手動ズームとドラッグを行い、線のちらつき、地面の読みやすさ、機体・建物による遮蔽を確認する。敵が視界を出入りする場面で、視界外に印が残らないことを確認する。

### 次の開発候補

アスターの武器・斬撃・被弾・効果音の実素材調整と初任務の通しプレイ。今回はタスク04まで。


## Ver.5 最新アスターと共通リグの導入（開発タスク05）

**実装日**　2026-12-22

### 開発目的

Battle_001のアスターを制作者が追加したモデルとPBRテクスチャへ移行し、後続の人型機体でも同じボーン階層、モーションとAnimator Controllerを利用できるようにする。

### 実装内容

- Battle_001はPlayer1 Unitを2機配置。一方には向きのシーンオーバーライドがある。旧表示子は `Prefabs/Units/Mechs/Aster/アスター.prefab` と同フォルダのFBX、`AsterController.controller` に依存し、別の `Art/Models/FBX/アスター.fbx` はその参照経路に含まれない。
- `Art/Models/Mechs/Aster/Aster.fbx` をPrefabの `Aster Visual/Aster` に配置。Scale Factor 1、Generic Avatarをモデルから生成、Optimize Game Objectsオフ。子モデルの一様スケール0.75、Y位置−0.041、Y回転0°。Unitの向き、可視性、攻撃演出は表示ルートの参照を使う。
- 11個のSkinnedMeshRendererの埋め込みMaterial `Shared_texture` を `Aster_Shared.mat` へリマップ。制作者のSubstance Painter出力4枚をBase Map、Metallic R／Smoothness A、Normal Map、Emissionへ設定。
- 3本のFBXを `Art/Animations/Common/HumanoidMech` から参照。Preserve Hierarchyで `アーマチュア.001/Root/Hip` 以下のクリップのパスをモデルと一致させ、共通Animator ControllerのIdle・Move・Destroyへ接続。
- 発生点候補として `HandWeapon.r/l`、`Blade.r/l`、`ChestThruster` を確認。Weapon Socketは `HandWeapon.r`、Hit Socketは `Chest`、Effect Socketは空欄。武器とエフェクトを接続する手順を運用書に記載。

### 変更した主要ファイル

- [Player1 Unit.prefab](../Prefabs/Units/Player1%20Unit.prefab)、[Aster.fbxとインポート設定](../Art/Models/Mechs/Aster)、[PBRテクスチャ](../Art/Textures/Mech/Aster)、[Aster_Shared.mat](../Art/Materials/Mech/Aster/Aster_Shared.mat)
- [共通アニメーションとAnimator Controller](../Art/Animations/Common/HumanoidMech)、[BeamSaber.asset](../Data/Units/PresentationData/BeamSaber.asset)
- [機体インポート手順](MECH_IMPORT_GUIDE.md)、[共通リグ運用手順](HUMANOID_MECH_ANIMATION_GUIDE.md)、[戦闘演出ガイド](COMBAT_PRESENTATION_GUIDE.md)、[現在の実装状態](CURRENT_STATE.md)、[開発計画](ROADMAPv2.md)

### 仕様上の変更点

- Idleは既定状態。MoveはTBSFの移動開始・終了フックに従って切り替える。Destroyは既存の撃破フックで開始し、戦闘上の除外後に0.875秒の演出時間を取り、Unityオブジェクトを破棄する。グリッド移動はTBSFが行う。
- 旧斬撃クリップは旧モデルのボーンパス用。今回は既存のSimpleMotionで表示ルートだけを最大0.20前進させ、0.30秒の往復の中央で命中させる。スキルの威力、EN、射程、対象決定とターンの進み方は従来のデータと経路を使用する。

### 実施したテストと結果

Unity 6000.0.41f1の作業用コピーで、コミット対象を反映した [Battle_001](../Scenes/Battle/Battle_001.unity) をDirect3D 11のバッチPlay Modeで実行。**169項目成功、失敗0**。従来の画面寸法や入力制限の確認を含む。

| 対象 | 確認結果 |
| --- | --- |
| モデル・接地・向き | 味方2機で新モデルを表示し、正面と移動時の旋回を画面で確認。初期操作機は高さ約1.97、水平最大寸法約1.06、最低頂点はセル原点より約0.004上。クリック用マーカーの幅・奥行き1.2とセルの移動判定を確認。 |
| マテリアル | 11個のレンダラーがURP/Litと4枚のPBRテクスチャを参照。正面と盤面の描画でベース色、反射、発光を確認。 |
| Idle・Move・Destroy | Idleはループ再生時間が進み、300本の変換カーブは全て値が一定。盤面の移動でMoveに入り、Hipの姿勢差は約29.4°。到着セルでIdleへ復帰。味方1機に致死ダメージを与え、戦闘上即時に除外された後、Destroyが正規化時刻0.99まで進んでからGameObjectを破棄することを確認。 |
| 戦闘とターン | ユニット・セルのクリックイベントから移動。Unit・Cell・Noneの発動と消費、スキル実行中の入力制限、行動終了と次ラウンドを確認。ビームサーベルでEN450→410、敵HP600→500、命中1回。 |
| 視界・索敵・UI・カメラ | 視界外の敵の非表示、敵ターン中の機体とマーカーの表示一致、手動Radar、精度と最終確認位置、ミニマップと全体図、日本語スキル名・HP・EN・行動終了、味方ターン開始の中央寄せ、移動中のカメラ挙動を確認。 |
| 依存関係 | Unityの依存関係取得でBattle_001から新FBXを解決し、旧アスターの2つのFBX、旧Prefabと旧Controllerへの参照が外れたことを確認。旧試験シーン `XenoSteel_TestBattle` と `Tets` には旧参照が残る。 |

**実行画面**　[待機時の盤面](../../../Docs/Screenshots/Ver5/Idle.png) ・ [機体の正面](../../../Docs/Screenshots/Ver5/AsterDetail.png) ・ [移動中](../../../Docs/Screenshots/Ver5/Move.png) ・ [撃破中](../../../Docs/Screenshots/Ver5/Destroy.png)

画面は1920×1080のRenderTextureに実際のシーンとUIを描画した。正面と撃破の画面のみ撮影用に視点を調整した。盤面とUIのイベントを検証コードから呼び、必要時に仮想キーボードとマウスを補った。場面に応じて敵位置・可視性・HP・EN・装備・索敵状態を一時設定。進行保存を避けるため結果ハンドラーを試験中のみ停止し、勝敗後のシーン遷移を除外した。試験用の変更を本編アセットへ保存せず、仮素材は使用していない。

### 既知の問題・未確認

- 提供されたIdleは固定姿勢。動く待機を使う場合は共通リグのIdle Actionを制作者が書き出し直す。
- 発光や金属反射の好み、武器の握りと刀身の実素材、最後の1機の撃破と勝敗遷移、実マウス入力、ビルド版、他シーン、全地形での干渉は未確認。
- 作業前からのTMP設定、フォント、PlayerTest_DataとBattle_001の差分は手元に保持し、コミットから除外した。4件を含む検証用コピーでも同じ169項目が成功し、失敗0。

### 制作者が行う手動作業

1. Unityで `Assets/XenoSteel/Scenes/Battle/Battle_001.unity` を開いてPlayし、味方2機の足元と向き、ターンごとのカメラ、実マウスでの移動・スキル・行動終了を確認する。自動的に両機のPrefab変更が反映される。
2. Animatorウィンドウで `Player1 Unit/Aster Visual/Aster` を選び、移動でIdle → Move → Idleを確認する。DestroyはPlay中のAnimatorのTriggerか、検証用のBattle_001で味方2機のうち1機を実際に撃破して確認する。
3. Idleを動かす場合はBlenderで共通リグのActionを確認し、`Humanoid_Idle.fbx` にベイクして上書きする。Unityでテイクのフレーム範囲、Loop Time、対応するボーンパスを再確認する。固定姿勢を採用する場合は現在の素材を使用できる。
4. 攻撃素材を追加するときは、BlenderとUnityで右手の `HandWeapon.r` の向き・寸法を確認し、グリップ原点の武器Prefabと発生点を接続する。最新版リグの攻撃ClipができたらAnimatorと専用演出データを設定し、Impact Timeを合わせる。

### 次の開発候補

武器・攻撃アニメーション・被弾・効果音の実素材接続、初任務の通しプレイ。
