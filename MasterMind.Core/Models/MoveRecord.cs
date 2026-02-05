using System;

namespace MasterMind.Core.Models
{
    public class MoveRecord
    {
        public int MoveNumber { get; }
        public string Guess { get; }
        public int Exact { get; }
        public int Partial { get; }
        public DateTime TimestampUtc { get; }

        public MoveRecord(int moveNumber, string guess, int exact, int partial, DateTime timestampUtc)
        {
            MoveNumber = moveNumber;
            Guess = guess;
            Exact = exact;
            Partial = partial;
            TimestampUtc = timestampUtc;
        }
    }
}
