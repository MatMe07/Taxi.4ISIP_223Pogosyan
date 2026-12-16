using System.Net.Http;
using System.Net.Http.Json;
using Taxi.Core.Models.DB;
using Taxi.Core.Models.Maintenance;

namespace Taxi.WPF.Services
{
    public class MaintenanceService
    {
        private readonly HttpClient _http;
        public MaintenanceService(HttpClient http)
        {
            _http = http;
        }

        public async Task<List<MaintenanceDTO>> GetAllMaintenanceAsync()
        {
            var response = await _http.GetFromJsonAsync<List<MaintenanceDTO>>("api/maintenance/getAllMaintenance");
            return response ?? [];
        }

        public async Task<List<MaintenanceStatusDTO>> GetStatusesAsync()
        {
            var response = await _http.GetFromJsonAsync<List<MaintenanceStatusDTO>>("api/maintenance/statuses");
            return response ?? [];
        }

        public async Task<MaintenanceSaveResponse> AddMaintenanceAsync(MaintenanceDTO dto)
        {
            var response = await _http.PostAsJsonAsync("api/maintenance/addMaintenance", dto);
            return await ReadResponseAsync(response);
        }

        public async Task<MaintenanceSaveResponse> UpdateMaintenanceAsync(MaintenanceDTO dto)
        {
            var response = await _http.PatchAsJsonAsync("api/maintenance/updateMaintenance", dto);
            return await ReadResponseAsync(response);
        }

        private static async Task<MaintenanceSaveResponse> ReadResponseAsync(HttpResponseMessage response)
        {
            var result = await response.Content.ReadFromJsonAsync<MaintenanceSaveResponse>();
            if (result != null) return result;
            return new MaintenanceSaveResponse { IsSuccess = false, message = "Не удалось получить ответ сервера" };
        }
    }
}
