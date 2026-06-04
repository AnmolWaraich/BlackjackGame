using System;
using System.Collections.Generic;
using System.IO;
using System.Media;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Speech.Synthesis;
using BlackjackGame.Blackjack;

namespace BlackjackGame
{
    public partial class MainWindow : Window
    {
        BlackjackEngine? game;
        SpeechSynthesizer speaker = new SpeechSynthesizer();

        int chips = 100;
        int bet = 10;
        bool dealerHidden = true;

        // One MediaPlayer per sound so they don't cut each other off
        private readonly MediaPlayer _cardPlayer = new MediaPlayer();
        private readonly MediaPlayer _winPlayer = new MediaPlayer();
        private readonly MediaPlayer _losePlayer = new MediaPlayer();
        private readonly MediaPlayer _chipPlayer = new MediaPlayer();

        public MainWindow()
        {
            InitializeComponent();
            GenerateSounds();
        }

        // ── Sound generation ────────────────────────────────────────────────────
        // We generate WAV files programmatically so no external assets are needed.

        private static readonly string SoundDir =
            Path.Combine(Path.GetTempPath(), "BlackjackSounds");

        private void GenerateSounds()
        {
            Directory.CreateDirectory(SoundDir);
            WriteWav("card.wav", GenerateCardSlide());
            WriteWav("win.wav", GenerateWin());
            WriteWav("lose.wav", GenerateLose());
            WriteWav("chip.wav", GenerateChipClick());
        }

        // Card slide: short white-noise burst
        private static short[] GenerateCardSlide()
        {
            var rng = new Random(42);
            int samples = 6000;
            var buf = new short[samples];
            for (int i = 0; i < samples; i++)
            {
                double env = i < 1500 ? i / 1500.0 : Math.Exp(-(i - 1500) / 1500.0);
                buf[i] = (short)((rng.NextDouble() * 2 - 1) * 8000 * env);
            }
            return buf;
        }

        // Win fanfare: ascending tones C E G C
        private static short[] GenerateWin()
        {
            int sr = 44100;
            double[] freqs = { 523.25, 659.25, 783.99, 1046.5 };
            int noteSamples = sr / 4;
            var buf = new short[freqs.Length * noteSamples];
            for (int n = 0; n < freqs.Length; n++)
            {
                double f = freqs[n];
                for (int i = 0; i < noteSamples; i++)
                {
                    double t = i / (double)sr;
                    double env = i < 2000 ? i / 2000.0 : Math.Exp(-(i - 2000) / 8000.0);
                    buf[n * noteSamples + i] = (short)(Math.Sin(2 * Math.PI * f * t) * 16000 * env);
                }
            }
            return buf;
        }

        // Lose: descending wah
        private static short[] GenerateLose()
        {
            int sr = 44100;
            int total = sr / 2;
            var buf = new short[total];
            for (int i = 0; i < total; i++)
            {
                double t = i / (double)sr;
                double freq = 400 - 250 * (i / (double)total);
                double env = Math.Exp(-i / 8000.0);
                buf[i] = (short)(Math.Sin(2 * Math.PI * freq * t) * 18000 * env);
            }
            return buf;
        }

        // Chip click: short metallic click
        private static short[] GenerateChipClick()
        {
            int sr = 44100;
            int total = 3000;
            var rng = new Random(7);
            var buf = new short[total];
            for (int i = 0; i < total; i++)
            {
                double env = Math.Exp(-i / 400.0);
                double tone = Math.Sin(2 * Math.PI * 1800 * i / sr);
                double noise = rng.NextDouble() * 2 - 1;
                buf[i] = (short)((tone * 0.6 + noise * 0.4) * 20000 * env);
            }
            return buf;
        }

        private static void WriteWav(string name, short[] samples)
        {
            string path = Path.Combine(SoundDir, name);
            if (File.Exists(path)) return;   // already generated this session

            int sr = 44100;
            using var fs = new FileStream(path, FileMode.Create);
            using var bw = new BinaryWriter(fs);
            int dataBytes = samples.Length * 2;
            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + dataBytes);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16); bw.Write((short)1); bw.Write((short)1);
            bw.Write(sr); bw.Write(sr * 2); bw.Write((short)2); bw.Write((short)16);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            bw.Write(dataBytes);
            foreach (var s in samples) bw.Write(s);
        }

        private void PlaySound(MediaPlayer player, string file)
        {
            string path = Path.Combine(SoundDir, file);
            player.Stop();
            player.Open(new Uri(path, UriKind.Absolute));
            player.Play();
        }

        // ── Card image loading ──────────────────────────────────────────────────

        private BitmapImage? LoadCardImage(string filename)
        {
            string? dir = AppDomain.CurrentDomain.BaseDirectory;
            while (dir != null)
            {
                string candidate = Path.Combine(dir, "cards", filename);
                if (File.Exists(candidate))
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.UriSource = new Uri(candidate, UriKind.Absolute);
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.EndInit();
                    bmp.Freeze();
                    return bmp;
                }
                dir = Directory.GetParent(dir)?.FullName;
            }
            return null;
        }

        private BitmapImage? LoadBackImage() => LoadCardImage("Back.png");

        // ── Game handlers ───────────────────────────────────────────────────────

        private void StartGame_Click(object sender, RoutedEventArgs e)
        {
            game = new BlackjackEngine();
            game.Start();
            dealerHidden = true;
            StatusText.Text = "Cards dealt! Hit or Stand?";
            PlaySound(_cardPlayer, "card.wav");
            UpdateScreen();
        }

        private void Hit_Click(object sender, RoutedEventArgs e)
        {
            if (game == null) { StatusText.Text = "Press START first."; return; }
            bool safe = game.Hit();
            PlaySound(_cardPlayer, "card.wav");
            if (!safe)
            {
                chips -= bet;
                dealerHidden = false;
                StatusText.Text = $"💥  BUST! You lose ${bet}.";
                PlaySound(_losePlayer, "lose.wav");
                SpeakLose();
            }
            else
            {
                StatusText.Text = "Card drawn. Hit again or Stand?";
            }
            UpdateScreen();
        }

        private void Stand_Click(object sender, RoutedEventArgs e)
        {
            if (game == null) { StatusText.Text = "Press START first."; return; }
            dealerHidden = false;
            int result = game.Stand();
            if (result == 0 || result == -1)
            {
                chips += bet;
                StatusText.Text = $"🏆  YOU WIN! +${bet}";
                PlaySound(_winPlayer, "win.wav");
                SpeakWin();
            }
            else if (result == 2)
            {
                StatusText.Text = "🤝  TIE — push!";
                SystemSounds.Question.Play();
                SpeakTie();
            }
            else
            {
                chips -= bet;
                StatusText.Text = $"🃏  Dealer wins. -${bet}";
                PlaySound(_losePlayer, "lose.wav");
                SpeakLose();
            }
            UpdateScreen();
        }

        private void Bet5_Click(object sender, RoutedEventArgs e) { bet = 5; BetText.Text = "BET: $5"; PlaySound(_chipPlayer, "chip.wav"); StatusText.Text = "Bet set to $5."; }
        private void Bet10_Click(object sender, RoutedEventArgs e) { bet = 10; BetText.Text = "BET: $10"; PlaySound(_chipPlayer, "chip.wav"); StatusText.Text = "Bet set to $10."; }
        private void Bet20_Click(object sender, RoutedEventArgs e) { bet = 20; BetText.Text = "BET: $20"; PlaySound(_chipPlayer, "chip.wav"); StatusText.Text = "Bet set to $20."; }
        private void Bet50_Click(object sender, RoutedEventArgs e) { bet = 50; BetText.Text = "BET: $50"; PlaySound(_chipPlayer, "chip.wav"); StatusText.Text = "Bet set to $50."; }

        // ── Screen update ───────────────────────────────────────────────────────

        private void UpdateScreen()
        {
            if (game == null) return;

            ChipsText.Text = $"💰  Chips: ${chips}";

            // Player cards
            var playerImages = new List<BitmapImage?>();
            foreach (Card card in game.playerCards)
                playerImages.Add(LoadCardImage(card.GetImageFilename()));
            PlayerCardPanel.ItemsSource = playerImages;
            PlayerText.Text = $"Hand: {string.Join("  ", game.playerCards)}   Score: {game.GetPlayerSum()}";

            // Dealer cards
            var dealerImages = new List<BitmapImage?>();
            if (dealerHidden)
            {
                for (int i = 0; i < game.dealerCards.Count; i++)
                    dealerImages.Add(i == 0
                        ? LoadCardImage(game.dealerCards[i].GetImageFilename())
                        : LoadBackImage());
                DealerText.Text = $"Showing: {game.dealerCards[0]}   Score: ?";
            }
            else
            {
                foreach (Card card in game.dealerCards)
                    dealerImages.Add(LoadCardImage(card.GetImageFilename()));
                DealerText.Text = $"Hand: {string.Join("  ", game.dealerCards)}   Score: {game.GetDealerSum()}";
            }
            DealerCardPanel.ItemsSource = dealerImages;
        }

        // ── Speech ──────────────────────────────────────────────────────────────

        private void SpeakWin() => speaker.SpeakAsync("Congratulations! You win!");
        private void SpeakLose() => speaker.SpeakAsync("Better luck next time!");
        private void SpeakTie() => speaker.SpeakAsync("It's a tie!");
    }
}
