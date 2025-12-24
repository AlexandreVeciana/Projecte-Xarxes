using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using BattleMages.Shared;

namespace BattleMagesClientWPF
{
    public partial class CharacterSelectWindow : Window
    {
        public CharacterSelectWindow()
        {
            InitializeComponent();
        }

        private void SelectMage_Click(object sender, MouseButtonEventArgs e)
        {
            SelectCharacter(CharacterClass.Mage);
        }

        private void SelectSorcerer_Click(object sender, MouseButtonEventArgs e)
        {
            SelectCharacter(CharacterClass.Sorcerer);
        }

        private void SelectWarlock_Click(object sender, MouseButtonEventArgs e)
        {
            SelectCharacter(CharacterClass.Warlock);
        }

        private void SelectCharacter(CharacterClass selectedClass)
        {
            // Open game window with selected character
            MainWindow gameWindow = new MainWindow(selectedClass);
            gameWindow.Show();
            this.Close();
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            MainMenuWindow menu = new MainMenuWindow();
            menu.Show();
            this.Close();
        }
    }
}
