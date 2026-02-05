using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using MasterMind.Core.Models;

namespace MasterMind.Core.Engine
{
    public class Game
    {
        private readonly Random _rng = new Random();
        private string _secret;
        private readonly List<MoveRecord> _moves = new List<MoveRecord>();

        public GameConfig Config { get; private set; }

        public DateTime StartTimeUtc { get; private set; }
        public DateTime LastMoveTimeUtc { get; private set; }

        public bool IsFinished { get; private set; }
        public bool IsSurrendered { get; private set; }
        public bool IsWon { get; private set; }

        public Game(GameConfig config)
        {
            StartNewGame(config);
        }

        public void StartNewGame(GameConfig config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));

            Config = config;
            _moves.Clear();

            IsFinished = false;
            IsSurrendered = false;
            IsWon = false;

            StartTimeUtc = DateTime.UtcNow;
            LastMoveTimeUtc = StartTimeUtc;

            _secret = GenerateSecret();
        }

        // Snapshot dla UI (bez sekretu)
        public GameSnapshot GetSnapshot()
        {
            return new GameSnapshot
            {
                Config = Config,
                Moves = _moves.ToList(),
                StartTimeUtc = StartTimeUtc,
                LastMoveTimeUtc = LastMoveTimeUtc,
                IsFinished = IsFinished,
                IsSurrendered = IsSurrendered,
                IsWon = IsWon,
                MovesUsed = _moves.Count,
                MovesRemaining = Math.Max(0, Config.MaxMoves - _moves.Count)
            };
        }

        public GuessResult MakeGuess(string guess)
        {
            if (IsFinished)
                throw new InvalidOperationException("Gra jest zakończona.");

            // Sprawdzenie limitu czasu na wykonanie ruchu
            var now = DateTime.UtcNow;
            if (_moves.Count > 0)
            {
                var seconds = (now - LastMoveTimeUtc).TotalSeconds;
                if (seconds > Config.MoveTimeLimitSeconds)
                {
                    IsFinished = true;
                    IsSurrendered = true;
                    throw new TimeoutException("Przekroczono limit czasu na ruch.");
                }
            }

            // Walidacja strzału (długość i dozwolone znaki)
            if (!Config.IsValidGuess(guess))
                throw new ArgumentException("Niepoprawny kod (długość lub znaki).");

            guess = guess.Trim().ToLowerInvariant();

            // Liczenie Exact i Partial
            int exact, partial;
            Evaluate(guess, _secret, out exact, out partial);

            // Zapis ruchu do historii
            _moves.Add(new MoveRecord(_moves.Count + 1, guess, exact, partial, now));
            LastMoveTimeUtc = now;

            // Warunki zakończenia gry
            if (exact == Config.CodeLength)
            {
                IsFinished = true;
                IsWon = true;
            }
            else if (_moves.Count >= Config.MaxMoves)
            {
                IsFinished = true;
            }

            return new GuessResult(exact, partial);
        }

        public void Surrender()
        {
            if (IsFinished) return;
            IsFinished = true;
            IsSurrendered = true;
        }

        // Sekret ujawniamy dopiero po zakończeniu / poddaniu
        public string RevealSecret()
        {
            if (!IsFinished)
                throw new InvalidOperationException("Nie można ujawnić sekretu w trakcie gry.");

            return _secret;
        }

        // Zapis gry do pliku JSON
        public void SaveToFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("Ścieżka zapisu jest pusta.");

            var save = new GameSaveDto
            {
                AllowedSymbols = Config.AllowedSymbols,
                CodeLength = Config.CodeLength,
                MaxMoves = Config.MaxMoves,
                MoveTimeLimitSeconds = Config.MoveTimeLimitSeconds,

                Secret = _secret,

                StartTimeUtc = StartTimeUtc,
                LastMoveTimeUtc = LastMoveTimeUtc,

                IsFinished = IsFinished,
                IsSurrendered = IsSurrendered,
                IsWon = IsWon,

                Moves = _moves.Select(m => new MoveDto
                {
                    MoveNumber = m.MoveNumber,
                    Guess = m.Guess,
                    Exact = m.Exact,
                    Partial = m.Partial,
                    TimestampUtc = m.TimestampUtc
                }).ToList()
            };

            var serializer = new JavaScriptSerializer();
            string json = serializer.Serialize(save);
            File.WriteAllText(filePath, json);
        }

        // Wczytanie gry z pliku JSON
        public static Game LoadFromFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("Ścieżka pliku jest pusta.");

            if (!File.Exists(filePath))
                throw new FileNotFoundException("Nie znaleziono pliku zapisu.", filePath);

            string json = File.ReadAllText(filePath);

            var serializer = new JavaScriptSerializer();
            var save = serializer.Deserialize<GameSaveDto>(json);

            if (save == null)
                throw new InvalidOperationException("Nie udało się wczytać pliku zapisu (pusty/niepoprawny JSON).");

            var cfg = new GameConfig(save.AllowedSymbols, save.CodeLength, save.MaxMoves, save.MoveTimeLimitSeconds);
            var game = new Game(cfg);

            // Odtworzenie stanu gry z pliku
            game._secret = save.Secret ?? "";
            game._moves.Clear();

            if (save.Moves != null)
            {
                foreach (var m in save.Moves)
                {
                    game._moves.Add(new MoveRecord(m.MoveNumber, m.Guess, m.Exact, m.Partial, m.TimestampUtc));
                }
            }

            game.StartTimeUtc = save.StartTimeUtc;
            game.LastMoveTimeUtc = save.LastMoveTimeUtc;

            game.IsFinished = save.IsFinished;
            game.IsSurrendered = save.IsSurrendered;
            game.IsWon = save.IsWon;

            return game;
        }

        // Losowanie sekretu na start gry
        private string GenerateSecret()
        {
            var chars = new char[Config.CodeLength];
            for (int i = 0; i < Config.CodeLength; i++)
            {
                int idx = _rng.Next(0, Config.AllowedSymbols.Length);
                chars[i] = Config.AllowedSymbols[idx];
            }
            return new string(chars);
        }

        // Liczenie Exact i Partial (MasterMind)
        private static void Evaluate(string guess, string secret, out int exact, out int partial)
        {
            exact = 0;
            partial = 0;

            var guessRest = new List<char>();
            var secretRest = new List<char>();

            // Exact: trafiony kolor i pozycja
            for (int i = 0; i < guess.Length; i++)
            {
                if (guess[i] == secret[i]) exact++;
                else
                {
                    guessRest.Add(guess[i]);
                    secretRest.Add(secret[i]);
                }
            }

            // Partial: trafiony kolor, ale zła pozycja
            var counts = new Dictionary<char, int>();
            foreach (var ch in secretRest)
            {
                if (!counts.ContainsKey(ch)) counts[ch] = 0;
                counts[ch]++;
            }

            foreach (var ch in guessRest)
            {
                int c;
                if (counts.TryGetValue(ch, out c) && c > 0)
                {
                    partial++;
                    counts[ch] = c - 1;
                }
            }
        }

        // DTO do zapisu w JSON (żeby nie mieszać w Twoich modelach)
        private class GameSaveDto
        {
            public string AllowedSymbols { get; set; }
            public int CodeLength { get; set; }
            public int MaxMoves { get; set; }
            public int MoveTimeLimitSeconds { get; set; }

            public string Secret { get; set; }

            public DateTime StartTimeUtc { get; set; }
            public DateTime LastMoveTimeUtc { get; set; }

            public bool IsFinished { get; set; }
            public bool IsSurrendered { get; set; }
            public bool IsWon { get; set; }

            public List<MoveDto> Moves { get; set; }
        }

        private class MoveDto
        {
            public int MoveNumber { get; set; }
            public string Guess { get; set; }
            public int Exact { get; set; }
            public int Partial { get; set; }
            public DateTime TimestampUtc { get; set; }
        }
    }
}
