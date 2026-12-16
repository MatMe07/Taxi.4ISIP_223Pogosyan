using LiveChartsCore.Geo;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using Taxi.WPF.Views.ManagerPages;
using Windows.ApplicationModel.VoiceCommands;

namespace Taxi.WPF.ViewModels.ManagerViewModels
{
    public class ManagerViewModel : ViewModelBase
    {
        public Frame? FrameMain { get; set; }

        private readonly DataCarsPage _carsPage;
        private readonly ReportsManagerPage _reportsManagerPage;
        private readonly MaintenanceRepairPage _maintenanceRepairPage;
        private readonly VehicleInsurancePage _vehicleInsurancePage;
        private readonly VehicleAdmissionPage _vehicleAdmissionPage;

        public ManagerViewModel(DataCarsPage dataCarsPage,
            ReportsManagerPage reportsManagerPage,
            MaintenanceRepairPage maintenanceRepairPage,
            VehicleInsurancePage vehicleInsurancePage,
            VehicleAdmissionPage vehicleAdmissionPage)
        {
            _carsPage = dataCarsPage;
            _reportsManagerPage = reportsManagerPage;
            _maintenanceRepairPage = maintenanceRepairPage;
            _vehicleInsurancePage = vehicleInsurancePage;
            _vehicleAdmissionPage = vehicleAdmissionPage;
        }

        public void Load()
        {
            SelectedIndexTc = 0;
            ChangePage(0);
        }

        private void ChangePage(int pId)
        {

            switch(pId)
            {
                case 0: FrameMain?.Navigate(_carsPage);break;
                case 1: FrameMain?.Navigate(_maintenanceRepairPage);break;
                case 2: FrameMain?.Navigate(_vehicleInsurancePage);break;
                case 3: FrameMain?.Navigate(_vehicleAdmissionPage);break;
                case 4: FrameMain?.Navigate(_reportsManagerPage);break;
            }
        }

        private int _selectedIndexTc = 0;
        public int SelectedIndexTc
        {
            get => _selectedIndexTc;
            set
            {
                _selectedIndexTc = value;
                ChangePage(value);
                OnPropertyChanged(nameof(SelectedIndexTc));
            }
        }

    }
}
