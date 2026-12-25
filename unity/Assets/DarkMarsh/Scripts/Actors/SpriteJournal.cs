using System.Collections.Generic;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>What this hunter has seen across runs in one session. Tells and outcomes, never a kind's name.</summary>
    public sealed class SpriteJournal
    {
        public static readonly SpriteJournal Session = new SpriteJournal();

        struct Sight
        {
            public SoulTells Tells;
            public SoulKind Came;
        }

        readonly List<Sight> seen = new List<Sight>();

        static readonly string[] Rising =
        {
            "The candles were steady. It climbed and was gone.",
            "The vents were quiet. A column of light stood over the marsh.",
            "The mask hung straight. The machines looked up, and their lights went out.",
            "The flames barely moved. It rose, and the way went quiet.",
            "The vents kept a slow count. It left in light.",
            "The candles held still. One hit closed while it climbed.",
            "The mask did not lean. The small machines turned to watch it.",
            "The flames were even. It went up, and nothing followed.",
            "The vents were thin. The hunter walked past while they stared.",
            "The candles burned low and calm. It climbed until it was gone.",
            "The mask sat true. Light took it, and the marsh held still.",
            "The flames did not jump. It rose, and the hunter stood easier."
        };

        static readonly string[] Spiteful =
        {
            "The candles jumped. It came for the hand that opened it.",
            "The vents were ragged. It darted, and the hunter paid a hit.",
            "The mask hung to one side. It rushed, then burned itself out.",
            "The flames guttered. It would not leave the hunter alone.",
            "The vents puffed hard. Other machines turned toward the noise.",
            "The candles would not sit still. It struck, then reeled.",
            "The mask leaned. Deep water was the only place it would not go.",
            "The flames were wild. One full draw made it reel.",
            "The vents were uneven. Two full draws put it out.",
            "The candles flared. It could not follow a hunter under water.",
            "The mask hung crooked. It burned out in the open marsh.",
            "The flames shook. It hated the open cage, and it showed."
        };

        static readonly string[] Blank =
        {
            "The candles were still. It went back to work.",
            "The vents kept time. It drifted to an empty cage and climbed in.",
            "The mask hung straight. The broken machine stood up again.",
            "The flames did not move. It ignored the hunter and walked a line.",
            "The vents were even. With no cage left, it followed at a walk.",
            "The candles were dead still. One full draw put it out.",
            "The mask did not lean. It never tired, and it never hurried.",
            "The flames were cold. A raised machine walked faster than before.",
            "The vents clicked like a clock. Each cage took it only once.",
            "The candles showed no life. Touching it cost a hit.",
            "The mask sat true. It made no sound as it came on.",
            "The flames stayed flat. It went back to the nearest empty cage."
        };

        public void Record(SoulTells tells, SoulKind came) => seen.Add(new Sight { Tells = tells, Came = came });

        /// <summary>At most one short line after a run. Null if nothing was seen.</summary>
        public string AfterRun()
        {
            if (seen.Count == 0) return null;
            Sight last = seen[seen.Count - 1];
            string[] lines = last.Came == SoulKind.Rising ? Rising : last.Came == SoulKind.Spiteful ? Spiteful : Blank;
            int pick = Mathf.Abs((int)(last.Tells.Flicker * 97f + last.Tells.VentRate * 53f + last.Tells.MaskTilt * 13f + seen.Count * 7f)) % lines.Length;
            return lines[pick];
        }
    }
}
