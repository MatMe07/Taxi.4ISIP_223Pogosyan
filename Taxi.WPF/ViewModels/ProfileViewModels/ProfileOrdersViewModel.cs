using OpenTK.Graphics.ES20;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Taxi.Core.Models.DB;
using Taxi.WPF.Services;

namespace Taxi.WPF.ViewModels.ProfileViewModels
{
    public class ProfileOrdersViewModel : ViewModelBase
    {
        private readonly OrderService _ordersService;
        public ProfileOrdersViewModel(OrderService orderService)
        {
            _ordersService = orderService;
        }


        public async Task  Load ()
        {
            var orders = await _ordersService.GetAllMyOrdersAsync();

            OrderDTOs.Clear();
            foreach (var order in orders)
            {
                OrderDTOs.Add(order);
            }
            
        }

        public ObservableCollection<OrderDTO> OrderDTOs { get;  } = [];
    }
}
