using UnityEngine;

// Marks where a caster holds a hammer: an empty child at the end of its arm, with its forward
// (blue arrow) pointing along the handle. HammerSlamData looks for one on the owner. Found = the
// hammer follows this object and the arm decides the swing. Not found = the skill swings its own arc.
public class HammerGrip : MonoBehaviour
{
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, 0.15f);
        Gizmos.DrawRay(transform.position, transform.forward * 2f);
    }
}
