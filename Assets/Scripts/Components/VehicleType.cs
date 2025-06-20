using UnityEngine;

namespace Simulator
{
    public enum VehicleCategory
    {
        Ground,
        Air
    }

    public class VehicleType : MonoBehaviour
    {
        [Tooltip("Select the type of vehicle")]
        public VehicleCategory Category;
    }
}