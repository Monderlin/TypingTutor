using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.IO;

namespace TypingTutor
{
    public partial class MainWindow : Window
    {
        // Поля для работы со словарями
        private Random _random = new Random();
        private string[] _russianWords;
        private string[] _englishWords;
        private bool _isEnglishMode = false;

        // Состояние игры
        private string _targetText = "";
        private int _currentIndex = 0;
        private int _errors = 0;
        private int _consecutiveErrors = 0;
        private const int ErrorThreshold = 3;

        // Таймеры и визуализация
        private Stopwatch _timer = new Stopwatch();
        private DispatcherTimer _displayTimer;
        private List<Run> _runs = new List<Run>();

        public MainWindow()
        {
            InitializeComponent();
            LoadWords(); // Загружаем слова из файлов

            // Настройка таймера обновления интерфейса (WPM и время)
            _displayTimer = new DispatcherTimer();
            _displayTimer.Interval = TimeSpan.FromMilliseconds(100);
            _displayTimer.Tick += DisplayTimer_Tick;

            // События ввода
            this.TextInput += MainWindow_TextInput;
            this.PreviewKeyDown += MainWindow_PreviewKeyDown;

            // Инициализация при старте
            this.Loaded += (s, e) =>
            {
                // Генерируем первый текст (по умолчанию русский)
                _targetText = GenerateRandomSentence(_russianWords, 10);
                ResetGame();
            };
        }

        private void LoadWords()
        {
            try
            {
                // Используем полное имя System.IO.Path, чтобы избежать конфликта с фигурами WPF
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string ruPath = System.IO.Path.Combine(baseDir, "ru.txt");
                string enPath = System.IO.Path.Combine(baseDir, "en.txt");

                _russianWords = File.Exists(ruPath) ? File.ReadAllLines(ruPath) : new[] { "ошибка", "файл", "не", "найден" };
                _englishWords = File.Exists(enPath) ? File.ReadAllLines(enPath) : new[] { "error", "file", "not", "found" };
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при загрузке словарей: " + ex.Message);
            }
        }

        private string GenerateRandomSentence(string[] source, int wordCount)
        {
            if (source == null || source.Length == 0) return "Dictionary empty";

            List<string> selectedWords = new List<string>();
            for (int i = 0; i < wordCount; i++)
            {
                string word = source[_random.Next(source.Length)].Trim().ToLower();
                if (!string.IsNullOrEmpty(word))
                    selectedWords.Add(word);
            }
            return string.Join(" ", selectedWords);
        }

        private void DisplayTimer_Tick(object sender, EventArgs e)
        {
            UpdateStats();
        }

        private void InitializeTextDisplay()
        {
            var subColor = (this.TryFindResource("SubColor") as SolidColorBrush) ?? Brushes.Gray;
            var textColor = (this.TryFindResource("TextColor") as SolidColorBrush) ?? Brushes.White;

            TextDisplay.Inlines.Clear();
            _runs.Clear();

            foreach (char c in _targetText)
            {
                var run = new Run(c.ToString())
                {
                    Foreground = subColor,
                    Background = Brushes.Transparent
                };
                TextDisplay.Inlines.Add(run);
                _runs.Add(run);
            }

            // Установка курсора на начало
            if (_runs.Count > 0)
            {
                _runs[0].Foreground = textColor;
                _runs[0].TextDecorations = TextDecorations.Underline;
            }
        }

        private void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                ResetGame();
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Space)
            {
                HandleInput(" ");
                e.Handled = true;
            }
        }

        private void MainWindow_TextInput(object sender, TextCompositionEventArgs e)
        {
            // Игнорируем управляющие символы и пробел (он в PreviewKeyDown)
            if (string.IsNullOrEmpty(e.Text) || e.Text == " " || char.IsControl(e.Text[0]))
                return;

            HandleInput(e.Text);
        }

        private void HandleInput(string input)
        {
            if (_currentIndex >= _targetText.Length) return;

            // Старт таймеров при первом нажатии
            if (!_timer.IsRunning)
            {
                _timer.Start();
                _displayTimer.Start();
            }

            char typedChar = input[0];
            char expectedChar = _targetText[_currentIndex];

            var textColor = (this.TryFindResource("TextColor") as SolidColorBrush) ?? Brushes.White;
            var errorColor = (this.TryFindResource("ErrorColor") as SolidColorBrush) ?? Brushes.Red;

            // Убираем подчеркивание с текущей буквы
            _runs[_currentIndex].TextDecorations = null;

            if (typedChar == expectedChar)
            {
                _runs[_currentIndex].Foreground = textColor;
                _consecutiveErrors = 0;
                LayoutWarning.Visibility = Visibility.Collapsed;
            }
            else
            {
                _runs[_currentIndex].Foreground = errorColor;
                _errors++;
                _consecutiveErrors++;
                ErrorsDisplay.Text = _errors.ToString();

                if (_consecutiveErrors >= ErrorThreshold)
                    LayoutWarning.Visibility = Visibility.Visible;
            }

            _currentIndex++;

            // Проверка завершения
            if (_currentIndex >= _targetText.Length)
            {
                FinishSession();
                return;
            }

            // Ставим курсор на следующую букву
            _runs[_currentIndex].TextDecorations = TextDecorations.Underline;

            UpdateStats();
        }

        private void UpdateStats()
        {
            if (!_timer.IsRunning && _currentIndex == 0) return;

            double seconds = _timer.Elapsed.TotalSeconds;
            TimerDisplay.Text = seconds.ToString("F1") + "s";

            if (seconds > 0.1)
            {
                // WPM = (символы / 5) / минуты. Но в тренажерах часто WPM = (символы / сек) * 12
                // Здесь считаем чистые знаки в минуту (CPM) и выводим как WPM
                double cpm = (_currentIndex / seconds) * 60;
                WpmDisplay.Text = Math.Round(cpm).ToString();
            }
        }

        private void ResetGame()
        {
            _displayTimer.Stop();
            _timer.Stop();
            _timer.Reset();

            // Генерация нового текста
            _targetText = _isEnglishMode
                ? GenerateRandomSentence(_englishWords, 12)
                : GenerateRandomSentence(_russianWords, 12);

            _currentIndex = 0;
            _errors = 0;
            _consecutiveErrors = 0;

            // Сброс UI
            WpmDisplay.Text = "0";
            ErrorsDisplay.Text = "0";
            TimerDisplay.Text = "0.0s";
            LayoutWarning.Visibility = Visibility.Collapsed;

            InitializeTextDisplay();
            this.Focus();
        }

        private void FinishSession()
        {
            _timer.Stop();
            _displayTimer.Stop();

            // Показываем наше красивое окно результатов
            ResultWindow resultDialog = new ResultWindow(WpmDisplay.Text, ErrorsDisplay.Text);
            resultDialog.Owner = this;
            resultDialog.ShowDialog();

            ResetGame();
        }

        private void SetRussian(object sender, RoutedEventArgs e)
        {
            _isEnglishMode = false;
            ResetGame();
        }

        private void SetEnglish(object sender, RoutedEventArgs e)
        {
            _isEnglishMode = true;
            ResetGame();
        }
    }
}