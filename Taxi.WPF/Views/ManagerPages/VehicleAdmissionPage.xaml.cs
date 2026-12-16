using System.Windows.Controls;
using Taxi.WPF.ViewModels.ManagerViewModels;

namespace Taxi.WPF.Views.ManagerPages
{
    public partial class VehicleAdmissionPage : Page
    {
        public VehicleAdmissionPage(VehicleAdmissionViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            Loaded += async (_, _) => await viewModel.Loaded();
        }
    }
}
