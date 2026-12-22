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
| Destroy | Any Stateから一度再生 | UnitのMark As Destroyed Fnに `Destroy`、Delay 875 ms |

3つのHighlighterのAnimatorには同じモデルAnimatorを割り当てる。撃破時は既存のTBSFフローで戦闘上の除外が先に行われ、演出待ちのあとにGameObjectが破棄される。試聴だけなら、Play Modeで対象のAnimatorを選び、Parametersの`Destroy` Triggerを押す。試聴時は演出の終端姿勢で止まる。通常の撃破を実際に確認するには、検証用に複製したBattle_001で味方がもう1機残った状態でアスターを撃破する。

## 武器と演出用ノード

| FBXのノード | 現在の接続と使用方法 |
| --- | --- |
| `Hand.r/HandWeapon.r` | Attack PresentationのWeapon Socketに接続。武器Prefabの原点をグリップにする |
| `Hand.l/HandWeapon.l` | 左手の武器接続候補。左手装備を採用するときにWeapon Socketを差し替える |
| `Hand.r/Blade.r`、`Hand.l/Blade.l` | 手に追従する刀身の起点候補。恒久的な用途を決める前に位置と向きを確認 |
| `Chest` | Attack PresentationのHit Socketに接続 |
| `ChestThruster` | 胴体の噴射演出候補 |

上記はFBXからリグの子Transformとして取り込まれる。武器を追加するときは、武器Prefabの `XenoSteelWeaponSocket.effectSocket` に銃口または刀身の起点を設定する。手に直接出す演出を採用した場合は、機体のEffect Socketに使用するノードを指定する。現在のEffect Socketは空欄。アスターのArmatureはUnity上でスケール100なので、武器はアタッチ時のワールド寸法を確認し、必要に応じて武器Prefabの子でスケール・回転を補正する。刀身や射撃方向には発生点のローカル+Z、上には+Yを合わせる。

## 攻撃クリップの追加

旧 `アーマチュア|Aster_BeamSaber` は旧アスター専用のバインディングを使う。現行 [BeamSaber.asset](../Data/Units/PresentationData/BeamSaber.asset) は既存SimpleMotionで表示ルートを0.20だけ前に出し、0.30秒で往復させる。命中時刻は正規化0.50。新しい攻撃素材ができたら、共通リグのボーンパスを確認した上で専用のNormalMotionとTriggerを [演出ガイド](COMBAT_PRESENTATION_GUIDE.md) の手順で接続する。命中はImpact Timeを使う。
