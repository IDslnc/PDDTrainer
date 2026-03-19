using System.Windows;
using PDDTrainer.Views;

namespace PDDTrainer.Services
{
    public static class MaterialMessageBox
    {
        public static MessageBoxResult Show(string message) =>
            Show(message, string.Empty, MessageBoxButton.OK, null);

        public static MessageBoxResult Show(string message, string title) =>
            Show(message, title, MessageBoxButton.OK, null);

        public static MessageBoxResult Show(string message, string title, MessageBoxButton buttons, Window? owner = null)
        {
            var dlg = new MaterialMessageBoxWindow(message, title);
            if (owner != null) dlg.Owner = owner;
            return dlg.ShowDialogWithButtons(buttons);
        }
    }
}