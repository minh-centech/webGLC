using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using webGLCv2.Models;
namespace webGLCv2.Services
{
    public class KhachHangService
    {
        private readonly HttpClient _httpClient;

        public KhachHangService(IHttpClientFactory httpClientFactory)
        {
            // Lấy đúng HttpClient "LegacyApi" đã cấu hình BaseAddress & Timeout
            _httpClient = httpClientFactory.CreateClient("LegacyApi");
        }

        // Gọi API Upsert
        public async Task<(bool Success, string Message)> UpsertKhachHangAsync(KhachHangUpsertRequest request)
        {
            // Đường dẫn tương đối sẽ tự động nối vào BaseAddress (vd: https://localhost:44304/)
            var response = await _httpClient.PostAsJsonAsync("api/khachhang/upsert", request);

            if (response.IsSuccessStatusCode)
            {
                return (true, "Cập nhật thông tin khách hàng thành công.");
            }

            // Đọc thông báo lỗi từ BadRequest(ex.Message) bên Legacy API trả về
            var errorContent = await response.Content.ReadAsStringAsync();
            return (false, errorContent);
        }

        // Gọi API lấy lịch sử theo Email
        public async Task<List<LichSuCapNhatResponse>> GetLichSuCapNhatAsync(string email)
        {
            var url = $"api/khachhang/lich-su?email={Uri.EscapeDataString(email)}";
            var result = await _httpClient.GetFromJsonAsync<List<LichSuCapNhatResponse>>(url);

            return result ?? new List<LichSuCapNhatResponse>();
        }
    }
}
