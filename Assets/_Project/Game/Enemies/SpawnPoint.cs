using UnityEngine;

namespace LastStand.Game
{
    /// <summary>
    /// A spawn point outside a doorway. Enemies walk to <see cref="entry"/> (just inside the doorway)
    /// before chasing the player directly, so the M1 direct chase does not pin them against outer walls.
    /// </summary>
    public sealed class SpawnPoint : MonoBehaviour
    {
        public Transform entry;

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, 0.4f);
            if (entry != null)
            {
                Gizmos.DrawLine(transform.position, entry.position);
                Gizmos.DrawWireSphere(entry.position, 0.2f);
            }
        }
    }
}
