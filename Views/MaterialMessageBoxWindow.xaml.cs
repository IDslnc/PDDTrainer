using System.Windows;

namespace PDDTrainer.Views
{
    public partial class MaterialMessageBoxWindow : Window
    {
        public MaterialMessageBoxWindow(string message, string title)
        {
            InitializeComponent();
            Title = title;
            MessageText.Text = message;
        }

        public MessageBoxResult ShowDialogWithButtons(MessageBoxButton buttons)
        {
            ButtonsPanel.Children.Clear();

            void AddButton(string content, MessageBoxResult result, bool isDefault = false)
            {
                var btn = new System.Windows.Controls.Button
                {
                    Content = content,
                    MinWidth = 75,
                    Margin = new Thickness(8, 0, 0, 0),
                    IsDefault = isDefault,
                    IsCancel = (result == MessageBoxResult.Cancel)
                };
                btn.Click += (_, __) =>
                {
                    this.Tag = result;
                    this.Close();
                };
                ButtonsPanel.Children.Add(btn);
            }

            switch (buttons)
            {
                case MessageBoxButton.OK:
                    AddButton("OK", MessageBoxResult.OK, true);
                    break;
                case MessageBoxButton.OKCancel:
                    AddButton("Cancel", MessageBoxResult.Cancel);
                    AddButton("OK", MessageBoxResult.OK, true);
                    break;
                case MessageBoxButton.YesNo:
                    AddButton("No", MessageBoxResult.No);
                    AddButton("Yes", MessageBoxResult.Yes, true);
                    break;
                case MessageBoxButton.YesNoCancel:
                    AddButton("Cancel", MessageBoxResult.Cancel);
                    AddButton("No", MessageBoxResult.No);
                    AddButton("Yes", MessageBoxResult.Yes, true);
                    break;
            }

            this.ShowDialog();

            if (this.Tag is MessageBoxResult r)
                return r;
            return MessageBoxResult.None;
        }
    }
}