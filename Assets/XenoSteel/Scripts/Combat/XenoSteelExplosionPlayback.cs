using TurnBasedStrategyFramework.Unity.Units;
using UnityEngine;
using XenoSteel.Information;

namespace XenoSteel.Combat
{
    internal sealed class XenoSteelExplosionPlayback : MonoBehaviour
    {
        private Unit unit;
        private Transform socket;
        private Vector3 offset;
        private GameObject prefab;
        private float scale;
        private float spawnAt;
        private float lifetime;
        private bool spawned;

        internal void Initialize(Unit source, Transform origin, Vector3 positionOffset, GameObject effect,
            float size, float delay, float effectLifetime)
        {
            unit = source;
            socket = origin;
            offset = positionOffset;
            prefab = effect;
            scale = size;
            spawnAt = Time.time + delay;
            lifetime = effectLifetime;
            FollowSocket();
            if (delay <= 0f)
                Spawn();
        }

        private void LateUpdate()
        {
            // Once the source is gone, the already authorized burst stays at its last visible position.
            if (unit != null && (!XenoSteelUnitVisibility.CanPresent(unit) ||
                (socket != null && !socket.gameObject.activeInHierarchy)))
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }

            if (spawned)
                return;

            if (socket != null)
                FollowSocket();
            if (Time.time >= spawnAt)
                Spawn();
        }

        private void FollowSocket()
        {
            var pose = XenoSteelUnitEffects.GetSocketPose(socket, offset);
            transform.SetPositionAndRotation(pose.position, pose.rotation);
        }

        private void Spawn()
        {
            spawned = true;
            if (prefab != null)
            {
                var instance = Instantiate(prefab, transform, false);
                instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                instance.transform.localScale *= scale;
            }

            Destroy(gameObject, lifetime);
        }
    }
}
