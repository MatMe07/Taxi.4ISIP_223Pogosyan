using System.Net.Http;
using System.Net.Http.Json;
using Taxi.Core.Models.DB;
using Taxi.Core.Models.VehicleDocument;

namespace Taxi.WPF.Services
{
    public class VehicleDocumentService
    {
        private readonly HttpClient _http;

        public VehicleDocumentService(HttpClient http)
        {
            _http = http;
        }

        public async Task<List<VehicleDocumentDTO>> GetAllAsync()
        {
            var response = await _http.GetFromJsonAsync<List<VehicleDocumentDTO>>("api/vehicleDocument/getAllVehicleDocuments");
            return response ?? [];
        }

        public async Task<List<VehicleDocumentTypeDTO>> GetTypesAsync()
        {
            var response = await _http.GetFromJsonAsync<List<VehicleDocumentTypeDTO>>("api/vehicleDocument/documentTypes");
            return response ?? [];
        }

        public async Task<VehicleDocumentSaveResponse> AddAsync(VehicleDocumentDTO dto)
        {
            var response = await _http.PostAsJsonAsync("api/vehicleDocument/addVehicleDocument", dto);
            return await ReadResponseAsync(response);
        }

        public async Task<VehicleDocumentSaveResponse> UpdateAsync(VehicleDocumentDTO dto)
        {
            var response = await _http.PatchAsJsonAsync("api/vehicleDocument/updateVehicleDocument", dto);
            return await ReadResponseAsync(response);
        }

        public async Task<VehicleDocumentSaveResponse> DeleteAsync(int id)
        {
            var response = await _http.DeleteAsync($"api/vehicleDocument/deleteVehicleDocument/{id}");
            return await ReadResponseAsync(response);
        }

        private static async Task<VehicleDocumentSaveResponse> ReadResponseAsync(HttpResponseMessage response)
        {
            var result = await response.Content.ReadFromJsonAsync<VehicleDocumentSaveResponse>();
            return result ?? new VehicleDocumentSaveResponse { IsSuccess = false, message = "Не удалось получить ответ сервера" };
        }
    }
}
