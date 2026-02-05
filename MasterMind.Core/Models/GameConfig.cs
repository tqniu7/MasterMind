using System;
using System.Linq;

namespace MasterMind.Core.Models
{
    public class GameConfig
    {
        public string AllowedSymbols { get; }
        public int CodeLength { get; }
        public int MaxMoves { get; }
        public int MoveTimeLimitSeconds { get; }

        public GameConfig(string allowedSymbols, int codeLength, int maxMoves, int moveTimeLimitSeconds)
        {
            if (string.IsNullOrWhiteSpace(allowedSymbols))
                throw new ArgumentException("AllowedSymbols nie może być puste.");

            allowedSymbols = allowedSymbols.Trim().ToLowerInvariant();

            if (allowedSymbols.Distinct().Count() != allowedSymbols.Length)
                throw new ArgumentException("AllowedSymbols musi mieć unikalne znaki.");

            if (codeLength <= 0) throw new ArgumentException("CodeLength musi być > 0.");
            if (maxMoves <= 0) throw new ArgumentException("MaxMoves musi być > 0.");
            if (moveTimeLimitSeconds <= 0) throw new ArgumentException("MoveTimeLimitSeconds musi być > 0.");

            AllowedSymbols = allowedSymbols;
            CodeLength = codeLength;
            MaxMoves = maxMoves;
            MoveTimeLimitSeconds = moveTimeLimitSeconds;
        }

        public bool IsValidGuess(string guess)
        {
            if (string.IsNullOrWhiteSpace(guess)) return false;

            guess = guess.Trim().ToLowerInvariant();
            if (guess.Length != CodeLength) return false;

            foreach (char ch in guess)
                if (!AllowedSymbols.Contains(ch)) return false;

            return true;
        }
    }
}
