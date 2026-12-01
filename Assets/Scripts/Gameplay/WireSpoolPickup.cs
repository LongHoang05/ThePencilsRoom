using UnityEngine;

namespace TangleUntangler
{
    /// <summary>
    /// Physical coiled wire pickup dropped onto the street when a cable is ripped.
    /// Bounces with Rigidbody physics, then swirls into the player when within MagnetRadius.
    /// </summary>
    public class WireSpoolPickup : MonoBehaviour
    {
        public long BaseCoinValue = 15;

        private Rigidbody _rb;
        private Collider _col;
        private float _spawnTime;
        private bool _isBeingSucked;
        private float _suckSpeed = 12f;
        private float _spinSign;

        public void Initialize(long coinValue, Vector3 ejectVelocity)
        {
            BaseCoinValue = coinValue;
            _spawnTime = Time.time;
            _isBeingSucked = false;
            _suckSpeed = 12f;
            _spinSign = Random.value > 0.5f ? 1f : -1f;

            _rb = GetComponent<Rigidbody>();
            if (_rb == null) _rb = gameObject.AddComponent<Rigidbody>();
            _rb.mass = 0.25f;
            _rb.linearDamping = 0.6f;
            _rb.angularDamping = 0.5f;
            _rb.linearVelocity = ejectVelocity;
            _rb.angularVelocity = Random.insideUnitSphere * 12f;

            _col = GetComponent<Collider>();
        }

        private void Update()
        {
            var g = GameLoop.Instance;
            if (g == null || g.State != GameState.Playing || g.Player == null)
                return;

            // Small grace bounce so players enjoy seeing physical spools splash onto the street
            if (Time.time - _spawnTime < 0.22f)
                return;

            Transform playerTf = g.Player.SpoolTarget != null ? g.Player.SpoolTarget : g.Player.transform;
            Vector3 targetPos = playerTf.position;
            Vector3 diff = targetPos - transform.position;
            float dist = diff.magnitude;
            float magnetRange = g.GetMagnetRadius();

            if (!_isBeingSucked && dist <= magnetRange)
            {
                _isBeingSucked = true;
                if (_rb != null)
                {
                    _rb.useGravity = false;
                    _rb.isKinematic = true;
                }
                if (_col != null) _col.enabled = false;
            }

            if (_isBeingSucked)
            {
                _suckSpeed += Time.deltaTime * 42f;
                Vector3 dir = diff.normalized;
                // Add slight vortex swirl perpendicular to pull direction
                Vector3 swirl = Vector3.Cross(dir, Vector3.up) * (_spinSign * Mathf.Clamp01(dist * 0.25f) * 5.5f);
                transform.position += (dir * _suckSpeed + swirl) * Time.deltaTime;
                transform.Rotate(0f, 540f * Time.deltaTime, 220f * Time.deltaTime);

                if (dist <= 0.65f)
                {
                    g.CollectSpool(BaseCoinValue);
                    Destroy(gameObject);
                }
            }
            else if (Time.time - _spawnTime > 25f)
            {
                // Auto-collect stale spools so the street never drops framerate
                g.CollectSpool(BaseCoinValue);
                Destroy(gameObject);
            }
        }
    }
}
