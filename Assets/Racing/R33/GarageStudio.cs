using UnityEngine;

public sealed class GarageStudio : MonoBehaviour
{
    Transform stage, chassis, wing, clamshell, roof, leftDoor, rightDoor, engineCover;
    Camera lens, mirror;
    RenderTexture reflection;
    Material floor;
    readonly Transform[] hubs = new Transform[4];
    readonly Transform[] wheels = new Transform[4];
    readonly Light[] beams = new Light[2];
    Renderer projectors, rings;
    float yaw = -36, pitch = 13, distance = 6.7f;
    float goalYaw = -36, goalPitch = 13, goalDistance = 6.7f;
    Vector3 focus, goalFocus;
    bool orbiting;
    public int view { get; private set; }
    public bool rotating, inspect;
    public bool lights { get; private set; } = true;

    Transform Child(string label, Transform parent)
    {
        var child = new GameObject(label).transform;
        child.SetParent(parent, false);
        return child;
    }

    public void Build(R33Drive car)
    {
        stage = new GameObject("Agera studio").transform;
        stage.position = new Vector3(0,-550,0);
        chassis = Child("Display car", stage);
        lens = Child("Studio lens",stage).gameObject.AddComponent<Camera>();
        lens.tag = "MainCamera";
        lens.clearFlags = CameraClearFlags.SolidColor;
        lens.backgroundColor = new Color(.074f,.065f,.094f);
        lens.nearClipPlane = .04f;
        lens.farClipPlane = 24;
        lens.fieldOfView = 33;
        var deck = Child("Turntable", stage);
        // Only the studio floor uses Ignore Raycast in the studio. Exclude it from its own reflection.
        deck.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
        mirror = Child("Floor reflection",stage).gameObject.AddComponent<Camera>();
        mirror.CopyFrom(lens);
        mirror.depth = lens.depth - 1;
        mirror.cullingMask &= ~(1 << deck.gameObject.layer);
        mirror.clearFlags = CameraClearFlags.SolidColor;
        mirror.backgroundColor = Color.black;
        mirror.allowMSAA = false;
        reflection = new RenderTexture(640,240,24,RenderTextureFormat.Default)
        {
            name = "Turntable reflection", filterMode = FilterMode.Bilinear,
            useMipMap = true, autoGenerateMips = true
        };
        mirror.targetTexture = reflection;
        deck.localRotation = Quaternion.Euler(90,0,0);
        deck.localScale = Vector3.one*50;
        deck.gameObject.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        floor = new Material(Resources.Load<Shader>("AgeraStage"));
        floor.SetTexture("_Reflection", reflection);
        deck.gameObject.AddComponent<MeshRenderer>().sharedMaterial = floor;
        for (int i=0; i<4; i++)
        {
            hubs[i] = Child("Hub",chassis);
            hubs[i].localPosition = car.hubs[i].localPosition;
            wheels[i] = Child("Spin",hubs[i]);
        }

        foreach (var source in car.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (!source.enabled || !source.GetComponent<MeshFilter>()) continue;
            if (!source.gameObject.activeInHierarchy && source.name != "Wing") continue;
            Transform parent = chassis;
            Transform relative = car.transform;
            for (int i=0; i<4; i++)
            {
                if (source.transform.IsChildOf(car.spins[i])) { parent = wheels[i]; relative = car.spins[i]; }
                else if (source.transform.IsChildOf(car.hubs[i])) { parent = hubs[i]; relative = car.hubs[i]; }
            }
            var copy = Child(source.name,parent);
            copy.localPosition = relative.InverseTransformPoint(source.transform.position);
            copy.localRotation = Quaternion.Inverse(relative.rotation)*source.transform.rotation;
            copy.localScale = (relative.worldToLocalMatrix * source.transform.localToWorldMatrix).lossyScale;
            copy.gameObject.AddComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
            var renderer = copy.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = source.sharedMaterials;
            switch (source.name)
            {
                case "Wing": wing = copy; break;
                case "Roof": roof = copy; break;
                case "LeftDoor": leftDoor = copy; break;
                case "RightDoor": rightDoor = copy; break;
                case "EngineCover": engineCover = copy; break;
                case "Clamshell": clamshell = copy; break;
                case "Agera Projectors": projectors = renderer; break;
                case "Agera Tail Rings": rings = renderer; break;
            }
        }
        void Softbox(Vector3 at, Color tint, float intensity)
        {
            var light = Child("Softbox",stage).gameObject.AddComponent<Light>();
            light.transform.localPosition = at;
            light.transform.LookAt(stage.position);
            light.type = LightType.Spot;
            light.range = 12;
            light.spotAngle = 100;
            light.innerSpotAngle = 68;
            light.color = tint;
            light.intensity = intensity;
        }
        Softbox(new Vector3(-3,5,3),new Color(1,.93f,.85f),68);
        Softbox(new Vector3(3,3,-3),new Color(.65f,.79f,1),75);
        Softbox(new Vector3(-2,2,-4),new Color(1,.27f,.27f),32);
        for(int i=0;i<2;i++)
        {
            var light = beams[i] = Child("Low beam",chassis).gameObject.AddComponent<Light>();
            light.transform.localPosition = new Vector3(i==0?-.71f:.71f,.58f,2);
            light.transform.localRotation = Quaternion.Euler(12,0,0);
            light.type = LightType.Spot;
            light.spotAngle = 58;
            light.range = 4;
            light.color = new Color(.8f,.9f,1);
            light.intensity = 12;
        }
        focus = goalFocus = new Vector3(0,.59f,0);
        Pose();
    }

    public void ToggleLights()
    {
        lights = !lights;
        foreach (var beam in beams) beam.enabled = lights;
        rings.enabled = projectors.enabled = lights;
    }

    public void Select(int index)
    {
        view = index;
        rotating = false;
        goalFocus = new Vector3(0,.59f,0);
        (goalYaw, goalPitch, goalDistance) = index switch {
            1 => (0f,8f,5.6f), 2 => (180f,9f,5.75f), 3 => (-90f,6f,7.1f),
            4 => (-90f,89.9f,7.4f), 5 => (-74f,7f,1.85f), _ => (-36f,13f,6.7f)
        };
        if (index == 5) goalFocus = new Vector3(-.87f,.34f,1.36f);
    }

    public void Sync(R33Garage.Tune tune, Transform blade)
    {
        wing.gameObject.SetActive(tune.wing);
        wing.localRotation = Quaternion.Euler(-90,0,0)*blade.localRotation;
        wing.localPosition = Quaternion.Euler(-90,0,0)*blade.localPosition;
        chassis.localPosition = Vector3.up*(tune.ride-.006f);
        for (int i=0; i<4; i++)
        {
            var p = hubs[i].localPosition;
            p.y = (i<2?.336f:.35f)-tune.ride;
            hubs[i].localPosition = p;
            hubs[i].localRotation = Quaternion.Euler(0,0,Mathf.Sign(p.x)*tune.camber);
            wheels[i].localScale = new Vector3(tune.width,1,1);
        }
    }

    public void HandleOrbit(Event e)
    {
        bool overVehicle = e.mousePosition.y < Screen.height*.665f;
        if (e.rawType == EventType.MouseUp) orbiting = false;
        if (e.type == EventType.MouseDown && e.button == 0) orbiting = overVehicle;
        if (e.type == EventType.MouseDrag && orbiting)
        {
            rotating = false;
            view = -1;
            goalYaw += e.delta.x * 520 / Screen.width;
            goalPitch = Mathf.Clamp(goalPitch + e.delta.y * 220 / Screen.height,2,89.9f);
            e.Use();
        }
        if (overVehicle && e.type == EventType.ScrollWheel)
        {
            goalDistance = Mathf.Clamp(goalDistance + e.delta.y*.13f,view==5 ? 1.2f : 3.2f,11);
            e.Use();
        }
    }

    void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        if (rotating) { goalYaw += 12*dt; view = -1; }
        float t = 1-Mathf.Exp(-9*dt);
        yaw = Mathf.LerpAngle(yaw,goalYaw,t);
        pitch = Mathf.Lerp(pitch,goalPitch,t);
        distance = Mathf.Lerp(distance,goalDistance,t);
        focus = Vector3.Lerp(focus,goalFocus,t);
        // Panels are authored in the body mesh's Z-up frame. Keep their hinge points fixed.
        void Hinge(Transform panel, Vector3 pivot, Quaternion rotation)
        {
            var rest = Quaternion.Euler(-90,0,0);
            panel.localRotation = Quaternion.Slerp(panel.localRotation, rotation * rest,t);
            panel.localPosition = pivot - panel.localRotation * (Quaternion.Inverse(rest) * pivot);
        }
        float lift = inspect ? 1 : 0;
        void LiftDoor(Transform door, float side)
        {
            Hinge(door, new Vector3(.94f*side,.49f,.53f),Quaternion.Euler(65*lift,-25*side*lift,0));
        }
        LiftDoor(leftDoor,-1);
        LiftDoor(rightDoor,1);
        Hinge(engineCover,new Vector3(0,.78f,-1.88f),Quaternion.Euler(-39*lift,0,0));
        var pivot = new Vector3(0,.55f,2.13f);
        clamshell.localRotation = Quaternion.Slerp(clamshell.localRotation,
            Quaternion.Euler(inspect?-52:-90,0,0),t);
        clamshell.localPosition = pivot - clamshell.localRotation * new Vector3(0,-2.13f,.55f);
        roof.localPosition = Vector3.Lerp(roof.localPosition,inspect?Vector3.up*.46f:Vector3.zero,t);
        Pose();
    }

    void Pose()
    {
        float height = Screen.height*.665f;
        lens.pixelRect = new Rect(0,Screen.height-height,Screen.width,height);
        var direction = Quaternion.Euler(-pitch,yaw,0)*Vector3.forward;
        float framing = Mathf.Max(1,1.79f/lens.aspect);
        float clearance = inspect && view != 5 ? 1.12f : 1;
        lens.transform.localPosition = focus + direction*distance*framing*clearance;
        lens.transform.LookAt(stage.position+focus);
        mirror.aspect = lens.aspect;
        mirror.transform.localPosition = Vector3.Scale(lens.transform.localPosition,new Vector3(1,-1,1));
        mirror.transform.localRotation = Quaternion.Euler(-lens.transform.localEulerAngles.x,
            lens.transform.localEulerAngles.y,0);
    }

    public void Close()
    {
        enabled = false;
        if (stage) { stage.gameObject.SetActive(false); Destroy(stage.gameObject); }
        if (reflection)
        {
            mirror.targetTexture = null;
            reflection.Release();
            Destroy(reflection);
        }
        if (floor) Destroy(floor);
    }
}


