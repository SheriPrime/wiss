using UnityEngine;

namespace BirthdayFinale
{
    sealed class FinaleAudio
    {
        readonly AudioSource[] sources = new AudioSource[5];
        readonly FinaleScript script;
        int current, nextSound;
        float nextBlip, captionEnd, lineStart;
        Line speaking;
        public string Caption { get; private set; }

        public FinaleAudio(GameObject stage, FinaleScript data)
        {
            script = data;
            for (int i=0; i<sources.Length; i++)
            {
                var s = sources[i] = stage.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.volume = 0;
            }
            sources[2].volume = .42f;
            sources[3].volume = .14f;
            sources[4].clip = data.room;
            sources[4].volume = .025f;
            sources[4].loop = true;
            sources[4].Play();
        }

        public void Pause(bool paused)
        {
            foreach (var s in sources)
                if (paused) s.Pause(); else s.UnPause();
        }

        public void Enter(FinaleShot shot,bool slow)
        {
            nextSound = 0;
            Caption = null;
            speaking = null;
            if (!shot.music && !shot.silence) return;
            current = 1-current;
            var s = sources[current];
            s.Stop();
            s.clip = shot.music;
            s.volume = 0;
            s.loop = shot.beat == Beat.A1 || shot.beat == Beat.A8 || (slow && shot.beat == Beat.E1);
            if (s.clip) s.Play();
        }

        public void Tick() => sources[2].PlayOneShot(script.tick,.35f);
        public void Update(FinaleShot shot, Line line, float elapsed, float dt, bool fading)
        {
            for (int i=0; i<2; i++)
            {
                var s = sources[i];
                float target = i!=current || fading ? 0 : line==null ? .72f : .43f;
                s.volume = Mathf.MoveTowards(s.volume,target,dt*.8f);
            }
            if (elapsed > captionEnd) Caption = null;
            while (nextSound < shot.sounds.Length && shot.sounds[nextSound].at <= elapsed)
            {
                var cue = shot.sounds[nextSound++];
                sources[2].PlayOneShot(cue.clip,cue.clip.name=="step"?.4f:1f);
                if (!string.IsNullOrEmpty(cue.caption))
                {
                    captionEnd = elapsed + 1.7f;
                    Caption = cue.caption;
                }
            }
            if (line == null || line.speaker >= Who.Sunny || (line.speaker == Who.Cat && !line.bubble)) return;
            if (speaking != line) { speaking = line; lineStart = nextBlip = elapsed; }
            int id = (int)line.speaker;
            if (elapsed < nextBlip || nextBlip < 0) return;
            var npc = script.dialogue[id];
            sources[3].pitch = npc ? npc.voicePitch : 1;
            sources[3].PlayOneShot(script.voices[id]);
            nextBlip = id == 4 || elapsed - lineStart > Mathf.Min(.76f,line.text.Length*.024f)
                ? -1 : elapsed+.34f;
        }
    }
}
