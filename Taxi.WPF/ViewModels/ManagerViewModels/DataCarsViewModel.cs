using MaterialDesignThemes.Wpf;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.Versioning;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using Taxi.Core.Models.DB;
using Taxi.WPF.Commands;
using Taxi.WPF.Services;
using Taxi.WPF.Services.Interfaces;
using Taxi.WPF.Views.Dialogs;

namespace Taxi.WPF.ViewModels.ManagerViewModels
{
    public class DataCarsViewModel : ViewModelBase
    {

        VehiclesServices vehiclesServices;
        AddCarsUC AddCars;
        EditCarUC EditCarUC;
        public DataCarsViewModel(VehiclesServices vehiclesServices, AddCarsUC addCars, EditCarUC editCarUC)
        {
            this.vehiclesServices = vehiclesServices;
            AddCars = addCars;
            EditCarUC = editCarUC;
        }

        private string _search = "";
        public string Search
        {
            get { return _search; }
            set
            {
                _search = value;
                SearchFilt();
                OnPropertyChanged(nameof(Search));
            }
        }

        private string _selectedClassSort = "Все";
        public string SelectedClassSort
        {
            get => _selectedClassSort;
            set
            {
               _selectedClassSort = value;
                SearchFilt();
                OnPropertyChanged(nameof(SelectedClassSort));
            }
        }


        private string _selectedDopuskSort = "Все";
        public string SelectedDopuskSort
        {
            get => _selectedDopuskSort;
            set
            {
                _selectedDopuskSort = value;
                SearchFilt();
                OnPropertyChanged(nameof(SelectedDopuskSort));
            }
        }


        public ObservableCollection<string> SortClasses { get; } = new ObservableCollection<string>();
        public ObservableCollection<string> SortDopusks { get; } = new ObservableCollection<string>();

        private List<VehicleDTO> _allVehicleDTOs;
        public ObservableCollection<VehicleDTO> VehicleDTOs { get; } = new ObservableCollection<VehicleDTO>();

        private AsyncRelayCommand _btnAddCar;
        public AsyncRelayCommand BtnAddCar
        {
            get
            {
                return _btnAddCar ??= new AsyncRelayCommand(
                        async obj=>
                        {
                            
                            //var view = new AddCarsUC();
                            var newVehicle = await DialogHost.Show(AddCars, "AddVehicleDialog");

                            if (newVehicle is VehicleDTO newVeh)
                            {
                                Load();
                                //var newId = VehicleDTOs.LastOrDefault()?.Id + 1;
                                //newVeh.Id = newId ?? 1;
                                //VehicleDTOs.Add(newVeh);
                            }
                        }   
                        );
            }
        }


        private AsyncRelayCommand _btnEditCar;
        public AsyncRelayCommand BtnEditCar
        {
            get
            {
                return _btnEditCar ??
                    (_btnEditCar = new AsyncRelayCommand(
                        async obj=>
                        {
                            //var view = new EditCarUC();
                            Debug.WriteLine("----------------------------------------");
                            Debug.WriteLine(obj);
                            Debug.WriteLine("----------------------------------------");
                            EditCarUC.SelectVehicle = obj as VehicleDTO;
                            VehicleDTO editVehicle;
                            bool isDelete;
                            var selVeh = obj as VehicleDTO;
                            var result= await DialogHost.Show(EditCarUC, "AddVehicleDialog") as (VehicleDTO editVehicle, bool isDelete)?;
                            if (result != null)
                            {
                                await Load();
                                //isDelete = result.Value.isDelete;
                                //editVehicle = result.Value.editVehicle;

                                //if (!isDelete)
                                //    VehicleDTOs[VehicleDTOs.IndexOf(selVeh)] = editVehicle;
                                //else
                                //{
                                //    selVeh.IsActive = false;
                                //    var us = VehicleDTOs.FirstOrDefault(u => u.Id == selVeh.Id);
                                //    if (us != null)
                                //    {
                                //        var ind = VehicleDTOs.IndexOf(us);
                                //        VehicleDTOs.Remove(us);
                                //        VehicleDTOs.Insert(ind, us);
                                //        OnPropertyChanged(nameof(VehicleDTOs));
                                //    }

                                //}
                                    //VehicleDTOs.Remove(obj as VehicleDTO);
                            }
                        }
                        ));
            }
        }


        private AsyncRelayCommand _deleteSelVehicleCommand;
        public AsyncRelayCommand DeleteSelVehicleCommand
        {
            get => _deleteSelVehicleCommand ??= new AsyncRelayCommand(async obj =>
                {

                    var selVeh = obj as VehicleDTO; 
                    if (!selVeh.IsActive)
                    {
                        MessageBox.Show(
                        "Автомобиль уже удален!",
                        "Предупреждение",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                        return;
                    }
                    var res = MessageBox.Show(
                        "Действительно ходите удалить?",
                        "Подтверждение",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);

                    if (res != MessageBoxResult.Yes)
                        return;

                    var result = await vehiclesServices.DeleteVehicleAsync(selVeh);
                    MessageBox.Show(
                        result.message,
                        result.IsDeleted ? "Готово" : "Ошибка",
                        MessageBoxButton.OK,
                        result.IsDeleted ? MessageBoxImage.Information : MessageBoxImage.Warning);
                    if (result.IsDeleted)
                    {

                        //VehicleDTOs.Remove(obj as VehicleDTO);
                        await Load();
                        //selVeh.IsActive = false;
                        //var us = VehicleDTOs.FirstOrDefault(u => u.Id == selVeh.Id);
                        //if (us != null)
                        //{
                        //    var ind = VehicleDTOs.IndexOf(us);
                        //    VehicleDTOs.Remove(us);
                        //    VehicleDTOs.Insert(ind, us);
                        //    OnPropertyChanged(nameof(VehicleDTOs));
                        //}
                    }
                });
        }

        private void SearchFilt()
        {
            var list = _allVehicleDTOs.Where(v => v.GovNumber.Contains(Search, StringComparison.OrdinalIgnoreCase) 
            || v.Model.Contains(Search, StringComparison.OrdinalIgnoreCase)).ToList();

            if (SelectedClassSort != "Все")
            {
                list = list.Where(v=>v.ClassName ==  SelectedClassSort).ToList();
            }
            if (SelectedDopuskSort != "Все")
            {
                list = list.Where(v=>v.AdmissionStatus == SelectedDopuskSort).ToList();
            }

            VehicleDTOs.Clear();
            foreach (var v in list)
                VehicleDTOs.Add(v);
        }

        public async Task Load()
        {
            _allVehicleDTOs = await vehiclesServices.GetAllVehiclesAsync();
            //SortClasses = new ObservableCollection<string>(_allVehicleDTOs.Select(s => s.ClassName).Distinct());
            //VehicleDTOs = new ObservableCollection<VehicleDTO>( await ManagerService.GetAllVehiclesAsync());
            SortClasses.Clear();
            foreach(var s in _allVehicleDTOs.Select(s => s.ClassName).Distinct())
                SortClasses.Add(s);
            SortClasses.Insert(0, "Все");


            SortDopusks.Clear();
            foreach(var s in _allVehicleDTOs.Select(s => s.AdmissionStatus).Distinct())
                SortDopusks.Add(s);
            SortDopusks.Insert(0, "Все");



            VehicleDTOs.Clear();
            foreach(var v in _allVehicleDTOs)
                VehicleDTOs.Add(v);
        }
    }
}
