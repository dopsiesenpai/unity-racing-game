using UnityEngine;

internal sealed class TokyoTimeTrial
{
    private const string BestTimeKey = "TokyoGrandCircuit.SoloTrial.v1";

    private readonly Gate[] gates;
    private readonly float countdownSeconds;
    private readonly float targetSeconds;
    private readonly float halfWidth;
    private readonly float heightTolerance;
    private Vector3 previousPosition;
    private int nextGate;
    private double elapsedSeconds;

    public float Countdown { get; private set; }
    public float Elapsed => (float)elapsedSeconds;
    public float Best { get; private set; }
    public bool Finished { get; private set; }
    public bool NewBest { get; private set; }
    public bool Won => Finished && Elapsed <= targetSeconds;
    public float Target => targetSeconds;
    public float Progress => Finished ? 1f : Mathf.Clamp01((nextGate - 1f) / (gates.Length - 1));

    public TokyoTimeTrial(TokyoRaceRoute route, float finishSample, int checkpoints,
        float countdownSeconds, float targetSeconds, float halfWidth, float heightTolerance)
    {
        this.countdownSeconds = countdownSeconds;
        this.targetSeconds = targetSeconds;
        this.halfWidth = halfWidth;
        this.heightTolerance = heightTolerance;
        Best = PlayerPrefs.GetFloat(BestTimeKey);
        Vector3[] center = route.Center;
        gates = new Gate[checkpoints + 2];
        for (int index = 0; index < gates.Length - 1; index++)
        {
            float sample = Mathf.Repeat(finishSample + index * center.Length / (checkpoints + 1f), center.Length);
            int lower = Mathf.FloorToInt(sample);
            Vector3 start = center[lower];
            Vector3 end = center[(lower + 1) % center.Length];
            Vector3 tangent = Vector3.ProjectOnPlane(end - start, Vector3.up).normalized;
            gates[index] = new Gate(Vector3.Lerp(start, end, sample - lower), tangent);
        }
        gates[^1] = gates[0];
    }

    public void Reset(Vector3 position)
    {
        previousPosition = position;
        Countdown = countdownSeconds;
        elapsedSeconds = 0d;
        nextGate = 0;
        Finished = NewBest = false;
    }

    public void Step(Vector3 position, float dt)
    {
        Vector3 from = previousPosition;
        previousPosition = position;
        if (Finished)
            return;
        if (Countdown > 0f)
        {
            Countdown = Countdown <= dt + .0001f ? 0f : Countdown - dt;
            return;
        }

        elapsedSeconds += dt;
        if (!gates[nextGate].CrossedForward(from, position, halfWidth, heightTolerance))
            return;
        nextGate++;
        if (nextGate != gates.Length)
            return;

        Finished = true;
        NewBest = Best <= 0f || Elapsed < Best;
        if (NewBest)
        {
            Best = Elapsed;
            PlayerPrefs.SetFloat(BestTimeKey, Best);
            PlayerPrefs.Save();
        }
    }

    private readonly struct Gate
    {
        private readonly Vector3 center;
        private readonly Vector3 forward;
        private readonly Vector3 right;

        public Gate(Vector3 center, Vector3 forward)
        {
            this.center = center;
            this.forward = forward;
            right = Vector3.Cross(Vector3.up, forward);
        }

        public bool CrossedForward(Vector3 from, Vector3 to, float halfWidth, float heightTolerance)
        {
            float before = Vector3.Dot(from - center, forward);
            float after = Vector3.Dot(to - center, forward);
            if (before > 0f || after <= 0f)
                return false;
            Vector3 crossing = Vector3.Lerp(from, to, -before / (after - before)) - center;
            return Mathf.Abs(Vector3.Dot(crossing, right)) <= halfWidth
                && Mathf.Abs(crossing.y) <= heightTolerance;
        }
    }
}
