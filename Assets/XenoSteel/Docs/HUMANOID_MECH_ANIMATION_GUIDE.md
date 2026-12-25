# 共通リグとアニメーションの運用

このプロジェクトの共通人型機体はUnityの **Generic** リグで骨階層を共有する。アセット名の `Humanoid` は機体の種類を表す。UnityのHumanoid Avatarによるリターゲットは使用しない。

## FBXとボーンパス

- 機体FBXは `Assets/XenoSteel/Art/Models/Mechs/Aster/Aster.fbx`。AnimatorはFBXの最上位GameObjectに置く。モデルとモーションが共有する階層は `アーマチュア.001/Root/Hip` で、Chest、Head、左右の腕、脚が続く。BlenderでArmatureオブジェクト、ボーン名、親子関係、基準姿勢と軸を揃える。左右のサフィックスと大文字小文字も合わせる。
- モーションFBXは [Art/Animations/Common/HumanoidMech](../Art/Animations/Common/HumanoidMech) の `Humanoid_Idle.fbx`、`Humanoid_Move.fbx`、`Humanoid_Destroy.fbx`。各FBXは `Scene` テイク1本。Generic、Avatar DefinitionをNo Avatar、Optimize Game Objectsオフ、Import Animationオン、**Preserve Hierarchyオン**。アニメーションだけのFBXではPreserve Hierarchyを外すとUnityが最上位のArmatureノードを取り除き、モデルとのボーンパスがずれる。
- 各テイクは24 fpsの1～22フレーム（0.875秒）。クリップ名はIdle、Move、Destroy。IdleとMoveはLoop Timeオン。今回のIdleは固定姿勢のクリップ。Destroyはオフ。ルート回転・垂直・水平変位はBake Into Poseに設定。モデルAnimatorのApply Root Motionはオフ。グリッド上の座標はTBSFの移動を使う。
- 次の機体で共有クリップを使う前に、Unity上でモデルの各ボーンパスとモーションのパスを照合する。特に `アーマチュア.001` の末尾、メッシュとArmatureを同階層に置くこと、モデルとモーションの変換スケールが一致していることを確認する。インポート後にPrefab上でボーン名を変更するとバインディングが外れる。

## Controllerと再生フック

[HumanoidMech.controller](../Art/Animations/Common/HumanoidMech/HumanoidMech.controller) をモデルAnimatorへ割り当て、AvatarはそのモデルFBXのGeneric Avatarを使う。モデルの子に個別補正を置き、表示ルートは機体の向きと簡易攻撃演出に使う。

| 状態 | 再生経路 | AnimationHighlighter |
| --- | --- | --- |
| Idle | Base Layerの初期状態。移動後に戻る | UnitのUn Mark As Movingに `MoveEnd`、Delay 0 ms |
| Move | 移動コマンド開始から終了まで | UnitのMark As Movingに `MoveStart`、Delay 0 ms |
| Attack | Idleから `AttackTrigger` で入り、Exit Time 1でIdleへ戻る | スキルのNormalMotionから開始 |
| Destroy | Any Stateから一度再生 | UnitのMark As Destroyed Fnに `Destroy`、Delay 875 ms |

3つのHighlighterのAnimatorには同じモデルAnimatorを割り当てる。撃破時は既存のTBSFフローで戦闘上の除外が先に行われ、演出待ちのあとにGameObjectが破棄される。試聴だけなら、Play Modeで対象のAnimatorを選び、Parametersの`Destroy` Triggerを押す。試聴時は演出の終端姿勢で止まる。通常の撃破を実際に確認するには、検証用に複製したBattle_001で味方がもう1機残った状態でアスターを撃破する。

## 武器と演出用ノード

| FBXのノード | 現在の接続と使用方法 |
| --- | --- |
| `Hand.r/HandWeapon.r` | Attack PresentationのWeapon Socketに接続。武器PrefabのGrip Socketをこの位置と回転に合わせる |
| `Hand.l/HandWeapon.l` | 左手の武器接続候補。左手装備を採用するときにWeapon Socketを差し替える |
| `Hand.r/Blade.r`、`Hand.l/Blade.l` | アスターのBlade Socketは右側の `Blade.r`。左側は別の演出で使用する場合の候補 |
| `Chest` | Attack PresentationのHit Socketに接続 |
| `ChestThruster` | アスターの力場推進の発生点。方向とオフセットはユニットPrefabのMovement Effectsで調整する |

上記はFBXからリグの子Transformとして取り込まれる。武器を追加するときは、武器PrefabのXenoSteelWeaponSocketにGrip SocketとEffect Socketを指定する。Grip Socketが空欄の場合は武器Prefabの原点を使う。BeamBladeはTipを登録し、そこから軌跡を生成する。刀身や射撃方向には発生点のローカル+Z、上には+Yを合わせる。アスターのArmatureはUnity上でスケール100。装着時は武器とエフェクトの寸法にボーン倍率を掛けない。[BlenderとUnityでの設定手順](COMBAT_PRESENTATION_GUIDE.md)

刀身や発光の軸だけを変える場合は、機体のBlade Direction・Effect Direction、または武器のEffect Directionを使う。既存の接続点とエフェクトPrefabをそのまま使い、ローカル6方向から選べる。[Inspectorの設定手順](COMBAT_PRESENTATION_GUIDE.md)

移動の開始と停止は、Move用AnimationHighlighterと同じUnity Unitのリストからエフェクト用Highlighterを呼ぶ。撃破エフェクトは既存の撃破通知を購読し、Destroyの再生と並行する。[移動・撃破エフェクトの設定手順](MOVEMENT_AND_DESTRUCTION_EFFECTS_GUIDE.md)

## 攻撃クリップの追加

提供された [Aster_BeamSaber.fbx](../Art/Animations/Aster/Aster_BeamSaber.fbx) は `Scene` テイクの1～25フレーム、24 fps、1秒。Generic、No Avatar、Preserve Hierarchyオン、Optimize Game Objectsオフ。クリップ名を `Aster_BeamSaber` とし、Loop Timeをオフ、ルート回転・垂直・水平変位はBake Into Poseにする。共通Idleと30本の変換パスが一致する。

`HumanoidMech.controller` のAttackは共通の `AttackSlot` を使用する。機体PrefabのXenoSteelAttackPresentationで **Attack Slot** に `AttackSlot.anim` を指定する。機体のOverridesから参照する各NormalMotionに **Attack Animation** と **AttackTrigger** を指定すると、発動ごとにその機体の実行時Override Controllerで置き換わる。`Aster.overrideController` のサーベルは初期設定として使われる。新しい兵装はPresentation DataとSkillの組を追加する。[新規武器のBlender・Unity操作](COMBAT_PRESENTATION_GUIDE.md#射撃兵装を追加する)

## ShellVeilの専用クリップ

`Art/Animations/ShellVeil/ShellVeil.overrideController` の元Controllerは共通Generic。IdleとDestroyを共有し、Moveを `ShellVeil_Move`（Loop Timeオン）に差し替えた。Attackの初期値は `ShellVeil_Machinegun`。近接時は機体のOverridesに登録した `ShellVeil_Melee` へ実行中に切り替える。攻撃クリップはループオフ。インポートした3本は各約0.79秒。再取り込み時はPreserve Hierarchyをオンにし、Animationウィンドウで手と推進器のパスをモデルと照合する。左右を併用する手順は[複数装備の設定](COMBAT_PRESENTATION_GUIDE.md#shellveilと複数装備の設定)を参照。
