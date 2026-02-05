using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Win32;
using MasterMind.Core.Engine;
using MasterMind.Core.Models;

namespace MasterMind.Wpf
{
    public partial class MainWindow : Window
    {
        private Game _game = null;
        private DispatcherTimer _timer = null;
        private int _secondsLeft;

        private readonly Random _rng = new Random();

        public MainWindow()
        {
            InitializeComponent();
            InitTimer();
            StartNewGameFromUi();
        }

        // TIMER

        private void InitTimer()
        {
            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += Timer_Tick;
        }

        private void ResetMoveTimer()
        {
            var snap = _game.GetSnapshot();
            _secondsLeft = snap.Config.MoveTimeLimitSeconds;
            UpdateTimerLabel();
            _timer.Start();
        }

        private void StopTimer()
        {
            _timer.Stop();
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (_game == null) return;

            var snap = _game.GetSnapshot();
            if (snap.IsFinished)
            {
                StopTimer();
                return;
            }

            _secondsLeft--;
            if (_secondsLeft < 0) _secondsLeft = 0;
            UpdateTimerLabel();

            if (_secondsLeft == 0)
            {
                // Auto zakończenie ruchu
                _game.Surrender();
                RefreshUi();
                StopTimer();

                try
                {
                    string secret = _game.RevealSecret();
                    MessageBox.Show("Czas minął. Gra przerwana.\nSekret: " + secret, "Koniec gry");
                }
                catch { }
            }
        }

        private void UpdateTimerLabel()
        {
            LblTimer.Text = _secondsLeft + " s";
        }

        // BUTTONS

        private void BtnNewGame_Click(object sender, RoutedEventArgs e)
        {
            StartNewGameFromUi();
        }

        private void BtnGuess_Click(object sender, RoutedEventArgs e)
        {
            if (_game == null) return;

            try
            {
                string guess = (TxtGuess.Text ?? "").Trim().ToLowerInvariant();
                TxtGuess.Text = guess;

                _game.MakeGuess(guess);

                TxtGuess.Clear();
                RefreshUi();

                var snap = _game.GetSnapshot();
                if (snap.IsFinished)
                {
                    StopTimer();
                    ShowEndMessage();
                }
                else
                {
                    ResetMoveTimer();
                    TxtGuess.Focus();
                }
            }
            catch (TimeoutException ex)
            {
                RefreshUi();
                StopTimer();
                MessageBox.Show(ex.Message, "Limit czasu");
                TryShowSecretAfterFinish();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Błąd");
                TxtGuess.Focus();
            }
        }

        private void BtnSurrender_Click(object sender, RoutedEventArgs e)
        {
            if (_game == null) return;

            _game.Surrender();
            RefreshUi();
            StopTimer();

            ShowEndMessage();
        }

        private void BtnComputer_Click(object sender, RoutedEventArgs e)
        {
            if (_game == null) return;

            var snap = _game.GetSnapshot();
            if (snap.IsFinished) return;

            // Prosty bonus: komputer strzela losowo poprawnym kodem
            string guess = RandomGuess(snap.Config);

            TxtGuess.Text = guess;
            BtnGuess_Click(sender, e);
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (_game == null) return;

            var dlg = new SaveFileDialog
            {
                Filter = "MasterMind save (*.json)|*.json",
                FileName = "mastermind_save.json"
            };

            if (dlg.ShowDialog() == true)
            {
                try
                {
                    _game.SaveToFile(dlg.FileName);
                    MessageBox.Show("Zapisano grę:\n" + dlg.FileName, "Zapis");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Błąd zapisu");
                }
            }
        }

        private void BtnLoad_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Filter = "MasterMind save (*.json)|*.json"
            };

            if (dlg.ShowDialog() == true)
            {
                try
                {
                    _game = Game.LoadFromFile(dlg.FileName);
                    RefreshUi();

                    var snap = _game.GetSnapshot();
                    if (snap.IsFinished)
                        StopTimer();
                    else
                        ResetMoveTimer();

                    MessageBox.Show("Wczytano grę:\n" + dlg.FileName, "Wczytanie");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Błąd wczytania");
                }
            }
        }

        private void TxtGuess_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && BtnGuess.IsEnabled)
            {
                BtnGuess_Click(sender, e);
            }
        }

        // GAME START / UI

        private void StartNewGameFromUi()
        {
            try
            {
                string symbols = (TxtSymbols.Text ?? "rygbmc").Trim().ToLowerInvariant();
                int len = ParseInt(TxtLen.Text, 4);
                int maxMoves = ParseInt(TxtMaxMoves.Text, 10);
                int time = ParseInt(TxtTime.Text, 60);

                var cfg = new GameConfig(symbols, len, maxMoves, time);

                _game = new Game(cfg);

                TxtGuess.Clear();
                RefreshUi();

                ResetMoveTimer();

                LblStatus.Text = "Nowa gra. Symbole: " + cfg.AllowedSymbols +
                                 ", długość: " + cfg.CodeLength +
                                 ", próby: " + cfg.MaxMoves +
                                 ", limit: " + cfg.MoveTimeLimitSeconds + "s";

                TxtGuess.Focus();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Błąd parametrów");
            }
        }

        private void RefreshUi()
        {
            if (_game == null) return;

            var snap = _game.GetSnapshot();

            DgMoves.ItemsSource = null;
            DgMoves.ItemsSource = snap.Moves.ToList();

            if (!snap.IsFinished)
            {
                LblStatus.Text = "Ruch: " + snap.MovesUsed + "/" + snap.Config.MaxMoves +
                                 " | Pozostało: " + snap.MovesRemaining +
                                 " | Limit: " + snap.Config.MoveTimeLimitSeconds + "s" +
                                 " | Symbole: " + snap.Config.AllowedSymbols;

                BtnGuess.IsEnabled = true;
                BtnSurrender.IsEnabled = true;
                BtnComputer.IsEnabled = true;

                TxtGuess.IsEnabled = true;
                BtnSave.IsEnabled = true;
            }
            else
            {
                string end = snap.IsWon ? "WYGRANA" : (snap.IsSurrendered ? "PRZERWANE" : "PRZEGRANA");
                LblStatus.Text = "Koniec gry: " + end + ". Ruchy: " + snap.MovesUsed + "/" + snap.Config.MaxMoves;

                BtnGuess.IsEnabled = false;
                BtnSurrender.IsEnabled = false;
                BtnComputer.IsEnabled = false;

                TxtGuess.IsEnabled = false;

                // Zapis dalej wolno
                BtnSave.IsEnabled = true;
            }

            // Timer label (gdyby ktoś wczytał grę bez odpalenia timera)
            if (_secondsLeft <= 0 && !snap.IsFinished)
            {
                _secondsLeft = snap.Config.MoveTimeLimitSeconds;
                UpdateTimerLabel();
            }
        }

        private void ShowEndMessage()
        {
            try
            {
                var snap = _game.GetSnapshot();
                string secret = _game.RevealSecret();

                if (snap.IsWon)
                    MessageBox.Show("Wygrałeś!\nSekret: " + secret, "Koniec gry");
                else if (snap.IsSurrendered)
                    MessageBox.Show("Gra przerwana.\nSekret: " + secret, "Koniec gry");
                else
                    MessageBox.Show("Koniec prób.\nSekret: " + secret, "Koniec gry");
            }
            catch { }
        }

        private void TryShowSecretAfterFinish()
        {
            try
            {
                var snap = _game.GetSnapshot();
                if (snap.IsFinished)
                {
                    string secret = _game.RevealSecret();
                    MessageBox.Show("Koniec gry.\nSekret: " + secret, "Koniec gry");
                }
            }
            catch { }
        }
       
        // HELPERS
        
        private static int ParseInt(string text, int fallback)
        {
            int v;
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out v))
                return v;
            return fallback;
        }

        private string RandomGuess(GameConfig cfg)
        {
            char[] arr = new char[cfg.CodeLength];
            for (int i = 0; i < cfg.CodeLength; i++)
            {
                int idx = _rng.Next(0, cfg.AllowedSymbols.Length);
                arr[i] = cfg.AllowedSymbols[idx];
            }
            return new string(arr);
        }
    }
}
