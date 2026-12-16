using System;
using System.Diagnostics;
using Taxi.Core.Models.DB;
using Taxi.WPF.Models;
using Taxi.WPF.Services;

namespace Taxi.WPF.ViewModels.ProfileViewModels
{
    public class ProfileMainViewModel : ViewModelBase
    {
        private readonly ProfileService _profileService;

        public ProfileMainViewModel(ProfileService profileService)
        {
            _profileService = profileService;
        }

        private UserDTO? User => AppSettings.Instance.userSession?.User;

        public bool IsDefaultUser => User?.RoleId is 2 or 1;

        public string Fio => User?.FIO ?? "—";
        public string Phone => User?.Phone ?? "—";
        public string Rating => (User?.DriverProfile?.Rating ?? User?.ClientProfile?.Rating ?? 0).ToString("0.0");
        public int RegistrationYear => User?.CreatedAt.Year ?? 0;

        private int _tripsCount;
        public int TripsCount
        {
            get => _tripsCount;
            private set
            {
                _tripsCount = value;
                OnPropertyChanged(nameof(TripsCount));
            }
        }

        public async void Load()
        {
            OnPropertyChanged(nameof(Fio));
            OnPropertyChanged(nameof(Phone));
            OnPropertyChanged(nameof(IsDefaultUser));
            OnPropertyChanged(nameof(Rating));
            OnPropertyChanged(nameof(RegistrationYear));

            try
            {
                UserStatsDto stat = null;
                switch (User?.RoleId)
                {
                    case 2:
                        stat = await _profileService.GetBalanceAndOrderAsync();
                        User.DriverProfile.Rating = stat.Rating;
                        break;
                    case 1:
                        stat = await _profileService.GetClientStatsAsync();
                        User.ClientProfile.Rating = stat.Rating;
                        break;
                }
                TripsCount = stat?.OrderCount ?? 0;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Не удалось загрузить статистику профиля: {ex.Message}");
            }
        }
    }
}
