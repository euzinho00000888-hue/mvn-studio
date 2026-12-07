namespace MvnStudio;

public class App : Application
{
    public App()
    {
        MainPage = new NavigationPage(new ProjectsPage())
        {
            BarBackgroundColor = Theme.Panel,
            BarTextColor = Colors.White
        };
    }
}
