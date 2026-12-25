using System;
using static UnityEngine.Mathf;
using UnityEngine;
using UnityEngine.InputSystem;

public class R33Race : MonoBehaviour
{
	public R33Drive car;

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

	public bool complete => finished;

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
		gameObject.AddComponent<RidgeBends>().Build(road);
		float.TryParse(PlayerPrefs.GetString("R33Best" + laps), out best);
	}

	private void LateUpdate()
	{
		Keyboard current = Keyboard.current;
		if (current != null)
		{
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
				started = (finished = false);
				lap = 1;
				clock = 0f;
				next = road.Length / 8;
				car.Respawn(0);
				car.charge = 1f;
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
		base.transform.SetPositionAndRotation(vector3 + UnityEngine.Random.insideUnitSphere * ((mode == 3) ? 0.012f : shake) * (car.impact + 0.09f * boost), Quaternion.LookRotation(vector4 - vector3, Vector3.up) * Quaternion.Euler(0f, 0f, Mathf.Clamp(car.slip * 0.07f, -2f, 2f)));
		if (car.speed > 4f)
		{
			started = true;
		}
		if (!started || finished)
		{
			return;
		}
		clock += deltaTime;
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
				if (best == 0f || clock < best)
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
        Origin(Screen.width/scale-302,h-168);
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
        float remaining=length[next]-length[index];
        if(remaining<0)remaining+=total;
        Text(16,88,240,finished?"FINISH    ENTER TO RETRY":"TIME   "+TimeSpan.FromSeconds(clock).ToString(@"mm\:ss\.fff"),15,cream);
        Text(16,110,106,"BEST   "+(best>0?best.ToString("F2")+" s":"--"),12,cream);
        Text(119,110,123,"CHECKPOINT  "+RoundToInt(remaining)+" M",11,cream,TextAnchor.MiddleRight);
        Text(246,107,22,">",14,red);
        if (showMap && road.Length > 1)
        {
            Origin(24,h-220);
            GUI.BeginGroup(new Rect(0,0,200,200));
            DrawMap();
            GUI.EndGroup();
        }
        GUI.matrix=old;
    }

    private Color GaugeColor(float progress)
    {
        Color green=new(.16f,1,.42f);
        Color yellow=new(1,.88f,.12f);
        return progress<.5f ? Color.Lerp(green,yellow,progress*2) : Color.Lerp(yellow,red,progress*2-1);
    }

    private void DrawMap()
    {
        Vector2 marker = new(100,174);
        Vector3 forward = Vector3.ProjectOnPlane(car.transform.forward,Vector3.up).normalized;
        Vector3 right = Vector3.Cross(Vector3.up,forward);
        Vector3 position = car.transform.position;
        Vector2 Project(int i)
        {
            Vector3 offset = road[Id(i)] - position;
            return marker + new Vector2(Vector3.Dot(offset,right),-Vector3.Dot(offset,forward))*.85f;
        }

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
        for(int row=0;row<18;row++)
        {
            float halfWidth=row*.48f;
            Panel(100-halfWidth,164+row,1+2*halfWidth,1,Color.white);
        }
    }
}
