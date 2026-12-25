using UnityEngine;
using MilkMoon;

namespace SunriseNest
{
    public sealed class HenInteractable : NPC
    {
        public SunriseLibrary library;
        public ModalPanel panel;
        InventoryController bag;
        SunriseSave Data=>GameSession.Data.sunrise;
        public override string GetInteractPrompt()=>"E  Talk to the hen";
        void OnEnable()=>SaveController.Restored+=Restore;
        void OnDisable()
        {
            SaveController.Restored-=Restore;
            if(bag)bag.Changed-=Deliver;
        }
        void Restore(SaveController saver)
        {
            if(saver.gameObject.scene!=gameObject.scene||!library||!library.shared)return;
            if(bag)bag.Changed-=Deliver;
            bag=FindAnyObjectByType<InventoryController>();
            if(!bag)return;
            bag.Changed+=Deliver;
            Deliver();
            var request=SunriseSession.returning;
            SunriseSession.returning=null;
            if(request!=null)
            {
                Offer();
                if(panel.IsOpen && SunriseSession.Available)
                    panel.Select(request.help ? (SunriseSession.Resting?1:2) : 0);
            }
            if(Data.pending>0)ItemPickupUIController.instance?.ShowPopup("Your eggs are safe. Make a little room in your bag.",library.Egg.Icon);
        }
        void Deliver()
        {
            if(Data.pending==0)return;
            var egg=library.Egg;
            int n=Data.Deliver(bag,egg);
            if(n==0)return;
            GameSession.Save();
            ItemPickupUIController.instance?.ShowPopup("Egg x "+n,egg.Icon);
        }
        void Notice(string message)
        {
            panel.Show("A CHILLY NEST",message,1,panel.Close);
            panel.Row(0,"Back",panel.Close);
        }
        public override void Interact()
        {
            if(GameplayState.WorldInputBlocked)return;
            Offer();
        }
        void Offer()
        {
            if(!SunriseSession.Available)
            {
                Notice("She is roosting. Come back in the morning.");
                return;
            }
            Show();
        }
        void Show()
        {
            if(SunriseSession.Resting)
            {
                panel.Show("A SNUG NEST","She is snug in the warm straw. Come back a little later.",3,panel.Close);
                panel.Row(0,"Practice anyway",StartVisit);
                panel.Row(1,"How to play",()=>Visit(true));
                panel.Row(2,"Back",panel.Close);
                return;
            }
            panel.Show("A CHILLY NEST",Data.introduced?"Ready for some sunshine?":"She is too tired to warm all her eggs. Help her catch the morning sun?",4,panel.Close);
            panel.Row(0,"Help the hen",StartVisit);
            panel.Row(1,"Settings",()=>SunriseSettings.Show(panel,Show));
            panel.Row(2,"How to play",()=>Visit(true));
            panel.Row(3,"Back",panel.Close);
        }
        public void StartVisit()=>Visit(false);
        void Visit(bool help)
        {
            if(GameplayState.Transitioning||SunriseSession.invitation!=null)return;
            if(!SunriseSession.Available){panel.Close();Interact();return;}
            if(!library||!library.Ready||!library.briefing||!levelLoader||!Application.CanStreamedLevelBeLoaded("SunriseNest"))
            {
                Notice("Her coop is not ready just yet.");
                return;
            }
            SunriseSession.invitation=new NestInvitation(help);
            panel.Close();
            levelLoader.LoadScene("SunriseNest");
            if(!GameplayState.Transitioning)
            {
                SunriseSession.invitation=null;
                Show();
            }
        }
    }
}
