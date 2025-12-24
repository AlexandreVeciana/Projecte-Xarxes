using System.Windows;

namespace BattleMagesClientWPF
{
    public partial class MainMenuWindow : Window
    {
        public MainMenuWindow()
        {
            InitializeComponent();
        }

        private void LanMultiplayer_Click(object sender, RoutedEventArgs e)
        {
            // Open character select
            CharacterSelectWindow charSelect = new CharacterSelectWindow();
            charSelect.Show();
            this.Close();
        }

        private void VsAI_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("AI mode coming soon!", "Not Implemented", 
                          MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}
