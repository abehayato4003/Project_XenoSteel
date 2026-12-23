# 戦場のライティングを調整する

[Battle_001](../Scenes/Battle/Battle_001.unity) は、アライヴァルダウン後のレイヤードフロントを想定して、少し暖かい斜光、灰色の環境光、控えめな発光を組み合わせている。設定はUnityのLight、Lightingウィンドウ、Volume Profile、Cameraにある。

## Battle_001の調整箇所

| 調整したいもの | Unityで開く場所と操作 |
| --- | --- |
| 光の方向・色・強度 | Hierarchyで **Battle Key Light** を選択。TransformのRotation Xで太陽高度、Yで光の方角を変える。Lightの **Color Temperature**、**Color**、**Intensity** で直射光を調整する。移動中の装甲と建物の影をGameビューで確認する。 |
| 影の濃さと接地 | **Battle Key Light → Shadows** のStrengthで濃さ、BiasとNormal Biasで影と足元の位置を調整する。細かい縞が出る場合はBiasを少し上げ、影が足元から離れる場合は下げる。距離、カスケード、解像度は品質別のURP Assetが管理する。 |
| 環境光 | **Window → Rendering → Lighting → Environment** を開く。**Environment Lighting → Source → Gradient** のSky、Equator、Groundを調整する。Skyは上面、Equatorは側面、Groundは下向きの面と影側の見え方に効く。視界用のユニットライトは機体の表示制御と連動するため、マップ全体の明るさにはこの環境設定を使う。 |
| 金属の反射 | 同じEnvironmentタブの **Environment Reflections → Source → Custom** でHDR Cubemapを指定し、Intensity Multiplierで調整する。Battle_001は空だけを焼いた `LayeredFrontSkyReflection` を使う。Skybox Materialの色を変えたときは、反射側も差し替えると色味を揃えられる。 |
| 画面全体の明るさ・色温度・彩度 | **Battle Global Volume → Profile** の **Color Adjustments** でPost Exposure、Contrast、Saturationを調整する。**White Balance → Temperature / Tint** は画面全体の色かぶり、**Tonemapping** は明暗の収まりを調整する。光源だけを暖める場合はLightのColor Temperatureを使う。 |
| 発光の見え方 | Volumeの **Bloom → Threshold / Intensity / Scatter** でにじみの開始輝度、量、広がりを調整する。特定の機体や武器を調整する場合は派生のMaterialやPrefabを作り、URP/Litの **Emission**、BeamBladeや推進Prefabの **Emission**、各粒子用Materialの **Tint** を設定する。 |
| 輪郭のジャギー | **Main Camera → Rendering → Anti-aliasing** のSMAAを調整する。**Post Processing** を有効にし、Volume MaskがVolumeのGameObject Layerを含んでいることを確認する。 |

BattleCanvasとTacticalMapCanvasはScreen Space - Overlay。画面全体の色を調整した後は、機体情報、スキル名、レーダー領域が読めることを確認する。青灰色の移動・射程、赤い対象範囲、機体マーカーは通常の戦闘カメラで見比べる。

設定の基準値は主光源のRotationが `(40°, −94°, 0°)`、色温度5300 K、Intensity 0.86、影のStrength 0.80。反射強度は0.72。VolumeではBloomの閾値1.25・強度0.15、Post Exposure −0.10、Contrast 5、Saturation −6、White BalanceのTemperature −3を使用している。

## 別の戦闘マップへ複製する

1. Battle_001を土台にする場合はProjectウィンドウでシーンを複製する。既存の別マップへ適用する場合は、そのシーンの主光源とGlobal Volumeを探し、Battle_001のLightとVolumeの値を移す。シーンに主光源とGlobal Volumeを各1つ置き、LightingのSun SourceへそのLightを登録する。
2. `Battle_001_Lighting` の **Battle_001_Volume.asset** を複製し、新マップのGlobal VolumeのProfileへ割り当てる。Main CameraでPost ProcessingとVolume Maskを合わせる。元のProfileを共有すると編集が両マップに適用される。
3. LightingのEnvironment設定はシーンごとに調整する。空色を変える場合は **LayeredFrontSky.mat** を複製し、そのシーンのSkybox Materialへ割り当てる。屋外・宇宙などで別の反射が必要なら、対象のCubemapをEnvironment ReflectionsのCustomへ指定する。
4. Skyboxから反射を作り直す場合は、検証用の空シーンに同じSkyboxと主光源を設定し、**GameObject → Light → Reflection Probe** を追加する。Typeを **Custom**、Culling Maskを **Nothing**、Clear Flagsを **Skybox**、HDRをオンにして **Bake** し、保存したCubemapを戦闘シーンのEnvironment Reflectionsへ指定する。戦闘中の機体を映さない空だけの反射を使う場合は、戦闘シーンへProbeを置く必要はない。
5. Gameビューの1920×1080と1280×720で、味方の装甲、足元の影、各マーカー、視界外の敵とレーダーを確認する。明るさを変えた後は、ビームサーベル、力場、撃破の閃光にも白飛びやにじみが出過ぎないかを見る。

Unity標準の設定項目は[Lightingウィンドウ](https://docs.unity3d.com/6000.0/Documentation/Manual/lighting-window.html)、[Reflection Probe](https://docs.unity3d.com/6000.0/Documentation/Manual/class-ReflectionProbe.html)、[URPのアンチエイリアス](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/anti-aliasing.html)を参照。
