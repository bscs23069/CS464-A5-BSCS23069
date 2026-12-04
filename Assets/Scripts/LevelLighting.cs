using UnityEngine;
using UnityEngine.Rendering;

// One row per scene, by build index: the sun, the ambient that fills the shadows, and the fog.
// A level's light is a Scene setting, so the scripts, the player and the HUD stay the same
// while each level becomes its own place. Row 0 is the menu (Credits, index 6, uses it too).
[DefaultExecutionOrder(-50)]   // before LevelIntro reads the sun's intensity
public class LevelLighting : MonoBehaviour
{
    [System.Serializable]
    public struct Look
    {
        public string mood;
        public Color sun;
        public float intensity;
        public Color ambient;
        public Color fog;          // also the sky behind the level, so the fog fades into it
        public float fogDensity;   // Exponential Squared; 0 = no fog
        public Vector2 sunAngle;   // pitch, yaw: the time of day
    }

    static Color Hex(string h)
    {
        ColorUtility.TryParseHtmlString(h, out Color c);
        return c;
    }

    static Look Row(string mood, string sun, float intensity, string ambient, string fog, float density, float pitch, float yaw) =>
        new Look { mood = mood, sun = Hex(sun), intensity = intensity, ambient = Hex(ambient), fog = Hex(fog), fogDensity = density, sunAngle = new Vector2(pitch, yaw) };

    public static readonly Look[] Looks =
    {
        Row("a room with the lights on", "#FFFFFF", 0.60f, "#4A5568", "#4A4585", 0f,     50f,  -30f),
        Row("morning",                   "#FFE6C4", 1.10f, "#6F86A6", "#A9BCD4", 0f,     28f,  -70f),
        Row("late afternoon",            "#FFBE7A", 0.95f, "#5C6A88", "#C4B49C", 0.006f, 18f,  115f),
        Row("night, by the fire",        "#4C5C7C", 0.28f, "#222B42", "#0D121B", 0.012f, 62f,  200f),
        Row("ice cavern",                "#BDE4FF", 0.55f, "#3C5A78", "#14304A", 0.020f, 76f,   20f),
        Row("the storm",                 "#C6CDDA", 0.50f, "#545F6D", "#394049", 0.024f, 48f,  330f),
    };

    [SerializeField] Light sun;
    [SerializeField] Camera cam;

    public static Look For(int buildIndex) => buildIndex > 0 && buildIndex < Looks.Length ? Looks[buildIndex] : Looks[0];

    void Awake() => Apply(For(gameObject.scene.buildIndex), sun, cam);

    // the builder calls this too, so the scene in the editor and the bake see the same light
    public static void Apply(Look look, Light sun, Camera cam)
    {
        // with the Source on Skybox (the default) the ambient colour is ignored
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = look.ambient;
        RenderSettings.fog = look.fogDensity > 0f;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = look.fog;
        RenderSettings.fogDensity = look.fogDensity;

        if (sun != null)
        {
            sun.color = look.sun;
            sun.intensity = look.intensity;
            sun.transform.rotation = Quaternion.Euler(look.sunAngle.x, look.sunAngle.y, 0f);
        }
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = look.fog;
        }
    }
}
