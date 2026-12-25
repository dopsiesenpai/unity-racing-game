using UnityEngine;
using UnityEngine.Audio;

[DisallowMultipleComponent, RequireComponent(typeof(TokyoCarDynamics), typeof(Rigidbody))]
public sealed class CarAudioController : MonoBehaviour
{
    [Header("Mixer and seamless loops")]
    public AudioMixer mixer;
    public string initialSnapshot = "Race";
    public AudioClip idle, pull, redline, screech, asphalt, gravel, wet, curb, wind, jet, scrape;
    [Header("One shots")]
    public AudioClip shift, pop, ignition, crash, landing;
    [Header("Engine")]
    public float[] gearTopKph = { 40, 68, 94, 119, 145, 170 };
    [Range(0,1)] public float downshiftFraction = .85f;
    [Range(0,1)] public float midPeak = .53f;
    [Range(0,1)] public float popRpm = .67f;
    public Vector2 enginePitch = new(.84f, 1.24f);
    public Vector2 cutoffHz = new(2500, 15500);
    public float shiftSeconds = .22f, popCooldown = .35f;
    [Range(0,1)] public float liftLoadFrom = .65f, liftLoadTo = .2f, shiftRpmDip = .22f;
    public Vector2 loadGain = new(.67f, 1f), distortion = new(.03f, .18f);
    [Range(0,1)] public float boostCutoffMultiplier = .65f;
    [Header("Tires, wind and impacts")]
    public Vector2 slipDegrees = new(5, 29), tirePitch = new(.9f, 1.16f);
    [Range(0,.99f)] public float windStart = .5f;
    public Vector2 windPitch = new(.78f, 1.22f);
    public Vector2 crashSpeed = new(3, 17), landingSpeed = new(1.8f, 10);
    public float crashCooldown = .32f, scrapeFullSpeed = 23, scrapeHold = .09f;
    [Range(0,1)] public float grazingRatio = .42f;
    [Header("Balance")]
    [Range(0,1)] public float engineGain = .46f, tireGain = .26f, roadGain = .16f,
        windGain = .23f, boostGain = .38f, impactGain = .48f;
    public float responseSeconds = .07f;

    TokyoCarDynamics car;
    Rigidbody chassis;
    WheelCollider[] wheels;
    AudioSource[] loops;
    AudioSource effects, boostShots;
    AudioLowPassFilter[] filters;
    readonly AudioDistortionFilter[] driveFilters = new AudioDistortionFilter[3];
    readonly float[] roadWeights = new float[4];
    int gear, resetVersion;
    bool boosted, grounded, sampled;
    float previousLoad, verticalSpeed, nextImpact, nextPop, lastScrape, scrapeLevel, nextShift, rpm;

    void Awake()
    {
        car = GetComponent<TokyoCarDynamics>();
        chassis = GetComponent<Rigidbody>();
        wheels = GetComponentsInChildren<WheelCollider>();
        AudioClip[] clips = { idle, pull, redline, screech, asphalt, gravel, wet, curb, wind, jet, scrape };
        loops = new AudioSource[clips.Length];
        filters = new AudioLowPassFilter[loops.Length];
        for (int i = 0; i < clips.Length; i++)
        {
            string bus = i < 3 ? "Engine" : i < 8 ? "Tires and Surface" : i < 10 ? "Boost and Wind" : "SFX and Impacts";
            var voice = Voice(clips[i] ? clips[i].name : bus, bus, i == 8 ? 0f : .38f);
            loops[i] = voice;
            filters[i] = voice.gameObject.AddComponent<AudioLowPassFilter>();
            voice.clip = clips[i];
            voice.loop = true;
            voice.volume = 0;
        }
        effects = Voice("Body and exhaust", "SFX and Impacts", .45f);
        boostShots = Voice("Ignition", "Boost and Wind", .28f);
        for (int i = 0; i < driveFilters.Length; i++)
            driveFilters[i] = loops[i].gameObject.AddComponent<AudioDistortionFilter>();
    }

    AudioSource Voice(string label, string bus, float spatial)
    {
        var node = new GameObject(label);
        node.transform.SetParent(transform, false);
        var voice = node.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.dopplerLevel = 0;
        voice.spatialBlend = spatial;
        voice.minDistance = 9;
        if (mixer)
        {
            var groups = mixer.FindMatchingGroups(bus);
            if (groups.Length > 0) voice.outputAudioMixerGroup = groups[0];
        }
        return voice;
    }

    void OnEnable()
    {
        if (mixer && !string.IsNullOrEmpty(initialSnapshot))
        {
            var snapshot = mixer.FindSnapshot(initialSnapshot);
            if (snapshot) snapshot.TransitionTo(.05f);
        }
        foreach (var voice in loops)
            if (voice.clip) { voice.volume = 0; voice.Play(); }
        ResetTelemetry();
    }

    void ResetTelemetry()
    {
        sampled = grounded = boosted = false;
        gear = 0;
        previousLoad = rpm = scrapeLevel = 0;
        nextShift = nextPop = nextImpact = Time.time;
        lastScrape = float.NegativeInfinity;
        System.Array.Clear(roadWeights, 0, roadWeights.Length);
    }

    void OnDisable()
    {
        foreach (var voice in loops) voice.Stop();
        effects.Stop();
        boostShots.Stop();
    }

    void FixedUpdate()
    {
        if (resetVersion != car.AudioResetVersion)
        {
            resetVersion = car.AudioResetVersion;
            ResetTelemetry();
            effects.Stop();
            boostShots.Stop();
        }
        System.Array.Clear(roadWeights, 0, roadWeights.Length);
        int contacts = 0;
        foreach (var wheel in wheels)
        {
            if (!wheel.GetGroundHit(out WheelHit hit)) continue;
            contacts++;
            var tag = hit.collider.GetComponentInParent<CarAudioSurface>();
            roadWeights[tag ? Mathf.Clamp((int)tag.surface, 0, 3) : 0]++;
        }
        bool touching = contacts > 0;
        if (touching && sampled && !grounded)
            Shot(effects, landing, impactGain * Mathf.InverseLerp(landingSpeed.x, landingSpeed.y, -verticalSpeed));
        for (int i = 0; i < roadWeights.Length; i++)
            roadWeights[i] /= Mathf.Max(1, contacts);
        grounded = touching;
        sampled = true;
        verticalSpeed = chassis.linearVelocity.y;
    }

    void LateUpdate()
    {
        if (Time.timeScale <= 0f)
            return;
        float dt = Time.deltaTime;
        float blend = 1 - Mathf.Exp(-dt / Mathf.Max(.005f, responseSeconds));
        float kph = Vector3.ProjectOnPlane(chassis.linearVelocity, Vector3.up).magnitude * 3.6f;
        float speed = Mathf.Clamp01(kph / car.MaxForwardKph);
        float load = car.AcceleratorInput;
        bool boost = car.Boost > 0 && load > 0 && !car.IsBraking;
        if (boost && !boosted) Shot(boostShots, ignition, boostGain);
        boosted = boost;

        float revs = speed;
        if (gearTopKph != null && gearTopKph.Length > 0)
        {
            gear = Mathf.Clamp(gear, 0, gearTopKph.Length - 1);
            int old = gear;
            if (Time.time >= nextShift)
            {
                if (gear + 1 < gearTopKph.Length && kph >= gearTopKph[gear]) gear++;
                else if (gear > 0 && kph < downshiftFraction * gearTopKph[gear-1]) gear--;
            }
            if (gear != old)
            {
                Shot(effects, shift, .21f);
                nextShift = Time.time + shiftSeconds;
            }
            revs = Mathf.Clamp01(kph / Mathf.Max(1, gearTopKph[gear]));
        }
        if (previousLoad > liftLoadFrom && load < liftLoadTo && rpm >= popRpm && Time.time >= nextPop)
        {
            Shot(effects, pop, .18f);
            nextPop = Time.time + popCooldown;
        }
        previousLoad = load;
        float dip = Mathf.Clamp01((nextShift - Time.time) / Mathf.Max(.01f, shiftSeconds));
        rpm = Mathf.Lerp(rpm, revs * (1 - shiftRpmDip * dip), blend);
        float peak = Mathf.Clamp(midPeak, .05f, .95f);
        float low = 1 - Mathf.InverseLerp(0, peak, rpm);
        float high = Mathf.InverseLerp(peak, 1, rpm);
        float gain = engineGain * Mathf.Lerp(loadGain.x, loadGain.y, load);
        float pitch = Mathf.Lerp(enginePitch.x, enginePitch.y, rpm);
        Mix(0, gain * Mathf.Sqrt(low), pitch, blend);
        Mix(1, gain * Mathf.Sqrt(Mathf.Max(0, 1-low-high)), pitch, blend);
        Mix(2, gain * Mathf.Sqrt(high), pitch, blend);
        float physicalSlip = Mathf.Atan2(Mathf.Abs(Vector3.Dot(chassis.linearVelocity, transform.right)),
            Mathf.Max(.1f, Mathf.Abs(Vector3.Dot(chassis.linearVelocity, transform.forward)))) * Mathf.Rad2Deg;
        float skid = grounded ? Mathf.InverseLerp(slipDegrees.x, slipDegrees.y,
            Mathf.Max(physicalSlip, Mathf.Abs(car.ChassisSlipDegrees))) * Mathf.InverseLerp(3, 20, kph) : 0;
        Mix(3, tireGain * skid, Mathf.Lerp(tirePitch.x, tirePitch.y, skid), blend);
        for (int i = 0; i < 4; i++)
            Mix(4+i, roadGain * roadWeights[i] * Mathf.Sqrt(speed), .72f + speed * .6f, blend);
        float rush = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(windStart, 1, speed));
        Mix(8, windGain * rush, Mathf.Lerp(windPitch.x, windPitch.y, rush), blend);
        Mix(9, boost ? boostGain : 0, 1 + car.Boost * .14f, blend);
        Mix(10, Time.time - lastScrape <= scrapeHold ? scrapeLevel * impactGain : 0, .85f + speed * .4f, blend);
        for (int i = 0; i < filters.Length; i++)
        {
            float cutoff = i < 3 ? Mathf.Lerp(cutoffHz.x, cutoffHz.y, load) :
                i == 8 ? Mathf.Lerp(1400, 9500, rush) : 18000;
            if (boost && i != 9) cutoff *= boostCutoffMultiplier;
            filters[i].cutoffFrequency = Mathf.Lerp(filters[i].cutoffFrequency, cutoff, blend);
        }
        foreach (var filter in driveFilters)
            filter.distortionLevel = Mathf.Lerp(filter.distortionLevel,
                Mathf.Clamp01(Mathf.Lerp(distortion.x, distortion.y, load)), blend);
    }

    void Mix(int i, float gain, float pitch, float blend)
    {
        loops[i].volume = Mathf.Lerp(loops[i].volume, gain, blend);
        loops[i].pitch = Mathf.Lerp(loops[i].pitch, pitch, blend);
    }

    static void Shot(AudioSource source, AudioClip clip, float gain)
    {
        if (clip && gain > .001f && !source.isPlaying)
            source.PlayOneShot(clip, Mathf.Clamp01(gain));
    }

    void OnCollisionEnter(Collision hit) => Contact(hit);
    void OnCollisionStay(Collision hit) => Contact(hit);

    void Contact(Collision hit)
    {
        if (!isActiveAndEnabled) return;
        float speed = hit.relativeVelocity.magnitude;
        for (int i = 0; i < hit.contactCount; i++)
        {
            Vector3 n = hit.GetContact(i).normal;
            if (Mathf.Abs(n.y) > .65f) continue;
            float normalSpeed = Mathf.Abs(Vector3.Dot(hit.relativeVelocity, n));
            if (normalSpeed < speed * grazingRatio)
            {
                scrapeLevel = Mathf.Clamp01(Vector3.ProjectOnPlane(hit.relativeVelocity, n).magnitude / Mathf.Max(1, scrapeFullSpeed));
                lastScrape = Time.time;
            }
            float severity = Mathf.Min(normalSpeed, hit.impulse.magnitude / Mathf.Max(1, chassis.mass));
            if (severity > crashSpeed.x && Time.time >= nextImpact)
            {
                Shot(effects, crash, impactGain * Mathf.InverseLerp(crashSpeed.x, crashSpeed.y, severity));
                nextImpact = Time.time + crashCooldown;
            }
        }
    }
}
