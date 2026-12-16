using System.Windows.Controls;
using Taxi.Core.Models.DB;
using Taxi.WPF.ViewModels.DialogsVM;

namespace Taxi.WPF.Views.Dialogs
{
    public partial class AddEditMaintenanceUC : UserControl
    {
        private readonly AddEditMaintenanceViewModel _viewModel;
        public MaintenanceDTO? SelectedMaintenance { get; set; }

        public AddEditMaintenanceUC(AddEditMaintenanceViewModel addEditMaintenanceViewModel)
        {
            InitializeComponent();
            _viewModel = addEditMaintenanceViewModel;
            DataContext = _viewModel;
            Loaded += async (_, _) => await _viewModel.LoadAsync(SelectedMaintenance);
        }
    }
}
