using System.Windows;

namespace BattleMagesClientWPF
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            
            // Start with main menu instead of game window
            MainMenuWindow mainMenu = new MainMenuWindow();
            mainMenu.Show();
        }
    }
}
