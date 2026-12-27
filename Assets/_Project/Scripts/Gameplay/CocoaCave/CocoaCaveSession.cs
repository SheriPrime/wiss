using System;
using UnityEngine;

namespace CocoaCave
{
    public enum ForagerCocoaQuest { NotStarted, Active, Complete }

    [Serializable]
    public class CocoaSaveData
    {
        public ForagerCocoaQuest quest;
        public int pods, motes, pending, visits;
        public bool hesitated, singleVisit, warmerHints, nudge;
        public string returnScene = "EnterLobby";
        public int Count { get { int n = 0; for (int bits = pods & 1023; bits != 0; bits &= bits - 1) n++; return n; } }
    }

    public static class CocoaCaveSession
    {
        public const int Pod = 6, Chocolate = 7, Goal = 10, Reward = 2;
        public static CocoaSaveData Data => GameSession.Data.cocoaCave ??= new CocoaSaveData();
        // Transient dialogue and travel state never enters the save.
        internal sealed class Invitation
        {
            public string village, message;
            public bool raw, flip, rejected;
            public Vector3 portrait;
            public bool Help => message != null;
        }
        internal static Invitation Incoming, Returning;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Incoming = Returning = null;

        internal static bool Enter(LevelLoader loader, ForagerInteractable npc, string message = null)
        {
            if (!loader || GameplayState.Transitioning || Data.quest == ForagerCocoaQuest.NotStarted) return false;
            Incoming = new Invitation {
                village = loader.gameObject.scene.name, raw = npc.returnRawPods, message = message,
                flip = npc.face.flipX, portrait = npc.panel.portrait.rectTransform.localScale
            };
            MilkMoon.MilkMoonRewards.SyncInventory(UnityEngine.Object.FindAnyObjectByType<InventoryController>());
            loader.LoadScene("CocoaCave");
            if (GameplayState.Transitioning) return true;
            Incoming = null;
            return false;
        }

        internal static bool BeginVisit(Invitation request)
        {
            if (request.Help || Data.quest == ForagerCocoaQuest.NotStarted) return false;
            string previousScene = Data.returnScene;
            bool hesitated = Data.hesitated;
            Data.returnScene = request.village;
            Data.hesitated = true;
            Data.visits++;
            if (GameSession.Save()) return true;
            Data.visits--;
            Data.hesitated = hesitated;
            Data.returnScene = previousScene;
            return false;
        }

        public static void StowPending(InventoryController bag)
        {
            // Older saves could bake a collected pod before the trade. Count each pickup once,
            // including any pods already waiting for room in the bag.
            if (Data.quest == ForagerCocoaQuest.Active)
                Data.pending = Math.Max(Data.pending, Data.Count - bag.Model.Count(Pod));
            if (Data.pending <= 0 || !bag.AddItem(Pod, Data.pending)) return;
            Data.pending = 0;
            MilkMoon.MilkMoonRewards.SyncInventory(bag);
            GameSession.Save();
        }

        public static bool Trade(InventoryController bag, bool raw)
        {
            if (Data.quest != ForagerCocoaQuest.Active || Data.Count != Goal) return false;
            var model = new InventoryModel(bag.slotCount);
            model.Restore(bag.GetInventoryItems(), MilkMoon.MilkMoonAssets.Load().StackLimit);
            if (!model.TryRemoveItem(Pod, Goal) || !model.TryAdd(raw ? Pod : Chocolate, Reward, 99)) return false;
            bag.SetInventoryItems(model.Snapshot());
            Data.quest = ForagerCocoaQuest.Complete;
            SaveController.SaveBeforeTravel();
            return true;
        }
    }

    public sealed class CocoaPodTracker
    {
        public event Action<int,int> OnPodCollected;
        readonly MilkMoon.MilkMoonAssets catalog = MilkMoon.MilkMoonAssets.Load();
        public bool Collect(int index)
        {
            var data = CocoaCaveSession.Data;
            if (data.quest != ForagerCocoaQuest.Active || (data.pods & (1 << index)) != 0) return false;
            var bag = new InventoryModel(MilkMoon.MilkMoonRewards.Data.inventoryCapacity);
            bag.Restore(GameSession.Data.inventoryItems, catalog.StackLimit);
            if (bag.TryAdd(CocoaCaveSession.Pod, 1, 99)) GameSession.Data.inventoryItems = bag.Snapshot();
            else data.pending++;
            data.pods |= 1 << index;
            if (data.Count == CocoaCaveSession.Goal) data.singleVisit = data.visits == 1;
            GameSession.Save();
            OnPodCollected?.Invoke(data.Count, CocoaCaveSession.Goal);
            return true;
        }
    }
}
