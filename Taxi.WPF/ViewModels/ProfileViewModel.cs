using OfficeOpenXml.CellPictures;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Navigation;
using Taxi.WPF.Commands;
using Taxi.WPF.Views.ProfilePages;

namespace Taxi.WPF.ViewModels
{
    public class ProfileViewModel : ViewModelBase
    {
        private readonly ProfileMainPage profileMainPage;
        private readonly ProfileEditPage profileEditPage;
        private readonly ProfileOrdersPage profileOrdersPage;
        public Frame frameMain { get; set; }

        public ProfileViewModel(ProfileMainPage _profileMainPage, ProfileEditPage _profileEditPage, ProfileOrdersPage _profileOrdersPage)
        {
            profileMainPage = _profileMainPage;
            profileEditPage = _profileEditPage;
            profileOrdersPage = _profileOrdersPage;
        }

        private RelayCommand _btnGoToProfile;

        public RelayCommand BtnGoToProfile
        {
            get
            {
                return _btnGoToProfile ??
                       (_btnGoToProfile = new RelayCommand(obj =>
                       {
                           frameMain.Navigate(profileEditPage);
                           SelectedItemIndex = -1;
                       }));
            }
        }
        private int _SelectedItemIndex;
        public int SelectedItemIndex
        {
            get => _SelectedItemIndex;
            set
            {
                _SelectedItemIndex = value;
                OnPropertyChanged(nameof(SelectedItemIndex));
                ChangePage();
            }
        }


        private void ChangePage()
        {
            switch (SelectedItemIndex)
            {
                case 0:
                    frameMain.Navigate(profileMainPage);
                    break;
                case 1:
                    frameMain.Navigate(profileOrdersPage);
                    break;
            }
        }

    }
}
