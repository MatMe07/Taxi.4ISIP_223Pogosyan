using MaterialDesignThemes.Wpf;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using Taxi.Core.Models.DB;
using Taxi.WPF.Commands;
using Taxi.WPF.Services;
using Taxi.WPF.Views.Dialogs;

namespace Taxi.WPF.ViewModels.AdminViewModels
{
    public class UsersViewModel : ViewModelBase
    {
        private readonly UsersServices _usersServices;
        private readonly UserEditUC _userEditUC;

        public UsersViewModel(UsersServices usersServices, UserEditUC userEditUC)
        {
            _usersServices = usersServices;
            _userEditUC = userEditUC;
        }

        private string _search = "";
        public string Search
        {
            get => _search;
            set
            {
                _search = value;
                SearchFilt();
                OnPropertyChanged(nameof(Search));
            }
        }

        private string _selectedRoleSort;
        public string SelectedRoleSort
        {
            get => _selectedRoleSort;
            set
            {
                _selectedRoleSort = value;
                SearchFilt();
                OnPropertyChanged(nameof(SelectedRoleSort));
            }
        }

        public ObservableCollection<string> SortRoles { get; } = [];

        private List<UserDTO> _allUsers = [];
        public ObservableCollection<UserDTO> Users { get; } = [];

        public async Task Load()
        {
            _allUsers = await _usersServices.GetAllUsersAsync();
            _selectedRoleSort = "Все";
            SortRoles.Clear();
            foreach (var role in _allUsers.Select(u => u.RoleName).Where(r => !string.IsNullOrWhiteSpace(r)).Distinct())
                SortRoles.Add(role);
            SortRoles.Insert(0, "Все");

            SearchFilt();
        }

        private void SearchFilt()
        {
            var list = _allUsers.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(Search))
            {
                var search = Search.ToLower();
                list = list.Where(u =>
                    (u.Login?.ToLower().Contains(search) ?? false) ||
                    (u.FIO?.ToLower().Contains(search) ?? false) ||
                    (u.Phone?.ToLower().Contains(search) ?? false));
            }

            if (SelectedRoleSort != "Все")
            {
                list = list.Where(u => u.RoleName == SelectedRoleSort);
            }

            Users.Clear();
            foreach (var user in list)
                Users.Add(user);
        }

        private AsyncRelayCommand _editUserCommand;
        public AsyncRelayCommand EditUserCommand =>
            _editUserCommand ??= new AsyncRelayCommand(async obj =>
            {
                if (obj is not UserDTO user) return;

                _userEditUC.SelectUser = user;

                var result = await DialogHost.Show(_userEditUC, "AddVehicleDialog") as (UserDTO editUser, bool isDelete)?;
                if (result != null)
                {
                    var sourceUser = _allUsers.FirstOrDefault(u => u.Id == user.Id);
                    if (sourceUser != null)
                    {
                        var index = _allUsers.IndexOf(sourceUser);
                        _allUsers[index] = result.Value.editUser;
                    }
                    SearchFilt();
                }
            });

        private AsyncRelayCommand _deleteUserCommand;
        public AsyncRelayCommand DeleteUserCommand =>
            _deleteUserCommand ??= new AsyncRelayCommand(async obj =>
            {
                if (obj is not UserDTO user)
                    return;

                if (!user.isActive)
                {
                    MessageBox.Show(
                        "Пользователь уже удален!",
                        "Предупреждение",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                var res = MessageBox.Show(
                    "Действительно хотите удалить пользователя?",
                    "Подтверждение",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (res != MessageBoxResult.Yes)
                    return;

                var ok = await _usersServices.DeleteUserAsync(user.Id);
                MessageBox.Show(
                    ok ? "Пользователь удалён" : "Не удалось удалить пользователя",
                    ok ? "Готово" : "Ошибка",
                    MessageBoxButton.OK,
                    ok ? MessageBoxImage.Information : MessageBoxImage.Warning);

                if (ok)
                {
                    user.isActive = false;
                    var us = _allUsers.FirstOrDefault(u => u.Id == user.Id);
                    if (us != null)
                        us.isActive = false;
                    SearchFilt();
                }
            });
    }
}
