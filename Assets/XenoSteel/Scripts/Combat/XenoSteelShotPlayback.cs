using System.Collections.Generic;
using UnityEngine;

namespace XenoSteel.Combat
{
    internal sealed class XenoSteelShotPlayback
    {
        private readonly XenoSteelCombatPresentationData data;
        private readonly List<Shot> active = new();
        private int remaining;
        private int nextOrigin;
        private float nextFire;
        private float firstArrival;
        private bool fired;

        private readonly struct Shot
        {
            public readonly GameObject Instance;
            public readonly Vector3 Start;
            public readonly Vector3 End;
            public readonly float Fired;
            public readonly float Ends;

            public Shot(GameObject instance, Vector3 start, Vector3 end, float fired, float ends)
            {
                Instance = instance;
                Start = start;
                End = end;
                Fired = fired;
                Ends = ends;
            }
        }

        public XenoSteelShotPlayback(XenoSteelCombatPresentationData data)
        {
            this.data = data;
            remaining = Mathf.Clamp(data.shotCount, 1, 32);
        }

        public bool CanFire => remaining > 0 && Time.time >= nextFire;
        public bool HasActiveShots => active.Count > 0;
        public bool FirstShotArrived => Time.time >= firstArrival;

        public void FireDueShots(IReadOnlyList<Transform> origins, Vector3 end, System.Action<Transform> flash)
        {
            float now = Time.time;
            while (origins.Count > 0 && CanFire)
            {
                if (data.firePattern == FirePattern.Simultaneous)
                {
                    foreach (var origin in origins)
                        Fire(origin, end, now, flash);
                }
                else
                {
                    // 表示区間が変わると有効な銃口の数も変わる。
                    Fire(origins[nextOrigin % origins.Count], end, now, flash);
                    nextOrigin++;
                }

                remaining--;
                nextFire = (nextFire == 0f ? now : nextFire) + Mathf.Max(data.shotInterval, 0f);
            }
        }

        private void Fire(Transform origin, Vector3 end, float now, System.Action<Transform> flash)
        {
            if (origin == null || !origin.gameObject.activeInHierarchy)
                return;

            var start = origin.position;
            var direction = end - start;
            float distance = direction.magnitude;
            if (distance < 0.001f)
                return;

            var forward = direction / distance;
            var up = Mathf.Abs(Vector3.Dot(forward, Vector3.up)) > 0.99f ? Vector3.forward : Vector3.up;
            var instance = Object.Instantiate(data.shotPrefab, start, Quaternion.LookRotation(forward, up));
            var root = instance.transform;
            float scale = Mathf.Max(data.shotScale, 0.01f);
            bool isBeam = data.shotType == ShotType.Beam;
            float arrival = now;
            float ends;
            if (isBeam)
            {
                var size = root.localScale;
                root.localScale = new Vector3(size.x * scale, size.y * scale, distance);
                ends = now + Mathf.Clamp(data.beamDuration, 0.01f, 10f);
            }
            else
            {
                root.localScale *= scale;
                arrival += Mathf.Clamp(distance / Mathf.Max(data.projectileSpeed, 0.01f), 0.001f, 10f);
                ends = arrival;
            }

            if (!fired)
            {
                firstArrival = arrival;
                fired = true;
            }
            active.Add(new Shot(instance, start, end, now, ends));
            flash(origin);
        }

        public void Advance(bool visible)
        {
            float now = Time.time;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var shot = active[i];
                if (!visible || shot.Instance == null || now >= shot.Ends)
                {
                    Remove(i);
                    continue;
                }

                if (data.shotType == ShotType.Projectile)
                    shot.Instance.transform.position = Vector3.Lerp(shot.Start, shot.End,
                        (now - shot.Fired) / (shot.Ends - shot.Fired));
            }
            if (!visible)
            {
                firstArrival = now;
                remaining = 0;
            }
        }

        public void Clear()
        {
            for (int i = active.Count - 1; i >= 0; i--)
                Remove(i);
        }

        private void Remove(int index)
        {
            var instance = active[index].Instance;
            if (instance != null)
            {
                instance.SetActive(false);
                Object.Destroy(instance);
            }
            active.RemoveAt(index);
        }
    }
}
