using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TurnBasedStrategyFramework.Common.Cells;
using TurnBasedStrategyFramework.Common.Units;
using UnityEngine;
using XenoSteel.Information;
using XenoSteel.Units;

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
        [SerializeField] private SkillOverride[] overrides;

        [Header("接続点")]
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

            var facing = user is Component unit ? unit.GetComponent<XenoSteelUnitFacing>() : null;
            // 範囲内の非表示ユニットの方向を向かない。
            var aim = cell ?? (XenoSteelUnitVisibility.CanPresent(selected) ? selected.CurrentCell : null);
            if (facing != null && aim != null && user.CurrentCell != null)
            {
                var from = user.CurrentCell.WorldPosition;
                var to = aim.WorldPosition;
                if (from.x != to.x || from.z != to.z)
                    facing.SetFacing(to.x - from.x, to.z - from.z);
            }

            var instances = new List<GameObject>();
            GameObject weapon = null;
            GameObject blade = null;
            XenoSteelBeamBlade beam = null;
            GameObject effect = null;
            AudioSource audioSource = null;
            float previous = -1f;
            var mount = data.useBladeSocket ? bladeSocket : weaponSocket;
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

            void Tick(float progress)
            {
                if (progress <= previous)
                    return;

                // 同じフレームでは装着、刀身、軌跡の順に発生点を用意する。
                if (previous < data.weaponShowTime && progress >= data.weaponShowTime &&
                    progress < data.weaponHideTime)
                {
                    bool internalBlade = data.useBladeSocket && !separateBlade && data.weaponPrefab != null &&
                        data.weaponPrefab.TryGetComponent<XenoSteelBeamBlade>(out _);
                    weapon = Spawn(data.weaponPrefab, mount,
                        internalBlade ? bladeDirection : SocketDirection.PositiveZ, alignGrip: true);
                    if (!separateBlade && weapon != null)
                        weapon.TryGetComponent(out beam);
                }
                if (weapon != null && progress >= data.weaponHideTime)
                    weapon.SetActive(false);

                if (separateBlade && previous < bladeStart && progress >= bladeStart && progress < bladeStop)
                {
                    Transform origin;
                    SocketDirection direction;
                    if (data.weaponPrefab != null)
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

                if (previous < data.impactTime && progress >= data.impactTime)
                {
                    if (data.hitEffectPrefab != null)
                    {
                        foreach (var target in targets)
                        {
                            if (target == null || target.Health <= 0 || !XenoSteelUnitVisibility.CanPresent(target))
                                continue;

                            var receiver = ((Component)target).GetComponent<XenoSteelAttackPresentation>();
                            if (receiver != null)
                                Spawn(data.hitEffectPrefab, receiver.hitSocket);
                        }
                    }
                    applyEffects();
                }
                previous = progress;
            }

            try
            {
                if (data.presentationType == PresentationType.SimpleMotion)
                    await PlaySimpleMotion(data, user, facing, Tick);
                else
                    await PlayAnimatorMotion(data, user, Tick);
            }
            finally
            {
                foreach (var instance in instances)
                {
                    if (instance == null)
                        continue;
                    instance.SetActive(false);
                    Destroy(instance);
                }
            }
        }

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

        private static GameObject Attach(GameObject prefab, Transform socket, SocketDirection direction, bool alignGrip)
        {
            var instance = Instantiate(prefab, socket.position, socket.rotation);
            var root = instance.transform;
            var scale = root.localScale;
            var rotation = direction switch
            {
                SocketDirection.PositiveX => Quaternion.Euler(0f, 90f, 0f),
                SocketDirection.NegativeX => Quaternion.Euler(0f, -90f, 0f),
                SocketDirection.PositiveY => Quaternion.Euler(-90f, 0f, 0f),
                SocketDirection.NegativeY => Quaternion.Euler(90f, 0f, 0f),
                SocketDirection.NegativeZ => Quaternion.Euler(0f, 180f, 0f),
                _ => Quaternion.identity
            };
            Transform grip = null;
            if (alignGrip && instance.TryGetComponent<XenoSteelWeaponSocket>(out var sockets) &&
                sockets.gripSocket != null && sockets.gripSocket.IsChildOf(root))
            {
                grip = sockets.gripSocket;
                rotation = Quaternion.Inverse(Quaternion.Inverse(root.rotation) * grip.rotation);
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
            XenoSteelCombatPresentationData data, IUnit user, XenoSteelUnitFacing facing,
            Action<float> tick)
        {
            if (visualRoot == null || facing == null || !(data.attackDuration > 0f))
                return;

            Vector3 direction = facing.Direction switch
            {
                XenoSteelUnitFacing.FacingDirection.Down => Vector3.back,
                XenoSteelUnitFacing.FacingDirection.Right => Vector3.right,
                XenoSteelUnitFacing.FacingDirection.Left => Vector3.left,
                _ => Vector3.forward
            };

            Vector3 start = visualRoot.position;
            float elapsed = 0;
            float duration = Mathf.Min(data.attackDuration, 10f);
            try
            {
                while (this != null && isActiveAndEnabled && visualRoot != null &&
                       XenoSteelUnitVisibility.CanPresent(user))
                {
                    float t = Mathf.Clamp01(elapsed / duration);
                    visualRoot.position = start + direction * (data.attackDistance * (1 - Mathf.Abs(2 * t - 1)));
                    tick(t);
                    if (t >= 1f)
                        break;
                    await Awaitable.NextFrameAsync();
                    elapsed += Time.deltaTime;
                }
            }
            finally
            {
                if (visualRoot != null)
                    visualRoot.position = start;
            }
        }

        private async Task PlayAnimatorMotion(
            XenoSteelCombatPresentationData data, IUnit user, Action<float> tick)
        {
            string trigger = data.animatorTriggerName;
            var clip = data.attackAnimation;
            if (animator == null || !animator.isActiveAndEnabled ||
                animator.runtimeAnimatorController == null || clip == null ||
                Array.IndexOf(animator.runtimeAnimatorController.animationClips, clip) < 0 ||
                string.IsNullOrEmpty(trigger) ||
                !Array.Exists(animator.parameters, p => p.type == AnimatorControllerParameterType.Trigger &&
                                                      p.name == trigger))
                return;

            var clips = new List<AnimatorClipInfo>();
            Predicate<AnimatorClipInfo> isAttack = info => info.clip == clip;
            bool started = false;
            float elapsed = 0f;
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
                        if (started || elapsed >= 0.5f)
                            break;
                        continue;
                    }

                    started = true;
                    float t = Mathf.Clamp01(animator.GetCurrentAnimatorStateInfo(0).normalizedTime);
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

        // 旧Clipとの互換用。効果はデータのimpactTimeだけで発火する。
        public void OnAttackTiming() { }
    }
}
