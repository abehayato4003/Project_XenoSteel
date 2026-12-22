# 戦闘演出の制作手順

基準は Unity 6000.0.41f1、URP、`Assets/XenoSteel/Scenes/Battle/Battle_001.unity`。以下のパスは `Assets/XenoSteel/` からの相対表記。

## 現行アスターの再生設定

Battle_001のアスター2機は、共通Genericリグとアスター用のAnimator Override Controllerを使用する。インポート、Animator、接続点は[機体の導入手順](MECH_IMPORT_GUIDE.md)と[共通リグ運用手順](HUMANOID_MECH_ANIMATION_GUIDE.md)を参照。

## まずビームサーベルを確認する

`Player1 Unit` の1枠目は `Data/Units/Skills/Aster_BeamSaber.asset`。Line、射程2、幅1、単体、EN40、DamageEffectのpower 100。共通演出は `Data/Units/PresentationData/BeamSaber.asset` のSimpleMotion。アスターはPrefabのOverridesから [AsterBeamSaber.asset](../Data/Units/PresentationData/AsterBeamSaber.asset) を使い、右腕の `Blade.r` から直接刀身を展開する。

| 制作するもの | 最小構成 | 用途 |
| --- | --- | --- |
| 機体 | アスターは既存FBXを利用可。新機体はメッシュ、マテリアル、リグ、待機・攻撃Action | Animatorで再生 |
| 武器 | グリップ原点の柄、URPマテリアル、刀身の起点 | 手に追従するPrefab |
| 攻撃エフェクト | 刀身や軌跡。または射撃時の発光・煙 | 武器か機体の発生点に追従 |
| 被弾エフェクト | 火花や短い閃光 | 視認中の被弾点に命中時に生成 |
| 音声 | 起動音、振り音、命中音など短いAudioClip | スキルごとの指定時刻に再生 |

モデル形状、握りの位置・向き、発光の見え方、当たりフレーム、音量と余韻は制作者が実素材で調整する。新機体ごとのC#編集は不要。

## 1．BlenderからUnityへ

1. 機体のルートと外観を分ける。待機・攻撃のルートは原点に置き、前進や振り抜きを子ボーンで作る。終端姿勢は待機へ戻しやすくする。
2. 手のボーン配下に握り位置、胴体に被弾位置を作る。固定砲なら機体に銃口を追加。武器にはグリップを原点として刀身・銃口の起点を作る。子ボーン、Empty、インポート後の空GameObjectのいずれでもよい。名前は任意。Unity側で接続点のローカル+Zを射出方向、+Yを上に合わせる。
3. FBXは選択物のみを出力。機体はMesh、Armature、必要なEmpty、アニメーションのベイクを含める。末端ボーンの自動追加はオフ。非変形ボーンの接続点を使う場合は変形ボーン限定を外す。別FBXのモーションも同じ階層と基準姿勢で出力する。武器は別ファイルにしてメッシュと発生点を含める。
4. Unityでスケールと正面を既存機に合わせる。RigはGeneric、Optimize Game Objectsはオフ、AnimationはImport Animationをオン。攻撃の範囲を切り出し、Loop Timeはオフ。AnimatorのApply Root Motionもオフ。モーション別FBXは同一機体のAvatarと階層を照合する。
5. Ver.4までのアスターで参照していたのは `Prefabs/Units/Mechs/Aster/アスター.fbx` の `アーマチュア|Aster_BeamSaber`（0～20フレーム、約0.833秒）。同名の別FBXと取り違えない。

## 2．Animator Controller

- Base Layerの初期状態を待機にする。Trigger型のパラメーターを追加し、待機から攻撃への遷移条件に指定。Has Exit Timeはオフ、Transition Durationはまず0にする。
- 攻撃StateのMotionに、演出データのAttack Animationと同じClipを指定。Speedはまず1。攻撃から待機へはHas Exit Timeオン、Exit Time 1で戻す。攻撃の途中で別Stateへ抜ける条件は外す。
- 共通 `HumanoidMech.controller` を使用する機体では、Animator Override Controllerを作り、ベースControllerに `HumanoidMech`、`AttackSlot` にその機体の攻撃Clipを指定する。演出データのAttack Animationにも同じClipを指定する。
- 旧 `Prefabs/Units/Mechs/AsterController.controller` は `Aster_Rest → Aster_BeamSaber → Aster_Rest`、Triggerは `AttackTrigger`。移動Stateへの条件なし遷移は解除済み。
- **Animation Eventの追加は不要。** 効果の発生元は演出データのImpact Timeだけ。旧OnAttackTimingは互換用で何も実行しない。ClipやPrefabにダメージを別途適用するスクリプトを付けない。

## 3．PrefabとInspector

| 取り付け先 | 設定 |
| --- | --- |
| Unitのルート | 既存のXenoSteelAttackAbility、XenoSteelAttackPresentation、XenoSteelUnitFacing、XenoSteelUnitVisibilityを使用。Attack Presentation参照が空なら同じGameObjectから取得する。 |
| XenoSteelAttackPresentation | Visual Rootに外観のTransform、AnimatorにそのAnimator。Weapon Socketに握り位置、Blade Socketに内蔵刀身の起点、Effect Socketに機体側の発生点を指定。Hit Socketは被弾する機体の外観配下に置く。 |
| FacingとVisibility | 外観ルートに対応する参照を設定する。判定・行動を持つUnit本体は表示切替の対象から外す。敵の表示許可や外観参照がない場合は敵の演出を抑制する。 |
| シーン配置後のUnit | XenoSteelDamagePopupReceiverは明示指定したDamage Canvasを優先し、空欄ならシーンのXenoSteelDamagePopupCanvasを使用する。味方のAttack AbilityのInformation Managerにはシーン内のXenoSteelInformationManagerを指定する。 |
| 武器Prefab | 有効なルートにXenoSteelWeaponSocketを追加してEffect Socketに銃口または刀身の起点を指定。空のルートの子にモデルを置き、子側で握り角度を調整。Collider、Unit、攻撃判定は不要。 |
| エフェクトPrefab | 有効なルート、URP対応マテリアル、Particle SystemのPlay On Awakeを使用。追従する刀身はLocal空間、火花は短い単発を推奨。演出終了までに消える長さに調整する。 |

武器と攻撃エフェクトは発生点に追従する。武器側の発生点を優先し、ない場合は機体側を使う。発生点がない素材は省略する。Use Blade Socketがオンの素材と被弾エフェクトは、FBXのボーン倍率に依存せずPrefabのワールド寸法で生成する。被弾エフェクトは視認中の相手のHit Socketに追従し、外観が非表示になるとエフェクトも隠れる。武器と攻撃エフェクトは指定時刻に非表示になり、生成物と一時AudioSourceは演出終了時に破棄される。音声は2Dで再生し、終了時に切れるため短いクリップを使う。

## 4．SkillDataと演出データ

1. 共通の性能は既存のSkillDataに保つ。UnitDataのSkillsにそのアセットを登録する。共通演出はSkillDataのPresentation欄で選ぶ。
2. 機体別に変える場合はProjectで `Create > XenoSteel > Combat Presentation Data` を選ぶか既存データを複製。機体PrefabのXenoSteelAttackPresentationのOverridesに要素を追加し、Skillに同じSkillData、Presentationに機体専用データを割り当てる。同じSkillを重複登録しない。上から最初の有効な組を使う。
3. 専用設定が空なら共通設定、両方が空なら即時適用。専用データのPresentation TypeをNoneにすると、その機体のみ共通演出を抑止できる。Specialは今回未対応。Animatorがない機体にはSimpleMotionを選び、Attack DistanceとAttack Duration（秒）を設定する。
4. NormalMotionではAnimatorのBase Layerで指定Clipが再生された時点から正規化時間を読む。SimpleMotionは往復時間に対する割合。時刻は0が開始、1が終了。指定Clipへの遷移を0.5秒以内に確認できない場合、Clipの早期終了、未設定時は未適用の効果を1回実行する。停止対策として通常演出の待機は最大10秒。長尺演出向けの仕組みは今回の範囲外。

### アスターのビームサーベルを調整する

Projectで `Data/Units/PresentationData/AsterBeamSaber.asset` を開く。次の時刻と伸縮時間はクリップ長に対する割合。1秒のクリップでは同じ数値を秒として読める。

| 項目 | 初期値 |
| --- | --- |
| Presentation Type / Animator Trigger Name / Attack Animation | NormalMotion / AttackTrigger / Aster_BeamSaber |
| Weapon Prefab / Use Blade Socket | BeamBlade / オン |
| Weapon Show Time / Weapon Hide Time | 0.05 / 0.85 |
| Blade Extend Duration / Blade Retract Duration | 0.09 / 0.10 |
| Attack Effect Prefab / Effect Start Time / Effect Stop Time | BeamSlash / 0.39 / 0.66 |
| Impact Time / Hit Effect Prefab | 0.495 / BeamHit |
| Sounds | 空欄。素材提供後にClipと正規化時刻を指定 |

1. `Prefabs/Effects/BeamBlade.prefab` をPrefab Modeで開き、ルートのXenoSteelBeamBladeで **Color、Length、Thickness、Emission** を調整する。LengthとThicknessはワールド単位。現在の刀身は長さ1.3、太さ0.11、発光強度2。刀身の向きは子の `Beam Axis` を回転して合わせる。発生位置を直す場合は機体のBlade Socketを確認する。
2. `BeamSlash.prefab` のTrail RendererでTime、Width、Colorを調整する。刀身のTipに接続するので、Lengthの調整に追従する。斬撃の表示区間は刀身を表示する区間内に収める。
3. `BeamHit.prefab` のFlashとSparksでParticle SystemのBurst、Start Lifetime、Start Sizeを調整する。位置は被弾側のHit Socketで合わせる。発光は各MaterialのTintで調整する。盤面ライトや全画面のBloomを追加せず、通常のGameビューで確認する。
4. AnimationウィンドウとGameビューで振り抜きにImpact Timeを合わせる。ダメージ、被弾エフェクト、既存のダメージ表示を同じ命中フレームで確認する。効果音を受領したらSoundsに登録する。Soundsは発動全体で再生するため、視界外の命中有無を示す用途には使わない。

## 5．Battle_001での実機確認

テスト用の変更は複製したシーンやデータで行う。Play中にScriptableObjectを直接編集すると終了後にも値が残る場合がある。

1. **単体**　複製したシーンでアスターと敵を同じ行または列で1～2マス離して配置。敵HPは100より大きくする。1枠目を押し敵を選択。腕からの伸縮、斬撃、火花、100の数字、HP変化1回、EN消費40、次ターンとIdleへの復帰を確認する。射程1と2で刀身と相手の見た目の距離も確認する。
2. **入力**　振り始めから終了まで対象連打、移動、他スキル、手動Radar、ターン終了ボタンとMキーを試す。割り込みがなく、通常終了で次の1機へ進むこと。EN不足時は消費も進行もないこと。
3. **共有**　2機に同じSkillDataを持たせ、一方だけPrefab VariantのOverridesに別の演出を割り当てる。威力とコストが変わらず見た目だけが変わること。武器の追従、刃の向き、音量、火花の位置と残留物をGameビューとHierarchyで確認する。
4. **範囲**　スキルの複製をUnit、Circle、AllInRangeにし、敵2体と味方を範囲に入れる。攻撃1回、各敵のHP変化1回、味方は無傷、ENは1回分。Lineでも向きと幅を確認する。
5. **CellとNone**　既存3枠目CellAttackはEN50、選択セル中心の半径1。空の範囲でも進行する。2枠目Radar_Testは確認ボタンでEN50、範囲10・精度4のRadar更新を確認する。どちらも共通演出なしで使える。演出を割り当てた複製でも発動時刻を確認する。
6. **敵AIと視界**　既存Enemy UnitのSkill_TestRangeは演出なし。テスト用の複製にSimpleMotionを指定してAIの視認・射程内に味方を配置。敵ターン後に次ラウンドへ進むこと。遮蔽などで敵を非表示にし、敵の発生点、武器、効果音が出ないことを確認する。範囲に視界外の敵が混ざっても被弾位置、数字、正体を表示せず、Radar領域や最終確認情報から実位置を示さないこと。
7. **欠落と終了**　Triggerの誤記、Clipや各接続点の未指定、演出なしを試す。効果とEN消費は各1回。最後の敵を倒す場合は勝利、最後の味方を失う場合は敗北となり、ステージ選択へ戻ること。進行データを保存してよいテスト環境を使う。

### 詰まったとき

- モーションが出ない場合は、Abilityと演出コンポーネントの位置、表示中の外観、Animator Controller、Trigger型・大文字小文字、Base LayerのClip参照、遷移時間を確認する。
- 刀身が出ない場合は、Use Blade Socket、PrefabのBlade Socketと表示時刻を確認する。軌跡だけ出ない場合は刀身ルートのXenoSteelWeaponSocketとTipを確認する。被弾だけ出ない場合は相手機体のHit Socketと視認状態を調べる。
- Battle_001の `BattleCanvas/SkillDetailPanel` に既存のMissing Scriptがある。必要なUIスクリプトを特定してから復旧する。今回この参照は変更していない。
