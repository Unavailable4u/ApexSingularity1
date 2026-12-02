using UnityEngine;

namespace ApexSingularity.Combat
{
    /// <summary>
    /// Counts the punches that have landed on the thief (T-105).
    /// The story punches count too: two story punches plus the player's first = 3 landed.
    /// The number is NOT shown on screen. The director still needs it to know when the thief dies,
    /// and the messenger is the one who tells the player how many more punches are too many.
    /// </summary>
    [DisallowMultipleComponent]
    public class PunchCounter : MonoBehaviour
    {
        public int Landed { get; private set; }

        public void Register()
        {
            Landed++;
        }

        public void ResetCount()
        {
            Landed = 0;
        }
    }
}
