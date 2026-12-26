# 戦闘マップ制作ガイド

Unity 6000.0.41f1。最初は [Battle_001](../Scenes/Battle/Battle_001.unity) の複製で、床1枚と壁1枚を使って試す。地形モデルを見た目に、CellManager配下のSquareを戦闘判定に使う。現行の盤面は水平なXZ平面で、上下に重なる階層や起伏への自動追従は扱わない。

## 1. 配線を引き継ぐ

1. 編集中のシーンを保存するか、ディスク上の保存済み版を使うか決める。Projectで `Assets/XenoSteel/Scenes/Battle/Battle_001.unity` を選び、Ctrl+Dで複製して未使用の名前にする。以下では `Battle_MapTest` とする。複製だけを開き、Hierarchyのシーン名を確認する。
2. 最初の動作確認では既存のCellManager、UnitManager、GridController、PlayerManager、カメラ、EventSystem、UIを残す。セルの編集はシーン内のPrefabインスタンスに限定する。OverridesのApply Allは元マップにも影響する。
3. 勝利時に初任務のクリア情報が保存されるため、再生前に [Stage_001.asset](../Data/Stages/Stage_001.asset) を複製し、Stage IdとStage Numberを未使用の値、Stage Nameを仮名、Battle Scene Nameを `Battle_MapTest` にする。Next Stage Idを確認し、複製シーンの XenoSteelGameResultHandler → Stage Data に新データを割り当てる。

## 2. セルを用意する

### 既存マップを編集する場合

保存済みのBattle_001を調べると、CellManager直下には [FloorCity_Cell](../Prefabs/Cells/City/FloorCity_Cell.prefab) 283個と [RoadCity_Cell](../Prefabs/Cells/City/RoadCity_Cell.prefab) 218個がある。いずれもSquare。座標はXが−1〜22、Yが−3〜19で、501個すべて一意。矩形の一部に欠けがある。

- [RegularCellManager](../../TBSFramework/Scripts/cells/RegularCellManager.cs) は初期化時にアクティブな子孫のCellをGrid Coordinatesで辞書に登録する。同じ座標を重複させると登録に失敗する。Transformだけを移動しても論理座標は変わらない。
- CellManagerは原点、回転なし、Scale 1。論理座標 (i, j) のセル中心は (i + 0.5, 0, j + 0.5)。例として (2, 3) は (2.5, 0, 3.5)。1マスは1×1、上面はY=0.5。移動コストの基準は1。隣接は上下左右の4方向。
- 数マス増やすなら未配置のRoadCity_CellをCellManager直下に置き、SquareのGrid CoordinatesとTransformを両方入力する。古いセルを残したまま同じ座標に重ねない。

### 別サイズの矩形を生成する場合

**Window → Grid Helper の Generate scene はシーンを消去して生成し、Undo履歴もクリアする。** Clear sceneも既存オブジェクトを削除する。必ず使い捨ての空シーンを単独で開いて行う。

1. File → New SceneでEmptyを選ぶ。Grid Helper → Grid generationでHuman players NoとAI players Noを各1、Is 2Dをオフ、Cell Prefabに `Assets/XenoSteel/Prefabs/Cells/City/RoadCity_Cell.prefab` を指定。Map WidthはX方向、Map HeightはZ方向。まず8×8でGenerate sceneを押す。
2. [四角形ジェネレーター](../../TBSFramework/Editor/GridGenerators/RectangularSquareGridGenerator.cs) は (0, 0) から生成する。最初のセルの位置 (0.5, 0, 0.5)、最後の座標 (7, 7)、Movement Cost 1、Is Takenオフを確認。生成したCellManagerの直下のセルだけを選び、Ctrl+Cでコピーする。
3. 元の戦闘シーンから作った**別の作業用複製**を開き、古いUnitManager配下の機体とCellManager配下の旧セルを置き換える。削除前に別名でバックアップし、両Manager本体は維持する。HierarchyでCellManagerを選択し、Paste As Childで貼り付ける。配置をやり直し、古いセルを参照していた項目のMissingと座標重複を確認する。生成用シーンのカメラや管理オブジェクトは持ち込まない。

## 3. Sceneビューでセルを選び、障害物を設定する

1. Edit Modeで **Tools → XenoSteel → Battle Grid** を開き、複製先のCellManagerを **Cell Manager** 欄にドラッグする。緑は通行可、赤は障害物、黄はユニット参照あり。ウィンドウを閉じると升目が消える。
2. **Sceneビューで編集** をオンにする。各Squareのワールド位置とCell Dimensionsから水平な上面を求める。セル本体のMesh Rendererがオフでも、地形やColliderの有無にかかわらず判定できる。白枠と座標がマウス位置、水色の内枠が選択中のセル。建物の裏を編集するときは真上から見る。
3. **セル選択** で左クリックするとセル本体がHierarchyとInspectorにも反映される。Shift＋左クリックで追加・解除する。編集可能数を確認し、**障害物に設定** または **通行可能に戻す** でまとめて変更する。Hierarchyからの複数選択も使える。
4. **障害物ブラシ** で左クリックすると赤、**通行可能ブラシ** で緑に変わる。左ボタンを押したままドラッグすると、線分が通ったセルを連続編集する。Ctrl+Zで1ドラッグ分を戻し、Ctrl+Yでやり直す。結果を確認してシーンを保存する。
5. Alt＋ドラッグや中・右ボタンは視点操作に使う。地形や機体を通常選択するときは **Sceneビューで編集** をオフにする。Cell Managerを変更すると編集はオフに戻る。
6. 指定Manager配下の有効なSquareのIs Takenだけが編集対象。ユニットのCurrent Cell、セルのCurrent Unitsのどちらか一方でも参照があれば、ブラシと一括変更の両方で保護する。黄のセルは両側の配置情報を確認する。Play中・Prefab Mode・非アクティブシーンでは操作できない。
7. 1セルならInspectorのSquare → Is Takenでも変更可能。FloorCity_Cellの既定はオン、RoadCity_Cellはオフ。Grid HelperのTile paintingはセル自体を交換するため、既存の参照を保ちたい場所ではBattle Gridを使う。

| Squareの状態 | 戦闘での扱い |
|---|---|
| Is Takenオフ、Current Unitsが空 | 通行可。地形モデルの壁を置いただけでは通行や視界を遮らない。 |
| Is Takenオン、Current Unitsが空 | 通過・停止を禁止。視線の途中にあればその先を遮る。障害物セル自体は攻撃対象から除外。 |
| Is Takenオン、Current Unitsに機体あり | 占有中。固定障害物としては視界を遮らない。 |

[移動](../../TBSFramework/External/tbsf-common/common/units/MoveComponent.cs) はIs Takenを参照する。[視界](../Scripts/Infomation/XenoSteelVisionSystem.cs) は距離と途中のセルを調べ、[攻撃](../Scripts/Combat/XenoSteelAttackTargeting.cs) は対象の障害物判定や武器の範囲を使う。[Radar](../Scripts/Infomation/XenoSteelRadarSystem.cs) は距離や探知性能で判定する。見通しが遮られてもRadarに反応し得る。セルを削除すると視線の途中で座標が見つからず判定を通過するため、壁の下にも障害物セルを残す。

## 4. 地形とクリック判定を分ける

1. Blenderで1マスをUnityの1単位に合わせ、床と建物を独立したモデルとして出力する。UnityでCellManagerと並ぶ空の親を作り、モデルをその下へ置く。床上面をY=0.5、マス境界を整数X/Zに合わせる。柱や壁の占有範囲を上から確認し、対応セルに障害物を設定する。
2. 表示用モデルのImport SettingsでGenerate Collidersをオフにし、床や建物にクリックを横取りするColliderがないか確認する。必要な物理Colliderを残す場合は専用Layerに分け、Main CameraのPhysics Raycaster → Event MaskからそのLayerを外す。セルと機体のLayerは含める。Grid Helperの3D選択はPhysics.Raycastを使うため、配置作業時は手前の地形Colliderを一時的に無効にする。
3. CellManager配下のセル本体を複数選択し、Inspectorで**ルートのMesh Rendererだけ**チェックを外す。セルのGameObject、Square、Box Collider（1×1×1）、Highlighters、RangeOverlayを維持する。セル本体はPhysics RaycasterとEventSystemからクリック・ホバーを受ける。子のRangeOverlayはY=0.504で、[BattlefieldHighlighter](../Scripts/Combat/BattlefieldHighlighter.cs) が必要時にRendererを有効にする。機体マーカーはUnit側で管理する。
4. Sceneビューの確認用升目はBattle Gridで表示する。ゲーム中に常時表示する升目が必要なら地形側のテクスチャ等で対応する。標高を変える場合も既存フィルターと範囲表示は平面なので、まず歩行面を同じ高さにそろえる。

## 5. 初期配置を合わせる

1. 既存の機体を動かす場合はUnitManagerの子の機体ルートを選ぶ。移動元のSquare → Current Unitsからその機体を外し、空き地に戻すならIs Takenをオフにする。
2. 移動先は緑の空きセルを選ぶ。機体のUnit → Current Cellに対象のSquareを指定し、機体ルートのワールド位置をセル中心に合わせる。移動先のCurrent Unitsにその機体を1件だけ登録し、Is Takenをオンにする。Player Numberは味方0、敵1。PrefabへApplyせずシーンに保存する。
3. 新規配置はWindow → Grid Helper → Unit paintingでUnit prefabに味方の `Player1 Unit` または敵の `ShellVeil`、Player numberに0または1を指定。Enter Unit Edit Modeを押し、空きセルを1回クリックしてExit Unit Edit Modeで終了する。親がUnitManagerであること、両側の参照、Is Taken、陣営、座標を確認する。既存の機体固有設定を引き継ぐ場合は複製シーン内の既存機体を優先する。
4. 調査時のBattle_001では機体参照4件のセルでIs Takenがオフだった。複製先で開始時の占有を確認する。Grid HelperはIs Takenを見て配置するため、黄の位置への重複配置に注意する。機体を削除した後も元セルの参照と占有を確認する。

## 6. シーンの参照を確認する

| 選択対象 | Inspectorで確認する箇所 |
|---|---|
| GridController | Cell Manager、Unit Manager、Player Managerを同名の親のコンポーネントへ割り当て、Turn Resolverを維持。CellManager以下は有効なSquare、UnitManager以下は味方・敵。PlayerManagerのPlayer_0とAI_Player_1はそれぞれ0と1。 |
| XenoSteelVisionManager | Vision FilterとTactical Mapを同シーン内の参照にする。Vision FilterのFilter MaterialはCellVisionFilter、Cell Sizeは1×1、Surface Offsetは0.502。Vision Light ReceiversのTerrain Rootsに新しい地形の親と建物を登録。機体は含めない。 |
| 視界とRadar | 機体のUnit DataでVision RangeとRadar Rangeを確認。既存のXenoSteelInformationManager、XenoSteelEnemyInformationManager、TacticalMapとミニマップを引き継ぐ。Radarの距離判定はGridControllerのCellManagerとUnitManagerを使う。 |
| 照明 | 主光源、Vision LightのVision Terrain、Main CameraのPost Processingを確認。Global VolumeのProfileを複製して割り当てる。[ライティングガイド](BATTLE_LIGHTING_GUIDE.md)を参照。 |
| XenoSteelPlayerDefeatCondition、XenoSteelEnemyDefeatCondition | 両方のUnit Manager、Player Manager、Grid Controllerを同じシーンの各ManagerとControllerに接続。0全滅で敗北、1全滅で勝利。 |
| XenoSteelGameResultHandler | Grid Controllerと新しいStage Dataを確認。勝利でクリア記録を更新し、結果処理後はStageSelectへ戻る。 |

単体テストは複製シーンから開始できる。選択画面に公開する段階で、File → Build ProfilesのScene Listに新シーンを追加し、StageSelectシーンのXenoSteelStageSelect → Stagesに新しいStage Dataを登録する。既存のStage Idとシーン名の重複を避ける。

## 7. 複製先での短い確認

- 保存して開き直し、Consoleに座標重複や参照エラーがないこと、赤・緑・黄と初期位置が一致することを確認。Battle Gridを閉じる。
- Playでセルの立方体が消えた状態で地面をクリックし、ホバー、移動範囲、経路、攻撃範囲、機体マーカーを確認する。障害物を迂回し、壁の上に停止できないことを試す。
- 味方と敵の間に障害物を1枚置き、視界内の直線上で壁の前後の視認とRadar、ミニマップを比較する。移動・ターン変更後のフィルター、斜めから見た床のちらつき、建物の受光を確認する。
- テスト用の進行データで敵全滅と味方全滅を別々に試し、勝敗、ステージ選択復帰、解放先を確認する。終了後に複製シーン以外のPrefabや共有素材へ変更が波及していないか確認する。
