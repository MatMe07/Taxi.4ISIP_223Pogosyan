using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Taxi.Core.Models.DB;
using Taxi.Core.Models.Export;
using Taxi.WPF.Commands;
using Taxi.WPF.Models;
using Taxi.WPF.Services;
using Windows.Foundation.Collections;

namespace Taxi.WPF.ViewModels.ManagerViewModels
{
    public class ReportsManagerViewModel : ViewModelBase
    {
        VehiclesServices _vehiclesServices;
        PoezdkaService _poezdkaService;
        GenerationFilesService _generationFilesService;
        public ReportsManagerViewModel(VehiclesServices vehiclesServices, PoezdkaService poezdkaService, GenerationFilesService generationFilesService)
        {
            _vehiclesServices = vehiclesServices;
            _poezdkaService = poezdkaService;
            _generationFilesService = generationFilesService;
        }
        public ObservableCollection<string> SortClasses { get; } = [];

        private DateTime _selectStartDate = DateTime.Now;
        public DateTime SelectStartDate
        {
            get => _selectStartDate;
            set { 
                _selectStartDate = value;
                OnPropertyChanged(nameof(SelectStartDate));
            }
        }
        private DateTime _selectEndDate = DateTime.Now.AddDays(5) ;
        public DateTime SelectEndDate
        {
            get => _selectEndDate;
            set { 
                _selectEndDate = value;
                OnPropertyChanged(nameof(SelectEndDate));
            }
        }

        private string _selectedClassSort;
        public string SelectedClassSort
        {
            get => _selectedClassSort;
            set
            {
                _selectedClassSort = value;
                OnPropertyChanged(nameof(SelectedClassSort));
            }
        }

        private bool _clikedBtn = true;
        public bool ClikedBtn
        {
            get => _clikedBtn;
            set
            {
                _clikedBtn = value;
                OnPropertyChanged(nameof(ClikedBtn));
            }
        }



        private bool _visibleDiagramBtn = false;
        public bool VisibleDiagramBtn
        {
            get => _visibleDiagramBtn;
            set
            {
                _visibleDiagramBtn = value;
                OnPropertyChanged(nameof(VisibleDiagramBtn));
            }
        }

        //public List<PoezdkaDTO> poezdkaDTOs { get; set; }


        public decimal TotalEarning => _rangePoezdka?.Sum(p => p.Earnings) ?? 0;

        public int TotalCountOrder => _rangePoezdka?.Select(p => p.OrderId).Distinct().Count() ?? 0;

        public ObservableCollection<decimal> Values1 { get; set; } = [];

        public ObservableCollection<string> Labels { get; } = [];

        public Func<double, string> Labeler { get; set; } = value => value.ToString();

        private List<PoezdkaDTO> _rangePoezdka;

        private AsyncRelayCommand _makeDiagramsCommand;
        public AsyncRelayCommand MakeDiagramsCommand =>
            _makeDiagramsCommand ??= new AsyncRelayCommand(async obj =>
            {
                var poezdkaDTOs = await _poezdkaService.GetAllPoezdkasAsync();
                _rangePoezdka = poezdkaDTOs.Where(p => p.StartedAt >= SelectStartDate && p.FinishedAt <= SelectEndDate).ToList();
                if (SelectedClassSort != "Все") _rangePoezdka = _rangePoezdka.Where(p => p.VehicleClassName == SelectedClassSort).ToList();


                var grouped = _rangePoezdka
                    .GroupBy(p => p.VehicleGosNumber)
                    .Select(g => new { GosNumber = g.Key, Earnings = g.Sum(p => p.Earnings) })
                    .ToList();

                Labels.Clear();
                foreach (var g in grouped)
                    Labels.Add(g.GosNumber);

                Values1.Clear();
                foreach (var g in grouped)
                    Values1.Add(g.Earnings);

                OnPropertyChanged(nameof(TotalCountOrder));
                OnPropertyChanged(nameof(TotalEarning));
                ClikedBtn = false;
                VisibleDiagramBtn = true;
            });

        private string? AskUserFIlePath(string filter, string defaultFilt)
        {
            var saveFileDialog = new SaveFileDialog { 
                Filter= filter,
                DefaultExt = defaultFilt,
                FileName="ВыручкаЗаОпределенныйПериод"
            
            };
            return saveFileDialog.ShowDialog() == true ? saveFileDialog.FileName : null ;
        }

        private async Task GenExcelAsync(string filePath)
        {

            var request = new ExportExcelRequest
            {
                fileName = filePath,
                ColumnNames = { "Госномер", "Выручка", "Заказов"},
                DataEarnings = _rangePoezdka.GroupBy(p => p.VehicleGosNumber)
                    .Select(g => new DataEarnings
                    {
                        GosNumber = g.Key,
                        Earnings = g.Sum(p => p.Earnings),
                        totalOrder = g.Select(p => p.OrderId).Distinct().Count()
                    }).ToList()
            };

            var excelBytes = await _generationFilesService.GenerateExcelAsync(request);
            Debug.WriteLine(excelBytes);

            await File.WriteAllBytesAsync(filePath, excelBytes);
        }


        private async Task GenPDFAsync(string filePath)
        {

            var request = new ExportPDFRequest
            {
                fileName = filePath,
                TtleFile = "Выручка за определенный период",
                Period = $"{SelectStartDate.ToString("dd.MM.yyyy")} - {SelectEndDate.ToString("dd.MM.yyyy")}",
                ClassVehicle = SelectedClassSort,
                WhoSform = AppSettings.Instance.userSession.User.FIO,
                isCreated = DateTime.UtcNow.ToString("g"),
                ColumnNames = new List<string> { "Госномер", "Выручка", "Заказов" },
                DataEarnings = _rangePoezdka.GroupBy(p => p.VehicleGosNumber)
                    .Select(g => new DataEarnings
                    {
                        GosNumber = g.Key,
                        Earnings = g.Sum(p => p.Earnings),
                        totalOrder = g.Select(p => p.OrderId).Distinct().Count()
                    }).ToList()
            };
            var pdfBytes = await _generationFilesService.GeneratePdfAsync(request);
            await File.WriteAllBytesAsync(filePath, pdfBytes);
        }




        private AsyncRelayCommand _exportToFile;
        public AsyncRelayCommand ExportToFileCommand =>
            _exportToFile ??= new AsyncRelayCommand(async obj =>
                {
                    string askUsFilePath;
                    switch (obj)
                    {
                        case "Excel":
                        {
                            askUsFilePath = AskUserFIlePath("Excel (*.xlsx)|*xlsx", ".xlsx");
                            if (askUsFilePath == null)
                            {
                                return;
                            }
                            await GenExcelAsync(askUsFilePath);
                                
                            break;
                        }
                        case "PDF":
                        {
                            askUsFilePath = AskUserFIlePath("PDF (*.pdf)|*pdf", ".pdf");
                            if (askUsFilePath == null)
                            {
                                return;
                            }
                            await GenPDFAsync(askUsFilePath);

                            break;
                        }

                    }
                }
            );

        public async Task Load()
        {
            
            var sort_cl = await _vehiclesServices.GetAllVehicleClassesAsync();
            ClikedBtn = true;
            VisibleDiagramBtn = false;

            SortClasses.Clear();
            foreach (var s in sort_cl.Select(c=>c.Name))
                SortClasses.Add(s);
            SortClasses.Insert(0, "Все");

            SelectedClassSort = "Все";

        }
    }
}
