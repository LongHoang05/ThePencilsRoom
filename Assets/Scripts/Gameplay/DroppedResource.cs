using UnityEngine;

namespace TangleUntangler
{
    public enum ResourceKind
    {
        WoodLog = 0,
        LeadOre = 1
    }

    /// <summary>
    /// Physical 3D dropped resource (Cedar Log or Graphite Ore Chunk) spawned when chopping trees or digging in the cave.
    /// Bounces onto the ground, then magnetically pulls into the player's carry arms when walked near (or picked up with [E]).
    /// </summary>
    public class DroppedResource : MonoBehaviour
    {
        public ResourceKind Kind;
        public int Amount = 1;

        private Vector3 _vel;
        private bool _settled;
        private float _age;
        private float _spinSpeed;

        public void Launch(Vector3 initialVel)
        {
            _vel = initialVel;
            _settled = false;
            _age = 0f;
            _spinSpeed = Random.Range(70f, 140f) * (Random.value > 0.5f ? 1f : -1f);
        }

        private void Update()
        {
            _age += Time.deltaTime;

            if (!_settled)
            {
                _vel.y -= 16f * Time.deltaTime;
                transform.position += _vel * Time.deltaTime;
                transform.Rotate(0f, _spinSpeed * Time.deltaTime, 0f, Space.World);

                if (transform.position.y <= 0.06f)
                {
                    Vector3 p = transform.position;
                    p.y = 0.06f;
                    transform.position = p;
                    if (_vel.y < -2.2f)
                    {
                        _vel.y = -_vel.y * 0.35f;
                        _vel.x *= 0.45f;
                        _vel.z *= 0.45f;
                    }
                    else
                    {
                        _settled = true;
                        _vel = Vector3.zero;
                    }
                }
            }
            else
            {
                transform.Rotate(0f, 45f * Time.deltaTime, 0f, Space.World);
            }

            if (_age < 0.38f) return;

            var g = GameLoop.Instance;
            if (g == null || g.State != GameState.Playing || g.Player == null) return;

            if (!g.CanCarryMore(Kind)) return;

            Vector3 playerPos = g.Player.transform.position;
            Vector3 diff = playerPos - transform.position;
            diff.y = 0f;
            float dist = diff.magnitude;

            if (dist < 2.25f)
            {
                // Smooth magnetic pull into the player's arms!
                Vector3 target = playerPos + Vector3.up * 0.7f;
                transform.position = Vector3.MoveTowards(transform.position, target, 14f * Time.deltaTime);
                if (Vector3.Distance(transform.position, target) < 0.65f)
                {
                    Collect(g);
                }
            }
        }

        public bool Collect(GameLoop g)
        {
            if (g == null || !g.TryCollectDroppedResource(Kind, Amount)) return false;
            Destroy(gameObject);
            return true;
        }
    }
}
