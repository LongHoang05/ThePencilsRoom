using UnityEngine;
using UnityEngine.Rendering;

namespace TangleUntangler
{
    /// <summary>
    /// Single color and material source for Tangle Untangler.
    /// Art Bible:
    /// 1. Style: Clean 3D Cartoon Utility Sim — chunky beveled silhouettes, crisp Wiretown colors, zero default-gray surfaces.
    /// 2. Palette: Asphalt #343B47, Sidewalk #C6CCD6, Warm Cream #EFE3CA, Terracotta #D97855, Teal #4B8FA6,
    ///    Utility Yellow #F2AC24, Cool Sky #6FB8F7, Shadow #4A5C75, Safe Green #2EE57D, Live Hazard #FFD12E.
    /// 3. Mood: Late afternoon sun (#FFEECA) angled across Wiretown street with cool blue-slate shadow bounce.
    /// </summary>
    public static class Palette
    {
        // Environment
        public static readonly Color Asphalt = Hex("#343B47");
        public static readonly Color AsphaltMark = Hex("#E6D9B8");
        public static readonly Color Sidewalk = Hex("#C6CCD6");
        public static readonly Color Curb = Hex("#9AA3B2");
        public static readonly Color BuildingCream = Hex("#EFE3CA");
        public static readonly Color BuildingCoral = Hex("#D97855");
        public static readonly Color BuildingTeal = Hex("#4B8FA6");
        public static readonly Color BuildingMint = Hex("#6FA686");
        public static readonly Color WindowGlass = Hex("#6BA8CC");
        public static readonly Color RoofSlate = Hex("#4B5566");

        // Utility Props & Tools
        public static readonly Color PoleWood = Hex("#8C623F");
        public static readonly Color Steel = Hex("#525D6B");
        public static readonly Color SteelBright = Hex("#9BA6B5");
        public static readonly Color Ceramic = Hex("#E5F1F8");
        public static readonly Color YellowBox = Hex("#F2AC24");
        public static readonly Color Concrete = Hex("#B5BCC7");
        public static readonly Color ToolGripBlack = Hex("#22262E");
        public static readonly Color LadderYellow = Hex("#F5A623");
        public static readonly Color LadderAluminum = Hex("#CFD7E3");

        // Cables (3 types + Unknown + Highlight)
        public static readonly Color WireUnknown = Hex("#7B8394");
        public static readonly Color WireCopper = Hex("#E86F3A");
        public static readonly Color WirePlastic = Hex("#3B8FF2");
        public static readonly Color WireFiber = Hex("#3CD0A0");
        public static readonly Color WireActive = Hex("#FFD12E");
        public static readonly Color WireHighlight = Hex("#8FF7A7");

        // Sky & Lighting
        public static readonly Color SkyTop = Hex("#6FB8F7");
        public static readonly Color SkyHorizon = Hex("#DDF0FF");
        public static readonly Color ShadowCool = Hex("#4A5C75");
        public static readonly Color GroundBounce = Hex("#5C4C40");
        public static readonly Color KeySunWarm = Hex("#FFEECA");

        // UI & Feedback
        public static readonly Color UiPanelBg = Hex("#182030");
        public static readonly Color UiPanelHeader = Hex("#232E45");
        public static readonly Color UiPanelBorder = Hex("#3D4F70");
        public static readonly Color UiTextMain = Hex("#F5F7FA");
        public static readonly Color UiTextMuted = Hex("#A9B6CC");
        public static readonly Color AccentGreen = Hex("#2EE57D");
        public static readonly Color AccentAmber = Hex("#F5B027");
        public static readonly Color AccentRed = Hex("#F24E42");
        public static readonly Color AccentCyan = Hex("#38D9F5");

        // Himalaya / Flatten Everest Palette
        public static readonly Color SnowWhite = Hex("#F1F7FF");
        public static readonly Color IceBlue = Hex("#9FD6F5");
        public static readonly Color RockGray = Hex("#727B8C");
        public static readonly Color GraniteDark = Hex("#414959");
        public static readonly Color CoreGold = Hex("#FFD12E");
        public static readonly Color MeadowPlain = Hex("#5CA866");
        public static readonly Color SkyHimalayaTop = Hex("#4CA3EB");
        public static readonly Color SkyHimalayaHorizon = Hex("#D6EEFF");
        public static readonly Color CampOrange = Hex("#F26D2E");
        public static readonly Color TntRed = Hex("#E83C2E");
        public static readonly Color DozerYellow = Hex("#F2AC24");
        public static readonly Color SpoonPink = Hex("#FF8FB8");
        public static readonly Color FlagRed = Hex("#F03E3E");

        // Pencil Factory Workshop Palette
        public static readonly Color WorkshopFloor = Hex("#525A66");
        public static readonly Color WorkshopWall = Hex("#D8D3C8");
        public static readonly Color WorkbenchOak = Hex("#A67246");
        public static readonly Color CedarWood = Hex("#D69B66");
        public static readonly Color CedarShaving = Hex("#E8BA88");
        public static readonly Color LeadGraphite = Hex("#2B3038");
        public static readonly Color ClayGray = Hex("#8E96A3");
        public static readonly Color KilnOrange = Hex("#FF6E24");
        public static readonly Color PencilYellow = Hex("#F5BA26");
        public static readonly Color PencilRed = Hex("#E3473C");
        public static readonly Color PencilTeal = Hex("#38A3B8");
        public static readonly Color PencilDiamond = Hex("#70F5FF");
        public static readonly Color BrassFerrule = Hex("#D9A83B");
        public static readonly Color EraserPink = Hex("#F2798F");
        public static readonly Color Cardboard = Hex("#C79E6B");
        public static readonly Color ConveyorBelt = Hex("#272D36");
        public static readonly Color MachineBlue = Hex("#367299");
        public static readonly Color TruckGreen = Hex("#37996B");

        private static Material _defaultUrpBase;

        public static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c))
                return c;
            return Color.magenta;
        }

        /// <summary>
        /// Creates a URP Lit material without relying on Shader.Find fallbacks that turn pink.
        /// </summary>
        public static Material CreateLitMaterial(
            string matName,
            Color baseColor,
            float smoothness = 0.35f,
            float metallic = 0f,
            Color? emission = null)
        {
            if (_defaultUrpBase == null && GraphicsSettings.currentRenderPipeline != null)
            {
                _defaultUrpBase = GraphicsSettings.currentRenderPipeline.defaultMaterial;
            }

            Shader shader = _defaultUrpBase != null
                ? _defaultUrpBase.shader
                : Shader.Find("Universal Render Pipeline/Lit");

            if (shader == null)
            {
                Debug.LogError($"[Palette] Failed to resolve URP Lit shader for '{matName}'.");
                return null;
            }

            var mat = new Material(shader) { name = matName };
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);

            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }

            return mat;
        }

        /// <summary>
        /// Creates a palette-derived procedural skybox material so the default Unity skybox never ships.
        /// </summary>
        public static Material CreateSkyMaterial()
        {
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader == null)
                return null;

            var mat = new Material(skyShader) { name = "Wiretown_Skybox" };
            mat.SetFloat("_SunSize", 0.045f);
            mat.SetFloat("_SunSizeConvergence", 6f);
            mat.SetFloat("_AtmosphereThickness", 0.85f);
            mat.SetColor("_SkyTint", SkyTop);
            mat.SetColor("_GroundColor", ShadowCool);
            mat.SetFloat("_Exposure", 1.15f);
            return mat;
        }
    }
}
