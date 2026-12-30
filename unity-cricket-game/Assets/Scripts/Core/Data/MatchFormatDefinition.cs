using UnityEngine;

namespace Cricket.Core.Data
{
    /// <summary>
    /// T20/ODI play out fully as a genuine two-innings run-chase (see MatchController). Test here
    /// is a flagged skeleton only: a fixed, capped overs count standing in for genuine multi-day/
    /// session/follow-on/declaration rules, which are not implemented - see the README.
    /// </summary>
    [CreateAssetMenu(fileName = "NewFormat", menuName = "Cricket/Match Format Definition")]
    public class MatchFormatDefinition : ScriptableObject
    {
        public string formatName = "T20";
        [Range(1, 90)] public int oversPerInnings = 20;
        [Range(1, 2)] public int inningsPerSide = 1;
    }
}
