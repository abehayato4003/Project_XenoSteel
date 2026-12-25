using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TurnBasedStrategyFramework.Common.Cells;
using TurnBasedStrategyFramework.Common.Units;
using TurnBasedStrategyFramework.Unity.Utilities;
using UnityEngine;
using XenoSteel.Information;

namespace XenoSteel.Combat
{
    public class XenoSteelAttackPresentation : MonoBehaviour
    {
        [Serializable]
        private struct SkillOverride
        {
            public SkillData skill;
            public XenoSteelCombatPresentationData presentation;
        }

        [SerializeField] private Transform visualRoot;
        [SerializeField] private Animator animator;
        [Tooltip("共有ControllerのAttack Stateに配置した元のクリップ。")]
        [SerializeField] private AnimationClip attackSlot;
        [SerializeField] private SkillOverride[] overrides;

        private AnimatorOverrideController runtimeOverrides;

        [Serializable]
        private struct WeaponSocket
        {
            public string socketName;
            public Transform socket;
        }

        [Header("接続点")]
        [SerializeField] private WeaponSocket[] weaponSockets;
        [SerializeField] private Transform weaponSocket;
        [SerializeField] private Transform bladeSocket;
        [SerializeField] private SocketDirection bladeDirection;
        [SerializeField] private Transform effectSocket;
        [SerializeField] private SocketDirection effectDirection;
        [SerializeField] private Transform hitSocket;

        private XenoSteelCombatPresentationData Resolve(SkillData skill)
        {
            if (overrides != null)
            {
                foreach (var entry in overrides)
                {
                    if (entry.skill == skill && entry.presentation != null)
                        return entry.presentation;
                }
            }
            return skill.presentation;
        }

        public async Task PlayAttackPresentation(
            SkillData skill, IUnit user, IUnit selected, ICell cell,
            IReadOnlyList<IUnit> targets, Action applyEffects)
        {
            var data = Resolve(skill);
            if (!isActiveAndEnabled || !XenoSteelUnitVisibility.CanPresent(user) ||
                data == null || (data.presentationType != PresentationType.SimpleMotion &&
                                 data.presentationType != PresentationType.NormalMotion))
                return;

            // 範囲内の非表示ユニットの方向を向かない。
            bool aimsAtCell = skill.targetType == SkillTargetType.Cell;
            var aim = skill.targetType switch
            {
                SkillTargetType.Cell => cell,
                SkillTargetType.Unit when XenoSteelUnitVisibility.CanPresent(selected) => selected.CurrentCell,
                _ => null
            };
            var direction = Vector3.zero;
            if (aim != null)
            {
                var targetPosition = aimsAtCell ? aim.WorldPosition : selected.WorldPosition;
                direction = Vector3.ProjectOnPlane(targetPosition.ToVector3() - user.WorldPosition.ToVector3(),
                    Vector3.up).normalized;
            }
            var root = visualRoot;
            if (root != null && user is Component unit &&
                (root == unit.transform || !root.IsChildOf(unit.transform)))
                root = null;

            bool rotate = root != null && direction != Vector3.zero;
            var originalRotation = rotate ? root.localRotation : Quaternion.identity;

            var instances = new List<GameObject>();
            GameObject weapon = null;
            GameObject blade = null;
            XenoSteelBeamBlade beam = null;
            GameObject effect = null;
            AudioSource audioSource = null;
            float previous = -1f;
            bool impactPlayed = false;
            bool shotStarted = false;
            var shots = data.shotType != ShotType.None && data.shotPrefab != null && data.shotPrefab.activeSelf && aim != null
                ? new XenoSteelShotPlayback(data) : null;
            var mount = data.useBladeSocket ? bladeSocket : weaponSocket;
            var weapons = data.weapons?.Length > 0 ? new GameObject[data.weapons.Length] : null;
            var origins = shots != null ? new List<Transform>() : null;
            bool separateBlade = data.bladePrefab != null;
            float bladeStart = separateBlade ? data.bladeShowTime : data.weaponShowTime;
            float bladeStop = separateBlade ? data.bladeHideTime : data.weaponHideTime;

            GameObject Spawn(GameObject prefab, Transform socket, SocketDirection direction = SocketDirection.PositiveZ,
                bool alignGrip = false)
            {
                if (prefab == null || socket == null || !socket.gameObject.activeInHierarchy)
                    return null;

                var instance = Attach(prefab, socket, direction, alignGrip);
                instances.Add(instance);
                return instance;
            }

            void UpdateWeapons(float progress)
            {
                for (int i = 0; i < weapons.Length; i++)
                {
                    var entry = data.weapons[i];
                    if (entry == null)
                        continue;

                    if (previous < entry.showTime && progress >= entry.showTime && progress < entry.hideTime &&
                        !string.IsNullOrWhiteSpace(entry.socketName) && weaponSockets != null)
                    {
                        var socket = Array.Find(weaponSockets, item => item.socketName == entry.socketName).socket;
                        if (entry.prefab == null || socket == null || !socket.gameObject.activeInHierarchy)
                            continue;

                        weapons[i] = Attach(entry.prefab, socket, SocketDirection.PositiveZ, true, entry.gripRotationOffset);
                        instances.Add(weapons[i]);
                    }
                    if (weapons[i] != null && progress >= entry.hideTime)
                        weapons[i].SetActive(false);
                }
                weapon = weapons[0];
            }

            void FireShots()
            {
                var targetSocket = aimsAtCell ? null : HitSocket(selected);
                origins.Clear();
                if (weapons == null)
                    origins.Add(EffectOrigin(weapon, out _) ?? effectSocket);
                else
                {
                    for (int i = 0; i < weapons.Length; i++)
                    {
                        if (data.weapons[i]?.fires != true)
                            continue;

                        var origin = EffectOrigin(weapons[i], out _);
                        if (origin != null)
                            origins.Add(origin);
                    }
                }

                shots.FireDueShots(origins,
                    targetSocket != null ? targetSocket.position : aim.WorldPosition.ToVector3(), Flash);
            }

            void Flash(Transform origin)
            {
                if (data.muzzleEffectPrefab == null)
                    return;

                var direction = origin == effectSocket ? effectDirection : SocketDirection.PositiveZ;
                var sockets = origin.GetComponentInParent<XenoSteelWeaponSocket>();
                if (sockets != null)
                    direction = sockets.effectDirection;
                var flash = Spawn(data.muzzleEffectPrefab, origin, direction);
                if (flash != null)
                    Destroy(flash, Mathf.Max(0.01f, data.muzzleDuration));
            }

            void Impact(float progress)
            {
                if (impactPlayed || progress < data.impactTime ||
                    (shots != null && (!shotStarted || !shots.FirstShotArrived)))
                    return;

                impactPlayed = true;
                if (data.hitEffectPrefab != null)
                {
                    foreach (var target in targets)
                    {
                        if (target == null || target.Health <= 0 || !XenoSteelUnitVisibility.CanPresent(target))
                            continue;

                        Spawn(data.hitEffectPrefab, HitSocket(target));
                    }
                }
                applyEffects();
            }

            bool ShotTargetVisible() => aimsAtCell || XenoSteelUnitVisibility.CanPresent(selected);

            void Tick(float progress)
            {
                bool shotVisible = shots != null && ShotTargetVisible();
                shots?.Advance(shotVisible);
                if (progress <= previous)
                {
                    Impact(progress);
                    return;
                }

                // 同じフレームでは装着、刀身、軌跡の順に発生点を用意する。
                if (weapons != null)
                    UpdateWeapons(progress);
                else if (previous < data.weaponShowTime && progress >= data.weaponShowTime &&
                    progress < data.weaponHideTime)
                {
                    bool internalBlade = data.useBladeSocket && !separateBlade && data.weaponPrefab != null &&
                        data.weaponPrefab.TryGetComponent<XenoSteelBeamBlade>(out _);
                    weapon = Spawn(data.weaponPrefab, mount,
                        internalBlade ? bladeDirection : SocketDirection.PositiveZ, alignGrip: true);
                    if (!separateBlade && weapon != null)
                        weapon.TryGetComponent(out beam);
                }
                if (weapons == null && weapon != null && progress >= data.weaponHideTime)
                    weapon.SetActive(false);

                if (separateBlade && previous < bladeStart && progress >= bladeStart && progress < bladeStop)
                {
                    Transform origin;
                    SocketDirection direction;
                    if (weapons != null || data.weaponPrefab != null)
                        origin = EffectOrigin(weapon, out direction);
                    else
                    {
                        origin = bladeSocket != null ? bladeSocket : effectSocket;
                        direction = bladeSocket != null ? bladeDirection : effectDirection;
                    }
                    blade = Spawn(data.bladePrefab, origin, direction);
                    if (blade != null)
                        blade.TryGetComponent(out beam);
                }
                if (blade != null && progress >= bladeStop)
                    blade.SetActive(false);

                if (beam != null && beam.isActiveAndEnabled)
                {
                    float extension = data.bladeExtendDuration > 0
                        ? Mathf.Clamp01((progress - bladeStart) / data.bladeExtendDuration) : 1f;
                    float retraction = data.bladeRetractDuration > 0
                        ? Mathf.Clamp01((bladeStop - progress) / data.bladeRetractDuration) : 1f;
                    beam.SetExtension(Mathf.Min(extension, retraction));
                }

                if (previous < data.effectStartTime && progress >= data.effectStartTime &&
                    progress < data.effectStopTime)
                {
                    // 刀身先端は刀身の回転を継承済み。実際に使う接続点の設定だけを参照する。
                    var origin = EffectOrigin(blade, out var direction);
                    if (origin == null)
                        origin = EffectOrigin(weapon, out direction);
                    effect = origin != null
                        ? Spawn(data.attackEffectPrefab, origin, direction)
                        : Spawn(data.attackEffectPrefab, effectSocket, effectDirection);
                }
                if (effect != null && progress >= data.effectStopTime)
                    effect.SetActive(false);

                if (shots != null && progress >= data.fireTime)
                {
                    shotStarted = true;
                    if (shotVisible && shots.CanFire)
                        FireShots();
                }
                if (data.sounds != null)
                {
                    foreach (var cue in data.sounds)
                    {
                        if (cue.clip == null || previous >= cue.time || progress < cue.time)
                            continue;

                        if (audioSource == null)
                        {
                            var sound = new GameObject("Skill Audio");
                            instances.Add(sound);
                            sound.transform.SetParent(transform, false);
                            audioSource = sound.AddComponent<AudioSource>();
                            audioSource.playOnAwake = false;
                        }
                        audioSource.PlayOneShot(cue.clip);
                    }
                }

                Impact(progress);
                previous = progress;
            }

            try
            {
                if (rotate)
                    root.rotation = Quaternion.LookRotation(direction, Vector3.up);

                if (data.presentationType == PresentationType.SimpleMotion)
                    await PlaySimpleMotion(data, user, root, Tick);
                else
                    await PlayAnimatorMotion(data, user, Tick);

                if (shots != null)
                {
                    if (weapons != null)
                    {
                        foreach (var instance in weapons)
                        {
                            if (instance != null)
                                instance.SetActive(false);
                        }
                    }
                    else if (weapon != null)
                        weapon.SetActive(false);
                    if (effect != null)
                        effect.SetActive(false);
                    while (shots.HasActiveShots)
                    {
                        await Awaitable.NextFrameAsync();
                        if (this == null || !isActiveAndEnabled || !XenoSteelUnitVisibility.CanPresent(user))
                            break;

                        shots.Advance(ShotTargetVisible());
                        Impact(previous);
                    }
                }
            }
            finally
            {
                if (rotate && root != null)
                    root.localRotation = originalRotation;

                shots?.Clear();
                foreach (var instance in instances)
                {
                    if (instance == null)
                        continue;
                    instance.SetActive(false);
                    Destroy(instance);
                }
            }
        }

        private static Transform HitSocket(IUnit unit) => unit is Component component &&
            component != null && component.TryGetComponent<XenoSteelAttackPresentation>(out var receiver)
                ? receiver.hitSocket : null;

        private static Transform EffectOrigin(GameObject instance, out SocketDirection direction)
        {
            direction = SocketDirection.PositiveZ;
            if (instance == null || !instance.activeInHierarchy ||
                !instance.TryGetComponent<XenoSteelWeaponSocket>(out var sockets))
                return null;

            var origin = sockets.effectSocket;
            if (origin == null || !origin.IsChildOf(instance.transform) || !origin.gameObject.activeInHierarchy)
                return null;
            direction = sockets.effectDirection;
            return origin;
        }

        private static GameObject Attach(GameObject prefab, Transform socket, SocketDirection direction, bool alignGrip,
            Vector3 gripOffset = default)
        {
            var instance = Instantiate(prefab, socket.position, socket.rotation);
            var root = instance.transform;
            var scale = root.localScale;
            var rotation = Quaternion.Euler(gripOffset) * direction.ToLocalRotation();
            Transform grip = null;
            if (alignGrip && instance.TryGetComponent<XenoSteelWeaponSocket>(out var sockets) &&
                sockets.gripSocket != null && sockets.gripSocket.IsChildOf(root))
            {
                grip = sockets.gripSocket;
                rotation = Quaternion.Euler(gripOffset) * Quaternion.Euler(sockets.gripRotationOffset) *
                    Quaternion.Inverse(Quaternion.Inverse(root.rotation) * grip.rotation);
            }

            // 装着姿勢で各軸に掛かる倍率を相殺し、Prefabの寸法を保つ。
            Vector3 axisScale = new(
                socket.TransformVector(rotation * Vector3.right).magnitude,
                socket.TransformVector(rotation * Vector3.up).magnitude,
                socket.TransformVector(rotation * Vector3.forward).magnitude);
            const float minScale = 0.000001f;
            root.SetParent(socket, false);
            root.SetLocalPositionAndRotation(Vector3.zero, rotation);
            root.localScale = new Vector3(
                scale.x / Mathf.Max(axisScale.x, minScale),
                scale.y / Mathf.Max(axisScale.y, minScale),
                scale.z / Mathf.Max(axisScale.z, minScale));
            if (grip != null)
                root.localPosition = -socket.InverseTransformPoint(grip.position);
            return instance;
        }

        private async Task PlaySimpleMotion(
            XenoSteelCombatPresentationData data, IUnit user, Transform root,
            Action<float> tick)
        {
            if (root == null || !(data.attackDuration > 0f))
                return;

            Vector3 direction = Vector3.ProjectOnPlane(root.forward, Vector3.up).normalized;
            Vector3 start = root.localPosition;
            Vector3 startWorld = root.position;
            float elapsed = 0;
            float duration = Mathf.Min(data.attackDuration, 10f);
            try
            {
                while (this != null && isActiveAndEnabled && root != null &&
                       XenoSteelUnitVisibility.CanPresent(user))
                {
                    float t = Mathf.Clamp01(elapsed / duration);
                    root.position = startWorld + direction * (data.attackDistance * (1 - Mathf.Abs(2 * t - 1)));
                    tick(t);
                    if (t >= 1f)
                        break;
                    await Awaitable.NextFrameAsync();
                    elapsed += Time.deltaTime;
                }
            }
            finally
            {
                if (root != null)
                    root.localPosition = start;
            }
        }

        private async Task PlayAnimatorMotion(
            XenoSteelCombatPresentationData data, IUnit user, Action<float> tick)
        {
            string trigger = data.animatorTriggerName;
            var clip = data.attackAnimation;
            if (animator == null || !animator.isActiveAndEnabled ||
                animator.runtimeAnimatorController == null || clip == null ||
                string.IsNullOrEmpty(trigger) ||
                !Array.Exists(animator.parameters, p => p.type == AnimatorControllerParameterType.Trigger &&
                                                      p.name == trigger) || !PrepareAttackClip(clip))
                return;

            var clips = new List<AnimatorClipInfo>();
            Predicate<AnimatorClipInfo> isAttack = info => info.clip == clip;
            bool started = false;
            float elapsed = 0f;
            float endEstimate = float.PositiveInfinity;
            // 遷移不成立・停止中のAnimatorを無期限に待たない。
            float timeout = Mathf.Clamp(clip.length * 3f + 0.5f, 1f, 10f);
            animator.SetTrigger(trigger);
            try
            {
                while (elapsed < timeout && this != null && isActiveAndEnabled &&
                       animator != null && animator.isActiveAndEnabled &&
                       XenoSteelUnitVisibility.CanPresent(user))
                {
                    await Awaitable.NextFrameAsync();
                    if (this == null || !isActiveAndEnabled || animator == null || !animator.isActiveAndEnabled ||
                        !XenoSteelUnitVisibility.CanPresent(user))
                        break;

                    elapsed += Time.deltaTime;
                    animator.GetCurrentAnimatorClipInfo(0, clips);
                    if (!clips.Exists(isAttack))
                    {
                        if (started && elapsed >= endEstimate)
                            tick(1f);
                        if (started || elapsed >= 0.5f)
                            break;
                        continue;
                    }

                    started = true;
                    var state = animator.GetCurrentAnimatorStateInfo(0);
                    float t = Mathf.Clamp01(state.normalizedTime);
                    float speed = animator.speed * state.speed * state.speedMultiplier;
                    if (speed > 0f)
                        endEstimate = elapsed + (1f - t) * state.length / speed;
                    tick(t);
                    if (t >= 1f)
                        break;
                }
            }
            finally
            {
                if (animator != null && animator.runtimeAnimatorController != null)
                    animator.ResetTrigger(trigger);
            }
        }

        private bool PrepareAttackClip(AnimationClip clip)
        {
            var controller = animator.runtimeAnimatorController;
            if (attackSlot == null)
                return Array.IndexOf(controller.animationClips, clip) >= 0;

            if (runtimeOverrides == null || controller != runtimeOverrides)
            {
                var assetOverrides = controller as AnimatorOverrideController;
                var instance = new AnimatorOverrideController(assetOverrides != null
                    ? assetOverrides.runtimeAnimatorController : controller);
                var clips = new List<KeyValuePair<AnimationClip, AnimationClip>>(instance.overridesCount);
                if (assetOverrides != null)
                    assetOverrides.GetOverrides(clips);
                else
                    instance.GetOverrides(clips);

                int slot = clips.FindIndex(pair => pair.Key == attackSlot);
                if (slot < 0)
                {
                    Destroy(instance);
                    return false;
                }

                clips[slot] = new KeyValuePair<AnimationClip, AnimationClip>(attackSlot, clip);
                instance.ApplyOverrides(clips);
                if (runtimeOverrides != null)
                    Destroy(runtimeOverrides);
                runtimeOverrides = instance;
                animator.runtimeAnimatorController = instance;
            }
            else if (runtimeOverrides[attackSlot] != clip)
                runtimeOverrides[attackSlot] = clip;

            return true;
        }

        private void OnDestroy()
        {
            if (runtimeOverrides != null)
                Destroy(runtimeOverrides);
        }

        // 旧Clipとの互換用。効果はデータのimpactTimeだけで発火する。
        public void OnAttackTiming() { }
    }
}
