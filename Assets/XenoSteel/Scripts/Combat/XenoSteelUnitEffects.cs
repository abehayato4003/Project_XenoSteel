using System;
using System.Collections.Generic;
using TurnBasedStrategyFramework.Common.Units;
using TurnBasedStrategyFramework.Unity.Units;
using UnityEngine;
using UnityEngine.SceneManagement;
using XenoSteel.Information;

namespace XenoSteel.Combat
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Unit))]
    [AddComponentMenu("XenoSteel/Unit Effects")]
    public sealed class XenoSteelUnitEffects : MonoBehaviour
    {
        [Serializable]
        private sealed class MovementEffect
        {
            public GameObject effectPrefab;
            public Transform socket;
            public SocketDirection direction;
            [Tooltip("接続点のローカル軸に沿ったワールド単位の補正。ボーン倍率は適用しない。")]
            public Vector3 positionOffset;
            public Vector3 scale = Vector3.one;
            [Min(0)] public float startDuration = 0.18f;
            [Min(0)] public float stopDuration = 0.22f;
        }

        private sealed class ActiveEffect
        {
            public GameObject instance;
            public XenoSteelMovementEffect visual;
            public Vector3 scale;
            public float intensity;
        }

        [SerializeField] private MovementEffect[] movementEffects = Array.Empty<MovementEffect>();

        [Header("Destruction")]
        [SerializeField] private GameObject explosionPrefab;
        [SerializeField] private Transform explosionSocket;
        [SerializeField] private Vector3 explosionPositionOffset;
        [SerializeField, Min(0.01f)] private float explosionScale = 1f;
        [SerializeField, Min(0f), Tooltip("撃破通知から発生までの秒数。")]
        private float explosionTime = 0.32f;
        [SerializeField, Min(0.01f), Tooltip("発生からPrefabを破棄するまでの秒数。")]
        private float explosionLifetime = 1.65f;

        private Unit unit;
        private bool moving;
        private bool destroyed;
        private readonly Dictionary<MovementEffect, ActiveEffect> activeEffects = new();
        private readonly List<MovementEffect> finishedEffects = new();

        private void Awake() => unit = GetComponent<Unit>();

        private void OnEnable() => unit.UnitDestroyed += OnUnitDestroyed;

        private void OnDisable()
        {
            unit.UnitDestroyed -= OnUnitDestroyed;
            moving = false;
            ClearMovementEffects();
        }

        public void SetMoving(bool value)
        {
            if (isActiveAndEnabled && !destroyed)
                moving = value;
        }

        private void LateUpdate()
        {
            if (!moving && activeEffects.Count == 0)
                return;

            if (!XenoSteelUnitVisibility.CanPresent(unit))
            {
                ClearMovementEffects();
                return;
            }

            if (moving)
            {
                foreach (var effect in movementEffects)
                {
                    if (effect?.effectPrefab == null || activeEffects.ContainsKey(effect) ||
                        (effect.socket != null && !effect.socket.gameObject.activeInHierarchy))
                        continue;

                    var pose = GetSocketPose(effect.socket != null ? effect.socket : transform, effect.positionOffset);
                    var instance = Instantiate(effect.effectPrefab, pose.position, pose.rotation * effect.direction.ToLocalRotation());
                    SceneManager.MoveGameObjectToScene(instance, gameObject.scene);
                    activeEffects.Add(effect, new ActiveEffect
                    {
                        instance = instance,
                        visual = instance.GetComponent<XenoSteelMovementEffect>(),
                        scale = Vector3.Scale(instance.transform.localScale, effect.scale)
                    });
                }
            }

            foreach (var pair in activeEffects)
            {
                var effect = pair.Key;
                var active = pair.Value;
                var socket = effect.socket != null ? effect.socket : transform;
                float duration = moving ? effect.startDuration : effect.stopDuration;
                active.intensity = duration > 0f
                    ? Mathf.MoveTowards(active.intensity, moving ? 1f : 0f, Time.deltaTime / duration)
                    : moving ? 1f : 0f;

                if (active.instance == null || !socket.gameObject.activeInHierarchy || (!moving && active.intensity <= 0f))
                {
                    RemoveEffect(active);
                    finishedEffects.Add(effect);
                    continue;
                }

                var pose = GetSocketPose(socket, effect.positionOffset);
                active.instance.transform.SetPositionAndRotation(pose.position, pose.rotation * effect.direction.ToLocalRotation());
                float intensity = Mathf.SmoothStep(0f, 1f, active.intensity);
                if (active.visual == null)
                    active.instance.transform.localScale = active.scale * intensity;
                else
                {
                    active.instance.transform.localScale = active.scale;
                    active.visual.SetIntensity(intensity);
                }
            }

            foreach (var effect in finishedEffects)
                activeEffects.Remove(effect);
            finishedEffects.Clear();
        }

        private void ClearMovementEffects()
        {
            foreach (var effect in activeEffects.Values)
                RemoveEffect(effect);
            activeEffects.Clear();
        }

        private static void RemoveEffect(ActiveEffect effect)
        {
            if (effect.instance == null)
                return;

            effect.instance.SetActive(false);
            Destroy(effect.instance);
        }

        private void OnUnitDestroyed(UnitDestroyedEventArgs args)
        {
            if (destroyed)
                return;

            destroyed = true;
            moving = false;
            ClearMovementEffects();
            if (explosionPrefab == null || !XenoSteelUnitVisibility.CanPresent(unit))
                return;

            var socket = explosionSocket != null ? explosionSocket : transform;
            if (!socket.gameObject.activeInHierarchy)
                return;

            // Scene-owned so playback can finish after TBSF removes the unit.
            var playback = new GameObject("Explosion Playback");
            SceneManager.MoveGameObjectToScene(playback, gameObject.scene);
            playback.AddComponent<XenoSteelExplosionPlayback>().Initialize(
                unit, socket, explosionPositionOffset, explosionPrefab, explosionScale, explosionTime, explosionLifetime);
        }

        internal static Pose GetSocketPose(Transform socket, Vector3 offset) =>
            new(socket.position + socket.rotation * offset, socket.rotation);
    }
}
