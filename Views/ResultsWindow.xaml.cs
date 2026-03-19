using PDDTrainer.Models;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace PDDTrainer.Views
{
    public partial class ResultsWindow : Window
    {
        public ResultsWindow(int correctCount, int total, List<(int Index, Question Q, int? UserSelection)> wrongs, int answeredCount)
        {
            InitializeComponent();

            TxtSummary.Text = $"Тест завершён.\nКоличество правильных ответов: {correctCount} из {total}\nОтветов дано: {answeredCount} из {total}";

            foreach (var (idx, q, sel) in wrongs)
            {
                var panel = new StackPanel { Margin = new Thickness(0, 6, 0, 12) };
                var header = new TextBlock { Text = $"{idx + 1}. {q.Text}", TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold };
                panel.Children.Add(header);

                if (q.HasImage && !string.IsNullOrWhiteSpace(q.ImageFullPath))
                {
                    try
                    {
                        var img = new Image { Height = 160, Stretch = System.Windows.Media.Stretch.Uniform };
                        var bmp = new BitmapImage();
                        bmp.BeginInit();
                        bmp.CacheOption = BitmapCacheOption.OnLoad;
                        bmp.UriSource = new System.Uri(q.ImageFullPath, System.UriKind.Absolute);
                        bmp.EndInit();
                        img.Source = bmp;
                        panel.Children.Add(img);
                    }
                    catch { }
                }

                var corr = q.CorrectAnswer > 0 && q.CorrectAnswer <= q.Answers.Count ? $"{q.CorrectAnswer}. {q.Answers[q.CorrectAnswer - 1]}" : q.CorrectAnswer.ToString();
                var corrText = new TextBlock { Text = $"Правильный ответ: {corr}", Margin = new Thickness(0, 6, 0, 0) };
                panel.Children.Add(corrText);

                // User's answer
                string userAns;
                if (sel.HasValue)
                {
                    int us = sel.Value;
                    userAns = (us > 0 && us <= q.Answers.Count) ? $"{us}. {q.Answers[us - 1]}" : us.ToString();
                }
                else
                {
                    userAns = "(нет ответа)";
                }
                var userText = new TextBlock { Text = $"Ваш ответ: {userAns}", Margin = new Thickness(0, 4, 0, 0) };
                panel.Children.Add(userText);

                var expl = new TextBlock { Text = $"Пояснение: {(string.IsNullOrWhiteSpace(q.Explanation) ? "(нет пояснения)" : q.Explanation)}", TextWrapping = TextWrapping.Wrap };
                panel.Children.Add(expl);

                WrongListPanel.Children.Add(panel);
            }
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
