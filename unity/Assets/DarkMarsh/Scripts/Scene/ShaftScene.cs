using UnityEngine;

namespace DarkMarsh
{
    /// <summary>Builds the Shaft when Play starts and runs its camera, hunter, events, light and sound.</summary>
    public sealed class ShaftScene : MonoBehaviour
    {
        void Awake()
        {
            new GameObject("The Shaft");
        }
    }
}
