using System.Windows.Controls;
using Taxi.WPF.ViewModels.DialogsVM;

namespace Taxi.WPF.Views.Dialogs
{
    public partial class CreateWaybillUC : UserControl
    {
        public CreateWaybillUC(CreateWaybillViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            Loaded += (_, _) => viewModel.Load();
        }
    }
}
