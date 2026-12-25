using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

[RequireComponent(typeof(Rigidbody))]
public class R33Drive : MonoBehaviour
{
    public RaceRoute route;
    [SerializeField] private bool menuDisplay;
    [System.NonSerialized]public bool ai;
    [System.NonSerialized]public Material rivalPaint;
    public void AIInput(float steering,float gas)
    {
        if (startHeld) return;
        axis = steering;
        throttle = gas;
    }

    bool startHeld;
    RigidbodyConstraints preStartConstraints;

    internal void SetStartHold(bool hold)
    {
        if (startHeld == hold) return;
        startHeld = hold;
        if (hold)
        {
            preStartConstraints = rb.constraints;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.constraints |= RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ |
                RigidbodyConstraints.FreezeRotationY;
            axis = throttle = 0f;
            hand = driftRequested = boostEnabled = reset = false;
        }
        else rb.constraints = preStartConstraints;
    }
    public Transform[] hubs, spins;
    public Material brakeLens, headlights;
    public AudioClip idle,pull,redline,wind,asphalt,gravel,screech,jet,shift,pop,ignition,crash,landing,scrape;
    [SerializeField] private AudioMixer raceMix;
    [Header("RB26 and five-speed AWD")]
    public float finalDrive=4.111f, power=1, redlineRPM=7900, topKph=275;
    public float[] ratios={5.9591f,2.97955f,1.98637f,1.48978f,1.19182f,0.99318f};
    public AnimationCurve torque=new AnimationCurve(new Keyframe(900,190),new Keyframe(3000,305),new Keyframe(4400,368),new Keyframe(6800,289),new Keyframe(7900,210));
    [Range(.1f,.6f)] public float frontShare=.37f;
    public float braking=11, drag=.43f, downforce=.52f, grip=1.24f;
    [Header("Wheel contact and body")]
    public float radius=.326f, rideHeight=0, travel=.16f, spring=38500, damper=4100, antiRoll=5400, camber=0;
    public Vector3 massCenter=new(0,.425f,.07f);
    public float maxLock=35, stability=3, driftGrip=.58f, driftAssist=3, boostForce=6400;
    [Range(0,1)]public float tractionControl=1,abs=1;
    public float speed {get;private set;}
    public float rpm {get;private set;}
    public float slip {get;private set;}
    public int gear {get;private set;}
    public int grounded {get;private set;}
    public float drift,charge=1,impact;
    public bool boosting,brakingNow,reverse,offroad;
    public Rigidbody rb {get;private set;}
    public float throttle {get;private set;}
    public string state=>grounded==0?"AIR":drift>.75f?"DRIFT":drift>.02f?(hand?"ENTRY":"RECOVER"):boosting?"BOOST":offroad?"LOOSE":"GRIP";
    Vector3[] mounts=new Vector3[4];
    
    float[] offset=new float[4],spin=new float[4],angle=new float[4];
    RaycastHit[] hits=new RaycastHit[4];
    bool[] contact=new bool[4];
    float steer,axis,cut,rollTime,air,hitDelay,skid;
    bool hand, reset, driftRequested, boostEnabled;
    private const float SkidLifetime = 14f;
    private readonly Transform[] tireContacts = new Transform[4];
    private readonly Vector3[] lastMarkPositions = new Vector3[4];
    private SimpleCarAutopilot autopilot;
    internal bool OnAutopilot => autopilot && autopilot.enabled;
    AudioSource[] loop;
    AudioSource shots, impacts;
    float scrapeGain, scrapeUntil;
    TrailRenderer[] rubber=new TrailRenderer[4];
    ParticleSystem[] smoke=new ParticleSystem[4];
    R33Lamps lamps;
    readonly float[] wheelRate = new float[4];
    R33Sidewalls sidewalls;
    public Material trailMat,smokeMat;
    public void Respawn(int i, float segmentFraction = 0, float lateralOffset = 0f)
    {
        var p=route.Center;
        var heading = Quaternion.LookRotation(p[(i+1)%p.Length] - p[i]);
        Vector3 position = Vector3.Lerp(p[i], p[(i+1)%p.Length], segmentFraction) + Vector3.up * .25f +
            heading * Vector3.right * lateralOffset;
        rb.position = position;
        rb.rotation = heading;
        if (lateralOffset != 0f) transform.SetPositionAndRotation(position, heading);
        rb.linearVelocity=rb.angularVelocity=Vector3.zero;
        drift=steer=rollTime=0; gear=0;
        scrapeGain = scrapeUntil = 0f;
        reset = false;
        axis = throttle = 0f;
        hand = driftRequested = boostEnabled = boosting = false;
        for (int j = 0; j < 4; j++)
        {
            EndSkidMark(j);
            wheelRate[j] = 0f;
        }
    }
    public float DashSpeed => speed * (260f / 180f);
    readonly System.Collections.Generic.List<int> straightBumps = new();
    Transform visualBody, steeringWheel;
    Vector3 wheelRestPosition;
    Vector3 bodyRest;

    void PlaceBumps()
    {
        var road = route.Center;
        float distance = 0;
        float next = 95;
        for (int i = 6; i < road.Length - 6; i++)
        {
            distance += Vector3.Distance(road[i-1], road[i]);
            if (distance < next) continue;
            Vector3 entry = road[i] - road[i-6];
            Vector3 exit = road[i+6] - road[i];
            if (Vector3.Angle(entry, exit) > 3.5f) continue;
            straightBumps.Add(i);
            next = distance + 780;
        }
    }

    float RoadRise(Vector3 point)
    {
        // A smooth eight-metre swell sampled at each contact, independent of frame rate.
        foreach (int index in straightBumps)
        {
            var center = route.Center[index];
            float distanceSquared = (point - center).sqrMagnitude;
            if (distanceSquared >= 64) continue;

            var road = route.Center;
            float along = Vector3.Dot(point-center,(road[index+1]-road[index-1]).normalized);
            if (Abs(along) < 4) return .018f * (1 + Cos(PI * along / 4));
        }
        return 0;
    }

    void Awake()
    {
        if (menuDisplay) return;
        PlaceBumps();
        steeringWheel = transform.Find("Agera Steering");
        if (steeringWheel)
        {
            wheelRestPosition = steeringWheel.localPosition;
        }
        visualBody = transform.Find("Agera Body");
        if (visualBody) bodyRest = visualBody.localPosition;
        TryGetComponent(out autopilot);
        rb=GetComponent<Rigidbody>();rb.centerOfMass=massCenter;rb.maxAngularVelocity=5;
        for(int i=0;i<4;i++){
            mounts[i]=transform.InverseTransformPoint(hubs[i].position);
            
            var obj=new GameObject("Contact "+i);obj.transform.SetParent(transform,false);
            tireContacts[i] = obj.transform;
            var ps=smoke[i]=obj.AddComponent<ParticleSystem>();ps.Stop();
            var main=ps.main;main.startLifetime=.65f;main.startSpeed=.54f;main.startSize=.72f;main.simulationSpace=ParticleSystemSimulationSpace.World;main.startColor=new Color(.8f,.84f,.88f,.115f);
            var em=ps.emission;em.rateOverTime=0;
            var sz=ps.sizeOverLifetime;sz.enabled=true;sz.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.3f,1,2.9f));
            var col=ps.colorOverLifetime;col.enabled=true;var grad=new Gradient();grad.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(0,1)});col.color=grad;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=smokeMat;ps.Play();
        }
        if (ai) return;
        var engine = FindBus("Engine");
        var tires = FindBus("Tires and Surface");
        var rush = FindBus("Boost and Wind");
        var sfx = FindBus("SFX and Impacts");
        var clips = new[] { idle, pull, redline, wind, asphalt, gravel, screech, jet, scrape };
        var buses = new[] { engine, engine, engine, rush, tires, tires, tires, rush, sfx };
        loop = new AudioSource[clips.Length];
        for (int i = 0; i < clips.Length; i++)
        {
            var source = loop[i] = NewAudioSource(buses[i]);
            source.clip = clips[i];
            source.loop = true;
            source.volume = 0f;
            if (source.clip) source.Play();
        }
        shots = NewAudioSource(sfx);
        impacts = NewAudioSource(sfx);
        Play(ignition, .38f);
    }
    private AudioMixerGroup FindBus(string group)
    {
        if (!raceMix) return null;
        var groups = raceMix.FindMatchingGroups(group);
        return groups.Length > 0 ? groups[0] : null;
    }

    private AudioSource NewAudioSource(AudioMixerGroup bus)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.outputAudioMixerGroup = bus;
        return source;
    }

    void Play(AudioClip clip,float gain){if(!ai&&clip&&shots)shots.PlayOneShot(clip,gain);}

    private void PlayImpact(AudioClip clip, float gain, float pitch)
    {
        if (!clip || !impacts) return;
        impacts.pitch = pitch;
        impacts.PlayOneShot(clip, gain);
    }
    void Update(){
        if(ai)return;
        var k=Keyboard.current;var pad=Gamepad.current;
        float x=0,y=0;
        driftRequested = false;
        bool toggleBoost = false;
        if(!startHeld && !OnAutopilot && k!=null){
            x=(k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0);
            y=(k.wKey.isPressed||k.upArrowKey.isPressed?1:0)-(k.sKey.isPressed||k.downArrowKey.isPressed?1:0);
            driftRequested = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
            reset |= k.rKey.wasPressedThisFrame;
            toggleBoost = k.spaceKey.wasPressedThisFrame;
        }
        if(!startHeld && !OnAutopilot && pad!=null){
            if(x==0)x=pad.leftStick.x.ReadValue();if(y==0)y=pad.rightTrigger.ReadValue()-pad.leftTrigger.ReadValue();
            driftRequested |= pad.buttonSouth.isPressed;
            reset |= pad.selectButton.wasPressedThisFrame;
            toggleBoost |= pad.buttonWest.wasPressedThisFrame;
        }
        if(!OnAutopilot){
            if(throttle>.7f&&y<=0&&rpm>5000)Play(pop,.17f);
            throttle=y;axis=x;
        }
        if (toggleBoost) ToggleBoost();
        impact=MoveTowards(impact,0,Time.deltaTime*3);
        MixDrivingAudio();

    }
    private void MixDrivingAudio()
    {
        float revs = Clamp01(rpm / redlineRPM);
        float motion = Clamp01(speed / topKph);
        float slide = hand && grounded >= 2 && !offroad
            ? InverseLerp(5f, 24f, Abs(slip)) * InverseLerp(14f, 62f, speed)
            : 0f;
        float tireLoad = hand && grounded > 0 && !offroad ? Max(slide, skid * .82f) : 0f;
        float scrape = Time.time < scrapeUntil ? scrapeGain : 0f;

        void Mix(int layer, float gain, float pitch)
        {
            var source = loop[layer];
            float rate = gain > source.volume ? 15f : 7f;
            source.volume = Lerp(source.volume, Clamp01(gain), 1f - Exp(-rate * Time.deltaTime));
            source.pitch = pitch;
        }

        Mix(0, .29f * Clamp01(1f - revs * 3f), .9f + revs);
        Mix(1, (.13f + .24f * Abs(throttle)) * Clamp01(revs * 4f), .6f + revs * .87f);
        Mix(2, Max(0f, revs - .67f) * .9f, .65f + revs * .52f);
        Mix(3, motion * motion * .39f, .8f + motion * .55f);
        Mix(4, grounded > 0 && !offroad ? motion * .22f * (1f - tireLoad * .45f) : 0f, .88f + motion * .28f);
        Mix(5, offroad && grounded > 0 ? motion * .39f : 0f, .89f + motion * .23f);
        Mix(6, tireLoad * .62f, .91f + motion * .18f + tireLoad * .08f);
        Mix(7, boosting ? .39f : 0f, .91f + motion * .18f);
        Mix(8, scrape * .58f, .87f + scrape * .24f);
    }

    void FixedUpdate(){
        if (OnAutopilot)
        {
            autopilot.GetControls(out axis, out float cruiseThrottle);
            throttle = cruiseThrottle;
            hand = driftRequested = boostEnabled = reset = false;
        }
        float dt=Time.fixedDeltaTime;
        Vector3 up=transform.up,forward=transform.forward,v=rb.linearVelocity;
        float vz=Vector3.Dot(forward,v),vx=Vector3.Dot(transform.right,v);
        speed=3.6f*Sqrt(vz*vz+vx*vx);slip=Atan2(vx,Max(2,Abs(vz)))*Rad2Deg;
        rollTime=up.y<.25f?rollTime+dt:0;
        if(reset||rollTime>2||rb.position.y<route.Center[route.Nearest(rb.position)].y-12){Respawn(route.Nearest(rb.position));reset=false;return;}
        steer=MoveTowards(steer,axis,dt*(axis==0?6:3.8f));
        float lockAngle=maxLock/(1+speed*speed*.000164f);
        float steerDeg=steer*lockAngle;
        hand = driftRequested && Abs(axis) > .16f && vz > 6f && grounded >= 2;
        drift = hand ? MoveTowards(drift, 1f, dt * 5f) : 0f;
        if (hand) steerDeg += Clamp(slip, -27f, 27f) * (.095f + .32f * drift);
        brakingNow=vz*throttle<0&&Abs(vz)>.65f;reverse=vz<-.65f;
        float engineRpm=Abs(vz)*9.5493f/radius*finalDrive;
        cut-=dt;
        if(cut<=0){
            int old=gear;
            if(engineRpm*ratios[gear]>6900&&gear<ratios.Length-1)gear++;
            else if(gear>0&&engineRpm*ratios[gear-1]<5350)gear--;
            if(gear!=old){cut=.14f;Play(shift,.23f);}
        }
        float ratio=ratios[gear];
        rpm=Clamp(Max(925+Abs(throttle)*2100,engineRpm*ratio),900,redlineRPM);
        grounded=0;offroad=false;
        for(int i=0;i<4;i++){
            var mount=mounts[i];mount.y=radius+travel+rideHeight;
            contact[i]=Physics.Raycast(transform.TransformPoint(mount),-up,out hits[i],radius+2*travel,~(1<<gameObject.layer),QueryTriggerInteraction.Ignore);
            offset[i]=contact[i]?radius+travel-hits[i].distance:-travel;
            if(contact[i]){
                grounded++;
                if (hits[i].collider.name == "Road") offset[i] += RoadRise(hits[i].point);
            }
        }
        if(grounded==0){
            air+=dt;rb.AddTorque(Vector3.Cross(up,Vector3.up)*4-rb.angularVelocity*1.2f,ForceMode.Acceleration);
        }else{
            if (air > .13f && v.y < -1.4f)
            {
                impact = Clamp01(-v.y * .09f);
                PlayImpact(landing, Lerp(.19f, .72f, impact), Lerp(1.10f, .9f, impact));
            }
            air = 0f;
            float target=vz*Tan(steerDeg*Deg2Rad)/2.72f;
            target=Clamp(target,-1.35f,1.35f);
            float yaw=Vector3.Dot(rb.angularVelocity,up);
            float assist=(target-yaw)*stability+drift*(steer*.9f+slip*.028f)*driftAssist;
            rb.AddTorque(up*Clamp(assist,-6,6)*Clamp01(speed/25),ForceMode.Acceleration);
            rb.AddForce(-up*downforce*v.sqrMagnitude);
        }
        UpdateBoost(vx, dt);
        float thrust=torque.Evaluate(rpm)*power*ratio*finalDrive*.9f/radius*throttle*(cut>0?.24f:1)+(boosting && throttle >= 0f && vz >= -.65f ? boostForce : 0f);
        thrust*=Clamp01(((throttle<0?38:topKph+(boosting?36:0))-speed)/12);
        rb.AddForce(-v*v.magnitude*drag);
        skid=0;
        for(int i=0;i<4;i++){
            bool front=i<2;
            angle[i]=front?steerDeg:0;
            var em=smoke[i].emission;
            if(!contact[i]){
                wheelRate[i]=MoveTowards(wheelRate[i],0,dt*(hand&&!front?24000:90));
                spin[i]=Repeat(spin[i]+wheelRate[i]*dt,360);
                EndSkidMark(i);
                em.rateOverTime=0;continue;
            }
            var h=hits[i];var vel=rb.GetPointVelocity(h.point);
            Vector3 f=Vector3.ProjectOnPlane(Quaternion.AngleAxis(angle[i],up)*forward,h.normal).normalized,r=Vector3.Cross(h.normal,f);
            float longV=Vector3.Dot(vel,f),latV=Vector3.Dot(vel,r);
            float load=Max(0,rb.mass*9.81f*(front?.263f:.237f)+offset[i]*spring-Vector3.Dot(vel,h.normal)*damper+(offset[i]-offset[i^1])*antiRoll);
            string surface=h.collider.name.ToLowerInvariant();
            float mu=surface.Contains("grass")||surface.Contains("hill")?.5f:surface.Contains("gravel")?.66f:surface.Contains("wet")?.79f:1;
            offroad|=mu<1;
            float budget=load*grip*mu*(front?1:Lerp(1,driftGrip,drift));
            float lat=-latV*rb.mass*.25f*Min(18,168/Max(6,Abs(longV)));
            float drive=brakingNow?0:thrust*.5f*(front?frontShare:1-frontShare);
            float decel=brakingNow?braking*Abs(throttle)*(front?1.24f:.76f):Abs(throttle)<.06f?1.05f:.16f;
            if(hand&&!front)decel+=6;
            decel+=(1-mu)*6;
            float brake=-Clamp(longV/dt,-decel,decel)*rb.mass*.25f;
            float reserve=Sqrt(Max(0,budget*budget-Pow(Min(Abs(lat),budget*.83f),2)));
            drive=Lerp(drive,Clamp(drive,-reserve,reserve),tractionControl);
            brake=Lerp(brake,Clamp(brake,-reserve,reserve),abs);
            var force=Vector2.ClampMagnitude(new Vector2(drive+brake,lat),budget);
            rb.AddForceAtPosition(h.normal*load+f*force.x+r*force.y,h.point);
            wheelRate[i]=hand&&!front ? 0 : longV/radius*Rad2Deg;
            spin[i]=Repeat(spin[i]+wheelRate[i]*dt,360);
            float amount = Clamp01((Abs(latV) - 1.3f) / 4f + (hand && !front ? .6f : 0f)) * Clamp01(speed / 25f);
            skid = Max(skid, amount);
            var tire = tireContacts[i];
            tire.SetPositionAndRotation(h.point + h.normal * .023f, Quaternion.LookRotation(h.normal, f));
            if (hand && amount > .22f) AddSkidMark(i, tire);
            else EndSkidMark(i);
            em.rateOverTime = hand ? amount * 47f : 0f;
        }
    }
    private void ToggleBoost()
    {
        boostEnabled = !boostEnabled && charge > 0f;
    }

    private void UpdateBoost(float sidewaysSpeed, float deltaTime)
    {
        boosting = boostEnabled && charge > 0f;
        bool sliding = hand && grounded >= 2 && transform.up.y > .5f &&
            Abs(sidewaysSpeed) >= 1.1f && Abs(slip) >= 7f;
        float refill = sliding ? Lerp(.20f, .46f, InverseLerp(7f, 26f, Abs(slip))) : air > .16f ? .08f : 0f;
        charge = Clamp01(charge + deltaTime * (boosting ? -.25f : refill));
        if (charge <= 0f) boostEnabled = false;
    }

    private void AddSkidMark(int wheel, Transform contactPoint)
    {
        if (!trailMat) return;
        var trail = rubber[wheel];
        if (!trail)
        {
            var mark = new GameObject("Tire skid mark");
            mark.transform.SetParent(transform, false);
            mark.transform.SetPositionAndRotation(contactPoint.position, contactPoint.rotation);
            trail = rubber[wheel] = mark.AddComponent<TrailRenderer>();
            trail.sharedMaterial = trailMat;
            trail.time = SkidLifetime;
            trail.widthMultiplier = .22f;
            trail.alignment = LineAlignment.TransformZ;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.emitting = false;
            trail.AddPosition(contactPoint.position);
            lastMarkPositions[wheel] = contactPoint.position;
            return;
        }

        if ((contactPoint.position - lastMarkPositions[wheel]).sqrMagnitude < .0144f) return;
        trail.transform.SetPositionAndRotation(contactPoint.position, contactPoint.rotation);
        trail.AddPosition(contactPoint.position);
        lastMarkPositions[wheel] = contactPoint.position;
    }

    private void EndSkidMark(int wheel)
    {
        if (!rubber[wheel]) return;
        Destroy(rubber[wheel].gameObject, SkidLifetime);
        rubber[wheel] = null;
    }

    void LateUpdate(){
        if (visualBody)
        {
            float strength = grounded > 0 ? Max(0, (DashSpeed - 150f) / 110f) : 0;
            float phase = Time.time * 2 * PI;
            visualBody.localPosition = bodyRest + strength * new Vector3(
                .0028f * Sin(phase * 9), .005f * Sin(phase * 13) + .002f * Sin(phase * 7), 0);
        }
        if (steeringWheel && visualBody)
            steeringWheel.localPosition = wheelRestPosition + (visualBody.localPosition - bodyRest);
        lamps ??= new R33Lamps(this);
        sidewalls ??= new R33Sidewalls(this);
        lamps.Update(brakingNow||hand,reverse);
        // Match the interpolated chassis between fixed physics ticks.
        float lag=rb.interpolation==RigidbodyInterpolation.Interpolate
            ? Clamp(Time.fixedDeltaTime-(Time.time-Time.fixedTime),0,Time.fixedDeltaTime) : 0;
        for(int i=0;i<4;i++){
            var p=mounts[i];p.y=radius+offset[i]-rideHeight;
            hubs[i].localPosition=Vector3.Lerp(hubs[i].localPosition,p,1-Exp(-35*Time.deltaTime));
            hubs[i].localRotation=Quaternion.Euler(0,angle[i],Sign(p.x)*camber);
            spins[i].localRotation=Quaternion.Euler(spin[i]-wheelRate[i]*lag,0,0);
        }
    }
    void OnCollisionEnter(Collision collision)
    {
        float hitSpeed = 0f;
        for (int i = 0; i < collision.contactCount; i++)
        {
            Vector3 normal = collision.GetContact(i).normal;
            if (Abs(normal.y) < .8f)
                hitSpeed = Max(hitSpeed, Abs(Vector3.Dot(collision.relativeVelocity, normal)));
        }
        if (hitSpeed > 2.8f && Time.time >= hitDelay)
        {
            impact = Clamp01(hitSpeed / 13f);
            float force = InverseLerp(2.8f, 17f, hitSpeed);
            PlayImpact(crash, Lerp(.22f, .93f, force), Lerp(1.13f, .86f, force));
            hitDelay = Time.time + .24f;
        }
        OnCollisionStay(collision);
    }

    void OnCollisionStay(Collision collision)
    {
        if (!impacts) return;
        float strength = 0f;
        for (int i = 0; i < collision.contactCount; i++)
        {
            Vector3 normal = collision.GetContact(i).normal;
            if (Abs(normal.y) < .45f)
            {
                float alongWall = Vector3.ProjectOnPlane(rb.linearVelocity, normal).magnitude;
                strength = Max(strength, InverseLerp(4.5f, 23f, alongWall));
            }
        }
        if (strength <= 0f) return;
        scrapeGain = Time.time >= scrapeUntil ? strength : Lerp(scrapeGain, strength, .45f);
        scrapeUntil = Time.time + .09f;
    }
    void OnDestroy(){lamps?.Dispose();sidewalls?.Dispose();if(rivalPaint)Destroy(rivalPaint);}
}



