using Unity.Cinemachine;
using UnityEngine;
namespace MilkMoon
{
    [DefaultExecutionOrder(-100)]
    public class VillageMoonBridge:MonoBehaviour
    {
        public MilkMoonAssets assets;
        public CowInteractable cow;
        InventoryController inventory;
        void OnEnable()=>SaveController.Restored+=Restored;
        void OnDisable(){SaveController.Restored-=Restored;if(inventory!=null)inventory.Changed-=Deliver;}
        void Restored(SaveController saver)
        {
            if(saver.gameObject.scene!=gameObject.scene)return;
            MilkMoonSession.Preview=false;MilkMoonRewards.Recover(assets);
            inventory=FindAnyObjectByType<InventoryController>();if(inventory!=null){inventory.Changed-=Deliver;inventory.Changed+=Deliver;}
            var data=MilkMoonRewards.Data;
            if(data.returnPending&&data.returnScene==gameObject.scene.name)
            {
                var player=GameObject.FindGameObjectWithTag("Player");Vector3 pos=SaveFileStore.Finite(data.returnPoint)?data.returnPoint:cow.returnAnchor.position;
                if(player!=null)
                {
                    player.transform.position=pos;if(player.TryGetComponent<Rigidbody2D>(out var body)){body.position=pos;body.linearVelocity=Vector2.zero;}
                    var confiner=FindAnyObjectByType<CinemachineConfiner2D>();
                    if(confiner!=null)foreach(var boundary in FindObjectsByType<PolygonCollider2D>())if(boundary.OverlapPoint(pos)){confiner.BoundingShape2D=boundary;break;}
                }
                data.returnPending=false;saver.Capture();MilkMoonRewards.Save();
            }
            Deliver();
            var request = MilkMoonSession.ReturnToFeed;
            if (request != null && request.village == gameObject.scene.name)
            {
                MilkMoonSession.ReturnToFeed = null;
                if (cow && DayNight.WorldClock.IsNight && !DayNight.WorldClock.Used) cow.RestoreFeed(inventory, request);
            }
            string notice=MilkMoonSession.ReturnNotice;
            MilkMoonSession.ReturnNotice=null;
            if(notice==null&&MilkMoonRewards.PendingCount>0)notice="Your milk is safe. Make a little room in your bag.";
            if(notice!=null&&ItemPickupUIController.instance!=null)ItemPickupUIController.instance.ShowPopup(notice,null);
        }
        void Deliver()=>MilkMoonRewards.Deliver(inventory,assets);
    }
    public static class MoonRecovery
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Recover()
        {
            string current=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if(Application.isEditor&&current=="MilkMoon"&&MilkMoonSession.runId==null){MilkMoonSession.Preview=true;return;}
            var assets=MilkMoonAssets.Load();if(assets==null)return;
            MilkMoonRewards.Recover(assets);
            var result=MilkMoonRewards.Unacknowledged();
            string target=result!=null?"MilkMoon":MilkMoonRewards.Data.returnPending?MilkMoonRewards.Data.returnScene:null;
            if(target==null||current==target)return;
            var loader=Object.FindAnyObjectByType<LevelLoader>();
            if(loader!=null)loader.LoadScene(target);
        }
    }
}
