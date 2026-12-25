using UnityEngine;
using static CocoaCave.CocoaCaveSession;

namespace CocoaCave
{
    public class CaveEntrance : MonoBehaviour, IInteractable
    {
        public ForagerInteractable forager;
        public LevelLoader loader;
        bool originalFlip, speaking;
        Vector3 portraitScale;
        public string GetInteractPrompt() => Data.quest == ForagerCocoaQuest.NotStarted ? "E  Lantern" : "E  Enter";
        public void Interact()
        {
            if (GameplayState.WorldInputBlocked) return;
            var panel = forager.panel;
            if (Data.quest == ForagerCocoaQuest.NotStarted)
            {
                panel.Show("A LITTLE LANTERN", "The forager left his lantern here. Perhaps he'd like some company.", 1, panel.Close);
                panel.Row(0,"Back",panel.Close);
                return;
            }
            if (Data.hesitated) { GoInside(); return; }
            originalFlip = forager.face.flipX;
            portraitScale = panel.portrait.rectTransform.localScale;
            speaking = true;
            forager.face.flipX = true;
            panel.portrait.rectTransform.localScale = new Vector3(-1,1,1);
            panel.Show("THE FORAGER", "Oh... just a moment. My paws are trembling again.", 1, Cancel, true);
            panel.Row(0,"Take a breath", () => {
                panel.portrait.rectTransform.localScale = portraitScale;
                panel.Show("THE FORAGER", "This is as far as I can go. Take my fireflies. They'll keep you company.", 1, Cancel, true);
                panel.Row(0,"Go inside", GoInside);
            });
        }
        void GoInside()
        {
            if (speaking) Cancel();
            if (!Enter(loader, forager)) ForagerInteractable.Unavailable();
        }
        void OnDisable() { if (speaking && forager && forager.panel) Cancel(); }
        void Cancel()
        {
            speaking = false;
            forager.face.flipX = originalFlip;
            forager.panel.portrait.rectTransform.localScale = portraitScale;
            forager.panel.Close();
        }
    }
}
