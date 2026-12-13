using System.Windows.Controls;
using Taxi.WPF.ViewModels.ProfileViewModels;

namespace Taxi.WPF.Views.ProfilePages
{
    public partial class ProfileWaybillsPage : Page
    {
        public ProfileWaybillsPage(ProfileWaybillsViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            Loaded += (_, _) => viewModel.Load();
        }
    }
}
