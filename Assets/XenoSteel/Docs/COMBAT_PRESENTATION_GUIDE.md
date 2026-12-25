# 戦闘演出の制作手順

移動時の推進表現と撃破時の爆発は[移動・撃破エフェクトの設定手順](MOVEMENT_AND_DESTRUCTION_EFFECTS_GUIDE.md)を参照する。

マップごとの環境光、反射、影、Bloomの設定は[戦場のライティング調整手順](BATTLE_LIGHTING_GUIDE.md)を参照する。

基準は Unity 6000.0.41f1、URP、`Assets/XenoSteel/Scenes/Battle/Battle_001.unity`。以下のパスは `Assets/XenoSteel/` からの相対表記。

## 現行アスターの再生設定

Battle_001のアスター2機は、共通Genericリグとアスター用のAnimator Override Controllerを使用する。インポート、Animator、接続点は[機体の導入手順](MECH_IMPORT_GUIDE.md)と[共通リグ運用手順](HUMANOID_MECH_ANIMATION_GUIDE.md)を参照。

## まずビームサーベルを確認する

`Player1 Unit` の1枠目は `Data/Units/Skills/Aster_BeamSaber.asset`。Line、射程2、幅1、単体、EN40、DamageEffectのpower 100。共通演出は `Data/Units/PresentationData/BeamSaber.asset` のSimpleMotion。アスターはPrefabのOverridesから [AsterBeamSaber.asset](../Data/Units/PresentationData/AsterBeamSaber.asset) を使い、右腕の `Blade.r` から直接刀身を展開する。

| 制作するもの | 最小構成 | 用途 |
| --- | --- | --- |
| 機体 | アスターは既存FBXを利用可。新機体はメッシュ、マテリアル、リグ、待機・攻撃Action | Animatorで再生 |
| 武器 | 武器モデル、URPマテリアル、握り位置と発生点のTransform | 手に追従するPrefab |
| 攻撃エフェクト | 刀身や軌跡。または射撃時の発光・煙 | 武器か機体の発生点に追従 |
| 被弾エフェクト | 火花や短い閃光 | 視認中の被弾点に命中時に生成 |
| 音声 | 起動音、振り音、命中音など短いAudioClip | スキルごとの指定時刻に再生 |

モデル形状、握りの位置・向き、発光の見え方、当たりフレーム、音量と余韻は制作者が実素材で調整する。新機体ごとのC#編集は不要。

## 1．BlenderからUnityへ

1. 機体のルートと外観を分ける。待機・攻撃のルートは原点に置き、前進や振り抜きを子ボーンで作る。終端姿勢は待機へ戻しやすくする。
2. 手のボーン配下に機体側の握り位置、胴体に被弾位置を作る。固定砲なら機体に銃口を追加。武器モデルは別FBXにし、握る位置に `Grip`、刀身や銃口の根元に `Emitter` のEmptyを置く。武器FBXのルート原点は制作しやすい位置に置ける。Emptyは武器と一緒に出力する。
3. 握り位置の軸を機体の装着点に合わせ、Unityで発生点のローカル+Zが刀身や射出の方向、+Yが上になるかを確認する。表示モデルのサイズはBlenderで揃え、接続用Transformのスケールは1を基準にする。寸法の補正はUnityの武器Prefabの子にあるモデルで行える。
4. FBXは選択物のみを出力。機体はMesh、Armature、必要なEmpty、アニメーションのベイクを含める。末端ボーンの自動追加はオフ。非変形ボーンの接続点を使う場合は変形ボーン限定を外す。別FBXのモーションも同じ階層と基準姿勢で出力する。
5. Unityでスケールと正面を既存機に合わせる。RigはGeneric、Optimize Game Objectsはオフ、AnimationはImport Animationをオン。攻撃の範囲を切り出し、Loop Timeはオフ。AnimatorのApply Root Motionもオフ。モーション別FBXは同一機体のAvatarと階層を照合する。
6. Ver.4までのアスターで参照していたのは `Prefabs/Units/Mechs/Aster/アスター.fbx` の `アーマチュア|Aster_BeamSaber`（0～20フレーム、約0.833秒）。同名の別FBXと取り違えない。

## 2．Animator Controller

- Base Layerの初期状態を待機にする。Trigger型のパラメーターを追加し、待機から攻撃への遷移条件に指定。Has Exit Timeはオフ、Transition Durationはまず0にする。
- 攻撃StateのMotionに、演出データのAttack Animationと同じClipを指定。Speedはまず1。攻撃から待機へはHas Exit Timeオン、Exit Time 1で戻す。攻撃の途中で別Stateへ抜ける条件は外す。
- 共通 `HumanoidMech.controller` を使用する機体では、XenoSteelAttackPresentationの **Attack Slot** に `Art/Animations/Common/HumanoidMech/AttackSlot.anim` を設定する。NormalMotionの **Attack Animation** を発動ごとにその機体専用の実行時Override Controllerへ設定し、同じ `AttackTrigger` を使う。既存のアセット上のOverrideは初期値として読み込む。Attack Slot欄を空にした従来型のControllerでは、指定ClipがAnimatorに登録されている必要がある。
- 旧 `Prefabs/Units/Mechs/AsterController.controller` は `Aster_Rest → Aster_BeamSaber → Aster_Rest`、Triggerは `AttackTrigger`。移動Stateへの条件なし遷移は解除済み。
- **Animation Eventの追加は不要。** 効果の発生元は演出データのImpact Timeだけ。旧OnAttackTimingは互換用で何も実行しない。ClipやPrefabにダメージを別途適用するスクリプトを付けない。

## 3．PrefabとInspector

| 取り付け先 | 設定 |
| --- | --- |
| Unitのルート | 既存のXenoSteelAttackAbility、XenoSteelAttackPresentation、XenoSteelUnitFacing、XenoSteelUnitVisibilityを使用。Attack Presentation参照が空なら同じGameObjectから取得する。 |
| XenoSteelAttackPresentation | Visual Rootに外観のTransform、AnimatorにそのAnimator。Weapon Socketに握り位置、Blade Socketに内蔵刀身の起点、Effect Socketに機体側の発生点を指定。Hit Socketは被弾する機体の外観配下に置く。 |
| FacingとVisibility | 外観ルートに対応する参照を設定する。判定・行動を持つUnit本体は表示切替の対象から外す。敵の表示許可や外観参照がない場合は敵の演出を抑制する。 |
| シーン配置後のUnit | XenoSteelDamagePopupReceiverは明示指定したDamage Canvasを優先し、空欄ならシーンのXenoSteelDamagePopupCanvasを使用する。味方のAttack AbilityのInformation Managerにはシーン内のXenoSteelInformationManagerを指定する。 |
| 武器Prefab | 有効なルートにXenoSteelWeaponSocketを追加。Grip Socketに握り位置、Effect Socketに刀身や銃口の起点を指定する。いずれもPrefabの子階層から指定する。 |
| エフェクトPrefab | 有効なルート、URP対応マテリアル、Particle SystemのPlay On Awakeを使用。追従する刀身はLocal空間、火花は短い単発を推奨。演出終了までに消える長さに調整する。 |

### Unityで武器Prefabを作る

1. 空のGameObjectの子に武器FBXを配置し、Prefabにする。Prefab Modeでモデルの寸法と向きを確認する。表示用のPrefabなのでColliderや攻撃判定は不要。
2. ルートにXenoSteelWeaponSocketを付け、インポートした `Grip` と `Emitter` を **Grip Socket** と **Effect Socket** に割り当てる。FBXに点がない場合は空のGameObjectを子階層に追加して設定する。Grip Socketが空欄の場合はPrefabルートの位置と回転を使用する。
3. 機体の武器位置はXenoSteelAttackPresentationの **Weapon Socket** で指定する。手に対する武器の位置・角度はWeapon SocketとGrip Socketで合わせる。刀身や発光の出る位置はEffect Socket、発生方向は下記のDirection欄で指定する。
4. 攻撃開始時に武器の握り位置・回転が機体のWeapon Socketと一致する。刀身、軌跡、銃口エフェクト、被弾はそれぞれの発生点に追従し、装着時にFBXのボーン倍率をPrefabの寸法へ掛けない。被弾エフェクトは視認中の相手の外観に追従する。各表示は設定時刻で終了し、生成物と一時AudioSourceは演出終了時に破棄される。

## 4．SkillDataと演出データ

1. 共通の性能は既存のSkillDataに保つ。UnitDataのSkillsにそのアセットを登録する。共通演出はSkillDataのPresentation欄で選ぶ。
2. 機体別に変える場合はProjectで `Create > XenoSteel > Combat Presentation Data` を選ぶか既存データを複製。機体PrefabのXenoSteelAttackPresentationのOverridesに要素を追加し、Skillに同じSkillData、Presentationに機体専用データを割り当てる。同じSkillを重複登録しない。上から最初の有効な組を使う。
3. 専用設定が空なら共通設定、両方が空なら即時適用。専用データのPresentation TypeをNoneにすると、その機体のみ共通演出を抑止できる。Specialは今回未対応。Animatorがない機体にはSimpleMotionを選び、Attack DistanceとAttack Duration（秒）を設定する。
4. NormalMotionではAnimatorのBase Layerで指定Clipが再生された時点から正規化時間を読む。SimpleMotionは往復時間に対する割合。時刻は0が開始、1が終了。指定Clipへの遷移を0.5秒以内に確認できない場合、Clipの早期終了、未設定時は未適用の効果を1回実行する。停止対策として通常演出の待機は最大10秒。長尺演出向けの仕組みは今回の範囲外。

### 兵装別のInspector設定例

| 方式 | Weapon Prefabと装着点 | Blade Prefab | Attack Effect Prefab |
| --- | --- | --- | --- |
| 内蔵型 | 空欄。機体のBlade Socketに腕などの起点を指定 | BeamBlade | BeamSlash。刀身のTipから発生 |
| 手持ち型 | 柄Prefabを設定。Use Blade Socketをオフにして機体のWeapon Socketへ装着 | BeamBlade。柄のEffect Socketから発生 | BeamSlash。刀身のTipから発生 |
| 射撃型 | 射撃兵装Prefabを設定。Use Blade Socketをオフにして機体のWeapon Socketへ装着 | 空欄 | 銃口の発光などを設定。武器のEffect Socketから発生 |
| 武器なし | 空欄 | 空欄 | 機体のEffect Socketから出す素材があれば設定 |

- Weapon Show Time／Hide Timeは武器、Blade Show Time／Hide Timeは独立した刀身、Effect Start Time／Stop Timeは攻撃エフェクトの表示区間。手持ちの例では武器0.07～0.91、刀身0.18～0.78、軌跡0.36～0.63。子の表示区間は親になる武器や刀身の表示区間に収める。
- Blade Extend Duration／Retract Durationは刀身が伸びる・縮む時間。手持ちの例は0.11／0.12。Impact Timeは被弾・ダメージの時刻で、Attack Effect Prefabの表示開始と独立して設定できる。
- 独立した刀身は、手持ち型なら表示中の武器のEffect Socket、内蔵型なら機体のBlade Socketを使用する。内蔵型のBlade Socketが空欄の場合は機体のEffect Socketを使う。手持ち型で武器またはその発生点を使えない場合は刀身表示を省略する。
- 刀身がある場合は刀身側のEffect Socketを軌跡などの起点として使う。そこが空欄なら武器側のEffect Socket、次に機体側のEffect Socketを使う。刀身先端から軌跡の位置をずらす場合は、Tip配下の調整用Transformを刀身側のEffect Socketへ割り当てる。

### 接続点から発生する方向を指定する

エフェクトPrefabの正面をローカル+Zとして制作する。各Direction欄で、実際に使う接続点のローカル軸から **+X、-X、+Y、-Y、+Z、-Z** を選ぶ。既定値は+Z。方向を変えるためのPrefab編集や空GameObjectの追加は不要。

| 発生元 | Inspectorの欄 |
| --- | --- |
| 機体のBlade Socketから出る内蔵刀身 | 機体のXenoSteelAttackPresentationの **Blade Direction**。アスターの既存方式と独立したBlade Prefabの両方に適用 |
| 機体のEffect Socketから出る発光や内蔵刀身 | 機体のXenoSteelAttackPresentationの **Effect Direction** |
| 手持ち武器のEffect Socketから出る刀身や発光 | 武器のXenoSteelWeaponSocketの **Effect Direction** |
| 刀身先端の軌跡 | Tipの回転に追従する。BeamBladeの **Effect Direction** は+Zのまま使うと、刀身側で選んだ向きがそのまま反映される |

複製したPlayer1 UnitのXenoSteelAttackPresentationでBlade Directionを+Xにし、ビームサーベルを使う。刀身が `Blade.r` のローカル+Xに出て、軌跡が先端を追うことを確認する。手持ち型では武器PrefabのEffect Directionで同様に調整する。握りの位置・角度は従来のWeapon SocketとGrip Socketで合わせる。

### 攻撃演出中の向きを確認する

1. `Battle_001` で対象がアスターから斜めに見える位置に移動し、4枠目のBNライフルを選ぶ。1マスずつずれた約45度の方向と、縦横の距離が異なる方向で、それぞれ武器の構えとビームの水平方向を確認する。演出が終わると攻撃前の向きに戻る。
2. ビームサーベル、セル対象、None対象も確認する。範囲攻撃は選択対象か選択セルが基準になる。None、同じ水平位置、視界外のユニットを選択対象とする場合は、開始時の向きを保つ。SimpleMotionの前進はそのときの外観の正面に沿う。
3. 新規機体ではXenoSteelAttackPresentationの **Visual Root** に、Animatorと武器の装着点を含む外観側の子Transformを指定する。外観のローカル+Zを正面とし、操作用Colliderはユニット側に置く。既存のアスターと敵機には追加のInspector設定やFBX再出力は不要。

### 射撃兵装を追加する

1. Blenderで実モデルと `Grip`・`Emitter` を同時に書き出す。ボーンを使う場合は非変形ボーンも含める。`Grip` の原点と軸を装着側の `HandWeapon.r` などと合わせ、`Emitter` は銃口に置く。モーションは機体と同じルート階層・基準姿勢・スケールで書き出し、照準、発射、反動、復帰が分かるActionを作る。FBXの書き出し範囲とfpsを記録する。
2. UnityでモーションFBXの **Rig** をGeneric・No Avatar、モデル側の階層を保持し、**Optimize Game Objects** をオフにする。**Animation** のTakeを切り出し、Loop Timeをオフ、ルート回転・垂直・水平位置をBake Into Poseにする。Animationウィンドウから機体でプレビューして、子ボーンが動くことを確認する。
3. 武器FBXをPrefabの子に置き、ルートのXenoSteelWeaponSocketに **Grip Socket** と **Effect Socket** を割り当てる。URP/LitでBase Map、Normal Map、Metallic（αにSmoothness）、Emissionを指定する。NormalのTexture TypeはNormal Map、MetallicはsRGBオフ。Prefab内の寸法は実寸で調整する。握りの軸が異なる場合はPlay中に接続点の座標軸を確認し、武器の **Grip Rotation Offset** で機体のWeapon Socketに対する角度を調整する。握り位置を変える場合はBlenderでGripの位置を調整するか、UnityでGrip配下に補正用Transformを置いてGrip Socketに割り当てる。
4. Presentation Dataを作成し、**NormalMotion / AttackTrigger / Attack Animation**、**Weapon Prefab** を設定する。機体Prefabの **Attack Slot** と **Weapon Socket** を確認し、**Overrides** にSkillとPresentation Dataの組を設定する。別機体でも同じSkillDataを登録できる。固定砲などはWeapon Prefabを空欄にし、機体側の **Effect Socket** を指定する。
5. **Shot Type** をBeamまたはProjectileにし、**Shot Prefab** を設定する。武器が表示中なら武器のEffect Socketを優先し、それ以外は機体のEffect Socketを使う。**Attack Effect Prefab** は銃口発光などの追従素材に使い、選んだ接続点の **Effect Direction** がその発光の軸になる。BeamとProjectileの+Zは発射時に視認できる対象のHit Socket、または選択セル・対象セルへ向く。飛翔はワールド空間を直進する。
6. **Weapon Show Time／Weapon Hide Time、Fire Time、Impact Time、Sounds** はモーション開始0から終了1までの比率。**Shot Count** が2以上なら連射になり、**Shot Interval** と **Beam Duration** は秒、**Projectile Speed** はワールド単位/秒。発射と連射はモーション中に行う。武器から撃つ場合は全弾の発射を武器の表示区間に収める。発射済みの弾体はモーション終了後も着弾まで進む。飛翔とビーム表示の上限は各10秒。
7. Beamの着弾と同時にスキル効果を出す場合はImpact TimeをFire Timeに合わせる。ProjectileではImpact Timeを初弾着弾の最早時刻として使う。Impact TimeをFire Time以下にすると初弾の距離に応じた到達フレームに被弾とEffectが揃う。連射の2発目以降は表示のみ。表示中の発射元と対象の視認許可を確認し、視界外へ変わった弾は消去される。

#### 交換用のShot Prefab

- Beamはルート原点からローカル+Zの1単位まで伸びる素材を作る。実行時にこの軸が距離に合わせて伸び、**Shot Scale** は横方向の太さに反映される。`Prefabs/Effects/NeedleBeam.prefab` の `Core` のScale X/Zが太さ、`Art/Materials/Combat/NeedleBeam.mat` の **Emission** のHDR色・Intensityが色と発光強度。表示時間はPresentation Dataの **Beam Duration** を調整する。
- Projectileはルートの原点を弾体の中心、+Zを進行方向にした素材を作る。**Shot Scale** は全軸に反映される。どちらのPrefabも有効なルートで作り、Colliderや攻撃処理は付けない。銃口で接続点の軸に沿った発光を使う場合は **Attack Effect Prefab** に渡す。

#### アスターのライフル構成

`Player1 Unit` を使うBattle_001のアスター2機が、既存の `BNRifle` を4枠目に持つ。`AsterBNRifle` の発射とImpactは、`Aster_BNRifle.fbx` の照準保持が終わる直前のBlender上の10フレーム目を基準に約0.333とした。武器は0～0.99、ビームは0.12秒。被弾は既存 `BeamHit`、Soundsは空欄。SkillDataは制作者が設定した射程9・EN消費80・威力160の暫定値を使用する。別の射程や発射方式は、複製した検証環境のPresentation DataとSkillDataで確認できる。

発射姿勢で `HandWeapon.r` に武器の `Grip` を合わせると銃身が上を向いたため、`Prefabs/Weapons/BNRifle.prefab` の **Grip Rotation Offset** を発射フレームの機体正面を基準に設定した。Gripの原点と機体側の装着点は一致する。銃口の **Effect Direction** はEmitterのローカル+Y。右手の握り角を変えたモーションに更新する場合は、発射フレームで武器の補正角を確認する。

### アスターのビームサーベルを調整する

Projectで `Data/Units/PresentationData/AsterBeamSaber.asset` を開く。次の時刻と伸縮時間はクリップ長に対する割合。1秒のクリップでは同じ数値を秒として読める。

| 項目 | 初期値 |
| --- | --- |
| Presentation Type / Animator Trigger Name / Attack Animation | NormalMotion / AttackTrigger / Aster_BeamSaber |
| Weapon Prefab / Use Blade Socket | BeamBlade / オン |
| Weapon Show Time / Weapon Hide Time | 0.05 / 0.85 |
| Blade Prefab | 空欄。Weapon Prefabに設定済みの刀身と武器側の表示時刻を使用 |
| Blade Extend Duration / Blade Retract Duration | 0.09 / 0.10 |
| Attack Effect Prefab / Effect Start Time / Effect Stop Time | BeamSlash / 0.39 / 0.66 |
| Impact Time / Hit Effect Prefab | 0.495 / BeamHit |
| Sounds | 空欄。素材提供後にClipと正規化時刻を指定 |

1. `Prefabs/Effects/BeamBlade.prefab` をPrefab Modeで開き、ルートのXenoSteelBeamBladeで **Color、Length、Thickness、Emission** を調整する。LengthとThicknessはワールド単位。現在の刀身は長さ1.3、太さ0.11、発光強度2。アスターの発生方向はPlayer1 UnitのBlade Direction、発生位置はBlade Socketで調整する。
2. `BeamSlash.prefab` のTrail RendererでTime、Width、Colorを調整する。刀身のTipに接続するので、Lengthの調整に追従する。斬撃の表示区間は刀身を表示する区間内に収める。
3. `BeamHit.prefab` のFlashとSparksでParticle SystemのBurst、Start Lifetime、Start Sizeを調整する。位置は被弾側のHit Socketで合わせる。発光は各MaterialのTintで調整する。戦場のBloomを適用した通常のGameビューで、閃光の大きさと周囲の視認性を確認する。
4. AnimationウィンドウとGameビューで振り抜きにImpact Timeを合わせる。ダメージ、被弾エフェクト、既存のダメージ表示を同じ命中フレームで確認する。効果音を受領したらSoundsに登録する。Soundsは発動全体で再生するため、視界外の命中有無を示す用途には使わない。

## 5．Battle_001での実機確認

テスト用の変更は複製したシーンやデータで行う。Play中にScriptableObjectを直接編集すると終了後にも値が残る場合がある。

1. **単体**　複製したシーンでアスターと敵を同じ行または列で1～2マス離して配置。敵HPは100より大きくする。1枠目を押し敵を選択。腕からの伸縮、斬撃、火花、100の数字、HP変化1回、EN消費40、次ターンとIdleへの復帰を確認する。射程1と2で刀身と相手の見た目の距離も確認する。
2. **入力**　振り始めから終了まで対象連打、移動、他スキル、手動Radar、ターン終了ボタンとMキーを試す。割り込みがなく、通常終了で次の1機へ進むこと。EN不足時は消費も進行もないこと。
3. **共有**　2機に同じSkillDataを持たせ、一方だけPrefab VariantのOverridesに別の演出を割り当てる。威力とコストが変わらず見た目だけが変わること。武器の追従、刃の向き、音量、火花の位置と残留物をGameビューとHierarchyで確認する。
4. **範囲**　スキルの複製をUnit、Circle、AllInRangeにし、敵2体と味方を範囲に入れる。攻撃1回、各敵のHP変化1回、味方は無傷、ENは1回分。Lineでも向きと幅を確認する。
5. **CellとNone**　既存3枠目CellAttackはEN50、選択セル中心の半径1。空の範囲でも進行する。2枠目Radar_Testは確認ボタンでEN50、範囲10・精度4のRadar更新を確認する。どちらも共通演出なしで使える。演出を割り当てた複製でも発動時刻を確認する。
6. **敵AIと視界**　Battle_001でShellVeilを視界・射程内に置き、味方手番を終えて二丁射撃または斬りつけを確認する。敵ターン後に次ラウンドへ進むこと。遮蔽などで敵を非表示にし、敵の発生点、武器、効果音が出ないことを確認する。範囲に視界外の敵が混ざっても被弾位置、数字、正体を表示せず、Radar領域や最終確認情報から実位置を示さないこと。
7. **欠落と終了**　Triggerの誤記、Clipや各接続点の未指定、演出なしを試す。効果とEN消費は各1回。最後の敵を倒す場合は勝利、最後の味方を失う場合は敗北となり、ステージ選択へ戻ること。進行データを保存してよいテスト環境を使う。
8. **手持ち型と銃口**　検証用のPrefab Variantと演出データに、原点からずらして回転させたGrip Socketのある柄を指定する。Hierarchyで手のWeapon SocketとGripの位置・回転を比較する。刀身の伸縮、Tipの軌跡、武器より先に消える刀身、演出後の片付けを確認する。次にBlade Prefabを空欄にして、同じ武器のEffect Socketから発光を出す。Grip Socketも空欄にした場合は武器のルートが手に一致することを確認する。

### 詰まったとき

- モーションが出ない場合は、Abilityと演出コンポーネントの位置、表示中の外観、Animator Controller、Trigger型・大文字小文字、Base LayerのClip参照、遷移時間を確認する。
- 武器がずれる場合は機体のWeapon Socketと武器のGrip Socketを確認する。刀身が出ない場合は、手持ち型の武器のEffect Socket、内蔵型の機体のBlade Socket、各表示時刻を確認する。軌跡だけ出ない場合は刀身ルートのXenoSteelWeaponSocketとTipを確認する。被弾だけ出ない場合は相手機体のHit Socketと視認状態を調べる。
- Battle_001の `BattleCanvas/SkillDetailPanel` に既存のMissing Scriptがある。必要なUIスクリプトを特定してから復旧する。今回この参照は変更していない。

## ShellVeilと複数装備の設定

[Battle_001の二丁射撃](../../../Docs/Screenshots/Ver11/Gun19.png)・[右手のナイフ](../../../Docs/Screenshots/Ver11/Knife19.png)・[振り下ろし](../../../Docs/Screenshots/Ver11/Knife25.png)

### 接続点と装備を追加する

1. Projectで [ShellVeil.prefab](../Prefabs/Units/ShellVeil.prefab) を開き、ルートの **Xeno Steel Attack Presentation → Weapon Sockets** を確認する。各行に重複しない **Socket Name** と実際の **Socket** を登録する。右は `HandWeapon.r`、左は `HandWeapon.l`。肩に増設する場合は肩ボーンの子に空のTransformを置き、例えば `Shoulder.r` と登録する。名前は機体間で共通にできる。
2. 武器Prefabの有効なルートに **Xeno Steel Weapon Socket** を付け、配下の `Grip` を **Grip Socket**、銃口の `Emitter` を **Effect Socket** にドラッグする。**Effect Direction** はモデルのローカル軸を見て選ぶ。実例は [二丁で共用する銃](../Prefabs/Weapons/Maeve_MP.prefab) と [実体ナイフ](../Prefabs/Weapons/CombatKnife.prefab)。FBXの階層倍率は装着時に相殺される。銃のEmitterは +Y、ナイフはPrefabの子の仮の刃先を使う。
3. SkillDataをUnit Dataの **Skills** に登録する。Projectの **Create → XenoSteel → Combat Presentation Data** で演出を作り、機体の **Overrides** に同じSkillと演出を1組登録する。Animatorの共通攻撃枠、トリガー `AttackTrigger`、**Attack Animation** も確認する。SkillDataの演出が空でも機体別に上書きできる。
4. 演出の **Weapons** に武器の本数だけ要素を作る。**Prefab** と **Socket Name** を設定する。同じ武器を左右に装備するときは両行に同じPrefabを指定する。名前は大文字・小文字・記号まで一致させる。未登録の行は表示されない。**Show Time** と **Hide Time** はモーションを0～1とした表示区間で、開始を終了より小さくする。**Grip Rotation Offset** は各接続点のローカル角度（度）。Prefab共通の補正に加えて左右を個別に直せる。Play中に一時停止し、手の原点とGripの一致、モデルの重なりと銃身方向を確認して値をアセットに記録する。
5. **Weapons** が1件以上なら先頭が刀身と共通の攻撃エフェクトの基準になる。**Weapons** が空のときは従来の単一武器・内蔵刀身の設定を読む。アスターのサーベルとライフルはこの経路を使用する。

### 発射元と連射を設定する

- **Fires** は射撃に参加する行だけオン。表示中で有効なEffect Socketを持つ武器から発射する。**Fire Pattern** の **Alternating** は配列順の交互射撃で **Shot Count** は全武器の合計。右・左で6なら右3発、左3発。**Simultaneous** は全銃口で同時に撃ち、**Shot Count** は各武器の発数。左右で2なら2斉射・計4発。1～32の範囲で設定する。手に持つだけの装備はFiresをオフにする。
- **Shot Type** はBeamかProjectile。**Shot Prefab** に弾、**Muzzle Effect Prefab** に銃口で毎回光らせる素材を指定する。**Muzzle Duration** は発光の秒数。**Fire Time** は初弾の正規化時刻、**Shot Interval** は発射間隔（秒）。最終発射が表示終了やクリップ終了より前になるよう調整する。**Shot Count** は演出用で、対象ごとのSkill Effect、発動時のEN消費と手番遷移は従来の発動単位で処理する。
- [射撃設定](../Data/Units/PresentationData/ShellVeilMachinegun.asset) は左右を0.04～0.96で表示し、`ShellVeil_Machinegun` の0.25から0.085秒ごとに右→左を3往復。弾速32、発光0.05秒。弾と発光は既存ビーム素材を使った仮Prefab。**Impact Time** は0.25で初弾の到着を待つ。[近接設定](../Data/Units/PresentationData/ShellVeilMelee.asset) は `ShellVeil_Melee` の0.5で命中、右手1本、Shot TypeはNone。刃先の仮発光は0.46～0.64。既存の被弾素材を流用している。**Attack Effect Prefab**、**Hit Effect Prefab**、射撃の各Prefabで交換できる。

### Battle_001の再確認

1. Playして味方の手番を終える。AIは現在視認している相手と残りENに応じて攻撃する。射程内の離れた位置で射撃、隣接時に残りEN40～59で斬りつけを確認する。技の候補が重なる場合はAIの選択に幅がある。
2. シーンで敵側の `ShellVeil Visual` を展開し、両手のGrip、銃口の発光と弾、右手だけのナイフ、終了後の武器消滅を確認する。敵が視界を出たときは武器と弾体が残らず、対象の再視認時に前の武器が残っていないことを確認する。
3. 近距離で機体が重なる場合はWeaponの補正とカメラ角を確認する。スキルの射程、消費、効果は `Data/Units/Skills` で管理し、見た目の調整は演出側で行う。
