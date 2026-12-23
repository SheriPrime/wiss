using UnityEngine;

namespace BirthdayFinale
{
    public enum Spot { FURNACE, TABLE, CAKE_SPOT, CHAIR_S, CHAIR_W, CHAIR_N, CHAIR_E, COW_SPOT, DOOR, DOORSTEP, SHELF, PHOTO_SPOT }
    public sealed class StageMarkers : MonoBehaviour
    {
        // World approaches are separate from the illustrated set, in frame pixels.
        public Vector2[] frame;
        public Transform[] approaches;
        public Vector2 this[Spot id] => approaches[(int)id].GetChild(0).position;
    }
}
