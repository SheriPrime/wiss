using UnityEngine;
using static CocoaCave.CocoaCaveSession;

namespace CocoaCave
{
    public class ForagerInteractable : MonoBehaviour, IInteractable
    {
        public MilkMoon.ModalPanel panel;
        public bool returnRawPods;
        public SpriteRenderer face;
        InventoryController bag;
        int last;
        static readonly string[] Lines = {
            "Take your time. I'll be right here.",
            "I wonder what you'll hear when the village grows quiet.",
            "Those little lights always make me feel a bit braver."
        };
        public string GetInteractPrompt() => "E  Talk";
        void OnEnable() => SaveController.Restored += Restore;
        void OnDisable()
        {
            SaveController.Restored -= Restore;
            if (bag != null) bag.Changed -= Stow;
        }
        void Restore(SaveController saver)
        {
            if (bag != null) bag.Changed -= Stow;
            bag = FindAnyObjectByType<InventoryController>();
            bag.Changed += Stow;
            var request = Returning;
            if (request == null || request.village != gameObject.scene.name) { Stow(); return; }
            Returning = null;
            face.flipX = request.flip;
            panel.portrait.rectTransform.localScale = request.portrait;
            if (request.Help)
            {
                returnRawPods = request.raw;
                Say(request.message);
                panel.Select(2);
            }
            if (request.rejected) Unavailable();
        }
        void Stow() => StowPending(bag);
        public void Interact()
        {
            if (GameplayState.WorldInputBlocked) return;
            Stow();
            if (Data.quest == ForagerCocoaQuest.NotStarted)
            {
                panel.Show("THE FORAGER", "The cocoa in the old cave is perfect this time of year... but I can't bring myself to go in there. Would you go for me?", 2, panel.Close, true);
                panel.Row(0, "I'll go", Accept);
                panel.Row(1, "Maybe later", panel.Close);
            }
            else if (Data.quest == ForagerCocoaQuest.Complete)
                Say("Thank you again. The whole village smells like cocoa today!");
            else if (Data.pending > 0)
                Say("Your cocoa is safe. Make a little room in your bag when you're ready.");
            else if (Data.Count == Goal)
            {
                if (!Trade(bag, returnRawPods)) { Say("Could you make a little space in your bag?"); return; }
                Say((Data.singleVisit ? "Ten in one trip? You're a wonder! " : "Ten? You found them all! ") +
                    "I only need eight. " + (returnRawPods ? "Keep two pods for yourself." : "I made you two pieces of Chocolate."));
            }
            else
            {
                last = (last + Random.Range(1, Lines.Length)) % Lines.Length;
                Say((Data.Count > 0 ? "You've made a start! " : "") + Lines[last]);
            }
        }
        public void Accept()
        {
            if (Data.quest != ForagerCocoaQuest.NotStarted) return;
            Data.quest = ForagerCocoaQuest.Active;
            SaveController.SaveBeforeTravel();
            Say("Thank you. Could you gather ten pods? I left my lantern by the cave.");
        }
        void Say(string line)
        {
            panel.Show("THE FORAGER", line, 3, panel.Close, true);
            panel.Row(0, "Back", panel.Close);
            panel.Row(1, "Cave settings", Settings);
            panel.Row(2, "How to play", () => {
                var gate = FindAnyObjectByType<CaveEntrance>();
                if (!gate || !Enter(gate.loader, this, line)) { Unavailable(); return; }
                panel.Close();
            });
        }
        internal static void Unavailable() =>
            ItemPickupUIController.instance?.ShowPopup("The cave is unavailable. Please try again.", null);
        public void Settings()
        {
            panel.Show("CAVE SETTINGS", "Choose how the little glints and chimes guide you.", 3, panel.Close);
            panel.Row(0, "Warmer hints   " + (Data.warmerHints ? "On" : "Off"), () => { Data.warmerHints = !Data.warmerHints; GameSession.Save(); Settings(); });
            panel.Row(1, "Extra glint after 45s   " + (Data.nudge ? "On" : "Off"), () => { Data.nudge = !Data.nudge; GameSession.Save(); Settings(); panel.Select(1); });
            panel.Row(2, "Back", panel.Close);
        }
    }
}
