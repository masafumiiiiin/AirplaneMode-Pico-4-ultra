using UnityEngine;

namespace AirplaneMode.Cabin
{
    public enum ServiceKind { Drink, Meal, Rest }

    public sealed class ServiceItemInteract : MonoBehaviour
    {
        public ServiceKind kind;
        public float spawnedAt;

    }
}
