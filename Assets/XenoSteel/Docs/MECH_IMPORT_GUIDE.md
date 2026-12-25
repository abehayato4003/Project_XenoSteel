# 人型機体のインポートとユニットPrefab作成

対象は Unity 6000.0.41f1 のURPプロジェクト。以下のアセットパスは `Assets/XenoSteel/` からの相対表記。アスターの実例は [Player1 Unit](../Prefabs/Units/Player1%20Unit.prefab) を参照。

## 1．モデルとマテリアル

1. BlenderからMesh、共通Armature、必要な接続用ノードをFBXで出力し、`Art/Models/Mechs/<機体名>/` に置く。モデルとモーションは同じFBX軸・単位・骨階層を使う。UnityでFBXのRigを **Generic / Create From This Model**、Optimize Game Objectsをオフにする。アスターのModelはScale Factor 1、Convert Unitsオン、Bake Axis Conversionオフ。別FBXからモーションを供給するため、モデルFBXのImport Animationはオフ。
2. テクスチャを `Art/Textures/Mech/<機体名>/` に置く。アスターはSubstance Painterで出力した2048×2048の1001タイル4枚をURP/LitのOpaqueマテリアル [Aster_Shared](../Art/Materials/Mech/Aster/Aster_Shared.mat) に使用する。

| ファイルの末尾 | UnityのTexture Type | マテリアルの項目 |
| --- | --- | --- |
| `AlbedoTransparency.1001.png` | Default、sRGBオン | Base Map。アスターの画像はRGB |
| `MetallicSmoothness.1001.png` | Default、sRGBオフ、Alpha SourceはInput Texture Alpha | Metallic Map。Rに金属度、Aに滑らかさ。Smoothness SourceはMetallic Alpha |
| `Normal.1001.png` | Normal map | Normal Map |
| `Emission.1001.png` | Default、sRGBオン | Emission。アスターは色を白にして書き出し色を使用 |

3. FBXのMaterialsタブでMaterial Slotを共有マテリアルにリマップする。アスターは埋め込み名 `Shared_texture` をリマップし、11個のSkinnedMeshRendererで共有。斜めから照明を当ててベース色、法線の凹凸、金属反射と発光を確認する。

## 2．ユニットPrefab

1. 既存ユニットから新規機体用のPrefabを作る。モデル専用の子を用意し、その下へモデルFBXをPrefabインスタンスとして配置。アスターでは `Player1 Unit/Aster Visual/Aster`。機体の正面を表示ルートの+Zへ向け、足元をセル面に合わせる。位置・回転・一様スケールは子のモデル側で調整する。アスターのモデル子は一様0.75、Y位置−0.041、正面のY回転0°。
2. 既存のUnit、能力、Unit Data、マーカー、クリック用Collider、PopupPoint、視界ライトは引き継ぐ。XenoSteelUnitFacing、XenoSteelUnitVisibility、XenoSteelAttackPresentationは表示ルートを参照。Attack PresentationのAnimatorにはモデル子のAnimatorを指定する。
3. [共通リグ運用手順](HUMANOID_MECH_ANIMATION_GUIDE.md)に沿ってAnimatorと移動・撃破のHighlighterを接続。武器と発生点は同手順および[戦闘演出の制作手順](COMBAT_PRESENTATION_GUIDE.md)を参照。
4. シーンに配置して初期セルとUnit Dataを設定し、Damage Canvasと味方Attack AbilityのInformation Managerをシーン側で接続する。Battle_001の味方2機は同一のPlayer1 Unit Prefabを使うため、今回のPrefab更新が両機に反映される。

## 3．盤面での確認

- Battle_001のGameビューで1マスに対する幅、足元、前後左右の向き、UnitHighLightのクリック範囲を確認する。アスターのクリック範囲は既存の幅・奥行き1.2。モデル子にColliderは付けない。
- ターン開始時にカメラがUnitルートの上方1.2を中央に捉え、移動ではカメラの自動中央寄せが再発火しないことを確認する。
- IdleとMoveの足元、建物沿いの見え方、モデルの影、武器の握り位置を必要なズームで確認する。機体が見えない場合はリマップ先、AnimatorのAvatar、Visibilityの表示ルート、スケールを確認する。

## ShellVeilの導入例

[モデル](../Art/Models/Mechs/ShellVeil/ShellVeil.fbx) はGeneric、Create From This Model、Preserve Hierarchyオン、Optimize Game ObjectsとImport Animationオフ。専用武器FBXは [MaeveMP](../Art/Models/Weapons/Maeve_MP.fbx) と [CombatKnife](../Art/Models/Weapons/CombatKnife.fbx)。3モデルの各4枚のテクスチャからAlbedo、Normal、Metallic/Smoothness、EmissionをURP/Litに割り当てた。Normalは法線、金属度はリニア。素材画像の修正や再出力は不要。

[機体Prefab](../Prefabs/Units/ShellVeil.prefab) の `ShellVeil Visual` 以下にあるモデルのScaleは0.75、Local Position Yは0.54。外観の足元を調整する場合はモデル子を操作する。ゲーム上の大きさと判定はUnit、Cell、UnitData、ハイライト側で管理する。アニメーション接続は[専用クリップ](HUMANOID_MECH_ANIMATION_GUIDE.md#shellveilの専用クリップ)を参照。
