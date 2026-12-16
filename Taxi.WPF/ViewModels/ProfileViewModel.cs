using OfficeOpenXml.CellPictures;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using Taxi.WPF.Commands;
using Taxi.WPF.Models;
using Taxi.WPF.Views.ProfilePages;

namespace Taxi.WPF.ViewModels
{
    public class ProfileViewModel : ViewModelBase
    {
        private readonly ProfileMainPage _profileMainPage;
        private readonly ProfileEditPage _profileEditPage;
        private readonly ProfileOrdersPage _profileOrdersPage;
        private readonly ProfileWaybillsPage _profileWaybillsPage;
        public Frame FrameMain { get; set; }

        public ProfileViewModel(ProfileMainPage profileMainPage, ProfileEditPage profileEditPage,
            ProfileOrdersPage profileOrdersPage, ProfileWaybillsPage profileWaybillsPage)
        {
            this._profileMainPage = profileMainPage;
            this._profileEditPage = profileEditPage;
            this._profileOrdersPage = profileOrdersPage;
            this._profileWaybillsPage = profileWaybillsPage;
        }

        public void LoadedData()
        {
            OnPropertyChanged(nameof(IsDriver));
            OnPropertyChanged(nameof(IsClientOrDriver));

        }
        public bool IsDriver => AppSettings.Instance.userSession?.User?.RoleId == 2;
        public bool IsClientOrDriver => AppSettings.Instance.userSession?.User?.RoleId is 1 or 2;

        private RelayCommand _btnGoToProfile;

        public RelayCommand BtnGoToProfile
        {
            get
            {
                return _btnGoToProfile ??= new RelayCommand(obj =>
                {
                    FrameMain.Navigate(_profileEditPage);
                    SelectedItemIndex = -1;
                });
            }
        }
        private RelayCommand _btnGoExitProfile;

        public RelayCommand BtnGoExitProfile
        {
            get
            {
                return _btnGoExitProfile ??= new RelayCommand(obj =>
                {
                    var result = MessageBox.Show("Вы уверены, что хотите выйти из аккаунта?",
                        "Подтверждение выхода",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);
                    if (result == MessageBoxResult.Yes)
                    {
                        var mainWindow = Application.Current.MainWindow;
                        if (mainWindow is MainWindow mw)
                            mw.ExitAccount();
                    }
                });
            }
        }
        private int _selectedItemIndex;
        public int SelectedItemIndex
        {
            get => _selectedItemIndex;
            set
            {
                _selectedItemIndex = value;
                OnPropertyChanged(nameof(SelectedItemIndex));
                ChangePage();
            }
        }


        private void ChangePage()
        {
            switch (SelectedItemIndex)
            {
                case 0:
                    FrameMain.Navigate(_profileMainPage);
                    break;
                case 1:
                    FrameMain.Navigate(_profileOrdersPage);
                    break;
                case 2:
                    FrameMain.Navigate(_profileWaybillsPage);
                    break;
            }
        }

    }
}
