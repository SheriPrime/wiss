using System;
using UnityEngine;
using static CocoaCave.CocoaCaveSession;

namespace CocoaCave
{
    [Serializable]
    public class DarkPatch
    {
        public CircleCollider2D pool;
        public SpriteRenderer shadow;
        public bool Tick(Vector2 point, float time)
        {
            shadow.transform.localRotation = Quaternion.Euler(0,0, time * 4);
            return pool.OverlapPoint(point);
        }
    }

    [Serializable]
    public class GlowMushroom
    {
        public SpriteRenderer cap, glow;
        public Sprite[] frames;
        public bool Tick(Vector2 point, float time)
        {
            float pulse = .5f + .5f * Mathf.Sin(time * 1.6f + cap.transform.position.x);
            cap.sprite = frames[Mathf.RoundToInt(pulse * 2)];
            var tint = glow.color;
            tint.a = .36f + pulse * .17f;
            glow.color = tint;
            return ((Vector2)cap.transform.position - point).sqrMagnitude < 3.24f;
        }
    }

    [Serializable]
    public class FireflyMote
    {
        public SpriteRenderer mote;
        public bool Tick(Vector2 point, int index, Sprite[] frames)
        {
            if (!mote.enabled) return false;
            mote.sprite = frames[(int)(Time.time + index) % 2];
            if (((Vector2)mote.transform.position - point).sqrMagnitude > .4f) return false;
            mote.enabled = false;
            Data.motes |= 1 << index;
            GameSession.Save();
            return true;
        }
    }

    [Serializable]
    public class CocoaPod
    {
        public SpriteRenderer shell, glint;
        float next, until;
        public bool Taken { get; private set; }
        public void Init(bool taken)
        {
            Taken = taken;
            glint.enabled = shell.enabled = false;
            next = Time.time + UnityEngine.Random.Range(0f, 2.5f);
        }
        public void Show(float distance, float radius, bool nudge)
        {
            if (Time.time >= next)
            {
                until = Time.time + .15f;
                next = Time.time + UnityEngine.Random.Range(2f,3f);
            }
            Draw(distance, radius, Time.time < until, nudge, Time.time);
        }
        public static bool InReach(float distance, float radius) => distance <= Mathf.Min(.68f, radius);
        public const float NudgeDelay = 45, NudgeDuration = 2;
        public void Draw(float distance, float radius, bool sparkle, bool nudge, float time)
        {
            shell.enabled = distance <= radius;
            glint.enabled = shell.enabled && (sparkle || nudge);
            if (!shell.enabled) return;
            shell.color = new Color(1,1,1,Mathf.SmoothStep(.18f,.92f,Mathf.InverseLerp(radius,.45f,distance)));
            float alpha = Data.warmerHints ? 1 : .62f;
            if (nudge) alpha = Mathf.Min(1,alpha + .18f + .17f * Mathf.Cos(time * 6));
            glint.color = new Color(1,1,1,alpha);
            glint.transform.localScale = Vector3.one * (Data.warmerHints ? 1 : .5f);
        }
    }

    [Serializable]
    public class HintAudio
    {
        public AudioSource hint, hum, effects;
        public AudioClip pickup, low, finish;
        public void Mix(float first, float second, bool nearMushroom, float dt)
        {
            float strength = Mathf.Min(1, Curve(first) + Curve(second));
            hint.volume = Mathf.MoveTowards(hint.volume, strength * (Data.warmerHints ? .42f : .18f), dt * 2);
            hint.pitch = .985f + .03f * strength;
            hum.volume = Mathf.MoveTowards(hum.volume, nearMushroom ? .18f : 0, dt);
        }
        static float Curve(float d) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.5f,.8f,d));
    }
}
