using PDDTrainer.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using PDDTrainer.Services;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace PDDTrainer.Views
{
    public partial class QuestionsWindow : Window
    {
        private readonly List<Question> _questions;
        private readonly List<Question>? _pool;
        private readonly List<int?> _userSelections;
        private int _index;

        private readonly bool _isExam;
        private DispatcherTimer? _timer;
        private TimeSpan _timeLeft;
        private readonly List<bool> _isExtraQuestion = new List<bool>();
        private readonly HashSet<int> _blocksWithAnyWrong = new HashSet<int>();
        private int _extraBatchesAdded = 0; // each batch == 5 extra questions
        private int _initialExamCount = 0;

        public QuestionsWindow(List<Question> questions, string title = "", List<Question>? pool = null)
        {
            InitializeComponent();

            // capture keyboard for quick answer selection and navigation
            this.PreviewKeyDown += QuestionsWindow_PreviewKeyDown;

            _questions = questions ?? throw new ArgumentNullException(nameof(questions));
            _pool = pool;
            _userSelections = Enumerable.Repeat<int?>(null, _questions.Count).ToList();
            // mark existing questions as not-extra
            for (int i = 0; i < _questions.Count; i++)
                _isExtraQuestion.Add(false);
            _index = 0;

            Title = title;
            _isExam = !string.IsNullOrWhiteSpace(title) && title.IndexOf("Экзамен", StringComparison.OrdinalIgnoreCase) >= 0;

            if (_isExam)
            {
                _initialExamCount = _questions.Count;
            }

            // Timer only for exam mode (20 minutes)
            if (_isExam)
            {
                TxtTimer.Visibility = Visibility.Visible;
                _timeLeft = TimeSpan.FromMinutes(20);
                _timer = new DispatcherTimer(TimeSpan.FromSeconds(1), DispatcherPriority.Normal, OnTimerTick, Dispatcher);
                UpdateTimerText();
                _timer.Start();
            }

            // Build and display progress indicators (UniformGrid will size to window)
            BuildProgressPanel();

            // initial visibility of show-answer button handled in UpdateUI
            UpdateUI();
            UpdateProgressPanel(); // reflect initial answers (none)
        }

        private void AddExtraQuestions(int count)
        {
            if (_pool == null || count <= 0)
                return;

            // Build set of existing identifiers to avoid duplicates
            var existing = new HashSet<string>(_questions.Select(q => $"{q.TicketNumber}:{q.NumberInTicket}"));

            var rnd = new Random();
            var candidates = _pool.Where(q => !existing.Contains($"{q.TicketNumber}:{q.NumberInTicket}")).ToList();
            if (!candidates.Any()) return;

            // Shuffle and take up to count
            var selected = candidates.OrderBy(_ => rnd.Next()).Take(count).ToList();

            foreach (var q in selected)
            {
                _questions.Add(q);
                _userSelections.Add(null);
                _isExtraQuestion.Add(true);
            }

            _extraBatchesAdded++;

            // Rebuild progress UI to reflect new total (will also reset children but states preserved via _userSelections)
            BuildProgressPanel();
            UpdateProgressPanel();
        }


        private void OnTimerTick(object? sender, EventArgs e)
        {
            _timeLeft = _timeLeft.Add(TimeSpan.FromSeconds(-1));
            UpdateTimerText();

            if (_timeLeft <= TimeSpan.Zero)
            {
                _timer.Stop();
                if (_isExam)
                {
                    // On exam timeout, show results according to exam pass/fail rules
                    // Build wrongs list
                    var wrongs = new List<(int Index, Question Q, int? UserSelection)>();
                    for (int i = 0; i < _questions.Count; i++)
                    {
                        var sel = _userSelections[i];
                        if (sel.HasValue && sel.Value != _questions[i].CorrectAnswer)
                            wrongs.Add((i, _questions[i], sel));
                    }

                    // Any wrong in extra questions => fail
                    bool extrasWrong = wrongs.Any(w => w.Index < _isExtraQuestion.Count && _isExtraQuestion[w.Index]);

                    // Count wrongs per original block (only original questions)
                    var blockCounts = new Dictionary<int, int>();
                    for (int i = 0; i < wrongs.Count; i++)
                    {
                        var w = wrongs[i];
                        if (w.Index < _initialExamCount)
                        {
                            int blockIdx = w.Index / 5;
                            if (!blockCounts.ContainsKey(blockIdx)) blockCounts[blockIdx] = 0;
                            blockCounts[blockIdx]++;
                        }
                    }

                    int maxWrongInBlock = blockCounts.Any() ? blockCounts.Max(kv => kv.Value) : 0;

                    int totalMistakes = wrongs.Count;
                    // Consider unanswered questions: exam fails if any question left unanswered
                    int answeredCount = 0;
                    for (int i = 0; i < _questions.Count; i++) if (_userSelections[i].HasValue) answeredCount++;

                    bool allAnswered = answeredCount == _questions.Count;
                    bool passed = !extrasWrong && totalMistakes <= 3 && maxWrongInBlock < 2 && allAnswered;
                    MaterialMessageBox.Show("Время вышло. Тест завершён.", "Время", MessageBoxButton.OK, this);
                    OpenResultsAndClose(passed);
                }
                /*else
                {
                    MaterialMessageBox.Show("Время вышло. Тест завершён.", "Время", MessageBoxButton.OK, this);
                    FinishAndClose();
                }*/
            }
        }

        private void UpdateTimerText()
        {
            TxtTimer.Text = _timeLeft.ToString(@"mm\:ss");
        }

        private void UpdateUI()
        {
            if (_questions.Count == 0)
            {
                MaterialMessageBox.Show("Вопросы не найдены.", "Ошибка", MessageBoxButton.OK, this);
                Close();
                return;
            }

            var q = _questions[_index];
            LblHeader.Text = $"Вопрос {_index + 1} из {_questions.Count} (Билет {q.TicketNumber}, №{q.NumberInTicket})";
            TxtQuestion.Text = q.Text ?? string.Empty;

            // Load image if available
            if (q.HasImage && !string.IsNullOrWhiteSpace(q.ImageFullPath) && File.Exists(q.ImageFullPath))
            {
                try
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.UriSource = new Uri(q.ImageFullPath, UriKind.Absolute);
                    bmp.EndInit();
                    ImgQuestion.Source = bmp;
                }
                catch
                {
                    ImgQuestion.Source = null;
                }
            }
            else
            {
                ImgQuestion.Source = null;
            }

            // Answers
            AnswersPanel.Children.Clear();
            bool isAlreadyAnswered = _userSelections[_index].HasValue;
            for (int i = 0; i < q.Answers.Count; i++)
            {
                var rb = new RadioButton
                {
                    Content = $"{i + 1}. {q.Answers[i]}",
                    Tag = i + 1,
                    Margin = new Thickness(0, 4, 0, 4),
                    IsChecked = (_userSelections[_index].HasValue && _userSelections[_index].Value == (i + 1)),
                    IsEnabled = !isAlreadyAnswered // lock controls after user answered
                };
                rb.Checked += Answer_Checked;
                AnswersPanel.Children.Add(rb);
            }

            BtnPrev.IsEnabled = _index > 0;
            BtnNext.Content = _index < _questions.Count - 1 ? "Следующий" : "Завершить";

            // Disable "Next" until user answers current question
            BtnNext.IsEnabled = _userSelections[_index].HasValue;

            // show/hide "Показать ответ" according to mode and answer correctness
            UpdateShowAnswerVisibility();

            // Refresh per-question indicator for current index and entire panel
            UpdateProgressPanel();
        }

        private void BuildProgressPanel()
        {
            // ProgressPanel is a UniformGrid (Rows=1). set number of columns to questions count
            ProgressPanel.Children.Clear();
            ProgressPanel.Columns = _questions.Count;

            for (int i = 0; i < _questions.Count; i++)
            {
                var border = new Border
                {
                    Height = 22,                       // fixed height, width will be provided by UniformGrid cell
                    Margin = new Thickness(2, 3, 2, 3),
                    Background = Brushes.LightGray,
                    CornerRadius = new CornerRadius(2),
                    Tag = i
                };

                // show number tooltip
                border.ToolTip = $"Вопрос {i + 1}";
                ProgressPanel.Children.Add(border);
            }
        }

        private void UpdateProgressPanel()
        {
            for (int i = 0; i < ProgressPanel.Children.Count; i++)
            {
                if (ProgressPanel.Children[i] is Border b)
                {
                    // In exam mode the progress bar must remain gray regardless of answers
                    if (_isExam)
                    {
                        // Inform user about timeout, then show results
                        //MaterialMessageBox.Show("Время вышло. Экзамен завершен.", "Время", MessageBoxButton.OK, this);
                        //b.Background = Brushes.LightGray;
                    }
                    else
                    {
                        var sel = _userSelections[i];
                        if (!sel.HasValue)
                        {
                            b.Background = Brushes.LightGray;
                        }
                        else
                        {
                            var correct = _questions[i].CorrectAnswer;
                            b.Background = sel.Value == correct ? new SolidColorBrush(Color.FromRgb(33, 150, 243)) /* blue */ : Brushes.IndianRed;
                        }
                    }

                    // highlight current question border (kept in both modes)
                    if (i == _index)
                    {
                        b.BorderThickness = new Thickness(2);
                        b.BorderBrush = Brushes.DimGray;
                    }
                    else
                    {
                        b.BorderThickness = new Thickness(0);
                        b.BorderBrush = null;
                    }
                }
            }
        }

        private void UpdateShowAnswerVisibility()
        {
            // Exam mode: always hidden
            if (_isExam)
            {
                BtnShowAnswer.Visibility = Visibility.Collapsed;
                return;
            }

            // Non-exam modes:
            // - Show "Показать ответ" only if user answered and answer is incorrect
            var sel = _userSelections[_index];
            if (!sel.HasValue)
            {
                BtnShowAnswer.Visibility = Visibility.Collapsed;
                return;
            }

            var correct = _questions[_index].CorrectAnswer;
            BtnShowAnswer.Visibility = (sel.Value != correct) ? Visibility.Visible : Visibility.Collapsed;
        }

        private void Answer_Checked(object? sender, RoutedEventArgs e)
        {
            if (sender is RadioButton rb && rb.Tag is int v)
            {
                // lock in selection
                _userSelections[_index] = v;

                // disable all radio buttons for this question to prevent changes
                foreach (var child in AnswersPanel.Children)
                {
                    if (child is RadioButton r)
                        r.IsEnabled = false;
                }

                // enable Next because the user answered
                BtnNext.IsEnabled = true;

                // Update "Показать ответ" visibility (only in non-exam modes)
                UpdateShowAnswerVisibility();

                // Update the visual indicator for this question immediately
                UpdateProgressPanel();

                // In exam mode apply special rules
                if (_isExam)
                {
                    int blockSize = 5;
                    int blockIndex = _index / blockSize; // 0-based block number
                    int start = blockIndex * blockSize;
                    int end = System.Math.Min(start + blockSize, _questions.Count);

                    bool isCurrentExtra = (_index < _isExtraQuestion.Count) && _isExtraQuestion[_index];

                    // If current question is an extra question and answer is wrong => fail immediately
                    var currentSel = _userSelections[_index];
                    bool currentWrong = currentSel.HasValue && currentSel.Value != _questions[_index].CorrectAnswer;
                    if (isCurrentExtra && currentWrong)
                    {
                        // Inform user about failure in extra questions, then show results
                        MaterialMessageBox.Show("Экзамен не сдан. Ошибка в дополнительных вопросах.", "Результат", MessageBoxButton.OK, this);
                        if (_timer != null && _timer.IsEnabled)
                            _timer.Stop();
                        OpenResultsAndClose(passed: false);
                        return;
                    }

                    // Count wrongs in this block (excluding extra questions appended from previous penalties)
                    int wrongCount = 0;
                    for (int i = start; i < end && i < _questions.Count; i++)
                    {
                        // treat extra-marked questions as part of block only if they are within the original block range
                        if (i < _isExtraQuestion.Count && _isExtraQuestion[i])
                            continue;

                        var sel = _userSelections[i];
                        if (sel.HasValue && sel.Value != _questions[i].CorrectAnswer)
                            wrongCount++;
                    }

                    // Two wrongs in same block => immediate fail
                    if (wrongCount >= 2)
                    {
                        // Inform user about block failure, then show results
                        MaterialMessageBox.Show($"Экзамен не сдан. В блоке {blockIndex + 1} допущено {wrongCount} неправильных ответа(ов).", "Результат", MessageBoxButton.OK, this);
                        if (_timer != null && _timer.IsEnabled)
                            _timer.Stop();
                        OpenResultsAndClose(passed: false);
                        return;
                    }

                    // If this current answer is wrong and this is the first wrong in this block, and this block wasn't recorded before
                    if (currentWrong && !_blocksWithAnyWrong.Contains(blockIndex))
                    {
                        // Record block as having a wrong answer
                        _blocksWithAnyWrong.Add(blockIndex);

                        // For each distinct block with a wrong answer we add 5 extra questions.
                        // Only add extras up to two times (per requirements: one error -> +5, second error -> +5)
                        if (_blocksWithAnyWrong.Count <= 2)
                        {
                            AddExtraQuestions(5);
                            MaterialMessageBox.Show($"Добавлено 5 дополнительных вопросов (ошибка в блоке {blockIndex + 1}).", "Внимание", MessageBoxButton.OK, this);
                        }
                    }
                }
            }
        }

        private void BtnPrev_Click(object sender, RoutedEventArgs e)
        {
            if (_index > 0)
            {
                _index--;
                UpdateUI();
            }
        }

        private void BtnNext_Click(object sender, RoutedEventArgs e)
        {
            // If not last - just move next
            if (_index < _questions.Count - 1)
            {
                _index++;
                UpdateUI();
            }
            else
            {
                // Finish: compute score and close
                FinishAndClose();
            }
        }

        private void FinishAndClose()
        {
            if (_isExam && _timer != null && _timer.IsEnabled)
                _timer.Stop();
            int correct = 0;
            int answered = 0;
            var wrongs = new List<(int Index, Question Q, int? UserSelection)>();
            for (int i = 0; i < _questions.Count; i++)
            {
                var sel = _userSelections[i];
                if (sel.HasValue) answered++;
                if (sel.HasValue && sel.Value == _questions[i].CorrectAnswer) correct++;
                if (sel.HasValue && sel.Value != _questions[i].CorrectAnswer)
                    wrongs.Add((i, _questions[i], sel));
            }

            if (wrongs.Count == 0)
            {
                if (_isExam)
                {
                    //bool passedAllAnswered = answered == _questions.Count;
                    //if (passedAllAnswered)
                    MaterialMessageBox.Show($"Экзамен сдан. Все ответы верны.", "Результат", MessageBoxButton.OK, this);
                    //else
                    //    MaterialMessageBox.Show($"Экзамен не сдан. Не на все вопросы даны ответы.", "Результат", MessageBoxButton.OK, this);

                    //OpenResultsAndClose(passedAllAnswered);
                }
                else
                {
                    MaterialMessageBox.Show($"Тест завершён. Все ответы верны. Правильных ответов: {correct} из {_questions.Count}", "Результат", MessageBoxButton.OK, this);
                    Close();
                }
                return;
            }

            if (_isExam)
            {
                // Determine pass/fail rules for exam completion
                int totalMistakes = wrongs.Count;

                // Any wrong in extra questions means fail (should have been caught earlier)
                bool extrasWrong = wrongs.Any(w => w.Index < _isExtraQuestion.Count && _isExtraQuestion[w.Index]);

                // Count wrongs per original block (blocks of size 5). Only consider original questions up to _initialExamCount
                var blockCounts = new Dictionary<int, int>();
                for (int i = 0; i < wrongs.Count; i++)
                {
                    var w = wrongs[i];
                    if (w.Index < _initialExamCount)
                    {
                        int blockIdx = w.Index / 5;
                        if (!blockCounts.ContainsKey(blockIdx)) blockCounts[blockIdx] = 0;
                        blockCounts[blockIdx]++;
                    }
                }

                int maxWrongInBlock = blockCounts.Any() ? blockCounts.Max(kv => kv.Value) : 0;

                // Consider unanswered questions: exam fails if any question left unanswered
                int answeredCount = 0;
                for (int i = 0; i < _questions.Count; i++) if (_userSelections[i].HasValue) answeredCount++;

                bool allAnswered = answeredCount == _questions.Count;
                bool passed = !extrasWrong && totalMistakes <= 3 && maxWrongInBlock < 2 && allAnswered;
                OpenResultsAndClose(passed);
                return;
            }

            // Non-exam modes: show results window with test summary
            var res = new ResultsWindow(correct, _questions.Count, wrongs, answered);
            res.Owner = this.Owner ?? this;
            try
            {
                this.Hide();
                res.ShowDialog();
            }
            finally
            {
                this.Show();
            }

            Close();
        }

        private void BtnShowAnswer_Click(object sender, RoutedEventArgs e)
        {
            var q = _questions[_index];
            string corrText = q.CorrectAnswer > 0 && q.CorrectAnswer <= q.Answers.Count ? $"{q.CorrectAnswer}. {q.Answers[q.CorrectAnswer - 1]}" : q.CorrectAnswer.ToString();
            string explanation = string.IsNullOrWhiteSpace(q.Explanation) ? "(нет пояснения)" : q.Explanation;
            MaterialMessageBox.Show($"Правильный ответ: {corrText}\n\nПояснение: {explanation}", "Пояснение", MessageBoxButton.OK, this);
        }

        private void QuestionsWindow_PreviewKeyDown(object? sender, KeyEventArgs e)
        {
            if (e == null) return;

            // navigation: left/right arrows -> previous/next (mirror button behavior)
            if (e.Key == Key.Right)
            {
                // Only navigate forward if Next is enabled (i.e. current question answered)
                if (BtnNext.IsEnabled)
                {
                    BtnNext_Click(this, new RoutedEventArgs());
                    e.Handled = true;
                }
                return;
            }
            if (e.Key == Key.Left)
            {
                BtnPrev_Click(this, new RoutedEventArgs());
                e.Handled = true;
                return;
            }

            // digit keys: 1..9 select corresponding answer if not yet answered
            int option = -1;
            if (e.Key >= Key.D0 && e.Key <= Key.D9)
            {
                option = e.Key - Key.D0; // Key.D1 -> 1
            }
            else if (e.Key >= Key.NumPad0 && e.Key <= Key.NumPad9)
            {
                option = e.Key - Key.NumPad0;
            }

            if (option > 0)
            {
                // only allow selecting if current question not already answered
                if (_userSelections[_index].HasValue)
                {
                    e.Handled = true;
                    return;
                }

                // find radio button with Tag == option
                foreach (var child in AnswersPanel.Children)
                {
                    if (child is RadioButton rb && rb.Tag is int tag && tag == option && rb.IsEnabled)
                    {
                        // set checked — will trigger Answer_Checked
                        rb.IsChecked = true;
                        e.Handled = true;
                        return;
                    }
                }
            }
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            if (_isExam && _timer != null && _timer.IsEnabled)
                _timer.Stop();
            Close();
        }

        private void OpenResultsAndClose(bool passed)
        {
            int correct = 0;
            var wrongs = new List<(int Index, Question Q, int? UserSelection)>();
            for (int i = 0; i < _questions.Count; i++)
            {
                var sel = _userSelections[i];
                if (sel.HasValue && sel.Value == _questions[i].CorrectAnswer) correct++;
                if (sel.HasValue && sel.Value != _questions[i].CorrectAnswer)
                    wrongs.Add((i, _questions[i], sel));
            }

            int answeredCount = 0;
            for (int i = 0; i < _questions.Count; i++) if (_userSelections[i].HasValue) answeredCount++;

            var results = new ResultsWindow(correct, _questions.Count, wrongs, answeredCount);
            results.TxtSummary.Text = passed ? $"Экзамен сдан. Количество правильных ответов: {correct} из {_questions.Count}\nОтветов дано: {answeredCount} из {_questions.Count}" : $"Экзамен не сдан. Количество правильных ответов: {correct} из {_questions.Count}\nОтветов дано: {answeredCount} из {_questions.Count}";
            results.Owner = this.Owner ?? this;
            try
            {
                this.Hide();
                results.ShowDialog();
            }
            finally
            {
                this.Show();
            }

            Close();
        }
    }
}