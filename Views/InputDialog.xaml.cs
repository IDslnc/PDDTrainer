using System.Windows;

namespace PDDTrainer.Views
{
    public partial class InputDialog : Window
    {
        public string? InputText => TxtInput.Text;

        public InputDialog(string? defaultText = null)
        {
            InitializeComponent();
            TxtInput.Text = defaultText ?? string.Empty;
            TxtInput.Focus();
            TxtInput.SelectAll();
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}