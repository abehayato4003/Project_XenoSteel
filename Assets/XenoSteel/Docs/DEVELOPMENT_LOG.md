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


## Ver.6 アスターの近接攻撃演出（開発タスク06）

**実装日**　2026-12-22

### 開発目的

Battle_001の最新アスターに、右腕内蔵のビームサーベルを展開して斬る演出を接続する。後続機体も同じスキル性能、Animator Controller、エフェクトを利用できるようにする。

### 実装内容

- 提供された `Aster_BeamSaber.fbx` の `Scene` テイクを1～25フレーム、24 fpsの1秒クリップとしてGenericで取り込み。Preserve Hierarchyオン。30パス・300カーブを確認し、共通Idleの変換パスと新アスター実体の階層を照合した。
- 共通Controllerに `Idle → Attack → Idle` を追加。アスターのAnimator Override Controllerに固有クリップを割り当て、Player1 UnitのOverridesからNormalMotionを再生する。アスター以外の共通設定はSimpleMotionを利用できる。
- `Blade.r` から発光する刀身、刀身先端から短い軌跡、敵機の外観配下のHit Socketから短い閃光と火花を生成する。刀身と軌跡は腕に追従し、FBXのボーン倍率をPrefabの寸法から除外する。URP対応の発光色を使用し、専用のライトや全画面発光は追加していない。
- 正規化時刻0.05～0.85で刀身を表示。展開0.09、収縮0.10、軌跡0.39～0.66。Impact Time 0.495でダメージ適用、被弾、既存の `UnitAttacked` から出る数字を同期する。既存のCanvas指定が空欄のユニットは、Battle_001のDamagePopupCanvasを取得できる。

### 変更した主要ファイル

- [アスターの攻撃FBXとOverride Controller](../Art/Animations/Aster)、[共通ControllerとAttackSlot](../Art/Animations/Common/HumanoidMech)、[アスター専用演出データ](../Data/Units/PresentationData/AsterBeamSaber.asset)
- [刀身・斬撃・被弾Prefab](../Prefabs/Effects)、[発光Material](../Art/Materials/Combat)、[URPシェーダー](../Art/Shaders/XenoSteelCombatGlow.shader)
- [戦闘演出の実行](../Scripts/Combat/XenoSteelAttackPresentation.cs)、[刀身調整](../Scripts/Combat/XenoSteelBeamBlade.cs)、[ダメージ表示](../Scripts/Combat/UI)、[Player1 Unit](../Prefabs/Units/Player1%20Unit.prefab)、[Enemy Unit](../Prefabs/Units/Enemy%20Unit.prefab)、[Battle_001](../Scenes/Battle/Battle_001.unity)
- [演出調整手順](COMBAT_PRESENTATION_GUIDE.md)、[共通リグ運用手順](HUMANOID_MECH_ANIMATION_GUIDE.md)、[現在の状態](CURRENT_STATE.md)、[開発計画](ROADMAPv2.md)、本記録、下記のPNG 4枚

### 仕様上の変更点

共通SkillDataの射程2、幅1、単体、EN40、威力100を使用する。攻撃演出は機体別に差し替え可能。ダメージ適用は既存のImpact Timeと適用済みガードを利用する。提供クリップにAnimation Eventはない。素材や接続点が空欄のときはその表示を省略し、指定クリップを再生できないときも既存の適用経路でターンが進む。視界外の敵には被弾位置とダメージ数字を生成しない。ユニットのワールド位置とグリッド座標は実測で維持を確認した。

### 実施したテストと結果

Unity 6000.0.41f1、Direct3D 11、Battle_001を作業用コピーでバッチPlay Mode実行。60 fps相当の時間刻みで **64項目成功、失敗0**。

作業前からあるTMP設定、フォント、PlayerTest_Data、Player1 UnitのモデルとPopupPointの高さ、Battle_001のローカル編集を含む構成でも同じ64項目が成功した。この構成で相手側のDamage Canvas指定が空欄の場合も数字が表示された。これらのローカル編集と空のWeaponsフォルダーの.metaはコミット対象外とした。

| 対象 | 結果 |
| --- | --- |
| リグと再生 | 30パスが共通Idleと同一で、味方2機のGenericリグに一致。専用クリップの再生、腕への追従、刀身の伸縮、軌跡、攻撃後のIdle、生成物の片付けを確認。別クリップをAttackSlotに一時指定して、同じスキルのENとダメージで実行できることを確認。 |
| 射程1・2 | 同じ行に1マス、2マス離して試験。それぞれ命中時刻0.495に対して正規化時刻0.500でHP600→500、`UnitAttacked`、被弾Prefabと数字の生成を同フレームで確認。ENは500→460、次ターンへの移行は1回。画面で発光と被弾を確認。 |
| 視界外と素材欠落 | 非表示の対象でもHP適用は1回。被弾エフェクトと数字は生成されない。Unit範囲攻撃に非表示の敵を混ぜ、見えている対象だけに数字が出ることを確認。Blade Socketと演出素材の欠落、攻撃Clipの欠落時もEN・効果・ターン移行は各1回。 |
| 回帰 | 501セルと4機の初期化、日本語のスキル表示、開始時のカメラ中央寄せ、演出中の対象連打・スキル切替・手動Radar・ターン終了の抑止、CellとNoneスキル、通常のRadar、敵AIのターンと次ラウンド、Move→Idle、撃破除外とDestroy→破棄を確認。 |

**実行画面**　[右腕の刀身](../../../Docs/Screenshots/Ver6/Range1_Windup.png) ・ [射程1の被弾](../../../Docs/Screenshots/Ver6/Range1_Impact.png) ・ [射程2の被弾](../../../Docs/Screenshots/Ver6/Range2_Impact.png) ・ [刀身格納後](../../../Docs/Screenshots/Ver6/Range1_Recovery.png)

盤面とUIのイベントを試験コードから実行し、バッチ環境に仮想キーボードとマウスを追加した。初期化時に仮想キーボードが登録される前の1フレームでTBSFのGUIControllerに例外が出た。登録後の試験は継続できた。試験中だけ敵の配置・HP・可視状態と一部の演出設定を変更した。勝敗後の保存とシーン遷移は結果ハンドラーを止めて除外した。画像は実際のシーンとUIを1920×1080で描画し、斜め見下ろしの角度を使って撮影時の位置と距離を調整した。仮素材は使用していない。

### 既知の問題・未確認

- 命中フレームの刀身中心線とHit Socketの最短距離は、コミット対象の構成では射程1で約0.19、射程2で約1.10ワールド単位。ローカルのモデル高さを含む構成では約0.50と約1.19。射程2ではダメージと被弾は合うが、刀身が相手に届かないように見える。盤面配置の変更は行っていない。
- 効果音は未提供。実マウスでの連続操作、全方向・全ズームと遮蔽物の組み合わせ、ビルド版、他シーン、最終撃破からの保存・画面遷移は未確認。

### 制作者が行う手動作業

1. UnityでBattle_001を開き、手元の調整を含めたアスターの接地と右腕の刀身位置を確認する。射程1・2は複製シーンで敵を同じ行か列に一時配置し、Gameビューで刀身、軌跡、被弾、ダメージ数字、次ターンを確認する。
2. BeamBlade PrefabのXenoSteelBeamBladeで色、長さ、太さ、発光強度を調整する。腕に対する向きはBeam Axis、軌跡はBeamSlashのTrail Renderer、火花の位置はEnemy UnitのHit Socketで調整する。出現・斬撃・消滅とダメージの時刻はAsterBeamSaberの演出データを使用する。
3. 射程2で接触して見える演出を採用する場合は、Blenderで共通リグの階層を保って踏み込みと斬り方向を調整し、Unityで射程1・2の見え方を再確認する。現在の素材は追加のBlender作業なしで再生できる。
4. 提供した効果音を使用する場合は、演出データのSoundsにClipとTimeを指定し、展開・振り・命中の音量と余韻を盤面で確認する。

### 次の開発候補

制作者の確認結果に応じた射程2の見た目と効果音の調整、初任務の通しプレイ。


## Ver.7 武器装着と攻撃エフェクトの共通化（開発タスク07）

**実装日**　2026-12-22

### 開発目的

Ver.6の戦闘演出で、腕内蔵の刀身、手持ち武器の刀身、銃口の発光を同じ装着・生成処理から設定できるようにする。

### 実装内容

- XenoSteelWeaponSocketにGrip Socketを追加。Prefab内の握り位置と回転を機体のWeapon Socketに合わせる。Gripが未指定ならPrefabルートを合わせる。Effect Socketは既存の参照を使う。
- 装着時の位置・回転を求め、接続点の各軸の倍率を補正してPrefabの寸法を保つ。武器、刀身、攻撃エフェクト、視認中の相手への被弾エフェクトに同じ生成処理を使う。
- 既存演出データにBlade PrefabとBlade Show Time／Hide Timeを追加。武器と刀身を別々に表示できる。Blade Prefabが空欄なら既存のWeapon Prefabに付いたXenoSteelBeamBladeと武器の表示時刻を使用する。アスターのPrefab、刀身Prefabとマテリアル、演出アセットは既存の値で再生した。
- 独立した刀身は手持ち武器のEffect Socket、内蔵型では機体のBlade SocketまたはEffect Socketへ接続する。軌跡などの攻撃エフェクトは刀身、武器、機体の順で利用可能な発生点を選ぶ。どの兵装も既存のNormalMotionまたはSimpleMotionとImpact Timeで実行する。

### 変更した主要ファイル

- [XenoSteelWeaponSocket.cs](../Scripts/Combat/XenoSteelWeaponSocket.cs)、[XenoSteelAttackPresentation.cs](../Scripts/Combat/XenoSteelAttackPresentation.cs)、[XenoSteelCombatPresentationData.cs](../Data/Units/XenoSteelCombatPresentationData.cs)
- [戦闘演出の制作手順](COMBAT_PRESENTATION_GUIDE.md)、[共通リグ運用手順](HUMANOID_MECH_ANIMATION_GUIDE.md)、[現在の状態](CURRENT_STATE.md)、[開発計画](ROADMAPv2.md)、本記録

### 仕様上の変更点

装着位置と角度は機体のWeapon Socketと武器のGrip Socket、発生位置と角度は武器または機体のEffect Socketで調整する。武器・刀身・攻撃エフェクトごとの表示時刻と刀身の伸縮時間を設定できる。親になる武器や刀身が消えると、その配下のエフェクトも隠れる。手持ち型で武器側の発生点を使えない場合は刀身表示を省略する。SkillData、ダメージ計算、AI、索敵とターン処理は従来の経路を使う。

### 実施したテストと結果

Unity 6000.0.41f1、Direct3D 11、Battle_001のバッチPlay Modeを60 fps相当の時間刻みで実行。Ver.6の回帰64項目と今回の追加36項目を合わせて **100項目成功、失敗0**。

作業前からのTMP設定、フォント、機体データ、アスターPrefabの高さ、Battle_001のローカル編集を反映したコピーでも同じ100項目が成功した。ローカル編集と空のWeaponsフォルダーの.metaはコミット対象外。途中の試験で回転した発生点が非一様な倍率を継承すると刀身の実寸がずれることを確認し、装着時に各軸の倍率を補正して再検証した。

| 対象 | 確認結果 |
| --- | --- |
| 既存アスター | 同じPrefabと演出データで射程1・2の `Blade.r` 追従、伸縮・軌跡、ダメージ数字、次ターン、Idle復帰を確認。 |
| 手持ち型 | 原点から0.2ワールド単位以上ずれ、20°以上回転した入れ子のGripを使った。攻撃中の装着の位置誤差は最大約0.000001ワールド単位、回転差は測定上0°。縦横で倍率が異なる柄Prefabの寸法を保ち、刀身の実測長は1.30。発生点に沿う向き、刀身の伸縮、Tipの軌跡、武器より先に刀身が消えること、終了後の破棄を確認。 |
| 内蔵型・銃口・武器なし | 独立したBlade Prefabを機体のBlade Socketへ接続し、手持ち型と同じ伸縮と軌跡を確認。銃口の仮発光ではGripが空欄の武器ルートが手に一致し、武器側Effect Socketに出現。武器なしの場合は機体側Effect Socketから発光した。 |
| 視界・欠落・回帰 | 武器装着点が空欄でもダメージ1回とターン移行を確認。視界外の被弾は表示されず、演出中に攻撃側を非表示にすると刀身も直ちに隠れ、残留なし。通常の命中はImpact Timeを越えたフレームで1回、HP600→500、EN500→460。移動、撃破、Unit・Cell・None、索敵、AI、ターンの回帰を確認。 |

検証用の円柱の柄Prefab、銃口の仮発光、演出データの差し替えは作業用コピーで使用した。検証用武器は本編アセットに含まない。UIと盤面のイベントは試験コードから実行し、バッチ環境に仮想入力を追加した。登録前に既存TBSFのGUIControllerでキーボード参照の例外が1回発生し、登録後の検証は継続できた。勝敗後の保存とシーン遷移は結果ハンドラーを停止して試験から除外した。

### 既知の問題・未確認

- 実際のライフルモデル、弾道演出は対象外。制作者の武器FBXでの握り・発生点の見た目、実マウスによる連続操作、ビルド版と他シーンは未確認。
- Ver.6で記録した射程2の刀身と被弾点の見た目の間隔は引き続き確認事項。

### 制作者が行う手動作業

1. Battle_001を開き、既存のアスターでビームサーベルを使う。腕からの刀身と軌跡、数字、次ターンをGameビューで確認する。既存アスターへの追加配線は不要。
2. 手持ち武器を制作するときはBlenderで武器モデルにGripとEmitterのEmptyを置き、武器だけをFBX出力する。Unityで武器Prefabを作り、ルートのXenoSteelWeaponSocketに両点を割り当てる。握り角度を直す場合は機体のWeapon Socketか武器のGrip SocketのTransformを調整する。
3. 複製した機体と演出データのOverridesでWeapon Prefab、Blade Prefab、Attack Effect Prefabを指定し、武器、刀身、軌跡の表示区間を設定する。刀身の向き・位置は武器のEffect Socket、命中はImpact Timeで合わせる。射撃の発光だけを試す場合はBlade Prefabを空欄にする。

### 次の開発候補

制作者が用意した武器素材への接続と初任務の通しプレイ。


## Ver.7.1 接続点ごとのエフェクト発生方向の指定（開発タスク07.1）

**実装日**　2026-12-22

### 開発目的

共有エフェクトを使う機体・武器ごとに、既存の接続点に対する発生方向をInspectorで選べるようにする。

### 実装内容と仕様上の変更点

- XenoSteelAttackPresentationにBlade DirectionとEffect Direction、XenoSteelWeaponSocketにEffect Directionを追加。+X、-X、+Y、-Y、+Z、-Zを選べる。+Zを列挙値0として既存データの向きを維持する。
- 既存の内蔵刀身と独立した刀身の両方で、実際に接続するソケットのローカル軸へPrefabの+Zを回す。武器側の発生点から刀身・発光を生成する場合は武器のEffect Direction、機体へ直接接続する場合は機体側の設定を使用する。装着時の寸法補正にも回転後の軸を使う。
- 軌跡の生成時はTipの回転を継承する。刀身に適用した方向補正を再適用しない。武器を手に合わせる計算とImpact Timeは従来の経路を使う。

### 変更した主要ファイル

- [XenoSteelAttackPresentation.cs](../Scripts/Combat/XenoSteelAttackPresentation.cs)、[XenoSteelWeaponSocket.cs](../Scripts/Combat/XenoSteelWeaponSocket.cs)
- [Inspector操作手順](COMBAT_PRESENTATION_GUIDE.md)、[共通リグ運用手順](HUMANOID_MECH_ANIMATION_GUIDE.md)、[現在の状態](CURRENT_STATE.md)、[開発計画](ROADMAPv2.md)、本記録

### 実施したテストと結果

Unity 6000.0.41f1、Direct3D 11のバッチPlay ModeでBattle_001を60 fps相当で実行。Ver.7の回帰100項目と方向設定の追加37項目で **137項目成功、失敗0**。アスターの既存方式で6方向を試し、2機に同じBeamBladeを使って異なる方向を確認した。検証用の一時的な柄設定で手持ち刀身の+Yと-X、および銃口の-Zを確認した。機体の独立刀身とEffect Socketへのフォールバック、機体の発光も確認した。

コミット対象の構成と、作業前からあるローカル編集を含む構成の両方で137項目が成功した。

各試行で発生位置と軸、刀身の実測長1.30、Tipの位置と軌跡の回転、Gripと手の一致、生成物の片付けを検証。通常の攻撃はダメージ適用1回、HP600→500、EN500→460、次ターンへの移行を確認した。設定はInspectorと同じシリアライズプロパティから作業用コピー内で変更した。共通BeamBladeと接続点の設定を編集せず、方向補正用GameObjectは使用していない。本編へ試験用の柄や発光素材を追加していない。

### 既知の問題・未確認

実マウスでのInspector・戦闘操作、ビルド版、他シーン、最終撃破後の保存と遷移は未確認。バッチ環境では仮想キーボード登録前に既存TBSFのGUIControllerで例外が1回記録され、登録後の試験は継続した。

### 制作者が行う手動作業

Battle_001または複製したPlayer1 Unitを開き、XenoSteelAttackPresentationのBlade Directionを選ぶ。まず+Xで、右腕のBlade.rから刀身が出てTipを軌跡が追うことをGameビューで確認する。手持ち型は武器PrefabのXenoSteelWeaponSocketでEffect Directionを指定する。既存と同じ向きが必要な箇所は+Zを使う。Blenderでの追加作業は不要。

### 次の開発候補

制作者が用意した兵装素材で各発生点の向きを調整する。


## Ver.8 汎用移動・撃破エフェクト（開発タスク08）

**実装日**　2026-12-23

### 開発目的

機体ごとの推進方式を共通の移動フックで切り替えられるようにし、Destroyと合わせて撃破を見せる。

### 実装内容

- Unity Unitの既存の移動開始・終了リストに、移動エフェクト用Highlighterを接続。位置と回転はAnimator更新後のソケットから取得し、生成物をボーン階層の外に置くことでFBX倍率の影響を除いた。複数マスを通過する間はエフェクトを継続し、停止後は各設定の時間で収束する。
- 半透明の多角形の断面と縁を連ねた力場、および発光する噴射のPrefabを制作。アスターは両機とも `ChestThruster` のローカル+Yから力場を使う。バーニアはInspectorで割り当てて使う。
- `MechExplosion` は閃光、爆発、火花、短時間の煙をそれぞれ粒子で再生する。アスターは胸から0.32秒後、Enemy Unitは既存のHit Socketから即時に発生する。発生後は機体から独立し、標準で1.65秒後に片付ける。視認許可を失った移動エフェクトと再生待ちの爆発を取り除く。

### 変更した主要ファイル

- [XenoSteelUnitEffects.cs](../Scripts/Combat/XenoSteelUnitEffects.cs)、[XenoSteelMovementEffectHighlighter.cs](../Scripts/Combat/XenoSteelMovementEffectHighlighter.cs)、[XenoSteelExplosionPlayback.cs](../Scripts/Combat/XenoSteelExplosionPlayback.cs)、[XenoSteelPropulsionMesh.cs](../Scripts/Combat/XenoSteelPropulsionMesh.cs)、[XenoSteelGameResultHandler.cs](../Scripts/Core/XenoSteelGameResultHandler.cs)
- [Player1 Unit](../Prefabs/Units/Player1%20Unit.prefab)、[Enemy Unit](../Prefabs/Units/Enemy%20Unit.prefab)、[ForceFieldPropulsion](../Prefabs/Effects/ForceFieldPropulsion.prefab)、[ThrusterFlame](../Prefabs/Effects/ThrusterFlame.prefab)、[MechExplosion](../Prefabs/Effects/MechExplosion.prefab)
- [移動・撃破の設定手順](MOVEMENT_AND_DESTRUCTION_EFFECTS_GUIDE.md)、[共通リグ運用手順](HUMANOID_MECH_ANIMATION_GUIDE.md)、[戦闘演出ガイド](COMBAT_PRESENTATION_GUIDE.md)、[現在の状態](CURRENT_STATE.md)、[開発計画](ROADMAPv2.md)、[実行画面](../../../Docs/Screenshots/Ver8)、本記録

### 仕様上の変更点

機体Prefabから、移動エフェクトの配列と撃破用のPrefab・位置・大きさ・時刻を設定する。視界の描画許可は既存のUnit Visibilityを使う。勝敗確定時は戦闘結果を処理し、画面遷移だけを同じシーンで再生中の爆発が終わるまで待つ。

### 実施したテストと結果

Unity 6000.0.41f1、Direct3D 11、Battle_001のバッチPlay Modeを60 fps相当の時間刻みで実行した。コミット対象の構成と作業前からのローカル編集を含む構成の両方で、**追加66項目とVer.7.1までの回帰137項目、計203項目成功・失敗0**。回帰範囲はビームサーベルと方向・装着、Unit・Cell・None、索敵、AI、ターン、移動・撃破を含む。

| 対象 | 確認結果 |
| --- | --- |
| 力場 | 味方2機のPrefab参照、移動時の展開、4マス移動中の方向転換と継続、揺らぎ、停止時の収束、Idle復帰を確認。移動コスト、セルの占有と移動完了通知も検証した。Moveポーズで `ChestThruster` の+Yと機体後方の内積は約0.999、ソケットのワールド倍率は75。エフェクトは指定どおりの実寸を維持した。 |
| 差し替え・複数発生点 | Inspectorと同じシリアライズ項目を使ってバーニア、2発生点、未指定と空配列、任意のPrefabへの差し替えを確認。方向、オフセット、XYZ倍率、個別の開始・停止、停止途中の再開、無効化時の片付けを確認した。 |
| 撃破・視界 | アスターのDestroy中の発生時刻、ソケット位置と補正、機体消滅後の煙、寿命での片付けを確認。Destroyなし、爆発なし、ソケットなしのケースを確認。既存の視認許可がない敵、移動中に非表示になった敵、爆発前に非表示になった機体は演出が表示されない。 |
| 結果遷移 | 最後の味方撃破で勝敗通知が即時に1回発生し、残留エフェクトが消えてからStageSelectへ遷移した。最後の敵の撃破でも同じ遷移を確認し、検証専用のステージIDでクリアと次ステージ解放を保存できた。 |

実行画面は撮影時のカメラ位置と画角を調整して保存した。[力場展開](../../../Docs/Screenshots/Ver8/ForceFieldPropulsion.png) ・ [力場収束](../../../Docs/Screenshots/Ver8/ForceFieldRecovery.png) ・ [バーニア差し替え](../../../Docs/Screenshots/Ver8/ThrusterFlame.png) ・ [撃破の閃光](../../../Docs/Screenshots/Ver8/MechExplosion.png) ・ [機体消滅後の煙](../../../Docs/Screenshots/Ver8/MechExplosionAftermath.png)

バーニアのアスターへの割り当て、独自Prefab用のCube、移動経路の指定、HP操作は検証用コピーで使用した。3つの製品用エフェクトPrefabは本編アセット。試験操作には仮想入力と既存のコマンドを使い、勝利テスト用の保存キーはテスト終了時に削除した。回帰スイートはスキルやターンを連続で確認するため結果ハンドラーを停止し、勝利時の進行保存と勝敗時の画面遷移は追加スイートで確認した。

作業前からのTMP設定、フォント、機体データ、アスターの刀身方向・モデル高さ・視界ライト高さ、Battle_001の編集、空のWeaponsフォルダーの.metaは手元に保全し、コミット対象から除いた。

### 既知の問題・未確認

- 実マウスでのInspector・戦闘操作、ビルド版、他の戦闘シーンは未確認。
- バッチ検証の初期試行で、仮想入力の登録前に既存TBSFのGUIControllerが例外を出した。またDestroy待機中に検証シーンを読み直した試行で、TBSFの非同期の機体破棄がシーンから消えた機体を参照した。最終試験は入力を先に用意し、機体消滅を待ってからシーンを切り替えた。旧回帰試験の刀身方向を+Z固定で期待していた1項目は、Prefabに設定済みのローカル軸を読み取って検証するよう試験側を修正した。

### 制作者が行う手動作業

1. Battle_001でアスターを複数マス移動させ、通常のカメラ距離で力場の幅、長さ、透過、停止時の見え方を確認する。機体別の発生位置はPlayer1 UnitのMovement Effects、見た目はForceFieldPropulsionまたはそのVariantで調整する。アスターの既存FBXでBlender側の追加作業は不要。
2. 検証用の機体VariantでThrusterFlameへ切り替え、2箇所の発生点と空の設定も試す。新機体の別のボーンへ追従させる場合は、必要なSocketをBlenderかUnityで用意して割り当てる。
3. 複製したBattle_001でアスターと視認できる敵を撃破し、Destroyと発生時刻、消滅後の煙をGameビューで確認する。調整にはDestructionのExplosion Socket、Scale、Time、Lifetimeを使う。[操作手順](MOVEMENT_AND_DESTRUCTION_EFFECTS_GUIDE.md)

### 次の開発候補

初任務の通しプレイと、通常のカメラ位置での演出テンポの調整。


## Ver.9 戦場ライティングとビジュアル基盤の整備（開発タスク09）

**実装日**　2026-12-23

### 開発目的

アライヴァルダウン後のレイヤードフロントを想定したBattle_001で、造形とPBRテクスチャが伝わる光と影を整える。今後の戦闘マップでも、制作者がUnity上で画作りを調整できる構成にする。

### 現状調査

| 項目 | 変更前 |
| --- | --- |
| URPとRenderer | 既定のUltraはForwardの `Ultra_PipelineAsset_ForwardRenderer` を使用。Decal Renderer Feature、Depth Texture、HDR、追加のPer Pixelライト4灯、反射のブレンドとBox Projectionを有効化。Render Scale 1、MSAAは無効。主光源のシャドウマップ4096、距離60、4カスケード、Soft Shadows対応。 |
| カメラとVolume | Main Cameraは透視投影60°、HDRとシャドウを有効化。Rendererは品質の既定値、Volume MaskはDefault。Post Processingとアンチエイリアスは無効。テンプレートのGlobal VolumeにはSaturation −40とBloomの設定があるが、戦闘カメラでは適用されていなかった。 |
| 主光源と環境 | DirectionalLightのGameObjectは非アクティブ。環境光は黒のFlat、Skyboxと反射はUnity標準。シーン内にReflection Probeはなく、カメラの背景は黒の単色。 |
| 視界と機体素材 | 視界で使うPoint Lightはユニットの表示・ターンに追随する。アスターは既存URP/LitのBase、Metallic/Smoothness、Normal、Emissionマップと白のEmission Colorを使用していた。 |

### 実装内容

- Battle_001の既存Directional Lightを有効化し、路面に機体のソフトシャドウが載る主光源とした。5300 Kの斜光、灰色の環境光、暗い単色背景を組み合わせ、黒つぶれを減らしつつ盤面と装甲に明暗を付けた。
- 環境光はGradient、反射はUnity標準のSkyboxをもとに空だけを焼いた128pxのHDR Cubemap。シーンのEnvironment Reflectionsへ指定し、機体やセルの状態に応じた反射の再撮影は行わない。
- シーン専用のGlobal VolumeにNeutralトーンマッピング、Bloom、Color Adjustments、White Balanceを設定。SMAAはMain Camera側で有効化した。接地には主光源のソフトシャドウを使用する構成とした。URP Asset、Renderer Asset、Screen Space - OverlayのHUD・戦術マップ、視界用Point Light、機体素材や戦闘エフェクトは既存の設定を使う。

### 変更した主要ファイル

- [Battle_001.unity](../Scenes/Battle/Battle_001.unity) と [ライティング用アセット](../Scenes/Battle/Battle_001_Lighting)
- [制作者向けの調整手順](BATTLE_LIGHTING_GUIDE.md)、[戦闘演出ガイド](COMBAT_PRESENTATION_GUIDE.md)、[現在の状態](CURRENT_STATE.md)、[開発計画](ROADMAPv2.md)と本記録
- [解像度別の前後比較](../../../Docs/Screenshots/Ver9)

### 仕様上の変更点

Battle_001を開くと調整済みの主光源、環境光、反射、Volumeが適用される。別マップではVolume Profileを複製し、シーンのLighting・Light・Cameraで設定を調整できる。ソフトシャドウ、HDR、主光源や追加ライトの描画は使用中の品質別URP Assetに従う。

### 実施したテストと結果

Unity 6000.0.41f1、Direct3D 11、UltraのバッチPlay Modeを60 fps相当で実行。通常のターン開始時のMain Cameraが静止した状態を使い、画角60°とカメラの姿勢を揃えて1920×1080、1280×720で保存した。撮影用コピーではポスト処理済みの戦場の上にHUDを合成し、ゲーム上のScreen Space - Overlayと同じ順序で描画した。レーダー領域の比較は一定の試験用レーダー情報を既存の情報Managerに渡して行い、通常のレーダー操作は回帰試験で実行した。

| 表示内容 | 1920×1080 | 1280×720 |
| --- | --- | --- |
| 通常戦闘画面、機体マーカー、足元の影 | [変更前](../../../Docs/Screenshots/Ver9/Before_Field_1080.png) ・ [変更後](../../../Docs/Screenshots/Ver9/After_Field_1080.png) | [変更前](../../../Docs/Screenshots/Ver9/Before_Field_720.png) ・ [変更後](../../../Docs/Screenshots/Ver9/After_Field_720.png) |
| 移動範囲 | [変更前](../../../Docs/Screenshots/Ver9/Before_MoveRange_1080.png) ・ [変更後](../../../Docs/Screenshots/Ver9/After_MoveRange_1080.png) | [変更前](../../../Docs/Screenshots/Ver9/Before_MoveRange_720.png) ・ [変更後](../../../Docs/Screenshots/Ver9/After_MoveRange_720.png) |
| 射程、赤い効果範囲、レーダー | [変更前](../../../Docs/Screenshots/Ver9/Before_AttackRadar_1080.png) ・ [変更後](../../../Docs/Screenshots/Ver9/After_AttackRadar_1080.png) | [変更前](../../../Docs/Screenshots/Ver9/Before_AttackRadar_720.png) ・ [変更後](../../../Docs/Screenshots/Ver9/After_AttackRadar_720.png) |

- 両解像度でアスターの造形、機体マーカー、セル表示、HUDの文字と戦術マップのレーダー領域を確認した。主光源の影を切り替えて1280×720の戦場描画を比較すると、コミット対象の構成で77,353ピクセルに差が出た。
- 視界外の敵を試験用コピーの撮影範囲に置いた。視界で隠した状態と敵オブジェクトを無効化した状態の戦場画像は、両構成ともRGBの差が0ピクセル。敵を表示した対照試験ではRGBが変化することも確認した。通常の視界用Point Lightの有効・無効は既存の表示状態に追随した。
- 変更前の比較13項目、変更後の調整対象21項目が成功。既存のローカル編集込みの同設定でも描画と視界の15項目が成功した。比較撮影とピクセル判定のための敵位置変更・レーダー情報は試験用コピーに限定した。外部素材や仮の照明素材をゲーム側へ追加する作業は発生していない。
- ビームサーベル、Unit・Cell・Noneスキル、AI、ターン、索敵の137項目と、移動・撃破、視界制御、勝敗後の遷移とテスト専用IDでの勝利保存の66項目が、コミット対象の構成とローカル編集を含む構成の両方で成功した。変更後の合計はコミット対象で224項目、ローカル編集込みで218項目。いずれも失敗0。勝敗遷移の確認は専用の試験で行い、連続してスキル・ターンを検証する試験は結果ハンドラーを停止した。

作業前からのTMP設定、フォント、機体データ、Player1 Unit、Battle_001内のUIアンカーと参照解除、空のWeaponsフォルダーの.metaは手元に保全し、コミットにはライティングに関係するシーン差分だけを含めた。

### 既知の問題・未確認

- 実マウス操作、ビルド版、Ultra以外の品質、他マップは未確認。
- マップ外を映す背景は暗い単色。市街地モデル、機体、外部素材の追加は今回の範囲外。

### 制作者が行う手動作業

1. Battle_001のGameビューを1920×1080と1280×720に切り替え、移動範囲、赤い攻撃範囲、機体の足元、レーダー領域を確認する。既存シーンの追加配線とBlender作業は不要。
2. 色や明るさの微調整はHierarchyのBattle Key LightとBattle Global Volume、反射と影側の明度はLightingウィンドウのEnvironmentから調整する。[調整箇所と具体的な操作](BATTLE_LIGHTING_GUIDE.md)
3. 次のマップで別の外観にする場合はVolume Profileを複製して個別に割り当て、同じ手順でLight、環境光と反射を設定する。空の反射を作り直す場合は空シーンでReflection Probeを焼く。

### 次の開発候補

初任務の通しプレイと、任務の進行に合わせた戦闘画面の見え方の調整。


## Ver.9.1 視界フィルターと機体照明の改善（開発タスク09.1）

**実装日**　2026-12-23

### 開発目的

地形を照らす既存の視界用Point Lightを活かし、装甲への強い直射を減らす。操作中の味方が実際に見通せる範囲を、地形のテクスチャを残しながら示す。

### 実装内容

- Unity標準のRendering Layersに **Vision Terrain** を登録し、品質別URP Assetで有効化した。Battle_001のCellManagerとBuildings配下のMesh Rendererは、再生時にこのレイヤーを追加する。両機の視界用Point LightはVision Terrainのみを照らす。機体と装着武器はDefaultのまま主光源、環境光、反射、通常の演出用ライトを受ける。
- Vision Filterは判定済みの視界外セルに深度テスト付きの半透明メッシュを描く。四角セル全体でメッシュと共通Materialを1つずつ使い、視界イベントで描画対象を更新する。標準のOpacityは0.35。地表フィルターを先に描画し、その上に移動・攻撃範囲と機体マーカーを描画する。
- 複数マスの移動中は既存のセル到達通知と視界計算から描画プレビューを更新する。移動完了とターン切り替えは通常の視界更新を利用する。敵ターンは直前の味方の視界を保持する。

### 変更した主要ファイル

- [Battle_001.unity](../Scenes/Battle/Battle_001.unity)、[XenoSteelVisionFilter.cs](../Scripts/Infomation/XenoSteelVisionFilter.cs)、[XenoSteelVisionLightReceivers.cs](../Scripts/Infomation/XenoSteelVisionLightReceivers.cs)、[XenoSteelVisionManager.cs](../Scripts/Infomation/XenoSteelVisionManager.cs)、[XenoSteelVisionSystem.cs](../Scripts/Infomation/XenoSteelVisionSystem.cs)
- [CellVisionFilter.mat](../Art/Materials/Battlefield/CellVisionFilter.mat)、[XenoSteelVisionFilter.shader](../Art/Shaders/XenoSteelVisionFilter.shader)、[Rendering Layer名](../../../ProjectSettings/TagManager.asset)と[品質別URP Asset](../../Settings)
- [Inspector調整手順](BATTLE_LIGHTING_GUIDE.md#視界用ライトと視界フィルター)、[現在の状態](CURRENT_STATE.md)、[開発計画](ROADMAPv2.md)、[比較画面](../../../Docs/Screenshots/Ver91)、本記録

### 仕様上の変更点

視界用Point Lightと視界フィルターを個別に無効化できる。フィルターの色・濃さ・地表の高さ補正をマップ側で指定する。既存の視界・索敵・敵表示の判定は従来の更新経路で動作する。Battle_001の主光源、環境設定、Volume Profile、Post Exposure、Contrastの値は変更対象に含めていない。

### 実施したテストと結果

Unity 6000.0.41f1、Direct3D 11のバッチPlay ModeでBattle_001を実行した。1920×1080で通常カメラと盤面を広く見渡す固定構図を前後で揃え、HUDを戦場の後に合成した。診断画像は1280×720で撮影した。

- 視界用Point Lightのオン・オフで、変更前はアスター単体の画像で14,325ピクセルが変わり、変更後は0ピクセルだった。RGBのいずれかが3階調以上変わった画素を数えた。変更後も地形・建物が光を受け、主光源と試験用のDefault Point Lightはアスターを照らした。右手のソケットに付けた試験用のLit武器モデルは描画され、視界用ライトによる画素差は0だった。
- 視界外セルとフィルターの一致、遮蔽物の先、レーダーのみの探知、実際の2マス移動の途中と終了、視界の再計算、味方・敵ターンと次ラウンドでの更新を確認した。ライトとフィルターは別々に切り替えられた。視界外の敵を撮影範囲へ移した試験では、非表示とオブジェクト無効化の画像差が0ピクセルだった。
- Ultraで既存のDecal Projectorと主光源の影を切り替え、描画差を確認した。Battle_demoを通常の設定とRendering Layers有効化前の設定で比較し、1280×720で差が0ピクセルだった。既存の6品質すべてで視界用ライトによる地形の変化と装甲への寄与が0であることを確認した。
- ビームサーベル、スキル、AI、ターン、索敵の137項目と移動・撃破などの66項目が、コミット対象とローカル編集込みの両方で成功した。追加検証はコミット対象で36項目、全6品質を含むローカル編集込みで42項目。最終試験は双方とも失敗0だった。レーダー情報の投入、敵位置、画角の比較位置、試験用の武器と光源は検証用コピーで使用した。勝利保存はテスト専用IDを使い、戦闘回帰スイートの一部では結果ハンドラーを停止した。

| 表示内容 | 変更前 | 変更後 |
| --- | --- | --- |
| 通常カメラでの機体照明 | [通常](../../../Docs/Screenshots/Ver91/Before_Field_1080.png) | [通常](../../../Docs/Screenshots/Ver91/After_Field_1080.png) |
| 視界境界を含む広い盤面 | [盤面](../../../Docs/Screenshots/Ver91/Before_Board_1080.png) | [盤面](../../../Docs/Screenshots/Ver91/After_Board_1080.png) |
| 移動範囲 | [移動](../../../Docs/Screenshots/Ver91/Before_MoveRange_1080.png) | [移動](../../../Docs/Screenshots/Ver91/After_MoveRange_1080.png) |
| 攻撃範囲とレーダー | [攻撃・レーダー](../../../Docs/Screenshots/Ver91/Before_AttackRadar_1080.png) | [攻撃・レーダー](../../../Docs/Screenshots/Ver91/After_AttackRadar_1080.png) |

作業前からのTMP設定、フォント、機体データ、Player1 UnitとBattle_001のローカル差分は保全した。戦場ライティング用アセットとVolume Profileの変更はコミットに含まれていない。

### 既知の問題・未確認

- フィルターは四角セルの地表向け。建物の屋根・壁は既存照明で描画し、屋根は下のセルのオーバーレイを遮る。段差があるマップではセル原点の高さとSurface Offsetを確認する。
- 実マウス操作とビルド版は未確認。

### 制作者が行う手動作業

1. Battle_001で味方ユニットの **VisionLight** を選び、LightコンポーネントのColorと有効チェック、Xeno Steel Vision LightのIntensityとRange Multiplierで調整する。
2. Hierarchyの **XenoSteelVisionManager → Xeno Steel Vision Filter** を開き、見出しのチェック、Color、Opacity、Surface Offsetを調整する。標準配線で追加のBlender作業は不要。
3. 別マップへ適用する場合はVision FilterのMaterialと参照を接続し、Vision Light Receiversに地形と建物の親を指定して、ユニットのライトをVision Terrainに設定する。[項目と参照の詳細](BATTLE_LIGHTING_GUIDE.md#視界用ライトと視界フィルター)

### 次の開発候補

初任務の通常のカメラ距離で、視界フィルターの濃さと環境ライティングを通して確認する。

## Ver.10（開発タスク10） 汎用射撃演出と複数攻撃モーション対応

### 実装日

2026-12-24

### 開発目的

同じ機体がスキルごとに武器と攻撃クリップを切り替えられるようにし、共通の戦闘経路で射撃を表示する。最初の実用例はアスターのBNライフル。

### 実装内容

- Presentation DataのAttack Animationを発動時に機体の実行時Animator Override Controllerへ設定する。共通 `HumanoidMech` の `AttackSlot` と `AttackTrigger` を使い、Controller資産の既存のOverrideを機体ごとに引き継ぐ。
- Beamは銃口から対象まで瞬時に表示し、Projectileは直進する。どちらも発射数、間隔、発射時刻、倍率を設定できる。銃口の追従発光はEffect Directionで向きを決め、射撃本体は選択対象へ向ける。射撃本体のワールド寸法はFBXのボーン倍率から独立する。
- 提供のGeneric射撃モーションとPBR素材を接続した。`Aster_BNRifle.fbx` の `Scene` はUnity上で1～25フレーム、24 fps、1秒。変換パス30本がアスターに一致する。`BNRifle.fbx` のGripとEmitterを表示Prefabから参照し、URP/Litに4枚のPBRテクスチャを設定。武器のGripとHandWeapon.rで軸が異なり銃身が上を向いたため、発射フレームで機体正面を向くように武器PrefabのGrip Rotation Offsetを調整した。FBX本体とボーンは制作時のまま。
- アスター2機で既存の `BNRifle` を4枠目に接続し、機体別Overridesを登録した。制作者が設定した射程9、EN消費80、威力160を暫定値として使う。射撃モーションの照準保持から反動へ移る直前を発射に選び、Fire Time・Impact Timeは約0.333、仮のBeamは0.12秒、武器表示は0～0.99とした。

### 変更した主要ファイル

- [XenoSteelAttackPresentation.cs](../Scripts/Combat/XenoSteelAttackPresentation.cs)、[XenoSteelShotPlayback.cs](../Scripts/Combat/XenoSteelShotPlayback.cs)、[XenoSteelWeaponSocket.cs](../Scripts/Combat/XenoSteelWeaponSocket.cs)、[XenoSteelCombatPresentationData.cs](../Data/Units/XenoSteelCombatPresentationData.cs)
- [Player1 Unit.prefab](../Prefabs/Units/Player1%20Unit.prefab)、[PlayerTest_Data.asset](../Data/Units/UnitData/PlayerTest_Data.asset)、[BNRifle.asset](../Data/Units/Skills/BNRifle.asset)、[AsterBNRifle.asset](../Data/Units/PresentationData/AsterBNRifle.asset)
- [BNRifle.prefab](../Prefabs/Weapons/BNRifle.prefab)、[ライフルのURP/Lit素材](../Art/Materials/Weapon/BNRifle.mat)、[NeedleBeam.prefab](../Prefabs/Effects/NeedleBeam.prefab)、[NeedleBeam.mat](../Art/Materials/Combat/NeedleBeam.mat)

### 仕様上の変更点

Beamは表示開始時、Projectileは初弾到達時が命中の基準になる。Impact Timeを後に設定した場合はその時刻まで待つ。既存AbilityのEffect適用・EN/AP消費・ターン進行は各発動につき1回。射撃が未設定または演出が中断された場合は、既存Abilityが未適用の効果を処理する。発射と描画は既存の視認許可に従う。連射はモーション中に行い、発射済みの弾体は到達まで継続する。

### 実施したテストと結果

Unity 6000.0.41f1、Direct3D 11、Battle_001の隔離コピーでバッチPlay Modeを実行した。制作者のローカル編集込みで戦闘・射撃160項目、移動・撃破・勝敗遷移66項目、視界と照明40項目が成功した。コミット対象と同じ戦闘構成でも戦闘・射撃160項目が成功した。いずれも失敗0。

- UIの4枠目から実際のBNライフルを発動し、ENが500から420へ減り、1回の被弾と次ターンへの遷移を確認した。同じアスターでライフル→サーベル→ライフルを再生し、2機目でも同じSkillを使用した。Clip、武器、Gripの位置と補正角、サイズ、共有Override Controllerの初期サーベル設定、演出後のIdleと除去を確認した。
- 検証用Prefabと一時データでBeam・Projectileを各3連射。Projectileは速度5、射程1マスと4マスで初弾から被弾まで約0.10秒と0.58秒。発射間隔、初弾からの被弾、サイズ、ダメージ・EN・ターン各1回、発射元または標的を非表示にした途中の後始末を確認した。
- 敵AIには検証用に同じSkillDataと固定発生点のSimpleMotionを割り当て、通常のBehaviour Treeから射撃と効果適用を確認した。敵が視界外の場合はビームと被弾描画を抑制した。レーダーのみの探知、視界フィルター、Battle_demoへの描画影響、既存のビームサーベル、移動と撃破も確認した。
- 敵の配置と視認状態、飛翔用の球体Prefabと試験用スキル値、敵AI用の演出設定、クローズアップ画角はテスト用。戦闘・射撃スイートでは結果ハンドラーを無効化した。勝敗遷移は別のスイートで試験用ステージIDを使って確認した。
- [通常カメラの射撃画面](../../../Docs/Screenshots/Ver10/RifleBeam_UI.png)と[握り・銃口の確認画面](../../../Docs/Screenshots/Ver10/RifleBeam_Close.png)。

コミットには兵装素材とアスター4枠目の登録、演出の配線を含めた。制作者が並行して調整したレーダー値、機体の高さ・接続方向、Battle_001とVolume Profile、フォントとTMPはローカルに保全した。

### 既知の問題・未確認

- 表示素材のNeedleBeamと発射時刻は暫定。効果音はSounds空欄のため、素材を用いた聴感の調整は未実施。射程・威力・EN消費のゲームバランス、実マウス操作、ビルド版は未確認。

### 制作者が行う手動作業

1. `Battle_001` でBNライフルを選び、発射、反動、ビームの太さと被弾のタイミングを通常カメラで確認する。`AsterBNRifle.asset` のFire Time・Impact Time・Weapon Show/Hide Time・Beam Durationと `NeedleBeam.prefab` のCoreおよびMaterialで調整する。
2. 握りを変更する場合は `BNRifle.prefab` のGrip Rotation OffsetとEffect Directionを確認する。軸補正をモデルへ反映する場合はBlenderでGripとEmitterの位置・軸を揃え、Unityで発射フレームを再確認する。
3. 新規武器や機体に追加する場合は、[BlenderとUnityの射撃兵装追加手順](COMBAT_PRESENTATION_GUIDE.md#射撃兵装を追加する)に沿ってFBXを出力し、Socket・URP素材・Clip・Presentation Overridesを設定する。効果音の素材が揃ったらPresentation DataのSoundsにClipと正規化時刻を指定する。

### 次の開発候補

初任務の実戦配置でサーベルとBNライフルの距離・威力・消費ENと戦闘テンポを確認する。

## Ver.10.1（開発タスク10.1） 攻撃演出中の機体方向の自由化

### 実装日

2026-12-24

### 開発目的

斜めの対象に攻撃するときも、アスターの構えや近接攻撃の踏み込みを対象の水平方向に合わせる。

### 実装内容

- `XenoSteelAttackPresentation` が発動時に機体と選択対象のワールド座標から水平角を計算し、モーションや武器表示の開始前にVisual Rootへ反映する。演出用の回転は一度設定し、終了・中断・例外時に元のローカル回転を復元する。
- SimpleMotionでは回転後の外観の正面を使って前進し、移動前のローカル位置へ復元する。対象による回転がない場合は開始時の外観の正面を使う。

### 変更した主要ファイル

- [XenoSteelAttackPresentation.cs](../Scripts/Combat/XenoSteelAttackPresentation.cs)
- [戦闘演出ガイド](COMBAT_PRESENTATION_GUIDE.md#攻撃演出中の向きを確認する)、[現在の状態](CURRENT_STATE.md)、[開発計画](ROADMAPv2.md)、本記録

### 仕様上の変更点

Unitは選択した視認中の対象、Cellは選択セルを基準にする。None、同じ水平位置、視界外の対象では元の姿勢を使う。範囲攻撃でも選択内容を基準とする。論理上のFacing Direction、Unitの座標とCollider、武器・射撃の設定、視界と戦闘判定は既存仕様を維持する。

### 実施したテストと結果

Unity 6000.0.41f1、Direct3D 11のBattle_001隔離コピーで、座標差を変えたUnityバッチPlay Modeテストを実施した。敵の位置・視認状態、例外を発生させる命中コールバック、SimpleMotion用データはテスト用。戦闘テストでは結果ハンドラーを停止し、勝敗遷移は別のスイートで試験用ステージIDを使う。射撃の回帰確認にはVer.10の仮ビームと試験用の弾体Prefabを使用した。

- 戦闘・射撃188項目（Ver.10の160項目と今回の28項目）が成功。前後左右、45度、縦横3対2の射撃、斜めのサーベルで、攻撃開始前の回転適用、再生中の姿勢、武器と銃口の方向、元の回転への復元を確認した。Unit本体・セル・Colliderの姿勢と論理上のFacing Directionを測定した。
- SimpleMotionで斜めのUnit・Cell、None、同じ位置、視界外の対象を検証した。視認が途中で失われた場合と命中処理が例外を送出した場合の復元を確認した。敵AIによる射撃、被弾、ターン進行も再確認した。
- 移動・撃破・ステージ遷移66項目、視界フィルター・レーダー・照明40項目も成功した。各スイートの失敗は0件。制作者のローカル編集は作業ツリーに保全した。

### 既知の問題・未確認

実マウス操作とビルド版は未確認。自由化の対象は水平角。構え自体の上下角は各モーション、光線の終点は従来の被弾点に従う。

### 制作者が行う手動作業

`Battle_001` でアスターの4枠目のBNライフルを選び、縦横に1マスずつずれた敵と、縦横の差が異なる敵に発射する。構え、発光、発射後に戻る向きを確認する。ビームサーベルも同じ手順で確認できる。既存Prefabへの追加設定やBlender作業は不要。新規機体では攻撃演出コンポーネントのVisual Rootに外観側の子Transformを指定する。[Unityでの確認手順](COMBAT_PRESENTATION_GUIDE.md#攻撃演出中の向きを確認する)

### 次の開発候補

初任務の実戦配置で、高低差や近距離を含む射撃の構えと見え方を確認する。

## Ver.11（開発タスク11）ShellVeilの導入と複数兵装対応

### 実装日・目的

2026-12-25。初任務の仮敵を制作者のShellVeilに置き換え、左右の手からの交互連射と実体ナイフを既存のスキル発動経路から再生する。

### 実装内容と変更した主要ファイル

- [Battle_001](../Scenes/Battle/Battle_001.unity) の敵2機を [ShellVeil.prefab](../Prefabs/Units/ShellVeil.prefab) へ差し替えた。シーンの既存セル・プレイヤー番号・位置と参照IDを継承した。仮敵を基にAI、行動、視界、Radar、向き、表示制御、当たり判定、移動・撃破、攻撃演出を接続。 [UnitData](../Data/Units/UnitData/ShellVeil.asset) は旧敵の機体性能とパイロット倍率を仮採用し、AI TypeをAssaultに設定した。
- 素材は `Art/Models/Mechs/ShellVeil/ShellVeil.fbx`、`Art/Models/Weapons/Maeve_MP.fbx`、`Art/Models/Weapons/CombatKnife.fbx` と各4枚のテクスチャ。URP/LitのBase Map、Normal Map、Metallic、Emissionを各Rendererに割り当てた。モデル子のみ一様0.75、Y 0.54。Genericの共通Idle・Destroyを使用し、`ShellVeil_Move` をループ再生。`ShellVeil_Machinegun` と `ShellVeil_Melee` をAttack Slotで切り替える。原本のFBX・画像をそのまま使い、取り込み設定はmetaに保存した。
- [XenoSteelCombatPresentationData.cs](../Data/Units/XenoSteelCombatPresentationData.cs)、[XenoSteelAttackPresentation.cs](../Scripts/Combat/XenoSteelAttackPresentation.cs)、[XenoSteelShotPlayback.cs](../Scripts/Combat/XenoSteelShotPlayback.cs) に接続名、表示区間、握り角補正、発射元、交互・同時、発射ごとの銃口演出を追加。Weapon SocketのGripとEffect Socket、ボーン倍率相殺、初弾着弾、視認判定、生成物の破棄を共用する。
- [射撃](../Data/Units/PresentationData/ShellVeilMachinegun.asset) と [近接](../Data/Units/PresentationData/ShellVeilMelee.asset) を機体のOverridesに設定した。右手 `HandWeapon.r`、左手 `HandWeapon.l` に同じ銃Prefabを登録し、各Emitterから交互に撃つ。近接は右手の実体ナイフ1本。`Prefabs/Effects/MachinegunRound.prefab`、`Prefabs/Effects/MachinegunFlash.prefab` は既存の発光素材を元にした仮素材。ナイフの刃先はPrefabに空の子を追加。斬撃と被弾には既存の発光を仮使用した。
- 移動は既存Unit EffectsのMovement Effectsを6件使用。胸2点と脚4点は `ChestThruster_l.001`、`ChestThruster_r.001`、`LegThrusterEmitter01_l`、`LegThrusterEmitter02_l`、`LegThrusterEmitter01_r`、`LegThrusterEmitter02_r`。各ノードのローカル+Y方向に追従し、待機で収束する。専用の常駐処理は追加していない。

### 仕様上の変更点

- Weaponsが空なら従来の単一装備経路を使う。配列があれば装着中のFires指定行を上から走査する。Shot Countは交互なら全銃の合計、同時なら各銃の発数。右左6発の演出で攻撃対象へのダメージ計算は1回。EN消費と手番移行は既存Abilityで1回。
- 保存済みの [MaeveMP](../Data/Units/Skills/MaeveMP.asset) は射程10・EN60・威力60、[CombatKnife](../Data/Units/Skills/CombatKnife.asset) は射程1・EN40・威力50。作業中に制作者が保存した状態を取り込み、対象、範囲、ダメージ効果を含めてそのまま使用した。実装側の変更は演出データとPrefabの対応付けに限定した。

### 実施したテストと結果

初期配置でのAI移動試験では、仮敵から引き継いだSniperが移動判定をスキップした。敵パイロットの既存倍率を複製し、[ShellVeilPilot.asset](../Data/Units/PilotData/ShellVeilPilot.asset) のAI TypeをAssaultへ変更した。共通AI、元のPilotDataとSkillDataのパラメーターは維持した。再試験では初期配置からの移動、Radar探知、2機の初期非表示、視認情報に基づく攻撃を確認した。両手の銃口とGrip、演出の効果通知回数は別の近距離試験で計測した。

Unity 6000.0.41f1、Direct3D 11、60 fps固定。作業用コピーでBattle_001を読み込み、最終Play Mode検査56項目成功、失敗0。検証用の位置・HP・EN・可視状態と交互以外の演出設定はコピー内でのみ変更。初回にバッチ環境でキーボード未登録によるGUIControllerの例外があり、検証環境で開始前に入力デバイスを登録して再実行した。

- 敵2機のUnitData・両スキル、戦闘開始、敵手番から次ラウンドまでを確認。隔離テストでは味方HPを1000とし、プレイヤーから3マスと2マスの敵2機を配置。実AIで射撃1回と近接1回、EN合計100消費、被弾通知2回。隣接と2マスに置いた2機のENを各40に制限した試験では近接1回、EN40消費、被弾通知1回。AIの候補選択には乱数がある。
- 直接演出試験でGrip位置誤差0.0001未満、左右各3発、発光6回、同時2斉射で計4発、左の表示終了を0.52に早めた場合の右手への切替、右手のみのナイフ、水平回転と復元、演出後の武器消去を確認。非表示の攻撃元、連射中の視認喪失、非表示機の移動も検証。アスターのサーベルとライフルを再生し、各1回の効果通知と終了処理を確認した。
- 移動開始・終了フックで専用クリップ、6口の発生位置と方向、Idle復帰、炎の消去を確認。撃破状態への遷移と機体削除、勝利・敗北それぞれからStageSelectへの復帰を確認。通常の戦闘試験中は結果ハンドラーを停止。勝敗試験では隔離用ステージIDとテスト用の致死ダメージを用いて結果ハンドラーを有効化した。
- 実行画面は試験用配置と確認用カメラで撮影。[二丁射撃](../../../Docs/Screenshots/Ver11/Gun19.png)・[振りかぶり](../../../Docs/Screenshots/Ver11/Knife19.png)・[斬撃](../../../Docs/Screenshots/Ver11/Knife25.png)・[推進器](../../../Docs/Screenshots/Ver11/Move.png)

### 既知の問題と未確認

現状の仮敵ではテスト時の対アスターダメージが両技とも1。初任務の強さは調整が必要。近距離の武器と相手機体の重なり、靴底の高さ、素材の反射、実マウス操作での通しプレイ、ビルド版での描画と実セーブの更新は未確認。弾速と連射間隔、左右の補正角、ナイフの角度、推進器の寸法は暫定値。

### 制作者が行う手動作業

UnityでBattle_001を開き、敵の視認後に距離を変えて敵手番を進める。射撃はEN60以上、斬りつけの確認は隣接して残りEN40～59。 [武器の追加・補正と発射数](COMBAT_PRESENTATION_GUIDE.md#shellveilと複数装備の設定)、[噴射方向と寸法](MOVEMENT_AND_DESTRUCTION_EFFECTS_GUIDE.md#shellveilの6口を調整する)、[機体の表示位置](MECH_IMPORT_GUIDE.md#shellveilの導入例)に沿って確認する。初期配線とBlenderでの再出力は不要。演出の最終素材ができたらPresentation Dataの各Prefabを差し替える。

### 次の開発候補

制作者の指定に沿って初任務の敵機体性能・配置と、実戦カメラでの武器演出を調整する。

## Ver.12.1（開発タスク12.1）キャラクター会話UIの基盤

### 実装日・開発目的

2026-12-25。ストーリーや味方同士の無線会話で使う台詞を、Inspectorで編集して再生できるようにする。

### 実装内容・主要ファイルと仕様変更

- [DialogueData.cs](../Scripts/UI/DialogueData.cs) と [TealAndRay.asset](../Data/Story/TealAndRay.asset) を追加。発言者名、本文、任意のSpriteを行ごとに保持する。仮台詞はティールとレイの2行で画像は両方とも未指定。
- [XenoSteelDialoguePanel.cs](../Scripts/UI/XenoSteelDialoguePanel.cs) の `Play(DialogueData)` が1行目から再生する。会話枠の左クリックで1行進み、最終行でクリックすると非表示。再度開始すると先頭に戻る。既存の単文用 `Show` と `Hide` も使用可能。
- [BattleDialogue.prefab](../Prefabs/UI/BattleDialogue.prefab) の枠をクリック対象にし、左端にPortraitを追加。画像のある行だけ話者名と本文を右へ寄せる。敵通信、戦闘処理への依存はない。

### 実施したテストと結果

Unity 6000.0.41f1の一時プロジェクトに対象のスクリプト、Prefab、仮会話と作業時点のTMP設定・フォントをコピー。バッチPlay Modeの640×480 Overlayで、描画後にEventSystemのRaycastAllで会話枠を検出し、クリックイベントを送って確認した。

- 初期非表示からティールを表示。右クリックでは進まず、左クリックでレイに交代し、次の左クリックで非表示になった。両名と本文についてTMPの字形生成と省略の有無を検査し、欠字・省略はなかった。
- 複製データの先頭に試験用の白いSpriteを設定し、画像の表示と文字の移動、次の画像なし行で画像と余白が消えることを確認。再開、空データでの非表示、単文の表示・非表示も成功した。試験用の画像・スクリプトは一時プロジェクト内だけで使用。

### 既知の問題と未確認

枠に収まらない長文は既存TMP設定に従う。手動で行を分ける。実マウス、実際の顔画像・エンブレム、Battle_001での他UI・盤面入力との併用、ビルド版は未確認。戦闘、AI、通信、TBSFをテストから除外した。

### 制作者が行う手動作業

1. UnityのProjectで `Assets/XenoSteel/Data/Story` を右クリックし、Create → XenoSteel → Dialogue Data を選ぶ。InspectorのLinesに要素を追加してSpeaker NameとMessageを入力。Portraitは任意のSprite。上から再生する順に並べる。
2. 単体確認用の空シーンで、Graphic Raycaster付きCanvasの下にBattleDialogueを初期非表示のまま置く。EventSystemと入力モジュールを有効にし、別のUI ButtonのOn ClickにHierarchyのBattleDialogueを指定。XenoSteelDialoguePanel → Playを選び、引数にTealAndRayを割り当てる。
3. Play Modeでボタンを押すとティール、会話枠の左クリックでレイ、もう一度で枠が消える。新規データでも確認し、長い台詞の改行や画像の収まりを調整する。Blender作業は不要。

### 次の開発候補

戦闘開始・ターン進行からの会話開始と、会話中の盤面操作の制御。

## Ver.13　マップ制作環境の調査・整備

- **実装日**　2026-12-25
- **開発目的**　初任務と後続マップで、3D地形と独立した判定グリッドを安全に編集する。
- **実装内容**　TBSFのGrid Helper、四角形生成、タイル・機体配置、Battle_001の参照を調査。Tile paintingはセルを交換するため、複数セルのIs Takenだけを更新するEditorウィンドウを追加した。Sceneビューで通行可・障害物・ユニット参照を区別し、変更をUndoとPrefabインスタンスの差分に記録する。
- **変更した主要ファイル**　[BattleGridWindow.cs](../Editor/BattleGridWindow.cs)、[BATTLE_MAP_GUIDE.md](BATTLE_MAP_GUIDE.md)、対応する.meta、[CURRENT_STATE.md](CURRENT_STATE.md)、[ROADMAPv2.md](ROADMAPv2.md)、本記録。
- **仕様上の変更点**　制作時の操作だけを追加。既存のIs TakenとCurrent Unitsから通行と遮蔽を判断する。Battle_001、実行時コード、機体データ、TBSFの変更はなし。
- **実施したテストと結果**　保存済みBattle_001のYAMLを静的に調査し、501セルで座標の重複0件、全セルのローカル位置が (x+0.5, 0, y+0.5) に一致した。Unity 6000.0.41f1の一時プロジェクトに既存TBSFのDLLとツールをコピーし、バッチEdit Modeで空き2セルの一括設定、Undo、Redo、解除に成功。Unitからだけ参照するセル、セル側だけに参照があるセル、管理対象外のセルを除外できた。仮のSquareとUnitをメモリ上に生成し、選択抽出・変更メソッドを直接実行した。仮の画像・地形素材は使用していない。
- **既知の問題・未確認**　調査時に初期機体4件のセルでIs Takenがオフ。複製先で占有を要確認。実シーンのSceneビュー描画、ボタン操作、Prefab差分の再読込、Grid Helperでの生成、3D地形上のクリック、視界・Radar、戦闘と勝敗遷移は今回のテスト対象外。
- **制作者が行う手動作業**　[制作ガイド](BATTLE_MAP_GUIDE.md) に従いBattle_001とStage_001を複製。床上面Y=0.5に合わせて地形を配置し、セル本体のMesh Rendererのみオフにする。Tools → XenoSteel → Battle Gridで複製先のCellManagerを指定し、障害物・初期配置・配線と再生結果を確認する。
- **次の開発候補**　制作者の試作マップで移動経路と遮蔽、表示の重なりを確認する。

## Ver.13.1　マップ編集ツールの操作性改善

- **実装日**　2026-12-26
- **開発目的**　セル本体のMesh Rendererをオフにしたマップで、地形の表示やColliderに関係なく升目を選択し、壁や通路を連続編集できるようにする。
- **実装内容**　指定したRegularCellManager配下の有効なSquareを対象に、Sceneビューのマウス位置からレイを作り、各セルのワールド位置とCell Dimensionsで決まる水平上面との交点を調べる。白枠にGrid Coordinatesを添え、選択中は水色の内枠で示す。左クリックとShift併用で選択を更新する。ブラシでは前回と今回の交点間を補間し、1ストロークのUndoをまとめる。Current CellとCurrent Unitsの両方を調べて配置セルを保護する。
- **変更した主要ファイル**　[BattleGridWindow.cs](../Editor/BattleGridWindow.cs)、[BATTLE_MAP_GUIDE.md](BATTLE_MAP_GUIDE.md)、[CURRENT_STATE.md](CURRENT_STATE.md)、[ROADMAPv2.md](ROADMAPv2.md)、本記録。
- **仕様上の変更点**　Sceneビューでの編集は初期オフ。セル選択・障害物ブラシ・通行可能ブラシを追加した。既存の一括操作と同じくSquareのIs Takenを変更し、Prefabインスタンスの差分に記録する。変更範囲はEditorと資料。戦闘、AI、TBSF本体、マップの構造は従来どおり。
- **実施したテストと結果**　Unity 6000.0.41f1の隔離プロジェクトに既存TBSFのDLL、Input SystemのDLLと最終版のツールをコピー。バッチEdit Modeで仮のManager、Renderer・ColliderなしのSquare 7個、Unit 1体をメモリ上に生成。地形・画像素材は使用していない。横8マスのうち1マスを欠けにし、2マスにユニット側だけ、セル側だけの参照を設定。判定・選択・ストローク処理を直接呼び、負座標、欠け、範囲外、境界、斜めのレイ、選択・追加・解除、単発設定、高速ドラッグ、両方向の参照保護、設定・解除のUndo／Redo、一括編集、角だけを通る線分の除外、編集終了など20項目に成功。別途、一時コピーで入力イベント種別とコントロールIDを模擬し、Alt・中・右ボタンで障害物が変化しないことを確認した。
- **既知の問題・未確認**　水平XZ盤面が対象。バッチ環境ではSceneビューの実マウス操作を再現できず、入力の取り合い、白枠・水色枠と座標の視認性、視点移動、地形越しの操作、保存後のPrefab差分は未確認。実マップの再生、戦闘、AI、TBSFの実行時処理をテストから除外した。
- **制作者が行う手動作業**　[制作ガイド第3節](BATTLE_MAP_GUIDE.md) に従いBattle_001の複製先でセル本体のMesh Rendererをオフにし、Cell Managerを指定。真上・斜めから白枠と水色枠、Shift選択、黄のセルをまたぐ両ブラシ、Ctrl+Z／Ctrl+Yを確認する。Alt＋ドラッグ、編集オフ後の地形選択を試し、保存・再読込後のIs Takenとユニット参照を確認する。Blender作業は不要。
- **次の開発候補**　試作マップで建物と判定の位置合わせ、移動経路と遮蔽を確認する。
