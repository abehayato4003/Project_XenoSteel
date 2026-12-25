# 移動・撃破エフェクトの設定手順

## 機体の移動エフェクト

1. Battle_001のアスターに使う [Player1 Unit.prefab](../Prefabs/Units/Player1%20Unit.prefab) をPrefab Modeで開く。個別機体に設定を持たせる場合は機体PrefabのVariantを使う。
2. ルートの **Xeno Steel Unit Effects → Movement Effects** を開く。Sizeは同時に使う発生点の数にする。各行でPrefabと発生点を設定する。Sizeが0、またはEffect Prefabが空欄の行は生成を省略する。

| 項目 | 設定 |
| --- | --- |
| Effect Prefab | 力場推進は `ForceFieldPropulsion`、バーニア搭載機は `ThrusterFlame` を指定する。 |
| Socket | リグ内の発生点Transformを登録する。空欄の場合は機体ルートを使う。 |
| Direction | Prefabのローカル+Zを、接続点の+X、−X、+Y、−Y、+Z、−Zのいずれかに向ける。Sceneビューでローカル軸を表示すると調整しやすい。 |
| Position Offset | ソケットのローカルXYZに沿った位置補正。入力はワールド単位。 |
| Scale | PrefabのXYZそれぞれへの倍率。例えばZのみ1.3にすると、進行方向の長さが1.3倍になる。 |
| Start Duration / Stop Duration | 運転状態への立ち上がりと、停止後に収束するまでの秒数。0で即時に切り替わる。 |

アスターの標準設定は `ChestThruster` に `ForceFieldPropulsion` を1件。Moveポーズで後方を向くローカル+Yを選び、Position OffsetのYを0.08に設定している。立ち上がりは0.14秒、収束は0.22秒。回転・姿勢・向きへの追従はソケットから取得し、機体のFBX階層にあるボーン倍率は寸法とオフセットへ掛けない。

## Prefabの見た目

- [ForceFieldPropulsion](../Prefabs/Effects/ForceFieldPropulsion.prefab) の **Xeno Steel Propulsion Mesh** でColor、Width、Height、Length、Opacity、Emissionを設定する。断面の頂点と縁を段状に配置した幾何形状が後方へ伸びる。Length Variation、Width VariationとVariation Frequencyで揺らぎを変える。
- [ThrusterFlame](../Prefabs/Effects/ThrusterFlame.prefab) も同じ項目で調整できる。WidthとHeightは噴射の横幅と縦幅、Lengthは噴射の長さ。共有の見た目を機体別に分ける場合はエフェクトPrefabのVariantを作る。
- [MechExplosion](../Prefabs/Effects/MechExplosion.prefab) はFlash、Explosion、Sparks、SmokeのParticle Systemを持つ。子のStart Delay、Burst、Start Lifetime、Start Size、Color over Lifetimeを変更したら、機体側のExplosion Lifetimeも最も長い粒子が消える時刻に合わせる。

## 撃破エフェクトを接続する

機体ルートの **Xeno Steel Unit Effects → Destruction** で、Explosion Prefabに `MechExplosion` を設定する。アスターは胸の `Chest` をExplosion Socketに使い、Destroy開始付近から0.32秒で発生する。Battle_001のShellVeilは外観のHit Socketを使い、撃破通知と同時に発生する。

- **Explosion Socket / Explosion Position Offset** で位置を合わせる。Socketの空欄は機体ルート。補正はソケットのローカル軸に沿ったワールド単位。
- **Explosion Scale / Explosion Time / Explosion Lifetime** は全体倍率、撃破通知から発生までの秒数、発生から後処理までの秒数。標準のLifetimeは1.65秒。爆発は発生時の位置にとどまり、機体が先に消えても寿命まで表示される。
- **Explosion Prefab** を空欄にすると撃破エフェクトを省略する。Destroyモーションを備えない機体にも爆発を割り当てられる。エフェクトのタイミングは、AnimatorのTrigger単体試聴と区別し、バトル中の撃破で確認する。

## 新しいエフェクトを追加する

1. UnityでエフェクトPrefabを作成し、Prefabルートの原点を発生点、+Zを伸びる方向に揃える。追従する粒子はSimulation SpaceをLocalにする。タイミングで展開を制御する場合はPrefabルートに `XenoSteelMovementEffect` を継承したコンポーネントを付け、`SetIntensity` の0から1で開始・維持、1から0で停止の外観を更新する。通常のPrefabを指定した場合は全体スケールで立ち上がりと収束を表現する。
2. 移動フックがない新規機体には、ルートへ **Xeno Steel Unit Effects** を置く。機体ルートか常時アクティブな子に **Xeno Steel Movement Effect Highlighter** を2つ置き、両方のUnit Effectsに同じコンポーネントを指定する。一方のStart Movementをオン、もう一方をオフにする。TBSF Unitの **Mark As Moving** と **Un Mark As Moving** に各Highlighterを対応させ、既存のMoveアニメーション用Highlighterもリストに入れておく。
3. 移動用はMovement Effectsに、単発の撃破用PrefabはDestructionに割り当てる。撃破用のHighlighterやAnimation Eventの追加は不要。Blenderで新しく発生点を作る場合は、追従先のボーンの子に配置してFBXを出力し、Unity側でSocketを割り当てる。

## Battle_001で確認する

1. アスターを複数マス移動させ、後方の力場が展開して方向転換に追従し、停止後に収束することをGameビューで確認する。
2. 検証用のVariantでEffect PrefabをThrusterFlameに替える。次にSizeを2にして異なるSocketへ割り当て、最後にSizeを0にして移動を試す。
3. 複製したBattle_001で、味方がもう1機残った状態でアスターを撃破する。Destroyのポーズ、閃光と火花、機体消滅後の煙、Hierarchyからの後処理を確認する。視認中の敵と視界外の敵でも試す。視認できない敵には移動エフェクトも爆発も表示されない。
4. 最後の機体を撃破した際は、勝敗判定の後、再生中の撃破エフェクトが終わるとステージ選択へ移る。保存を伴う勝利確認は検証用の進行データを使用する。

## ShellVeilの6口を調整する

[ShellVeil](../Prefabs/Units/ShellVeil.prefab) の **Xeno Steel Unit Effects → Movement Effects** で、胸部左右の末端2点と両脚の末端4点に `ThrusterFlame` を個別に指定している。登録順のボーンは `ChestThruster_l.001`、`ChestThruster_r.001`、`LegThrusterEmitter01_l`、`LegThrusterEmitter02_l`、`LegThrusterEmitter01_r`、`LegThrusterEmitter02_r`。胸部の親と子を二重登録しない。Moveをプレビューし、噴射口から外へ伸びる方向をSceneのLocal軸で選ぶ。今回は全6口がそれぞれのローカル+Y。

**Scale** は胸部が (0.22, 0.22, 0.48)、脚部が (0.17, 0.17, 0.36)。行ごとにXで幅、Yで高さ、Zで長さ、**Start Duration** と **Stop Duration** で展開と収束を変更できる。初期値は0.11秒と0.15秒。Battle_001で移動を開始し、背面から追従と噴射方向を確認する。移動終了後はIdle姿勢へ戻り、停止時間を過ぎると炎が消える。[移動の確認画面](../../../Docs/Screenshots/Ver11/Move.png)
