using System.Windows.Controls;
using Taxi.WPF.ViewModels.ManagerViewModels;

namespace Taxi.WPF.Views.ManagerPages
{
    public partial class VehicleInsurancePage : Page
    {
        public VehicleInsurancePage(VehicleInsuranceViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            Loaded += async (_, _) => await viewModel.Loaded();
        }
    }
}
