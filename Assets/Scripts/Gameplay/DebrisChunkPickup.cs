using UnityEngine;

namespace TangleUntangler
{
    /// <summary>
    /// Physical snow, rock, granite, or core-gold chunk ejected when excavating Mount Everest.
    /// Rolls down the mountain slope using Rigidbody physics, then swirls into the player's pocket via Magnet.
    /// </summary>
    public class DebrisChunkPickup : MonoBehaviour
    {
        public long BaseCoinValue = 12;

        private Rigidbody _rb;
        private Collider _col;
        private float _spawnTime;
        private bool _isBeingSucked;
        private float _suckSpeed = 14f;
        private float _spinSign;

        public void Initialize(long coinValue, Vector3 ejectVelocity)
        {
            BaseCoinValue = coinValue;
            _spawnTime = Time.time;
            _isBeingSucked = false;
            _suckSpeed = 14f;
            _spinSign = Random.value > 0.5f ? 1f : -1f;

            _rb = GetComponent<Rigidbody>();
            if (_rb == null) _rb = gameObject.AddComponent<Rigidbody>();
            _rb.mass = 0.35f;
            _rb.linearDamping = 0.45f;
            _rb.angularDamping = 0.45f;
            _rb.linearVelocity = ejectVelocity;
            _rb.angularVelocity = Random.insideUnitSphere * 10f;

            _col = GetComponent<Collider>();
        }

        private void Update()
        {
            var g = GameLoop.Instance;
            if (g == null || g.State != GameState.Playing || g.Player == null)
                return;

            // Brief grace tumble so players see snow & boulders cascade down Everest
            if (Time.time - _spawnTime < 0.24f)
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
                _suckSpeed += Time.deltaTime * 52f;
                Vector3 dir = diff.normalized;
                Vector3 swirl = Vector3.Cross(dir, Vector3.up) * (_spinSign * Mathf.Clamp01(dist * 0.22f) * 6.0f);
                transform.position += (dir * _suckSpeed + swirl) * Time.deltaTime;
                transform.Rotate(240f * Time.deltaTime, 480f * Time.deltaTime, 180f * Time.deltaTime);

                if (dist <= 0.75f)
                {
                    g.CollectChunk(BaseCoinValue);
                    Destroy(gameObject);
                }
            }
            else if (Time.time - _spawnTime > 22f)
            {
                // Auto-collect stale chunks so framerate stays crisp
                g.CollectChunk(BaseCoinValue);
                Destroy(gameObject);
            }
        }
    }
}
