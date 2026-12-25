using UnityEngine;

namespace DarkMarsh
{
    /// <summary>What the machines sound like: every one is heard from where it stands, before it is seen.</summary>
    public sealed class Haunting
    {
        public Haunting(Transform world, Transform listener) { }

        public void Tick(float dt, Story story, Vector3 hunter, float insideFogEdge) { }
    }
}
