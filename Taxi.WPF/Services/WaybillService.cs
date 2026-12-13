using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Taxi.Core.Models.DB;
using Taxi.Core.Models.Waybill;

namespace Taxi.WPF.Services
{
    public class WaybillService
    {
        private readonly HttpClient _httpClient;

        public WaybillService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<List<WaybillDTO>> GetMyAsync()
        {
            var response = await _httpClient.GetFromJsonAsync<List<WaybillDTO>>("api/waybill/my");
            return response ?? [];
        }

        public async Task<List<VehicleDTO>> GetAvailableVehiclesAsync()
        {
            var response = await _httpClient.GetFromJsonAsync<List<VehicleDTO>>("api/waybill/available-vehicles");
            return response ?? [];
        }

        public async Task<WaybillResponse> CreateAsync(CreateWaybillRequest request)
        {
            var response = await _httpClient.PostAsJsonAsync("api/waybill", request);
            return await ReadResponseAsync(response);
        }

        public async Task<WaybillResponse> RequestCloseAsync(int waybillId, int fuelEndLiters)
        {
            var request = new RequestCloseWaybillRequest
            {
                WaybillId = waybillId,
                FuelEndLiters = fuelEndLiters
            };
            var response = await _httpClient.PatchAsJsonAsync("api/waybill/request-close", request);
            return await ReadResponseAsync(response);
        }

        private static async Task<WaybillResponse> ReadResponseAsync(HttpResponseMessage response)
        {
            var result = await response.Content.ReadFromJsonAsync<WaybillResponse>();
            return result ?? new WaybillResponse { Message = "Не удалось получить ответ сервера" };
        }
    }
}
