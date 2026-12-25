using System;
using UnityEngine;

namespace Briefings
{
    [CreateAssetMenu(menuName = "Wiss/Tutorial")]
    public sealed class BriefingContent : ScriptableObject
    {
        public enum Kind { Look, Try, Ready }

        [Serializable]
        public struct Step
        {
            public Kind kind;
            public string target;
            [TextArea(1, 3)] public string prompt;
            public string tapOnlyPrompt;
        }

        public string gameId;
        public Step[] steps;
        string SeenKey => "tutorial_seen_" + gameId;
        public bool Seen => PlayerPrefs.GetInt(SeenKey) == 1;

        public void MarkStarted()
        {
            PlayerPrefs.SetInt(SeenKey, 1);
            PlayerPrefs.Save();
        }
    }
}
