using System.Windows.Controls;
using Taxi.Core.Models.DB;
using Taxi.WPF.ViewModels.DialogsVM;

namespace Taxi.WPF.Views.Dialogs
{
    public partial class AddEditVehicleDocumentUC : UserControl
    {
        private readonly AddEditVehicleDocumentViewModel _viewModel;

        public VehicleDocumentDTO? SelectedDocument { get; set; }

        public AddEditVehicleDocumentUC(AddEditVehicleDocumentViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = _viewModel;
            Loaded += async (_, _) => await _viewModel.LoadAsync(SelectedDocument);
        }
    }
}
