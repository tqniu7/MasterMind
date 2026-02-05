using System;
using System.Collections.Generic;

namespace MasterMind.Core.Models
{
    public class GameSnapshot
    {
        public GameConfig Config { get; set; }
        public IList<MoveRecord> Moves { get; set; }

        public DateTime StartTimeUtc { get; set; }
        public DateTime LastMoveTimeUtc { get; set; }

        public bool IsFinished { get; set; }
        public bool IsSurrendered { get; set; }
        public bool IsWon { get; set; }

        public int MovesUsed { get; set; }
        public int MovesRemaining { get; set; }
    }
}
