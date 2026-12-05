using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Http;
using webAPI.Models;
using Dapper;

namespace webAPI.Controllers
{
    public class KhachHangController: ApiController
    {
        private readonly string _connectionString = ConfigurationManager.AppSettings["ConnectionString"];

        [HttpPost]
        [Route("api/khachhang/upsert")]
        public async Task<IHttpActionResult> UpsertKhachHang([FromBody] KhachHangUpsertRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.MaSoThue))
            {
                return BadRequest("Mã số thuế không được để trống.");
            }

            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    var parameters = new DynamicParameters();
                    parameters.Add("@MaSoThue", request.MaSoThue, DbType.String, size: 128);
                    parameters.Add("@TenCongTy", request.TenCongTy, DbType.String, size: 255);
                    parameters.Add("@DiaChi", request.DiaChi, DbType.String, size: 512);
                    parameters.Add("@EmailNguoiCapNhat", request.EmailNguoiCapNhat, DbType.String, size: 128);

                    await conn.ExecuteAsync(
                        "dbo.sp_UpsertDanhMucKhachHang",
                        parameters,
                        commandType: CommandType.StoredProcedure
                    );

                    return Ok(new { success = true, message = "Cập nhật thông tin khách hàng thành công." });
                }
            }
            catch (SqlException ex)
            {
                // Bắt chính xác thông báo lỗi từ lệnh RAISERROR trong SQL Server
                // Ví dụ: "Khách hàng chưa tồn tại. Vui lòng nhập đầy đủ Mã số thuế, Tên công ty và Địa chỉ!"
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }

        [HttpGet]
        [Route("api/khachhang/lich-su")]
        public async Task<IHttpActionResult> GetLichSuCapNhat([FromUri] string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return BadRequest("Email không được để trống.");
            }

            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    var parameters = new DynamicParameters();
                    parameters.Add("@Email", email, DbType.String, size: 128);

                    var result = await conn.QueryAsync<LichSuCapNhatResponse>(
                        "dbo.sp_GetLichSuCapNhatKhachHang",
                        parameters,
                        commandType: CommandType.StoredProcedure
                    );

                    return Ok(result.ToList());
                }
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }
    }
}