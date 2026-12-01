using UnityEngine;

namespace TangleUntangler
{
    /// <summary>
    /// Cozy shopfront NPC customer system (Direction B: Supermarket / Schedule I vibe):
    /// - CC0 customers walk in through the East Bay up to the Wooden Counter &amp; Display Shelf
    /// - Display floating order requests above their head (e.g. "Cần 4 cây HB!")
    /// - Serving them drops physical cash on the counter, pays bonus tip, and advances contracts!
    /// - Display Shelf slots dynamically fill with 3D pencil packs as PackedBoxes / SharpenedLoose grow.
    /// </summary>
    public class CustomerCounterSystem : MonoBehaviour
    {
        public Transform[] CustomerVisuals = new Transform[4];
        public GameObject[] ShelfBoxSlots = new GameObject[12];
        public GameObject CounterCashPile;
        public Transform QueueAnchor;
        public Transform SpawnAnchor;

        private int _activeCustomerIdx = 0;
        private float _walkT = 0f;
        private bool _waitingAtCounter;
        private bool _leaving;
        private float _respawnDelay = 1.0f;
        private int _requestedCount = 3;
        private PencilRecipe _requestedRecipe = PencilRecipe.HB;

        private TextMesh _bubbleText;
        private float _happyBounceTimer;

        public bool HasWaitingCustomer => _waitingAtCounter && !_leaving;
        public int RequestedCount => _requestedCount;
        public PencilRecipe RequestedRecipe => _requestedRecipe;

        private void Awake()
        {
            for (int i = 0; i < CustomerVisuals.Length; i++)
            {
                if (CustomerVisuals[i] != null)
                    CustomerVisuals[i].gameObject.SetActive(false);
            }
            if (CounterCashPile != null) CounterCashPile.SetActive(false);
        }

        private void Update()
        {
            var g = GameLoop.Instance;
            if (g == null) return;

            SyncShelfDisplay(g.Profile);

            if (g.State != GameState.Playing) return;

            UpdateCustomerAgent(g);
        }

        private void SyncShelfDisplay(PencilFactoryProfile p)
        {
            int visibleBoxes = Mathf.Min(ShelfBoxSlots.Length, p.PackedBoxes + (p.SharpenedLoose > 0 ? 1 : 0));
            for (int i = 0; i < ShelfBoxSlots.Length; i++)
            {
                if (ShelfBoxSlots[i] != null && ShelfBoxSlots[i].activeSelf != (i < visibleBoxes))
                    ShelfBoxSlots[i].SetActive(i < visibleBoxes);
            }
        }

        private void UpdateCustomerAgent(GameLoop g)
        {
            Transform cust = CustomerVisuals != null && _activeCustomerIdx < CustomerVisuals.Length
                ? CustomerVisuals[_activeCustomerIdx]
                : null;
            if (cust == null || QueueAnchor == null || SpawnAnchor == null) return;

            if (!cust.gameObject.activeSelf && !_leaving && !_waitingAtCounter)
            {
                _respawnDelay -= Time.deltaTime;
                if (_respawnDelay <= 0f)
                    SpawnNextCustomer(g);
                return;
            }

            if (_leaving)
            {
                _walkT += Time.deltaTime * 0.65f;
                Vector3 pos = Vector3.Lerp(QueueAnchor.position, SpawnAnchor.position, Mathf.Clamp01(_walkT));
                pos.y += Mathf.Abs(Mathf.Sin(Time.time * 9f)) * 0.05f;
                cust.position = pos;
                Vector3 dir = SpawnAnchor.position - QueueAnchor.position; dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                    cust.rotation = Quaternion.Slerp(cust.rotation, Quaternion.LookRotation(dir.normalized), Time.deltaTime * 8f);

                if (_walkT >= 1f)
                {
                    cust.gameObject.SetActive(false);
                    _leaving = false;
                    _waitingAtCounter = false;
                    _respawnDelay = 1.8f;
                    _activeCustomerIdx = (_activeCustomerIdx + 1) % CustomerVisuals.Length;
                }
            }
            else if (!_waitingAtCounter)
            {
                _walkT += Time.deltaTime * 0.72f;
                Vector3 pos = Vector3.Lerp(SpawnAnchor.position, QueueAnchor.position, Mathf.Clamp01(_walkT));
                pos.y += Mathf.Abs(Mathf.Sin(Time.time * 9f)) * 0.05f;
                cust.position = pos;
                Vector3 dir = QueueAnchor.position - SpawnAnchor.position; dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                    cust.rotation = Quaternion.Slerp(cust.rotation, Quaternion.LookRotation(dir.normalized), Time.deltaTime * 8f);

                if (_walkT >= 1f)
                {
                    _waitingAtCounter = true;
                    Vector3 lookShop = new Vector3(-1f, 0f, 0f);
                    cust.rotation = Quaternion.LookRotation(lookShop, Vector3.up);
                }
            }
            else
            {
                if (_happyBounceTimer > 0f)
                {
                    _happyBounceTimer -= Time.deltaTime;
                    cust.position = QueueAnchor.position + Vector3.up * (Mathf.Abs(Mathf.Sin(_happyBounceTimer * 18f)) * 0.14f);
                }
                else
                {
                    cust.position = QueueAnchor.position;
                }
            }

            if (_bubbleText != null && Camera.main != null)
            {
                Vector3 toCam = Camera.main.transform.position - _bubbleText.transform.position;
                toCam.y = 0f;
                if (toCam.sqrMagnitude > 0.01f)
                    _bubbleText.transform.rotation = Quaternion.LookRotation(-toCam.normalized, Vector3.up);
            }
        }

        private void SpawnNextCustomer(GameLoop g)
        {
            Transform cust = CustomerVisuals[_activeCustomerIdx];
            if (cust == null) return;

            var contract = g.GetCurrentContract();
            _requestedRecipe = g.CanSelectRecipe(contract.RequiredRecipe) ? contract.RequiredRecipe : PencilRecipe.HB;
            _requestedCount = Random.Range(2, 6);

            cust.position = SpawnAnchor.position;
            cust.gameObject.SetActive(true);
            _walkT = 0f;
            _waitingAtCounter = false;
            _leaving = false;

            EnsureBubble(cust);
            if (_bubbleText != null)
            {
                _bubbleText.text = $"Mua {_requestedCount} bút {ShortRecipe(_requestedRecipe)}!";
                _bubbleText.color = Palette.AccentAmber;
            }
        }

        public int TryServeCustomer(GameLoop g)
        {
            if (!HasWaitingCustomer || g == null) return 0;

            int totalAvail = g.Profile.PackedBoxes * 12 + g.Profile.SharpenedLoose;
            if (totalAvail <= 0) return 0;

            int sold = Mathf.Min(totalAvail, _requestedCount);
            int rem = sold;
            int boxesUsed = 0;
            if (g.Profile.SharpenedLoose >= rem)
            {
                g.Profile.SharpenedLoose -= rem;
            }
            else
            {
                rem -= g.Profile.SharpenedLoose;
                g.Profile.SharpenedLoose = 0;
                while (rem > 0 && g.Profile.PackedBoxes > 0)
                {
                    g.Profile.PackedBoxes--;
                    boxesUsed++;
                    if (rem >= 12) rem -= 12;
                    else
                    {
                        g.Profile.SharpenedLoose += (12 - rem);
                        rem = 0;
                    }
                }
            }

            // Customer counter sale includes +25% retail tip!
            long baseVal = g.CalculateSaleValue(sold, boxesUsed);
            long earned = System.Math.Max(2L, (long)Mathf.RoundToInt(baseVal * 1.25f));
            g.Profile.Coins += earned;
            g.Profile.TotalPencilsShipped += sold;

            if (CounterCashPile != null) CounterCashPile.SetActive(true);
            _happyBounceTimer = 0.55f;
            if (_bubbleText != null)
            {
                _bubbleText.text = $"Cảm ơn! +${GameLoop.FormatCoins(earned)}";
                _bubbleText.color = Palette.AccentGreen;
            }

            _leaving = true;
            _walkT = 0f;
            return sold;
        }

        private void EnsureBubble(Transform cust)
        {
            Transform existing = cust.Find("CustomerBubble");
            if (existing != null)
            {
                _bubbleText = existing.GetComponent<TextMesh>();
                return;
            }
            var go = new GameObject("CustomerBubble");
            go.transform.SetParent(cust, false);
            go.transform.localPosition = new Vector3(0f, 1.85f, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.alignment = TextAlignment.Center;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.characterSize = 0.028f;
            tm.fontSize = 36;
            tm.fontStyle = FontStyle.Bold;
            _bubbleText = tm;
        }

        private static string ShortRecipe(PencilRecipe r) => r switch
        {
            PencilRecipe.Art6B => "6B",
            PencilRecipe.Tech2H => "2H",
            PencilRecipe.Color => "Màu",
            PencilRecipe.Diamond => "Kim Cương",
            _ => "HB"
        };
    }
}
