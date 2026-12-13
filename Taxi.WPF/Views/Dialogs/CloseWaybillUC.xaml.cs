using System.Windows.Controls;
using Taxi.WPF.ViewModels.DialogsVM;

namespace Taxi.WPF.Views.Dialogs
{
    public partial class CloseWaybillUC : UserControl
    {
        public CloseWaybillUC(CloseWaybillViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }
    }
}
