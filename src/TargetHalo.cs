using UnityEngine;

namespace TaxmanContracts
{
    /// <summary>A pulsing golden light attached to the Intact Delivery target. Purely local and visual.</summary>
    internal sealed class TargetHalo : MonoBehaviour
    {
        private static TargetHalo _current;
        private Light _light;
        private Transform _follow;
        private PhysGrabObject _grab;

        public static bool HasHalo => _current != null;

        public static void Attach(GameObject target)
        {
            if (target == null) return;
            if (_current != null && _current._follow == target.transform) return;
            Clear();

            // Not parented to the valuable: the light must never touch its physics or colliders.
            var go = new GameObject("TaxmanContracts.Halo");
            var halo = go.AddComponent<TargetHalo>();
            halo._follow = target.transform;
            halo._grab = target.GetComponent<PhysGrabObject>();
            halo._light = go.AddComponent<Light>();
            halo._light.type = LightType.Point;
            halo._light.color = new Color(1f, 0.78f, 0.2f);
            halo._light.range = 3.5f;
            halo._light.intensity = 3f;
            halo._light.shadows = LightShadows.None;
            halo._light.renderMode = LightRenderMode.ForcePixel;
            _current = halo;
            halo.LateUpdate();
        }

        public static void Clear()
        {
            if (_current != null) Destroy(_current.gameObject);
            _current = null;
        }

        private void LateUpdate()
        {
            if (_follow == null)
            {
                if (_current == this) _current = null;
                Destroy(gameObject);
                return;
            }

            Vector3 center = _follow.position;
            if (_grab != null && _grab.centerPoint != Vector3.zero) center = _grab.centerPoint;
            transform.position = center + Vector3.up * 0.6f;
            _light.intensity = 2.2f + Mathf.Sin(Time.time * 4f) * 1.2f;
        }
    }
}
