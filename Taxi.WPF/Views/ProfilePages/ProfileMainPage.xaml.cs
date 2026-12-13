using System.Windows.Controls;
using Taxi.WPF.ViewModels.ProfileViewModels;

namespace Taxi.WPF.Views.ProfilePages
{
    /// <summary>
    /// Логика взаимодействия для ProfileMainPage.xaml
    /// </summary>
    public partial class ProfileMainPage : Page
    {
        public ProfileMainPage(ProfileMainViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            Loaded += (_, _) => viewModel.Load();
        }
    }
}
