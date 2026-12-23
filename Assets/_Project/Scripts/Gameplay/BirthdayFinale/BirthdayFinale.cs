using UnityEngine;
using UnityEngine.SceneManagement;

namespace BirthdayFinale
{
    public static class BirthdayFinale
    {
        public static bool Preview
        {
            get
            {
#if UNITY_EDITOR
                return UnityEditor.SessionState.GetBool("Wiss.FinalePreview", false);
#else
                return false;
#endif
            }
        }

        static InventorySaveData Cake(SaveData data) =>
            data.inventoryItems.Find(item => item != null && item.itemID == 9 && item.quantity > 0);

        public static bool Pending => !GameSession.Data.birthdayFinaleSeen && Cake(GameSession.Data) != null;

        public static bool TryBegin()
        {
            if (SceneManager.GetActiveScene().name != "home" || GameplayState.WorldInputBlocked ||
                (!Preview && !Pending)) return false;
            var director = Object.FindAnyObjectByType<FinaleDirector>();
            if (!director || director.Playing) return false;
            director.Begin();
            return true;
        }

        // Update just the saved stack so unrelated slots and overflow records survive unchanged.
        public static void Apply(SaveData data)
        {
            if (data.birthdayFinaleSeen) return;
            var cake = Cake(data);
            if (cake != null && --cake.quantity == 0) data.inventoryItems.Remove(cake);
            data.birthdayFinaleSeen = true;
        }

        internal static bool Complete()
        {
            var data = GameSession.Data;
            if (Preview || data.birthdayFinaleSeen) return true;
            var cake = Cake(data);
            int index = data.inventoryItems.IndexOf(cake);
            Apply(data);
            if (SaveController.SaveBeforeTravel()) return true;
            data.birthdayFinaleSeen = false;
            if (cake != null && ++cake.quantity == 1) data.inventoryItems.Insert(index, cake);
            return false;
        }
    }
}
