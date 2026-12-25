using System;
using static UnityEngine.Mathf;
using UnityEngine;
using UnityEngine.InputSystem;

public class R33Race : MonoBehaviour
{
	public R33Drive car;

	[SerializeField] private RaceFinishManager finishManager;

	public float distance = 4.9f;

	public float height = 1.94f;

	public float baseFov = 55f;

	public float fastFov = 70f;

	public float shake = 0.065f;

	public float follow = 0.105f;

	public bool dynamicFov = true;

	public bool showMap = true;

	public int laps = 1;

	private Camera cam;
	private R33Pack pack;
    [SerializeField, Min(0f)] private float countdownSeconds = 3f;
    private double goAt = double.NaN;
    private GUIStyle countdownFont;
    private float wrongWayTime;
    private float recoveryCue;
    private const float WrongWayWarning = .55f;
    private const float WrongWayRecovery = 2.4f;

    internal bool HasStarted => started;
    internal bool WaitingForStart => !double.IsNaN(goAt) && !started;
    private float SecondsToGo => (float)(goAt - Time.timeAsDouble);

	private Vector3 dir;

	private Vector3 pos;

	private Vector3 velocity;

	private Vector3 previousAnchor;

	private float prev;

	private float boost;

	private float kick;

	private float clock;

	private float best;

	private int mode;

	private int index;

	private int next;

	private int lap = 1;

	private bool started;

	private bool finished;
	private bool debugRun;

	private Vector3[] road;

	private float[] limit;

	private float[] length;

	private float total;

	private readonly Color cream = new Color(1f, .9f, .78f);

	private readonly Color gold = new Color(1f, 0.72f, 0.15f);

	private readonly Color red = new Color(1f, .19f, .25f);

	private readonly Color dark = new Color(0.09f, 0.08f, 0.11f, 0.84f);

	private GUIStyle font;

	public float clockSeconds => clock;

	public bool complete => finishManager ? finishManager.Finished : finished;
	internal int FinishBoardIndex => finishManager ? finishManager.FinishRouteIndex : -1;

	internal void ResetRun()
	{
		started = finished = debugRun = false;
        wrongWayTime = recoveryCue = 0f;
		lap = 1;
		clock = 0f;
		next = road.Length / 8;
		car.Respawn(0);
		if (pack) pack.RestartGrid();
		car.charge = 1f;
        BeginCountdown();
	}

#if UNITY_EDITOR || DEVELOPMENT_BUILD
	internal void JumpToFinishApproach(int finishIndex)
	{
		float target = Mathf.Repeat(length[finishIndex] - 100f, total);
		int sample = System.Array.BinarySearch(length, target);
		if (sample < 0) sample = ~sample - 1;
		float segmentEnd = sample + 1 < length.Length ? length[sample + 1] : total;
		car.Respawn(sample, Mathf.InverseLerp(length[sample], segmentEnd, target));
		previousAnchor = car.rb.position;
		dir = car.rb.rotation * Vector3.forward;
		pos = previousAnchor - dir * distance + Vector3.up * height;
		velocity = Vector3.zero;
		debugRun = true;
        ReleaseGrid();
        wrongWayTime = recoveryCue = 0f;
        goAt = double.NaN;
		started = true;
		finished = false;
		clock = 0;
		next = 0;
		lap = laps;
	}
#endif

	public float LimitAt(int i)
	{
		return limit[i];
	}

	private int Id(int i)
	{
		return (i + road.Length) % road.Length;
	}

	private void Start()
	{
		cam = GetComponent<Camera>();
		TryGetComponent(out pack);
		road = car.route.Center;
		dir = car.transform.forward;
		previousAnchor = car.transform.position;
		pos = car.transform.position - dir * distance + Vector3.up * height;
		limit = new float[road.Length];
		length = new float[road.Length];
		next = road.Length / 8;
		for (int i = 0; i < road.Length; i++)
		{
			Vector3 vector = road[i] - road[Id(i - 2)];
			Vector3 to = road[Id(i + 2)] - road[i];
			float b = Vector3.Angle(vector, to) * (MathF.PI / 180f) / Mathf.Max(0.01f, (vector.magnitude + to.magnitude) * 0.5f);
			limit[i] = Mathf.Sqrt(8.9f / Mathf.Max(0.001f, b));
			length[i] = total;
			total += Vector3.Distance(road[i], road[Id(i + 1)]);
		}
		for (int num = road.Length * 2 - 1; num >= 0; num--)
		{
			int num2 = num % road.Length;
			int num3 = Id(num2 + 1);
			limit[num2] = Mathf.Min(limit[num2], Mathf.Sqrt(limit[num3] * limit[num3] + 16f * Vector3.Distance(road[num2], road[num3])));
		}
		gameObject.AddComponent<RidgeBends>().Build(road, FinishBoardIndex);
		float.TryParse(PlayerPrefs.GetString("R33Best" + laps), out best);
        BeginCountdown();
	}

    private void BeginCountdown()
    {
        if (!finishManager || countdownSeconds <= 0f) return;
        goAt = Time.timeAsDouble + countdownSeconds;
        car.SetStartHold(true);
        if (pack) pack.SetStartHold(true);
        previousAnchor = car.rb.position;
        dir = car.rb.rotation * Vector3.forward;
        pos = previousAnchor - dir * distance + Vector3.up * height;
        velocity = Vector3.zero;
    }

    private void ReleaseGrid()
    {
        car.SetStartHold(false);
        if (pack) pack.SetStartHold(false);
    }

    internal float CourseLength => total;

    internal float CourseDistance(Vector3 position, int sample)
    {
        var (segment, fraction) = ClosestCourseSegment(position, sample);
        float segmentLength = Vector3.Distance(road[segment], road[Id(segment + 1)]);
        // Keep the distance continuous on either side of the cached sample, including at the lap seam.
        return length[sample] + (segment == sample ? fraction : fraction - 1f) * segmentLength;
    }

    private (int segment, float fraction) ClosestCourseSegment(Vector3 point, int sample)
    {
        int previous = Id(sample - 1);
        float behind = SegmentFraction(previous);
        float ahead = SegmentFraction(sample);
        Vector3 before = Vector3.Lerp(road[previous], road[sample], behind);
        Vector3 after = Vector3.Lerp(road[sample], road[Id(sample + 1)], ahead);
        return (point - before).sqrMagnitude < (point - after).sqrMagnitude
            ? (previous, behind) : (sample, ahead);

        float SegmentFraction(int start)
        {
            Vector3 edge = road[Id(start + 1)] - road[start];
            return Clamp01(Vector3.Dot(point - road[start], edge) / Max(.001f, edge.sqrMagnitude));
        }
    }

    private Vector3 CourseForward(int segment) =>
        Vector3.ProjectOnPlane(road[Id(segment + 1)] - road[segment], Vector3.up).normalized;

    private bool UpdateWrongWay(float deltaTime)
    {
        recoveryCue = Max(0f, recoveryCue - deltaTime);
        if (WaitingForStart || complete || car.OnAutopilot || recoveryCue > 0f)
        {
            wrongWayTime = 0f;
            return false;
        }

        var (segment, fraction) = ClosestCourseSegment(car.rb.position, index);
        Vector3 forward = CourseForward(segment);
        Vector3 travel = Vector3.ProjectOnPlane(car.rb.linearVelocity, Vector3.up);
        bool wrongWay = car.grounded >= 2 && travel.sqrMagnitude >= 4f &&
            Vector3.Dot(travel.normalized, forward) < -.65f;
        wrongWayTime = wrongWay ? wrongWayTime + deltaTime : 0f;
        if (wrongWayTime < WrongWayRecovery) return false;

        float offset = 0f;
        Vector3 center = Vector3.Lerp(road[segment], road[Id(segment + 1)], fraction);
        var rival = pack ? pack.Rival : null;
        if (rival && (rival.rb.position - center).sqrMagnitude < 25f)
        {
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            offset = Vector3.Dot(rival.rb.position - center, right) >= 0f ? -2f : 2f;
        }
        car.Respawn(segment, fraction, offset);
        dir = forward;
        previousAnchor = car.rb.position;
        pos = previousAnchor - dir * distance + Vector3.up * height;
        velocity = Vector3.zero;
        wrongWayTime = 0f;
        recoveryCue = 1f;
        return true;
    }

	private void LateUpdate()
	{
		Keyboard current = Keyboard.current;
		if (current != null)
		{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			if (!finishManager && current.f1Key.wasPressedThisFrame)
				JumpToFinishApproach(0);
#endif
			if (current.cKey.wasPressedThisFrame)
			{
				mode = (mode + 1) % 4;
			}
			if (current.mKey.wasPressedThisFrame)
			{
				showMap = !showMap;
			}
			if (current.enterKey.wasPressedThisFrame)
			{
				if (finishManager) finishManager.Restart();
				else ResetRun();
			}
		}
		Transform transform = car.transform;
		float deltaTime = Time.deltaTime;
		float num = Mathf.Clamp01(car.speed / car.topKph);
		Vector3 normalized = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
		if (normalized.sqrMagnitude < 0.1f)
		{
			normalized = dir;
		}
		Vector3 normalized2 = Vector3.ProjectOnPlane(car.rb.linearVelocity, Vector3.up).normalized;
		Vector3 b = (car.reverse ? (-normalized) : Vector3.Slerp(normalized, normalized2, (car.speed < 6f) ? 0f : (0.2f + 0.15f * num + 0.45f * car.drift)));
		dir = Vector3.Slerp(dir, b, 1f - Mathf.Exp((0f - deltaTime) * (float)((car.grounded == 0) ? 2 : 8))).normalized;
		boost = Mathf.MoveTowards(boost, car.boosting ? 1 : 0, deltaTime * 4f);
		kick = Mathf.Lerp(kick, Mathf.Clamp((car.speed - prev) / Mathf.Max(0.001f, deltaTime) * 0.012f, -0.34f, 0.34f), deltaTime * 6f);
		prev = car.speed;
		index = car.route.Nearest(transform.position);
        if (UpdateWrongWay(deltaTime)) return;
		Vector3 vector = transform.position + Vector3.up * 0.87f;
		float num2 = Mathf.Clamp((road[Id(index + 2)] - road[index]).normalized.y, -0.22f, 0.22f);
		float num3 = distance + num + 0.78f * boost + kick + (float)((mode == 1) ? 2 : 0);
		Vector3 vector2 = transform.position - dir * num3 + Vector3.up * (height + 0.29f * num + (float)((mode == 1) ? 1 : 0) - num2 * num3);
		pos += (transform.position - previousAnchor) * 0.87f;
		previousAnchor = transform.position;
		if ((vector2 - pos).sqrMagnitude > 225f)
		{
			pos = vector2;
			velocity = Vector3.zero;
		}
		pos = Vector3.SmoothDamp(pos, vector2, ref velocity, follow);
		Vector3 vector3 = pos;
		if (Physics.SphereCast(vector, 0.22f, (pos - vector).normalized, out var hitInfo, Vector3.Distance(pos, vector), ~(1 << car.gameObject.layer), QueryTriggerInteraction.Ignore))
		{
			vector3 = vector + (pos - vector).normalized * Mathf.Max(0.34f, hitInfo.distance - 0.1f);
		}
		Vector3 vector4 = transform.position + dir * (4.5f + 7f * num) + Vector3.up * (0.87f + num2 * (4.5f + 7f * num));
		if (mode == 2)
		{
			vector3 = transform.TransformPoint(0f, 1.08f, 0.91f);
			vector4 = vector3 + transform.forward * 10f - transform.up * 0.68f;
		}
		if (mode == 3)
		{
			vector3 = transform.TransformPoint(-0.394f, 1.002f, 0.226f);
			vector4 = vector3 + transform.forward * 10f - transform.up * 1.584f;
		}
		cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, (mode == 3) ? 64f : (baseFov + (dynamicFov ? ((fastFov - baseFov) * num + 6f * boost) : 0f)), deltaTime * 6f);
        Vector3 chasePosition = vector3 + UnityEngine.Random.insideUnitSphere *
            (mode == 3 ? .012f : shake) * (car.impact + .09f * boost);
        Quaternion chaseRotation = Quaternion.LookRotation(vector4 - vector3, Vector3.up) *
            Quaternion.Euler(0f, 0f, Clamp(car.slip * .07f, -2f, 2f));
        if (WaitingForStart)
        {
            Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
            Vector3 gridCenter = road[0];
            Vector3 target = gridCenter + dir * 1.3f + Vector3.up * .73f;
            Vector3 opening = gridCenter - dir * 4.6f + right * 3.1f + Vector3.up * 2.9f;
            Vector3 offset = opening - target;
            if (Physics.SphereCast(target, .22f, offset.normalized, out var obstruction,
                offset.magnitude, ~(1 << car.gameObject.layer), QueryTriggerInteraction.Ignore))
                opening = target + offset.normalized * Max(.45f, obstruction.distance - .12f);

            float blend = SmoothStep(0f, 1f, 1f - Clamp01(SecondsToGo / countdownSeconds));
            base.transform.SetPositionAndRotation(Vector3.Lerp(opening, chasePosition, blend),
                Quaternion.Slerp(Quaternion.LookRotation(target - opening), chaseRotation, blend));
            cam.fieldOfView = Lerp(54f, baseFov, blend);
            if (SecondsToGo > 0f) return;
            ReleaseGrid();
            started = true;
        }
        else
        {
            base.transform.SetPositionAndRotation(chasePosition, chaseRotation);
            if (car.speed > 4f) started = true;
        }
		if (!started || finished)
		{
			return;
		}
		clock = double.IsNaN(goAt) ? clock + deltaTime : Max(0f, -SecondsToGo);
		if (finishManager) return;
		int num4 = Mathf.Abs(index - next);
		if (Mathf.Min(num4, road.Length - num4) >= 3 || !(Vector3.Dot(car.rb.linearVelocity, road[Id(index + 1)] - road[index]) > 0f))
		{
			return;
		}
		if (next == 0)
		{
			if (lap >= laps)
			{
				finished = true;
				if (!debugRun && (best == 0f || clock < best))
				{
					best = clock;
					PlayerPrefs.SetString("R33Best" + laps, best.ToString());
					PlayerPrefs.Save();
				}
			}
			else
			{
				lap++;
			}
			next = road.Length / 8;
		}
		else
		{
			next += road.Length / 8;
			if (next >= road.Length - 7)
			{
				next = 0;
			}
		}
	}

	private void Panel(float x, float y, float w, float h, Color c)
	{
		GUI.color = c;
		GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
		GUI.color = Color.white;
	}

	private void Text(float x, float y, float w, string value, int size, Color c, TextAnchor align = TextAnchor.MiddleLeft)
	{
		font.fontSize = size;
		font.normal.textColor = c;
		font.alignment = align;
		GUI.Label(new Rect(x, y, w, (float)size * 1.5f), value, font);
	}

	private void Line(Vector2 a, Vector2 b, float width, Color color)
    {
        var matrix = GUI.matrix;
        Vector2 delta = b-a;
        GUI.matrix = matrix * Matrix4x4.TRS(a, Quaternion.Euler(0,0,Atan2(delta.y,delta.x)*Rad2Deg), Vector3.one);
        Panel(0,-width/2,delta.magnitude,width,color);
        GUI.matrix = matrix;
    }

    private void OnGUI()
    {
        if (road == null || Event.current.type != EventType.Repaint) return;
        font ??= new GUIStyle(GUI.skin.label){fontStyle=FontStyle.BoldAndItalic,padding=new RectOffset()};
        float scale=Min(Screen.width/1280f,Screen.height/720f);
        var old=GUI.matrix;
        float h=Screen.height/scale;
        void Origin(float x,float y)
        {
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1))*Matrix4x4.Translate(new Vector3(x,y,0));
        }
        Origin(Screen.width/scale-302,h-217);
        Panel(0,0,270,136,dark);
        Color edge=new(1,.86f,.72f,.27f);
        Panel(0,0,270,1,edge);
        Panel(0,135,270,1,edge);
        for(int i=0;i<3;i++)
        {
            Color glow=new(1,.1f,.18f,.09f);
            Line(new(-4,13),new(14,-5),2+i*4,glow);
            Line(new(256,141),new(274,123),2+i*4,glow);
        }
        Panel(-5,13,2,27,red);
        Line(new(-4,13),new(14,-5),2,red);
        Panel(14,-6,38,2,red);
        Panel(218,140,38,2,red);
        Line(new(256,141),new(274,123),2,red);
        Panel(273,97,2,26,red);
        Panel(0,116,1,20,cream);
        Panel(0,135,11,1,cream);
        Panel(259,0,11,1,cream);
        Panel(269,0,1,10,cream);
        Text(16,-6,109,RoundToInt(car.DashSpeed).ToString("000"),48,cream);
        Text(124,32,57,"KM/H",14,red);
        Panel(197,14,58,38,new Color(.42f,.09f,.13f,.48f));
        Text(197,11,58,car.reverse?"R":"G"+(car.gear+1),28,red,TextAnchor.MiddleCenter);
        int displayedRpm=RoundToInt(car.DashSpeed)==0 ? 0 : RoundToInt(car.rpm);
        float rpm=Clamp01(displayedRpm/Max(1,car.redlineRPM));
        for(int i=0;i<30;i++)
        {
            Color tick=i<rpm*30?GaugeColor(i/29f):new Color(.28f,.26f,.3f);
            Line(new(17+i*5,76),new(21+i*5,66),4,tick);
        }
        Panel(16,78,151,2,red);
        Text(170,60,51,displayedRpm.ToString(),15,cream,TextAnchor.MiddleRight);
        Text(225,61,42,"RPM",14,red);
        int targetIndex = finishManager ? finishManager.NextRouteIndex : next;
        float record = finishManager ? finishManager.BestTime : best;
        float remaining=length[targetIndex]-length[index];
        if(remaining<0)remaining+=total;
        Text(16,88,240,finished?"FINISH    ENTER TO RETRY":"TIME   "+TimeSpan.FromSeconds(clock).ToString(@"mm\:ss\.fff"),15,cream);
        Text(16,110,106,"BEST   "+(record>0?record.ToString("F2")+" s":"--"),12,cream);
        Text(119,110,123,((finishManager && finishManager.IsFinishNext) ? "FINISH  " : "CHECKPOINT  ")+RoundToInt(remaining)+" M",11,cream,TextAnchor.MiddleRight);
        Text(246,107,22,">",14,red);
        Origin((Screen.width / scale - BoostMeterWidth) * .5f, h - 86f);
        DrawBoost();
        if (showMap && road.Length > 1)
        {
            Origin(24, h - 252);
            GUI.BeginGroup(new Rect(0, 0, MapSize, MapSize));
            DrawMap();
            GUI.EndGroup();
            if (pack && pack.Rival) DrawRivalGap(pack.RivalGapMeters);
        }
        if (pack && pack.opponents && GameConfig.SelectedMode == RaceMode.VsAI)
        {
            Origin(Screen.width/scale-302,32);
            Panel(0,0,270,44,dark);
            Panel(0,0,3,44,red);
            Text(17,8,160,"VS AI   " + GameConfig.SelectedDifficulty.ToString().ToUpperInvariant(),18,cream);
            Text(182,8,70,pack.Place + " / 2",18,cream,TextAnchor.MiddleRight);
        }
        if (wrongWayTime >= WrongWayWarning || recoveryCue > 0f)
        {
            Origin(Screen.width / scale * .5f - 106f, h * .12f);
            Panel(0, 0, 212, 55, dark);
            Panel(0, 0, 212, 3, red);
            bool correcting = recoveryCue > 0f;
            Text(0, 5, 212, correcting ? "BACK ON COURSE" : "WRONG WAY", 21,
                correcting ? cream : red, TextAnchor.MiddleCenter);
            if (!correcting)
                Text(0, 29, 212, "AUTO RE-ALIGNING", 12, cream, TextAnchor.MiddleCenter);
        }
        else if (!double.IsNaN(goAt) && SecondsToGo > -.85f)
        {
            bool go = !WaitingForStart;
            int number = Clamp(CeilToInt(SecondsToGo), 1, CeilToInt(countdownSeconds));
            float width = Screen.width / scale;
            Origin(width * .5f - 78f, h * .12f);
            Panel(0f, 0f, 156f, 114f, dark);
            Panel(0f, 0f, 156f, 3f, red);
            countdownFont ??= new GUIStyle(GUI.skin.label) {
                alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.BoldAndItalic,
                fontSize = 68, padding = new RectOffset()
            };
            countdownFont.normal.textColor = go ? cream : red;
            GUI.Label(new Rect(0f, 2f, 156f, 99f), go ? "GO" : number.ToString(), countdownFont);
            for (int tick = 0; tick < 3; tick++)
                Panel(37f + tick * 29f, 96f, 24f, 4f, go || tick >= 3 - number ? red : new Color(.35f,.27f,.31f));
        }
        GUI.matrix=old;
    }

    private const float BoostMeterWidth = 420f;

    private void DrawBoost()
    {
        const float inset = 18f;
        const float fillWidth = BoostMeterWidth - inset * 2f;
        float charge = Clamp01(car.charge);
        Panel(0, 0, BoostMeterWidth, 63, dark);
        Panel(0, 0, BoostMeterWidth, 2, red);
        Text(inset, 4, 246, "BOOST", 20, cream);
        Text(BoostMeterWidth - 100f, 4, 100f - inset, $"{RoundToInt(charge * 100f)}%", 20, cream, TextAnchor.MiddleRight);
        Panel(inset, 37, fillWidth, 13, new Color(.32f, .26f, .3f));
        if (charge > 0f) Panel(inset, 37, fillWidth * charge, 13, red);
        for (int quarter = 1; quarter <= 3; quarter++)
            Panel(inset + fillWidth * quarter / 4f, 37, 1, 13, dark);
    }

    private void DrawRivalGap(float meters)
    {
        float distance = Abs(meters);
        string gap = distance < 2f ? "ALONGSIDE" :
            (distance >= 1000f ? $"{distance / 1000f:0.0} km" : $"{RoundToInt(distance)} m") +
            (meters > 0f ? " AHEAD" : " BEHIND");
        Panel(0, MapSize + 5, MapSize, 26, dark);
        Panel(0, MapSize + 5, 3, 26, RivalMarkerColor);
        Text(10, MapSize + 8, 30, "AI", 13, RivalMarkerColor);
        Text(38, MapSize + 8, MapSize - 48, gap, 13, cream, TextAnchor.MiddleRight);
    }

    private Color GaugeColor(float progress)
    {
        Color green=new(.16f,1,.42f);
        Color yellow=new(1,.88f,.12f);
        return progress<.5f ? Color.Lerp(green,yellow,progress*2) : Color.Lerp(yellow,red,progress*2-1);
    }

    private const float MapSize = 200f;
    private static readonly Color RivalMarkerColor = new(1f, .29f, .37f);

    private void DrawMap()
    {
        Vector2 marker = new(100, 150);
        Vector3 position = car.transform.position;
        var (segment, _) = ClosestCourseSegment(position, index);
        Vector3 forward = CourseForward(segment);
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        Vector2 ProjectPosition(Vector3 worldPosition)
        {
            Vector3 offset = worldPosition - position;
            return marker + new Vector2(Vector3.Dot(offset,right),-Vector3.Dot(offset,forward))*.85f;
        }

        Vector2 Project(int i) => ProjectPosition(road[Id(i)]);

        Vector2 center = Project(index);
        Vector2 Closest(Vector2 neighbor)
        {
            Vector2 segment = neighbor-center;
            return center + segment*Clamp01(Vector2.Dot(marker-center,segment)/Max(.001f,segment.sqrMagnitude));
        }
        Vector2 behind = Closest(Project(index-1));
        Vector2 ahead = Closest(Project(index+1));
        bool pastCenter = (ahead-marker).sqrMagnitude < (behind-marker).sqrMagnitude;
        Vector2 last = pastCenter ? ahead : behind;
        float traveled = 0;
        for(int j=pastCenter?1:0;j<road.Length && traveled<165;j++)
        {
            Vector2 point = Project(index+j);
            float span = Vector2.Distance(last,point);
            if(span<.01f) continue;
            int pieces = CeilToInt(span/4);
            Vector2 start = last;
            for(int k=1;k<=pieces && traveled<165;k++)
            {
                Vector2 end = Vector2.Lerp(last,point,k/(float)pieces);
                traveled += span/pieces;
                float alpha = Clamp01((165-traveled)/42);
                Color route = GaugeColor(traveled/140);
                route.a = alpha;
                Line(start,end,12,new Color(route.r,route.g,route.b,.18f*alpha));
                Line(start,end,8,route);
                start = end;
            }
            last = point;
        }
        var rival = pack ? pack.Rival : null;
        if (rival) DrawRivalMarker(marker, ProjectPosition(rival.transform.position));

        Vector2 arrow = ProjectPosition(position + car.transform.forward) - marker;
        var matrix = GUI.matrix;
        GUI.matrix *= Matrix4x4.TRS(marker, Quaternion.Euler(0, 0, Atan2(arrow.x, -arrow.y) * Rad2Deg), Vector3.one);
        for (int row = 0; row < 18; row++)
        {
            float halfWidth = row * .48f;
            Panel(-halfWidth, -10 + row, 1f + 2f * halfWidth, 1f, Color.white);
        }
        GUI.matrix = matrix;

        Color cue = wrongWayTime >= WrongWayWarning ? red : new Color(.68f, .94f, 1f);
        for (int step = 0; step < 2; step++)
        {
            Vector2 tip = marker + new Vector2(15f, -27f - step * 13f);
            Line(tip + new Vector2(-7, 6), tip, 2.7f, cue);
            Line(tip, tip + new Vector2(7, 6), 2.7f, cue);
        }
    }

    private void DrawRivalMarker(Vector2 player, Vector2 projected)
    {
        Vector2 separation = projected - player;
        // Keep both icons distinguishable when the cars are side by side.
        if (separation.sqrMagnitude < 14f * 14f)
            projected = player + (separation.sqrMagnitude > .001f ? separation.normalized : Vector2.right) * 14f;
        Vector2 point = ConstrainToMap(player, projected, out bool offMap);
        int radius = offMap ? 4 : 7;
        // A dark outline keeps the diamond readable over the map's racing line.
        for (int row = -radius; row <= radius; row++)
        {
            int halfWidth = radius - Abs(row);
            Panel(Round(point.x) - halfWidth, Round(point.y) + row, 2 * halfWidth + 1, 1, dark);
            if (halfWidth > 1)
                Panel(Round(point.x) - halfWidth + 1, Round(point.y) + row,
                    2 * halfWidth - 1, 1, RivalMarkerColor);
        }
    }

    private static Vector2 ConstrainToMap(Vector2 player, Vector2 projected, out bool offMap)
    {
        const float inset = 8f;
        var bounds = new Rect(inset, inset, MapSize - 2f * inset, MapSize - 2f * inset);
        Vector2 delta = projected - player;
        float x = delta.x > 0f ? (bounds.xMax - player.x) / delta.x
            : delta.x < 0f ? (bounds.xMin - player.x) / delta.x : float.PositiveInfinity;
        float y = delta.y > 0f ? (bounds.yMax - player.y) / delta.y
            : delta.y < 0f ? (bounds.yMin - player.y) / delta.y : float.PositiveInfinity;
        float fraction = Min(x, y);
        offMap = fraction < 1f;
        return offMap ? player + delta * fraction : projected;
    }
}
