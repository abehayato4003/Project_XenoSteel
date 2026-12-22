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
        [SerializeField] private Transform effectSocket;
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
            XenoSteelBeamBlade blade = null;
            GameObject effect = null;
            AudioSource audioSource = null;
            float previous = -1f;
            var mount = data.useBladeSocket ? bladeSocket : weaponSocket;

            void Tick(float progress)
            {
                if (progress <= previous)
                    return;

                if (previous < data.weaponShowTime && progress >= data.weaponShowTime &&
                    progress < data.weaponHideTime && data.weaponPrefab != null && mount != null)
                {
                    weapon = Attach(data.weaponPrefab, mount, data.useBladeSocket);
                    instances.Add(weapon);
                    if (data.useBladeSocket)
                        weapon.TryGetComponent(out blade);
                }
                if (weapon != null && progress >= data.weaponHideTime)
                    weapon.SetActive(false);
                else if (blade != null)
                {
                    float extension = data.bladeExtendDuration > 0
                        ? Mathf.Clamp01((progress - data.weaponShowTime) / data.bladeExtendDuration) : 1f;
                    float retraction = data.bladeRetractDuration > 0
                        ? Mathf.Clamp01((data.weaponHideTime - progress) / data.bladeRetractDuration) : 1f;
                    blade.SetExtension(Mathf.Min(extension, retraction));
                }

                if (previous < data.effectStartTime && progress >= data.effectStartTime &&
                    progress < data.effectStopTime && data.attackEffectPrefab != null)
                {
                    var socket = weapon != null ? weapon.GetComponent<XenoSteelWeaponSocket>() : null;
                    Transform origin = socket != null && socket.effectSocket != null
                        ? socket.effectSocket : effectSocket;
                    if (origin != null)
                    {
                        effect = Attach(data.attackEffectPrefab, origin, data.useBladeSocket);
                        instances.Add(effect);
                    }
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
                            if (receiver != null && receiver.hitSocket != null)
                            {
                                var point = receiver.hitSocket;
                                instances.Add(Attach(data.hitEffectPrefab, point, true));
                            }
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

        private static GameObject Attach(GameObject prefab, Transform socket, bool preserveSize)
        {
            if (preserveSize)
            {
                // 発生点の位置と回転に追従し、FBXのボーン倍率をPrefabの寸法に含めない。
                var visual = Instantiate(prefab, socket.position, socket.rotation);
                visual.transform.SetParent(socket, true);
                return visual;
            }

            var instance = Instantiate(prefab, socket, false);
            instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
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
