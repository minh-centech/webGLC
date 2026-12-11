using Dapper;
using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Net;
using System.Threading.Tasks;
using System.Web.Http;
using webAPI.Models;

namespace webAPI.Controllers
{
    public class LenhXuatKhoController : ApiController
    {
        private readonly string _connectionString = ConfigurationManager.AppSettings["ConnectionString"];

        // Model nhận tham số truyền lên từ body (nếu dùng HttpPost)
        public class KiemTraLenhXuatRequest
        {
            public string SoLenhXuat { get; set; }
        }

        [HttpPost]
        [Route("api/lenhxuatkho/kiemtra")]
        public async Task<IHttpActionResult> KiemTraVaLayThongTin([FromBody] KiemTraLenhXuatRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.SoLenhXuat))
            {
                return BadRequest("Vui lòng nhập số lệnh xuất.");
            }

            try
            {
                using (IDbConnection conn = new SqlConnection(_connectionString))
                {
                    var parameters = new DynamicParameters();
                    parameters.Add("@SoLenhXuat", request.SoLenhXuat.Trim(), DbType.String, ParameterDirection.Input, 35);

                    var result = await conn.QueryFirstOrDefaultAsync<LenhXuatKhoDto>(
                        "dbo.sp_KiemTraVaLayThongTinLenhXuatKho",
                        parameters,
                        commandType: CommandType.StoredProcedure
                    );

                    if (result == null)
                    {
                        return NotFound();
                    }

                    return Ok(new
                    {
                        Success = true,
                        Message = "Lấy thông tin lệnh xuất thành công.",
                        Data = result
                    });
                }
            }
            catch (SqlException sqlEx)
            {
                if (sqlEx.Class == 16)
                {
                    return Content(HttpStatusCode.BadRequest, new
                    {
                        Success = false,
                        Message = sqlEx.Message
                    });
                }

                return InternalServerError(sqlEx);
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }
    }
}