using UnityEngine;

namespace TangleUntangler
{
    /// <summary>
    /// Streetlamp mounted on a utility pole. Stays dim while the cluster is tangled and lights up warmly
    /// with a celebratory spark burst once the cluster is cleared!
    /// </summary>
    public class StreetLampController : MonoBehaviour
    {
        public int ClusterId = 1;
        public Renderer BulbRenderer;
        public Light PointLight;
        public bool IsLit { get; private set; }

        public void SetLit(bool lit)
        {
            IsLit = lit;
            if (PointLight != null)
            {
                PointLight.enabled = lit;
                PointLight.color = Palette.KeySunWarm;
                PointLight.intensity = lit ? 9.5f : 0f;
                PointLight.range = 14f;
            }

            if (BulbRenderer != null && BulbRenderer.material != null)
            {
                if (lit)
                {
                    BulbRenderer.material.SetColor("_BaseColor", Palette.KeySunWarm);
                    BulbRenderer.material.EnableKeyword("_EMISSION");
                    BulbRenderer.material.SetColor("_EmissionColor", Palette.KeySunWarm * 2.4f);
                }
                else
                {
                    BulbRenderer.material.SetColor("_BaseColor", Palette.Steel);
                    BulbRenderer.material.DisableKeyword("_EMISSION");
                }
            }
        }
    }
}
