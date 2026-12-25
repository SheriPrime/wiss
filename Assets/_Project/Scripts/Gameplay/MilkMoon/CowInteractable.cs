using UnityEngine;
namespace MilkMoon
{
    public class CowInteractable:MonoBehaviour,IInteractable
    {
        public MilkMoonAssets assets;
        public ModalPanel panel;
        public Transform returnAnchor;
        public LevelLoader loader;
        InventoryController inventory;
        int fed=1;
        public string GetInteractPrompt()=>DayNight.WorldClock.Used ? "E  She is dreaming" : "E  A little lullaby";
        public void Interact()
        {
            if (!isActiveAndEnabled || !DayNight.WorldClock.IsNight || GameplayState.WorldInputBlocked) return;
            if (DayNight.WorldClock.Used)
            {
                panel.Show("SWEET DREAMS", "She is fast asleep. Come back tomorrow night.", 1, panel.Close, true);
                panel.Row(0, "Back", panel.Close);
                return;
            }
            inventory=FindAnyObjectByType<InventoryController>();MilkMoonRewards.SyncInventory(inventory);fed=1;ShowFeed();
        }
        void ShowFeed()
        {
            int count=inventory!=null?inventory.Model.Count(assets.wheatId):0;
            if(count==0)
            {panel.Show("A HUNGRY FRIEND","She is hungry. Bring some ripe wheat.",1,panel.Close,true);panel.Row(0,"Back",panel.Close);return;}
            fed=Mathf.Clamp(fed,1,Mathf.Min(3,count));
            panel.Show("A LITTLE LULLABY","She seems restless. Feed her ripe wheat?",5,panel.Close,true);
            panel.Row(0,"Wheat   <  "+fed+"  >",()=>Change(1),Change);
            panel.Row(1,"Feed and sing",()=>Visit(false));
            panel.Row(2,"Settings",()=>panel.Settings(ShowFeed));
            panel.Row(3,"How to play",()=>Visit(true));
            panel.Row(4,"Back",panel.Close);
            panel.Select(1);
        }

        public void RestoreFeed(InventoryController bag, MoonInvitation request)
        {
            inventory = bag;
            fed = request.wheat;
            ShowFeed();
            panel.Select(request.help ? 3 : 1);
        }

        void Change(int delta)
        {fed=Mathf.Clamp(fed+delta,1,Mathf.Min(3,inventory.Model.Count(assets.wheatId)));panel.Label(0,"Wheat   <  "+fed+"  >");}

        void Visit(bool help)
        {
            if (GameplayState.Transitioning || MilkMoonSession.Invitation != null) return;
            if (!isActiveAndEnabled || !DayNight.WorldClock.IsNight || DayNight.WorldClock.Used)
            {
                panel.Close();
                return;
            }
            if (inventory.Model.Count(assets.wheatId) < fed) { ShowFeed(); return; }
            if (!assets.song || assets.song.Validate() != null || !assets.briefing || !loader ||
                !Application.CanStreamedLevelBeLoaded("MilkMoon"))
            {
                panel.Show("A LITTLE REST","Her meadow is not ready just yet. You keep your wheat.",1,ShowFeed);
                panel.Row(0,"Back",ShowFeed);
                return;
            }
            MilkMoonRewards.SyncInventory(inventory);
            MilkMoonSession.Preview = false;
            MilkMoonSession.Invitation = new MoonInvitation
            {
                wheat = fed, night = DayNight.WorldClock.Data.day, help = help,
                village = gameObject.scene.name, anchor = returnAnchor.position
            };
            panel.Close();
            loader.LoadScene("MilkMoon");
            if (GameplayState.Transitioning) return;
            MilkMoonSession.Invitation = null;
            ShowFeed();
        }
    }
}
