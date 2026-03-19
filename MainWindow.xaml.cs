using PDDTrainer.Services;
using PDDTrainer.Views;
using System.Diagnostics;
using System.Linq;
using System.Windows;

namespace PDDTrainer
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void BtnTickets_Click(object sender, RoutedEventArgs e)
        {
            var loader = new TicketLoader();
            var allTickets = loader.LoadAllTickets();

            if (allTickets == null || !allTickets.Any())
            {
                MaterialMessageBox.Show("Билеты не найдены в папке Test_file.", "Ошибка", MessageBoxButton.OK, this);
                return;
            }

            var dlg = new InputDialog();
            dlg.Owner = this;
            if (dlg.ShowDialog() == true)
            {
                if (int.TryParse(dlg.InputText, out int ticketNumber))
                {
                    var ticket = loader.LoadSingleTicket(ticketNumber);
                    if (ticket == null || !ticket.Questions.Any())
                    {
                        MaterialMessageBox.Show($"Билет {ticketNumber} не найден или пуст.", "Ошибка", MessageBoxButton.OK, this);
                        return;
                    }

                    var wnd = new QuestionsWindow(ticket.Questions.ToList(), $"Билет {ticketNumber}");
                    wnd.Owner = this;
                    try
                    {
                        this.Hide();
                        wnd.ShowDialog();
                    }
                    finally
                    {
                        this.Show();
                    }
                }
                else
                {
                    MaterialMessageBox.Show("Неверный номер билета.", "Ошибка", MessageBoxButton.OK, this);
                }
            }
        }

        private void BtnRandom_Click(object sender, RoutedEventArgs e)
        {
            var loader = new TicketLoader();
            var allTickets = loader.LoadAllTickets();
            var allQuestions = allTickets.SelectMany(t => t.Questions).ToList();

            if (!allQuestions.Any())
            {
                MaterialMessageBox.Show("Вопросы не найдены.", "Ошибка", MessageBoxButton.OK, this);
                return;
            }

            var rnd = new System.Random();
            var selection = allQuestions.OrderBy(_ => rnd.Next()).Take(40).ToList();
            var wnd = new QuestionsWindow(selection, "Случайный набор (40)");
            wnd.Owner = this;
            try
            {
                this.Hide();
                wnd.ShowDialog();
            }
            finally
            {
                this.Show();
            }
        }

        private void BtnExam_Click(object sender, RoutedEventArgs e)
        {
            var loader = new TicketLoader();
            var allTickets = loader.LoadAllTickets();
            var allQuestions = allTickets.SelectMany(t => t.Questions).ToList();

            if (!allQuestions.Any())
            {
                MaterialMessageBox.Show("Вопросы не найдены.", "Ошибка", MessageBoxButton.OK, this);
                return;
            }

            var rnd = new System.Random();
            var exam = allQuestions.OrderBy(_ => rnd.Next()).Take(20).ToList();
            var wnd = new QuestionsWindow(exam, "Экзамен", allQuestions);
            wnd.Owner = this;
            try
            {
                this.Hide();
                wnd.ShowDialog();
            }
            finally
            {
                this.Show();
            }
        }
    }
}