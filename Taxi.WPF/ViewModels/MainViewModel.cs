using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Taxi.Core.Models.DB;
using Taxi.WPF.Commands;
using Taxi.WPF.Models;
using Taxi.WPF.Services;
using Taxi.WPF.Services.Interfaces;
using Taxi.WPF.Views;
using Taxi.WPF.Views.UserPages;

namespace Taxi.WPF.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        private string btnContent;
        public string BtnContent
        {
            get
            {
                return btnContent;
            }
            set
            {
                btnContent = value;
                OnPropertyChanged(nameof(BtnContent));
            }
        }
        public ConfigurationService _configurationSerivce;

        private int _rowFrame = 1;
        public int RowFrame
        {
            get { return _rowFrame; }
            set
            {
                _rowFrame = value;
                OnPropertyChanged(nameof(RowFrame));
            }
        }
        public Frame frameMain;

        private RelayCommand _commandOpenProfile;
        public RelayCommand CommandOpenProfile
        {
            get
            {
                return _commandOpenProfile ??= new RelayCommand(obj =>
                    {
                        if (!CheckUserAuth().Result) return;
                        RowFrame = 1;
                        frameMain.Navigate(profilePage);
                    }
                );
            }
        }
        private bool _isBlurVisible = false;
        public bool IsBlurVisible
        {
            get { return _isBlurVisible; }
            set
            {
                _isBlurVisible = value;
                OnPropertyChanged(nameof(IsBlurVisible));
            }
        }

        public void ShowBlur(bool blur)
        {
            _isBlurVisible = blur;
        }

        private Page _mainPage;


        private async Task<bool> CheckUserAuth()
        {
            //return false;
            if (!AppSettings.Instance.IsAuth)
            {
                MessageBox.Show("Сначала войдите в систему!!", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if ( AppSettings.Instance.userSession.User == null)
            {
                var userDTO = await authService.GetMe();
                if (userDTO is null)
                {
                    //AppSettings.Instance.userSession = null;
                    ConfigurationService.RemoveSettings();
                    MessageBox.Show("Ваш аккаунт удален!!", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
                
                _configurationSerivce.AddUser(userDTO);
                
            }
            
            return true;
        }

        public async Task LoadNextPageRoleId()
        {
            if (!await CheckUserAuth())
            {
                frameMain.Navigate(_authorizationPage);
                return;
            }
            switch (AppSettings.Instance.userSession.User.RoleId)
            {
                case 1:
                    {
                        RowFrame = 0;
                        _mainPage = mapPage;
                        break;
                    }
                case 2:
                    {
                        RowFrame = 0;
                        //frameMain.Navigate(mapPage);
                        _mainPage = driverMapPage;
                        break;
                    }
                case 3:
                    {
                        //frameMain.Navigate(managerAutoPage);
                        _mainPage = managerAutoPage;
                        break;
                    }
                case 4:
                    {
                        //frameMain.Navigate(mapPage);
                        _mainPage = administratorPage;
                        break;
                    }
            }
            frameMain.Navigate(_mainPage);

        }

        private MapPage mapPage;
        private DriverMapPage driverMapPage;
        private ProfilePage profilePage;
        private ManagerAutoPage managerAutoPage;
        private AdministratorPage administratorPage;
        private AuthService authService;


        private RelayCommand _btnThemsCommand;

        public RelayCommand BtnThemsCommand
        {
            get
            {
                return _btnThemsCommand ??= new RelayCommand(obj =>
                {
                    string style = AppSettings.Instance.Theme == "light" ? "dark" : "light";
                    AppSettings.Instance.Theme = style;
                    _configurationSerivce.ChangeThems();
                });
            }
        }
        private AsyncRelayCommand _btnIconClickCommand;

        public AsyncRelayCommand BtnIconClickCommand
        {
            get
            {
                return _btnIconClickCommand ??= new AsyncRelayCommand(async obj =>
                {
                    await LoadNextPageRoleId();
                });
            }
        }
        AuthorizationPage _authorizationPage;


        public MainViewModel(MapPage mapPage, ConfigurationService configuration,
            ProfilePage profilePage, ManagerAutoPage managerAutoPage,
            AdministratorPage administratorPage, IAuthService authService,
        AuthorizationPage authorizationPage,
            DriverMapPage driverMapPage
                )
        {
            this.profilePage = profilePage;
            this.driverMapPage = driverMapPage; 
            this.mapPage = mapPage;
            _authorizationPage = authorizationPage;
            _configurationSerivce = configuration;
            this.managerAutoPage = managerAutoPage;
            this.administratorPage = administratorPage;
            this.authService = authService as AuthService;
        }

    }
}
