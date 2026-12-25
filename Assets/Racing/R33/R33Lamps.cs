using System.Collections.Generic;
using UnityEngine;

public sealed class R33Lamps
{
    readonly List<Renderer> rings = new(), cores = new(), reverse = new();
    readonly MaterialPropertyBlock block = new();
    static readonly int Emission = Shader.PropertyToID("_EmissionColor");
    readonly MeshRenderer ageraRings;
    readonly Light spill;
    readonly List<Renderer> stops = new();
    readonly Material frontGlow, rearGlow;

    // The built-in quad faces -Z. No colliders or extra scene lights.
    static void Halo(Transform parent, Material material, Vector3 center, Vector2 size, bool front)
    {
        var obj = new GameObject("Lens scatter", typeof(MeshFilter), typeof(MeshRenderer));
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition = center;
        obj.transform.localScale = new Vector3(size.x,size.y,1);
        if (front) obj.transform.localRotation = Quaternion.Euler(0,180,0);
        obj.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        var renderer = obj.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    public void Dispose()
    {
        Object.Destroy(frontGlow);
        Object.Destroy(rearGlow);
    }
    bool braking, backing;

    public R33Lamps(R33Drive car)
    {
        foreach (var r in car.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r.sharedMaterial == car.brakeLens)
            {
                if (r.name.StartsWith("Fresnel")) cores.Add(r);
                else if (r.name.StartsWith("TailRing")) rings.Add(r);
                else if (r.name.StartsWith("StopBar")) stops.Add(r);
                else Set(r, Color.black);
            }
            else if (r.name.StartsWith("Reverse"))
            {
                r.sharedMaterial = car.headlights;
                reverse.Add(r);
            }
            else if (r.sharedMaterial == car.headlights)
            {
                // Keep the reflector darker so the three projectors read separately.
                Set(r, r.name.StartsWith("Bulb") ? new Color(9,11,14) : new Color(.15f,.22f,.32f));
            }
        }
        ageraRings = car.transform.Find("Agera Tail Rings")?.GetComponent<MeshRenderer>();
        if (!ageraRings)
        {
            var shader = Resources.Load<Shader>("R33LensScatter");
            frontGlow = new Material(shader);
            frontGlow.SetColor("_Glow",new Color(.28f,.35f,.45f));
            rearGlow = new Material(shader);
            foreach (int side in new[]{-1,1})
            {
                Halo(car.transform,frontGlow,new Vector3(side*.57f,.70f,2.36f),new Vector2(.99f,.43f),true);
                Halo(car.transform,rearGlow,new Vector3(side*.425f,.788f,-2.36f),Vector2.one*.59f,false);
                Halo(car.transform,rearGlow,new Vector3(side*.662f,.788f,-2.36f),Vector2.one*.69f,false);
            }
        }
        if (!car.ai)
        {
            foreach (var l in car.GetComponentsInChildren<Light>())
            {
                if (l.name.EndsWith("low beam"))
                {
                    float side = Mathf.Sign(l.transform.localPosition.x);
                    l.transform.localPosition = ageraRings
                        ? new Vector3(side*.715f,.58f,1.99f)
                        : new Vector3(side*.57f,.7f,2.39f);
                    l.transform.localRotation = Quaternion.Euler(4.5f,side*2,0);
                    l.color = new Color(.82f,.91f,1);
                    l.spotAngle = 59;
                    l.innerSpotAngle = 25;
                    l.intensity = 285;
                    l.enabled = true;
                }
                else if (l.name == "Moon bounce")
                {
                    l.transform.localPosition = new Vector3(-.9f,2.7f,-1.6f);
                    l.intensity = 6;
                }
            }
            if (!ageraRings)
            {
                spill = new GameObject("Rear lamp wash").AddComponent<Light>();
                spill.transform.SetParent(car.transform,false);
                spill.transform.localPosition = new Vector3(0,.72f,-2.4f);
                spill.transform.localRotation = Quaternion.Euler(34,180,0);
                spill.type = LightType.Spot;
                spill.spotAngle = 125;
                spill.innerSpotAngle = 62;
                spill.range = 3.3f;
                spill.shadows = LightShadows.None;
            }
        }
        Apply();
    }

    void Set(Renderer r, Color value)
    {
        r.GetPropertyBlock(block);
        block.SetColor(Emission,value);
        r.SetPropertyBlock(block);
    }

    public void Update(bool brake, bool reverseGear)
    {
        if (braking == brake && backing == reverseGear) return;
        braking = brake;
        backing = reverseGear;
        Apply();
    }

    void Apply()
    {
        if (ageraRings)
        {
            block.SetColor("_BaseColor", braking ? new Color(3.2f,.025f,.012f) : new Color(.93f,.009f,.005f));
            ageraRings.SetPropertyBlock(block);
            return;
        }
        rearGlow.SetColor("_Glow",braking ? new Color(.56f,.006f,.002f) : new Color(.34f,.002f,.001f));
        foreach (var r in stops) Set(r, braking ? new Color(7,.06f,.01f) : Color.black);
        foreach (var r in rings) Set(r, braking ? new Color(4.8f,.082f,.015f) : new Color(.84f,.006f,.002f));
        foreach (var r in cores) Set(r, braking ? new Color(2.7f,.052f,.012f) : new Color(.23f,.002f,.001f));
        foreach (var r in reverse) Set(r, backing ? new Color(4,4.6f,5) : Color.black);
        if (!spill) return;
        spill.color = backing ? new Color(.86f,.92f,1) : new Color(1,.012f,.004f);
        spill.intensity = backing ? 2.5f : braking ? 1.25f : .32f;
    }
}

