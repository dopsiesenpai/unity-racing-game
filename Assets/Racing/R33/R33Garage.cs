using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(R33Drive))]
public partial class R33Garage : MonoBehaviour
{
    public Color[] finishes = { new(.35f,.16f,.575f), new(.87f,.89f,.91f), new(.08f,.265f,.75f),
        new(.83f,.065f,.063f), new(.12f,.13f,.16f), new(.48f,.5f,.56f) };

    [System.Serializable]
    public struct Tune
    {
        public Color body, rim, brakes;
        public int finish;
        public float width;
    }

    const string Prefix = "R33.tune.";
    const string Profile = Prefix + "Agera.v1";
    R33Drive drive;
    Tune factory, saved, draft;
    readonly Stack<Tune> undo = new();
    Material paint, rims, brakes;
    MeshRenderer body;
    [SerializeField, HideInInspector] List<Material> owned = new();
    bool open;
    float previousScale;
    bool previousPause, previousVisible;
    CursorLockMode previousLock;
    Behaviour[] suspended;
    GarageStudio studio;

    Material Instance(Material source)
    {
        var copy = new Material(source);
        owned.Add(copy);
        return copy;
    }

    void Start()
    {
        drive = GetComponent<R33Drive>();
        if (drive.ai)
        {
            enabled = false;
            return;
        }
        body = transform.Find("Agera Body")?.GetComponent<MeshRenderer>();
        if (!body)
        {
            if (GetComponentsInChildren<Transform>(true).Any(t => t.name == "Blade") &&
                !TryGetComponent<SkylineGarage>(out _))
                gameObject.AddComponent<SkylineGarage>().finishes = finishes;
            enabled = false;
            return;
        }
        var slots = body.sharedMaterials;
        paint = slots[0] = Instance(slots[0]);
        body.sharedMaterials = slots;
        body.GetComponent<MeshFilter>().sharedMesh = Resources.Load<Mesh>("AgeraShell");
        void Panel(string part, params Material[] materials)
        {
            var obj = new GameObject(part, typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(body.transform, false);
            obj.GetComponent<MeshFilter>().sharedMesh = Resources.Load<Mesh>("Agera" + part);
            obj.GetComponent<MeshRenderer>().sharedMaterials = materials;
        }
        Panel("Clamshell", paint);
        Panel("Roof", paint);
        // The door meshes keep the original paint, mirror, side glass and cabin trim slots.
        Panel("LeftDoor", paint, slots[1], slots[2], slots[5]);
        Panel("RightDoor", paint, slots[1], slots[2], slots[5]);
        Panel("EngineCover", paint);
        Panel("Wing", slots[1]);
        for (int i = 0; i < drive.hubs.Length; i++)
        {
            var wheel = drive.spins[i].GetComponentsInChildren<MeshRenderer>()
                .First(r => r.enabled && r.name.StartsWith("Agera "));
            var materials = wheel.sharedMaterials;
            if (!rims) rims = Instance(materials[1]);
            materials[1] = rims;
            wheel.sharedMaterials = materials;
            var caliper = drive.hubs[i].GetComponentsInChildren<MeshRenderer>(true)
                .First(r => r.name.StartsWith("Caliper"));
            if (!brakes) brakes = Instance(caliper.sharedMaterial);
            caliper.sharedMaterial = brakes;
            caliper.transform.parent.gameObject.SetActive(true);
            caliper.gameObject.SetActive(true);
            caliper.enabled = true;
            float side = Mathf.Sign(drive.hubs[i].localPosition.x);
            var center = new Vector3(side * .087f, 0, i < 2 ? -.154f : .168f);
            caliper.transform.position += drive.hubs[i].TransformPoint(center) - caliper.bounds.center;
        }
        InitializeTune();
    }

    void InitializeTune()
    {
        originalMetal = paint.GetFloat("_Metallic");
        originalGloss = paint.GetFloat("_Smoothness");
        factory = new Tune {
            body = paint.color, rim = rims.color, brakes = brakes.color, width = 1f
        };
        saved = ReadTune();
        draft = saved;
        Apply(saved);
    }

    Tune ReadTune()
    {
        if (PlayerPrefs.HasKey(Profile))
        {
            try
            {
                var loaded = JsonUtility.FromJson<Tune>(PlayerPrefs.GetString(Profile));
                loaded.width = ValidWidth(loaded.width);
                return loaded;
            }
            catch (System.ArgumentException) { return factory; }
        }
        var tune = factory;
        Color Legacy(string key, Color original)
        {
            int index = PlayerPrefs.GetInt(Prefix + key, -1);
            return index >= 0 && index < finishes.Length ? finishes[index] : original;
        }
        tune.body = Legacy("color", tune.body);
        tune.rim = Legacy("rim", tune.rim);
        tune.width = ValidWidth(PlayerPrefs.GetFloat(Prefix + "width", 1f));
        return tune;
    }

    static float ValidWidth(float width) => width >= .88f && width <= 1.12f ? width : 1f;

    static void Coat(Material material, Color tint)
    {
        material.color = tint;
        if (material.HasProperty("_EmissionColor"))
            material.SetColor("_EmissionColor", tint.linear * .058f);
    }

    void Apply(Tune tune)
    {
        Coat(paint, tune.body);
        Coat(rims, tune.rim);
        Coat(brakes, tune.brakes);
        var (metal, gloss) = tune.finish switch {
            1 => (.9f,.9f), 2 => (.1f,.97f), 3 => (.02f,.18f), 4 => (.35f,.54f),
            _ => (originalMetal,originalGloss)
        };
        paint.SetFloat("_Metallic", metal);
        paint.SetFloat("_Smoothness", gloss);
        foreach (var spin in drive.spins) spin.localScale = new Vector3(tune.width,1,1);
        if (open && studio) studio.SetWheelWidth(tune.width);
    }

    float originalMetal, originalGloss;

    internal bool IsOpen => open;

    internal bool TryOpen()
    {
        if (open || Time.timeScale <= 0 || !body) return false;
        var camera = Camera.main;
        if (!camera) return false;
        draft = saved;
        undo.Clear();
        previousScale = Time.timeScale;
        previousPause = AudioListener.pause;
        previousLock = Cursor.lockState;
        previousVisible = Cursor.visible;
        suspended = camera.GetComponents<Behaviour>().Where(x => x.enabled &&
            (x is Camera || x is R33Race || x is R33Pack || x is PineMoon || x is RidgeMist))
            .Append(drive).Where(x => x.enabled).ToArray();
        open = true;
        try
        {
            foreach (var component in suspended) component.enabled = false;
            Time.timeScale = 0;
            AudioListener.pause = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            studio = gameObject.AddComponent<GarageStudio>();
            studio.Build(drive);
            studio.SetWheelWidth(draft.width);
            tab = 0;
            picker = -1;
            editing = false;
        }
        catch { Exit(false); throw; }
        return true;
    }

    void Exit(bool commit)
    {
        if (!open) return;
        if (commit)
        {
            PlayerPrefs.SetString(Profile, JsonUtility.ToJson(draft));
            PlayerPrefs.Save();
            saved = draft;
        }
        open = false;
        if (studio) { studio.Close(); Destroy(studio); }
        foreach (var component in suspended) if (component) component.enabled = true;
        Time.timeScale = previousScale;
        AudioListener.pause = previousPause;
        Cursor.lockState = previousLock;
        Cursor.visible = previousVisible;
        draft = saved;
        Apply(saved);
    }

    void Update()
    {
        var keys = Keyboard.current;
        if (keys == null || !body) return;
        if (keys.escapeKey.wasPressedThisFrame && open)
        {
            if (picker >= 0) picker = -1;
            else Exit(false);
        }
        else if (open && keys.ctrlKey.isPressed && keys.zKey.wasPressedThisFrame) Undo();
    }

    void OnDisable()
    {
        Exit(false);
        type = null;
    }

    void OnDestroy()
    {
        foreach (var material in owned) Destroy(material);
        if (wheelTexture) Destroy(wheelTexture);
    }
}


