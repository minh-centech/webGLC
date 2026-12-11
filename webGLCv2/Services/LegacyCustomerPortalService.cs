using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using webGLCv2.Models;
using System.Net;

namespace webGLCv2.Services;

public sealed class LegacyCustomerPortalService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;
    private readonly EmailHelper _emailHelper;

    public LegacyCustomerPortalService(HttpClient httpClient, EmailHelper emailHelper)
    {
        _httpClient = httpClient;
        _emailHelper = emailHelper;
    }
    public async Task<AuthenticatedUserDto> LoginAsync(string email, string password)
    {
        var payload = new
        {
            Email = email,
            Password = password
        };

        var response = await _httpClient.PostAsJsonAsync("api/DanhMucKhachHangDoiLenh/Login", payload, JsonOptions);
        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope>(JsonOptions);
        EnsureSuccess(envelope, "Đăng nhập không thành công.");

        using var document = JsonDocument.Parse(envelope!.Data);
        var root = document.RootElement;
        var accountType = GetInt(root, "LoaiTaiKhoan");
        var roleCode = GetString(root, "Ma");
        var emailValue = GetString(root, "Email");
        var displayName = GetString(root, "Ten");

        return new AuthenticatedUserDto
        {
            Id = GetString(root, "ID"),
            Email = string.IsNullOrWhiteSpace(emailValue) ? email : emailValue,
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? email : displayName,
            AccountType = accountType,
            AccountTypeName = GetAccountTypeName(accountType),
            RoleName = GetRoleName(roleCode, accountType)
        };
    }

    public async Task<List<AccountListItem>> GetAccountsAsync()
    {
        var response = await _httpClient.PostAsJsonAsync("api/DanhMucKhachHangDoiLenh/List", new { }, JsonOptions);
        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope>(JsonOptions);
        EnsureSuccess(envelope, "Không thể tải danh sách tài khoản.");

        var result = new List<AccountListItem>();
        using var document = JsonDocument.Parse(envelope!.Data);
        foreach (var item in document.RootElement.EnumerateArray())
        {
            var accountType = GetInt(item, "LoaiTaiKhoan");
            var isActive = GetBool(item, "IsActive");
            var isLockAccount = GetBool(item, "IsLockAccount");
            result.Add(new AccountListItem
            {
                Id = GetString(item, "ID"),
                Name = GetString(item, "Ten"),
                Email = GetString(item, "Email"),
                Phone = GetString(item, "SoDienThoai"),
                AccountType = accountType,
                AccountTypeText = GetAccountTypeName(accountType),
                IsActive = isActive,
                IsLockAccount = isLockAccount,
                StatusText = ResolveStatusText(isActive, isLockAccount)
            });
        }

        return result;
    }

    public async Task<List<ConfigHDDTListItem>> GetConfigHDDTListAsync(
        int? nam = null,
        long? idDanhMucDonVi = null,
        long? idDanhMucLoaiDoiTuong = null)
    {
        var response = await _httpClient.PostAsJsonAsync(
            "api/ConfigHDDT/List",
            new
            {
                Nam = nam,
                IDDanhMucDonVi = idDanhMucDonVi,
                IDDanhMucLoaiDoiTuong = idDanhMucLoaiDoiTuong
            },
            JsonOptions);

        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope>(JsonOptions);
        EnsureSuccess(envelope, "Không thể tải danh sách cấu hình hóa đơn điện tử.");

        if (string.IsNullOrWhiteSpace(envelope!.Data))
        {
            return new List<ConfigHDDTListItem>();
        }

        return JsonSerializer.Deserialize<List<ConfigHDDTListItem>>(envelope.Data, JsonOptions)
               ?? new List<ConfigHDDTListItem>();
    }

    //Insert User mới
    public async Task<ApiEnvelope> InsertKhachHangDoiLenhAsync(
    string email,
    string ten,
    string loaiTaiKhoan,
    string? soDienThoai = null)
    {
        if (string.IsNullOrWhiteSpace(soDienThoai))
        {
            soDienThoai = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString();
        }

        var response = await _httpClient.PostAsJsonAsync(
            "/api/DanhMucKhachHangDoiLenh/Insert",
            new
            {
                LoaiTaiKhoan = loaiTaiKhoan,
                IsActive = true,
                IsLockAccount = false,
                Email = email,
                Ten = ten,
                SoDienThoai = soDienThoai,
                Password = "123654789",
                PasswordConfirm = "123654789",
            },
            JsonOptions);

        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope>(JsonOptions);
        EnsureSuccess(envelope, "Không thể thêm khách hàng đổi lệnh.");

        return envelope!;
    }

    public async Task<long> CreateConfigHDDTAsync(ConfigHDDTEditModel model)
    {
        var response = await _httpClient.PostAsJsonAsync(
            "api/ConfigHDDT/Insert",
            new
            {
                Nam = model.Nam,
                URLHDDT = model.URLHDDT,
                Account = model.Account,
                ACPass = model.ACPass,
                UserName = model.UserName,
                Pass = model.Pass,
                Pattern = model.Pattern,
                Serial = model.Serial,
                IDDanhMucDonVi = model.IDDanhMucDonVi,
                IDDanhMucLoaiDoiTuong = model.IDDanhMucLoaiDoiTuong
            },
            JsonOptions);

        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope>(JsonOptions);
        EnsureSuccess(envelope, "Không thể thêm cấu hình hóa đơn điện tử.");

        using var document = JsonDocument.Parse(envelope!.Data);
        return GetLong(document.RootElement, "ID");
    }

    public async Task UpdateConfigHDDTAsync(ConfigHDDTListItem model)
    {
        var response = await _httpClient.PostAsJsonAsync(
            "api/ConfigHDDT/Update",
            new
            {
                ID = model.ID,
                Nam = model.Nam,
                URLHDDT = model.URLHDDT,
                Account = model.Account,
                ACPass = model.ACPass,
                UserName = model.UserName,
                Pass = model.Pass,
                Pattern = model.Pattern,
                Serial = model.Serial,
                IDDanhMucDonVi = model.IDDanhMucDonVi,
                IDDanhMucLoaiDoiTuong = model.IDDanhMucLoaiDoiTuong
            },
            JsonOptions);

        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope>(JsonOptions);
        EnsureSuccess(envelope, "Không thể cập nhật cấu hình hóa đơn điện tử.");
    }

    public async Task DeleteConfigHDDTAsync(long id)
    {
        var response = await _httpClient.PostAsJsonAsync(
            "api/ConfigHDDT/Delete",
            new { ID = id },
            JsonOptions);

        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope>(JsonOptions);
        EnsureSuccess(envelope, "Không thể xoá cấu hình hóa đơn điện tử.");
    }

    public async Task SetAccountStateAsync(string id, bool isActive, bool isLockAccount)
    {
        var response = await _httpClient.PostAsJsonAsync(
            "api/DanhMucKhachHangDoiLenh/SetActive",
            new { ID = id, IsActive = isActive, IsLockAccount = isLockAccount },
            JsonOptions);

        response.EnsureSuccessStatusCode();
        var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope>(JsonOptions);
        EnsureSuccess(envelope, "Không thể cập nhật trạng thái tài khoản.");
    }

    public async Task DeleteAccountAsync(string id)
    {
        var response = await _httpClient.PostAsJsonAsync(
            "api/DanhMucKhachHangDoiLenh/Delete",
            new { ID = id },
            JsonOptions);

        response.EnsureSuccessStatusCode();
        var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope>(JsonOptions);
        EnsureSuccess(envelope, "Không thể xoá tài khoản.");
    }

    public async Task ApproveAccountAndNotifyAsync(string id, string email)
    {
        await SetAccountStateAsync(id, true, false);
        await _emailHelper.SendEmailAsync(email, EmailHelper.AccountApprovedSuccessTemplateId);
    }

    public Task<long?> FindOnlineOrderIdByHouseBillAsync(long idDanhMucKhachHangDoiLenh, string houseBill)
        => FindOnlineOrderIdByHouseBillAsync(idDanhMucKhachHangDoiLenh, houseBill, includeCustomerFilter: true);

    private async Task<long?> FindOnlineOrderIdByHouseBillAsync(long? idDanhMucKhachHangDoiLenh, string houseBill, bool includeCustomerFilter)
    {
        if (string.IsNullOrWhiteSpace(houseBill))
        {
            return null;
        }

        if (includeCustomerFilter && (!idDanhMucKhachHangDoiLenh.HasValue || idDanhMucKhachHangDoiLenh.Value <= 0))
        {
            return null;
        }

        object request = includeCustomerFilter
            ? new
            {
                IDDanhMucKhachHangDoiLenh = idDanhMucKhachHangDoiLenh,
                HouseBill = houseBill.Trim(),
                Page = 1,
                PageSize = 1
            }
            : new
            {
                HouseBill = houseBill.Trim(),
                Page = 1,
                PageSize = 1
            };

        var response = await _httpClient.PostAsJsonAsync("api/LenhOnlines/List", request, JsonOptions);

        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope>(JsonOptions);
        EnsureSuccess(envelope, "Không thể kiểm tra lệnh online theo House Bill.");

        using var document = JsonDocument.Parse(envelope!.Data);
        var root = document.RootElement;
        var itemsElement = root.TryGetProperty("Items", out var itemsValue) ? itemsValue : root;

        if (itemsElement.ValueKind != JsonValueKind.Array || itemsElement.GetArrayLength() == 0)
        {
            return null;
        }

        var item = itemsElement[0];
        return GetLong(item, "ID");
    }

    public async Task<OnlineOrderRecord?> FindOnlineOrderByHouseBillAsync(string houseBill)
    {
        var orderId = await FindOnlineOrderIdByHouseBillAsync(null, houseBill, includeCustomerFilter: false);
        if (!orderId.HasValue)
        {
            return null;
        }

        return new OnlineOrderRecord
        {
            Id = orderId.Value.ToString(),
            OrderCode = string.Empty,
            UserId = 0,
            UserEmail = string.Empty,
            CustomerName = string.Empty,
            PhoneNumber = string.Empty,
            IdentityNumber = string.Empty,
            VehicleNumber = string.Empty,
            TaxCode = string.Empty,
            CompanyName = string.Empty,
            CompanyAddress = string.Empty,
            CompanyEmail = string.Empty,
            HouseBill = houseBill.Trim(),
            ContainerNumber = string.Empty,
            DeclarationNumber = string.Empty,
            StatusCode = 0,
            Status = string.Empty
        };
    }

    public async Task<bool> HouseBillExistsAsync(string houseBill)
    {
        var order = await FindOnlineOrderByHouseBillAsync(houseBill);
        return order is not null;
    }

    public async Task<AccountDocumentDetails> GetAccountDocumentsAsync(string id)
    {
        var envelope = await _httpClient.GetFromJsonAsync<ApiEnvelope>(
            $"api/DanhMucKhachHangDoiLenh/GetHoSoDoanhNghiep?id={Uri.EscapeDataString(id)}",
            JsonOptions);

        EnsureSuccess(envelope, "Không thể tải hồ sơ tài liệu.");

        using var document = JsonDocument.Parse(envelope!.Data);
        var root = document.RootElement;
        var accountType = GetInt(root, "LoaiTaiKhoan");
        var details = new AccountDocumentDetails
        {
            Id = GetString(root, "ID"),
            Name = GetString(root, "Ten"),
            Email = GetString(root, "Email"),
            Phone = GetString(root, "SoDienThoai"),
            AccountType = accountType,
            AccountTypeText = GetAccountTypeName(accountType),
            IsActive = GetBool(root, "IsActive"),
            IsLockAccount = GetBool(root, "IsLockAccount"),
            CompanyName = GetString(root, "TenDoanhNghiep"),
            TaxCode = GetString(root, "MaSoThue"),
            CompanyEmail = GetString(root, "EmailDoanhNghiep"),
            BillingEmail = GetString(root, "EmailXuatHoaDon")
        };

        if (accountType == 2)
        {
            var companyProfile = await GetLatestEnterpriseProfileAsync(id);
            if (companyProfile is not null)
            {
                details.CompanyId = companyProfile.ID.ToString();
                details.CompanyName = companyProfile.TenDoanhNghiep;
                details.TaxCode = companyProfile.MaSoThue;
                details.CompanyEmail = companyProfile.EmailDoanhNghiep;
                details.CompanyAddress = companyProfile.DiaChi;
                details.CompanyPhone = companyProfile.SoDienThoaiDoanhNghiep;
                details.CompanyFax = companyProfile.SoFax;
                details.BusinessLicenseNumber = companyProfile.GiayPhepKinhDoanh;
                details.IssueDate = companyProfile.NgayCap;
                details.IssuePlace = companyProfile.NoiCap;
                details.AuthorizedRepresentative = companyProfile.DaiDienCoThamQuyen;
                details.RepresentativeTitle = companyProfile.ChucVu;
                details.AuthorizedCompany = companyProfile.DoanhNghiepCongTyDuocUyQuyen;
                details.ServiceUserName = companyProfile.TenDangNhapDangKyDichVu;
                details.BillingEmail = companyProfile.EmailXuatHoaDon;
                details.CitizenIdNumber = companyProfile.SoCMNDCanCuoc;
            }

            details.Documents.Add(BuildDocument("Bản scan giấy phép kinh doanh", GetString(root, "BanScanGiayPhepKinhDoanhPath"), "BanScanGiayPhepKinhDoanhPath", "NguoiDungDoanhNghiep/GiayPhepKinhDoanh"));
            details.Documents.Add(BuildDocument("Bản scan CMND / Căn cước", GetString(root, "BanScanSoCMNDCanCuocPath"), "BanScanSoCMNDCanCuocPath", "NguoiDungDoanhNghiep/CanCuoc"));
            details.Documents.Add(BuildDocument("Bản đăng ký ePort có chữ ký số", GetString(root, "BanDangKyEPortChuKySoPath"), "BanDangKyEPortChuKySoPath", "NguoiDungDoanhNghiep/DangKyEPort"));
        }
        else
        {
            details.Documents.Add(BuildDocument("Bản scan CMND / Căn cước", GetString(root, "BanScanSoCMNDCanCuocPathCaNhan"), "BanScanSoCMNDCanCuocPathCaNhan", "KhachHangCaNhan/CanCuoc"));
            details.Documents.Add(BuildDocument("Bản đăng ký cá nhân có chữ ký", GetString(root, "BanDangKyCaNhanCoChuKyPath"), "BanDangKyCaNhanCoChuKyPath", "KhachHangCaNhan/DangKy"));
        }

        return details;
    }

    public async Task UpdatePersonalDocumentsAsync(
        string accountId,
        string currentCitizenCardPath,
        string currentSignedFormPath,
        string fieldKey,
        string relativePath)
    {
        var payload = new
        {
            ID = accountId,
            BanScanSoCMNDCanCuocPathCaNhan = fieldKey == "BanScanSoCMNDCanCuocPathCaNhan" ? relativePath : NullIfEmpty(currentCitizenCardPath),
            BanDangKyCaNhanCoChuKyPath = fieldKey == "BanDangKyCaNhanCoChuKyPath" ? relativePath : NullIfEmpty(currentSignedFormPath)
        };

        var response = await _httpClient.PostAsJsonAsync("api/DanhMucKhachHangDoiLenh/SaveTaiLieuCaNhan", payload, JsonOptions);
        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope>(JsonOptions);
        EnsureSuccess(envelope, "Không thể cập nhật tài liệu cá nhân.");
    }

    public async Task UpdateEnterpriseDocumentAsync(string accountId, string fieldKey, string relativePath)
    {
        var profile = await GetLatestEnterpriseProfileAsync(accountId);
        if (profile is null)
        {
            throw new InvalidOperationException("Không tìm thấy hồ sơ doanh nghiệp để cập nhật tài liệu.");
        }

        switch (fieldKey)
        {
            case "BanScanGiayPhepKinhDoanhPath":
                profile.BanScanGiayPhepKinhDoanhPath = relativePath;
                break;
            case "BanScanSoCMNDCanCuocPath":
                profile.BanScanSoCMNDCanCuocPath = relativePath;
                break;
            case "BanDangKyEPortChuKySoPath":
                profile.BanDangKyEPortChuKySoPath = relativePath;
                break;
            default:
                throw new InvalidOperationException("Loại tài liệu doanh nghiệp không hợp lệ.");
        }

        var payload = new
        {
            ID = profile.ID,
            IDDanhMucKhachHangDoiLenh = profile.IDDanhMucKhachHangDoiLenh,
            TenDoanhNghiep = profile.TenDoanhNghiep,
            MaSoThue = profile.MaSoThue,
            DiaChi = profile.DiaChi,
            SoDienThoaiDoanhNghiep = profile.SoDienThoaiDoanhNghiep,
            EmailDoanhNghiep = profile.EmailDoanhNghiep,
            SoFax = NullIfEmpty(profile.SoFax),
            GiayPhepKinhDoanh = NullIfEmpty(profile.GiayPhepKinhDoanh),
            NgayCap = profile.NgayCap,
            NoiCap = NullIfEmpty(profile.NoiCap),
            DaiDienCoThamQuyen = NullIfEmpty(profile.DaiDienCoThamQuyen),
            ChucVu = NullIfEmpty(profile.ChucVu),
            DoanhNghiepCongTyDuocUyQuyen = NullIfEmpty(profile.DoanhNghiepCongTyDuocUyQuyen),
            TenDangNhapDangKyDichVu = NullIfEmpty(profile.TenDangNhapDangKyDichVu),
            EmailXuatHoaDon = NullIfEmpty(profile.EmailXuatHoaDon),
            SoCMNDCanCuoc = NullIfEmpty(profile.SoCMNDCanCuoc),
            BanScanGiayPhepKinhDoanhPath = NullIfEmpty(profile.BanScanGiayPhepKinhDoanhPath),
            BanScanSoCMNDCanCuocPath = NullIfEmpty(profile.BanScanSoCMNDCanCuocPath),
            BanDangKyEPortChuKySoPath = NullIfEmpty(profile.BanDangKyEPortChuKySoPath),
            IsActive = profile.IsActive
        };

        var response = await _httpClient.PostAsJsonAsync("api/DanhMucKhachHangDoiLenh/SaveDoanhNghiep", payload, JsonOptions);
        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope>(JsonOptions);
        EnsureSuccess(envelope, "Không thể cập nhật tài liệu doanh nghiệp.");
    }

    public async Task<List<LegacyCompanyProfile>> GetCompaniesByCustomerAsync(string accountId)
    {
        var envelope = await _httpClient.GetFromJsonAsync<ApiEnvelope>(
            $"api/DanhMucKhachHangDoiLenh/ListDoanhNghiepByKhachHang?khachHangId={Uri.EscapeDataString(accountId)}",
            JsonOptions);

        EnsureSuccess(envelope, "Không thể tải thông tin doanh nghiệp.");

        return JsonSerializer.Deserialize<List<LegacyCompanyProfile>>(envelope!.Data, JsonOptions) ?? new List<LegacyCompanyProfile>();
    }

    public async Task<long> CreateCompanyAsync(string accountId, UserCompanyFormModel model)
    {

        var payload = new
        {
            IDDanhMucKhachHangDoiLenh = accountId,
            TenDoanhNghiep = model.TenDoanhNghiep,
            MaSoThue = model.MaSoThue,
            DiaChi = model.DiaChi,
            SoDienThoaiDoanhNghiep = model.SoDienThoaiDoanhNghiep,
            EmailDoanhNghiep = model.EmailDoanhNghiep,
            SoFax = NullIfEmpty(model.SoFax ?? string.Empty),
            GiayPhepKinhDoanh = NullIfEmpty(model.GiayPhepKinhDoanh ?? string.Empty),
            NgayCap = model.NgayCap,
            NoiCap = NullIfEmpty(model.NoiCap ?? string.Empty),
            DaiDienCoThamQuyen = NullIfEmpty(model.DaiDienCoThamQuyen ?? string.Empty),
            ChucVu = NullIfEmpty(model.ChucVu ?? string.Empty),
            DoanhNghiepCongTyDuocUyQuyen = NullIfEmpty(model.DoanhNghiepCongTyDuocUyQuyen ?? string.Empty),
            TenDangNhapDangKyDichVu = NullIfEmpty(model.TenDangNhapDangKyDichVu ?? string.Empty),
            EmailXuatHoaDon = NullIfEmpty(model.EmailXuatHoaDon ?? string.Empty),
            SoCMNDCanCuoc = NullIfEmpty(model.SoCMNDCanCuoc ?? string.Empty),
            BanScanGiayPhepKinhDoanhPath = (string?)null,
            BanScanSoCMNDCanCuocPath = (string?)null,
            BanDangKyEPortChuKySoPath = (string?)null,
            IsActive = false
        };

        var response = await _httpClient.PostAsJsonAsync("api/DanhMucKhachHangDoiLenh/SaveDoanhNghiep", payload, JsonOptions);
        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope>(JsonOptions);
        EnsureSuccess(envelope, "Không thể tạo thông tin doanh nghiệp.");

        using var document = JsonDocument.Parse(envelope!.Data);
        return GetLong(document.RootElement, "ID");
    }


    public async Task SetEnterpriseApprovalAsync(LegacyCompanyProfile company, bool isApproved)
    {
        var payload = new
        {
            ID = company.ID,
            IDDanhMucKhachHangDoiLenh = company.IDDanhMucKhachHangDoiLenh,
            TenDoanhNghiep = company.TenDoanhNghiep,
            MaSoThue = company.MaSoThue,
            DiaChi = company.DiaChi,
            SoDienThoaiDoanhNghiep = company.SoDienThoaiDoanhNghiep,
            EmailDoanhNghiep = company.EmailDoanhNghiep,
            SoFax = NullIfEmpty(company.SoFax),
            GiayPhepKinhDoanh = NullIfEmpty(company.GiayPhepKinhDoanh),
            NgayCap = company.NgayCap,
            NoiCap = NullIfEmpty(company.NoiCap),
            DaiDienCoThamQuyen = NullIfEmpty(company.DaiDienCoThamQuyen),
            ChucVu = NullIfEmpty(company.ChucVu),
            DoanhNghiepCongTyDuocUyQuyen = NullIfEmpty(company.DoanhNghiepCongTyDuocUyQuyen),
            TenDangNhapDangKyDichVu = NullIfEmpty(company.TenDangNhapDangKyDichVu),
            EmailXuatHoaDon = NullIfEmpty(company.EmailXuatHoaDon),
            SoCMNDCanCuoc = NullIfEmpty(company.SoCMNDCanCuoc),
            BanScanGiayPhepKinhDoanhPath = NullIfEmpty(company.BanScanGiayPhepKinhDoanhPath),
            BanScanSoCMNDCanCuocPath = NullIfEmpty(company.BanScanSoCMNDCanCuocPath),
            BanDangKyEPortChuKySoPath = NullIfEmpty(company.BanDangKyEPortChuKySoPath),
            IsActive = isApproved
        };

        var response = await _httpClient.PostAsJsonAsync("api/DanhMucKhachHangDoiLenh/SaveDoanhNghiep", payload, JsonOptions);
        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope>(JsonOptions);
        EnsureSuccess(envelope, "Không thể cập nhật trạng thái duyệt doanh nghiệp.");
    }

    public async Task ApproveEnterpriseAndNotifyAsync(LegacyCompanyProfile company, string email)
    {
        await SetEnterpriseApprovalAsync(company, true);
        await _emailHelper.SendEmailAsync(email, EmailHelper.AccountApprovedSuccessTemplateId);
    }

    public async Task UpdateCompanyProfileAsync(
        LegacyCompanyProfile company,
        string companyName,
        string billingEmail,
        string companyAddress,
        string companyPhone)
    {
        var payload = new
        {
            ID = company.ID,
            IDDanhMucKhachHangDoiLenh = company.IDDanhMucKhachHangDoiLenh,
            TenDoanhNghiep = companyName,
            MaSoThue = company.MaSoThue,
            DiaChi = companyAddress,
            SoDienThoaiDoanhNghiep = companyPhone,
            EmailDoanhNghiep = NullIfEmpty(company.EmailDoanhNghiep),
            SoFax = NullIfEmpty(company.SoFax),
            GiayPhepKinhDoanh = NullIfEmpty(company.GiayPhepKinhDoanh),
            NgayCap = company.NgayCap,
            NoiCap = NullIfEmpty(company.NoiCap),
            DaiDienCoThamQuyen = NullIfEmpty(company.DaiDienCoThamQuyen),
            ChucVu = NullIfEmpty(company.ChucVu),
            DoanhNghiepCongTyDuocUyQuyen = NullIfEmpty(company.DoanhNghiepCongTyDuocUyQuyen),
            TenDangNhapDangKyDichVu = NullIfEmpty(company.TenDangNhapDangKyDichVu),
            EmailXuatHoaDon = NullIfEmpty(billingEmail),
            SoCMNDCanCuoc = NullIfEmpty(company.SoCMNDCanCuoc),
            BanScanGiayPhepKinhDoanhPath = NullIfEmpty(company.BanScanGiayPhepKinhDoanhPath),
            BanScanSoCMNDCanCuocPath = NullIfEmpty(company.BanScanSoCMNDCanCuocPath),
            BanDangKyEPortChuKySoPath = NullIfEmpty(company.BanDangKyEPortChuKySoPath),
            IsActive = company.IsActive
        };

        var response = await _httpClient.PostAsJsonAsync("api/DanhMucKhachHangDoiLenh/SaveDoanhNghiep", payload, JsonOptions);
        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope>(JsonOptions);
        EnsureSuccess(envelope, "Không thể cập nhật thông tin doanh nghiệp.");
    }

    public async Task UpdateEnterpriseProfileAsync(
        string accountId,
        string companyName,
        string companyEmail,
        string companyAddress,
        string companyPhone,
        string? companyFax,
        string? businessLicenseNumber,
        DateTime? issueDate,
        string? issuePlace,
        string? authorizedRepresentative,
        string? representativeTitle,
        string? billingEmail)
    {
        var profile = await GetLatestEnterpriseProfileAsync(accountId);
        if (profile is null)
        {
            throw new InvalidOperationException("Không tìm thấy hồ sơ doanh nghiệp để cập nhật.");
        }

        var payload = new
        {
            ID = profile.ID,
            IDDanhMucKhachHangDoiLenh = profile.IDDanhMucKhachHangDoiLenh,
            TenDoanhNghiep = companyName,
            MaSoThue = profile.MaSoThue,
            DiaChi = companyAddress,
            SoDienThoaiDoanhNghiep = companyPhone,
            EmailDoanhNghiep = companyEmail,
            SoFax = NullIfEmpty(companyFax ?? string.Empty),
            GiayPhepKinhDoanh = NullIfEmpty(businessLicenseNumber ?? string.Empty),
            NgayCap = issueDate,
            NoiCap = NullIfEmpty(issuePlace ?? string.Empty),
            DaiDienCoThamQuyen = NullIfEmpty(authorizedRepresentative ?? string.Empty),
            ChucVu = NullIfEmpty(representativeTitle ?? string.Empty),
            DoanhNghiepCongTyDuocUyQuyen = NullIfEmpty(profile.DoanhNghiepCongTyDuocUyQuyen),
            TenDangNhapDangKyDichVu = NullIfEmpty(profile.TenDangNhapDangKyDichVu),
            EmailXuatHoaDon = NullIfEmpty(billingEmail ?? string.Empty),
            SoCMNDCanCuoc = NullIfEmpty(profile.SoCMNDCanCuoc),
            BanScanGiayPhepKinhDoanhPath = NullIfEmpty(profile.BanScanGiayPhepKinhDoanhPath),
            BanScanSoCMNDCanCuocPath = NullIfEmpty(profile.BanScanSoCMNDCanCuocPath),
            BanDangKyEPortChuKySoPath = NullIfEmpty(profile.BanDangKyEPortChuKySoPath),
            IsActive = profile.IsActive
        };

        var response = await _httpClient.PostAsJsonAsync("api/DanhMucKhachHangDoiLenh/SaveDoanhNghiep", payload, JsonOptions);
        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope>(JsonOptions);
        EnsureSuccess(envelope, "Không thể cập nhật thông tin doanh nghiệp.");
    }
    public async Task RegisterAccountAsync(RegisterAccountModel model)
    {
        var response = await _httpClient.PostAsJsonAsync("api/DanhMucKhachHangDoiLenh/RegisterTaiKhoan", model, JsonOptions);
        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope>(JsonOptions);
        EnsureSuccess(envelope, "Không thể gửi đăng ký tài khoản.");
    }

    public async Task<string> RecoverPasswordAsync(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("Email is required.", nameof(email));
        }

        var response = await _httpClient.PostAsJsonAsync(
            "api/DanhMucKhachHangDoiLenh/RecoverPassword",
            new { Email = email.Trim() },
            JsonOptions);

        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope>(JsonOptions);
        EnsureSuccess(envelope, "Không thể cấp lại mật khẩu.");

        var newPassword = envelope?.Data?.Trim();
        if (string.IsNullOrWhiteSpace(newPassword))
        {
            throw new InvalidOperationException("Không thể tạo mật khẩu mới.");
        }

        return newPassword;
    }

    public async Task RecoverPasswordAndNotifyAsync(string email)
    {
        var newPassword = await RecoverPasswordAsync(email);
        await _emailHelper.SendPasswordResetEmailAsync(email, newPassword);
    }

    public async Task UpdatePersonalProfileAsync(string accountId, string fullName, string phoneNumber, string? billingEmail, string? email = null)
    {
        var payload = new
        {
            ID = accountId,
            Ten = fullName,
            SoDienThoai = phoneNumber,
            Email = NullIfEmpty(email ?? string.Empty),
            EmailXuatHoaDon = NullIfEmpty(billingEmail ?? string.Empty)
        };

        var response = await _httpClient.PostAsJsonAsync("api/DanhMucKhachHangDoiLenh/SaveThongTinCaNhan", payload, JsonOptions);
        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope>(JsonOptions);
        EnsureSuccess(envelope, "Không thể cập nhật thông tin cá nhân.");
    }

    public async Task UpdateOrderPickupDateAsync(OnlineOrderRecord order, DateTime pickupDate)
    {
        if (!long.TryParse(order.Id, out var id))
        {
            throw new InvalidOperationException("Không xác định được ID lệnh để cập nhật ngày lấy hàng.");
        }

        var response = await _httpClient.PostAsJsonAsync(
            "api/LenhOnlines/Update",
            new LenhOnlinesUpdateRequest
            {
                ID = id,
                HoVaTen = order.CustomerName,
                SoDienThoai = order.PhoneNumber,
                SoCMND = order.IdentityNumber,
                SoXe = order.VehicleNumber,
                MaSoThue = order.TaxCode,
                TenCongTy = order.CompanyName,
                DiaChi = order.CompanyAddress,
                Email = order.CompanyEmail,
                HouseBill = order.HouseBill,
                SoCont = order.ContainerNumber,
                NgayLayHang = pickupDate.Date,
                SoToKhai = order.DeclarationNumber,
                TrangThai = order.StatusCode,
                IDDanhMucKhachHangDoiLenh = order.UserId
            },
            JsonOptions);

        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope>(JsonOptions);
        EnsureSuccess(envelope, "Không thể cập nhật ngày lấy hàng cho lệnh online.");
    }

    public async Task UpdateOrderInfoAsync(OnlineOrderRecord order)
    {
        if (!long.TryParse(order.Id, out var id))
        {
            throw new InvalidOperationException("Không xác định được ID lệnh để cập nhật thông tin.");
        }

        var response = await _httpClient.PostAsJsonAsync(
            "api/LenhOnlines/Update",
            new LenhOnlinesUpdateRequest
            {
                ID = id,
                HoVaTen = order.CustomerName,
                SoDienThoai = NullIfEmpty(order.PhoneNumber),
                SoCMND = NullIfEmpty(order.IdentityNumber),
                SoXe = NullIfEmpty(order.VehicleNumber),
                MaSoThue = NullIfEmpty(order.TaxCode),
                TenCongTy = NullIfEmpty(order.CompanyName),
                DiaChi = NullIfEmpty(order.CompanyAddress),
                Email = NullIfEmpty(order.CompanyEmail),
                HouseBill = NullIfEmpty(order.HouseBill),
                SoCont = NullIfEmpty(order.ContainerNumber),
                SoToKhai = NullIfEmpty(order.DeclarationNumber),
                TrangThai = order.StatusCode,
                IDDanhMucKhachHangDoiLenh = order.UserId
            },
            JsonOptions);

        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope>(JsonOptions);
        EnsureSuccess(envelope, "Không thể cập nhật thông tin lệnh online.");
    }

    //Delete Lenhonline
    public async Task<ApiEnvelope> DeleteLenhOnline(long idLenhOnline)
    {
        var response = await _httpClient.PostAsJsonAsync(
           "api/LenhOnlines/Delete",
           new 
           {
               ID = idLenhOnline,
               
           },
           JsonOptions);
        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope>(JsonOptions);
        EnsureSuccess(envelope, "Không thể cập nhật thông tin lệnh online.");
        return envelope;
    }

    public async Task MarkOrderAsCompletedAsync(OnlineOrderRecord order, string? traceTag = null)
    {
        if (!long.TryParse(order.Id, out var id))
        {
            throw new InvalidOperationException("Không xác định được ID lệnh để cập nhật trạng thái hoàn thành.");
        }

        var request = new LenhOnlinesUpdateRequest
        {
            ID = id,
            HoVaTen = order.CustomerName,
            SoDienThoai = order.PhoneNumber,
            SoCMND = order.IdentityNumber,
            SoXe = order.VehicleNumber,
            MaSoThue = order.TaxCode,
            TenCongTy = order.CompanyName,
            DiaChi = order.CompanyAddress,
            Email = order.CompanyEmail,
            HouseBill = order.HouseBill,
            SoCont = order.ContainerNumber,
            SoToKhai = order.DeclarationNumber,
            TrangThai = 1,
            IDDanhMucKhachHangDoiLenh = order.UserId,
            HoanThanh = true
        };

        var logPrefix = string.IsNullOrWhiteSpace(traceTag)
            ? "[LegacyCustomerPortalService][MarkOrderAsCompleted]"
            : $"[LegacyCustomerPortalService][MarkOrderAsCompleted][{traceTag}]";

        Console.WriteLine($"{logPrefix} POST api/LenhOnlines/Update");
        Console.WriteLine($"{logPrefix} Request={JsonSerializer.Serialize(request, JsonOptions)}");
        Console.WriteLine($"{logPrefix} CompleteSync => TrangThai={request.TrangThai} | HoanThanh={request.HoanThanh?.ToString().ToLowerInvariant()}");

        var response = await _httpClient.PostAsJsonAsync("api/LenhOnlines/Update", request, JsonOptions);
        var responseBody = await response.Content.ReadAsStringAsync();

        Console.WriteLine($"{logPrefix} Response={(int)response.StatusCode} {response.ReasonPhrase}");
        Console.WriteLine($"{logPrefix} ResponseBody={responseBody}");

        response.EnsureSuccessStatusCode();

        ApiEnvelope? envelope;
        try
        {
            envelope = JsonSerializer.Deserialize<ApiEnvelope>(responseBody, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("Không thể cập nhật trạng thái hoàn thành cho lệnh online.", ex);
        }

        EnsureSuccess(envelope, "Không thể cập nhật trạng thái hoàn thành cho lệnh online.");
    }

    public async Task ChangePasswordAsync(string email, string oldPassword, string newPassword, string newPasswordConfirm)
    {
        var payload = new
        {
            Email = email,
            OldPassword = oldPassword,
            NewPassword = newPassword,
            NewPasswordConfirm = newPasswordConfirm,
            Ten = string.Empty
        };

        var response = await _httpClient.PostAsJsonAsync("api/DanhMucKhachHangDoiLenh/UpdateChangePassword", payload, JsonOptions);
        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope>(JsonOptions);
        EnsureSuccess(envelope, "Không thể đổi mật khẩu.");
    }

    public async Task<LegacyUploadPdfResult> UploadPdfAsync(
        Stream stream,
        string fileName,
        string folder,
        CancellationToken cancellationToken = default)
    {
        using var content = new MultipartFormDataContent();
        using var fileContent = new StreamContent(stream);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        content.Add(fileContent, "file", fileName);

        var response = await _httpClient.PostAsync(
            $"api/TaiLieu/UploadPdf?folder={Uri.EscapeDataString(folder)}",
            content,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope>(JsonOptions, cancellationToken);
        EnsureSuccess(envelope, "Không thể tải file PDF lên hệ thống.");

        var result = JsonSerializer.Deserialize<LegacyUploadPdfResult>(envelope!.Data, JsonOptions);
        if (result is not null)
        {
            result.ViewUrl = BuildPdfViewUrl(result.RelativePath);
        }

        return result ?? new LegacyUploadPdfResult();
    }

    public async Task<Stream> ViewPdfAsync(string path, CancellationToken cancellationToken = default)
    {
        var trimmedPath = path?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(trimmedPath))
        {
            throw new InvalidOperationException("Đường dẫn file PDF không hợp lệ.");
        }

        var response = await _httpClient.GetAsync(
            $"api/TaiLieu/ViewPdf?path={Uri.EscapeDataString(trimmedPath)}",
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorMessage = await response.Content.ReadAsStringAsync(cancellationToken);
            var message = string.IsNullOrWhiteSpace(errorMessage)
                ? "Không thể tải file PDF."
                : errorMessage;

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                throw new FileNotFoundException(message);
            }

            throw new InvalidOperationException(message);
        }

        await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var memoryStream = new MemoryStream();
        await responseStream.CopyToAsync(memoryStream, cancellationToken);
        memoryStream.Position = 0;
        return memoryStream;
    }

    public async Task<LegacyCompanyProfile?> GetLatestEnterpriseProfileAsync(string accountId)
    {
        var envelope = await _httpClient.GetFromJsonAsync<ApiEnvelope>(
            $"api/DanhMucKhachHangDoiLenh/ListDoanhNghiepByKhachHang?khachHangId={Uri.EscapeDataString(accountId)}",
            JsonOptions);

        EnsureSuccess(envelope, "Không thể tải hồ sơ doanh nghiệp.");

        var companies = JsonSerializer.Deserialize<List<LegacyCompanyProfile>>(envelope!.Data, JsonOptions);
        return companies?.FirstOrDefault();
    }

    private static void EnsureSuccess(ApiEnvelope? envelope, string fallbackMessage)
    {
        if (envelope is null)
        {
            throw new InvalidOperationException(fallbackMessage);
        }

        if (envelope.Status != 0)
        {
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(envelope.ErrorMsg) ? fallbackMessage : envelope.ErrorMsg);
        }
    }

    private static string GetString(JsonElement element, string propertyName)
        => element.TryGetProperty(propertyName, out var value)
            ? value.ToString() ?? string.Empty
            : string.Empty;

    private static int GetInt(JsonElement element, string propertyName)
        => int.TryParse(GetString(element, propertyName), out var parsed) ? parsed : 0;

    private static long GetLong(JsonElement element, string propertyName)
        => long.TryParse(GetString(element, propertyName), out var parsed) ? parsed : 0;

    private static bool GetBool(JsonElement element, string propertyName)
    {
        var value = GetString(element, propertyName);
        return value.Equals("true", StringComparison.OrdinalIgnoreCase)
            || value.Equals("1", StringComparison.OrdinalIgnoreCase);
    }

    private static string GetAccountTypeName(int accountType)
        => accountType switch
        {
            0 => "Admin",
            1 => "Cá nhân",
            2 => "Doanh nghiệp",
            3 => "Thương vụ",
            _ => "Chưa xác định"
        };

    private static string GetRoleName(string? roleCode, int accountType)
    {
        var normalizedRoleCode = (roleCode ?? string.Empty).Trim();

        if (!string.IsNullOrWhiteSpace(normalizedRoleCode))
        {
            return normalizedRoleCode.ToUpperInvariant() switch
            {
                "ADMIN" => "Admin",
                "THUONG_VU" => "ThuongVu",
                "THUONGVU" => "ThuongVu",
                "THUONG-VU" => "ThuongVu",
                _ => normalizedRoleCode
            };
        }

        return accountType switch
        {
            0 => "Admin",
            3 => "ThuongVu",
            _ => "User"
        };
    }

    private DocumentFileItem BuildDocument(string name, string relativePath, string fieldKey, string uploadFolder)
    {
        var trimmedPath = relativePath?.Trim() ?? string.Empty;
        return new DocumentFileItem
        {
            Name = name,
            FieldKey = fieldKey,
            UploadFolder = uploadFolder,
            RelativePath = trimmedPath,
            ViewUrl = string.IsNullOrWhiteSpace(trimmedPath)
                ? string.Empty
                : BuildPdfViewUrl(trimmedPath)
        };
    }

    private static string BuildPdfViewUrl(string relativePath)
        => string.IsNullOrWhiteSpace(relativePath)
            ? string.Empty
            : $"/api/TaiLieu/ViewPdf?path={Uri.EscapeDataString(relativePath.Trim())}";

    private static string? NullIfEmpty(string value)
        => string.IsNullOrWhiteSpace(value) ? null : value;

    private static string ResolveStatusText(bool isActive, bool isLockAccount)
    {
        if (isLockAccount)
        {
            return "Đã khóa";
        }

        return isActive ? "Đang hoạt động" : "Chờ kích hoạt";
    }

    public async Task<string> KiemTraVaLayThongTinLenhXuatKhoAsync(string soLenhXuat, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(soLenhXuat))
        {
            throw new InvalidOperationException("Vui lòng nhập số lệnh xuất.");
        }

        // Gửi POST tới API nội bộ (.NET Framework)
        var payload = new { SoLenhXuat = soLenhXuat.Trim() };
        using var response = await _httpClient.PostAsJsonAsync("api/lenhxuatkho/kiemtra", payload, cancellationToken);

        var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

        // Nếu API nội bộ trả về 400 (các lỗi nghiệp vụ từ RAISERROR trong SP)
        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            var errorMessage = ExtractErrorMessage(responseContent);
            throw new InvalidOperationException(errorMessage);
        }

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            throw new FileNotFoundException($"Không tìm thấy lệnh xuất có số: {soLenhXuat}");
        }

        response.EnsureSuccessStatusCode();

        // Trả về nguyên chuỗi JSON từ API nội bộ (hoặc deserialize sang DTO nếu bạn cần xử lý thêm ở web public)
        return responseContent;
    }

    private static string ExtractErrorMessage(string jsonContent)
    {
        if (string.IsNullOrWhiteSpace(jsonContent))
            return "Dữ liệu không hợp lệ.";

        try
        {
            using var doc = JsonDocument.Parse(jsonContent);
            if (doc.RootElement.TryGetProperty("Message", out var msgProp) ||
                doc.RootElement.TryGetProperty("message", out msgProp))
            {
                return msgProp.GetString() ?? jsonContent;
            }
        }
        catch
        {
            // Trường hợp API nội bộ trả về plain text
        }

        return jsonContent;
    }

    private sealed class LenhOnlinesUpdateRequest
    {
        public long? ID { get; set; }
        public string HoVaTen { get; set; } = string.Empty;
        public string? SoDienThoai { get; set; }
        public string? SoCMND { get; set; }
        public string? SoXe { get; set; }
        public string? MaSoThue { get; set; }
        public string? TenCongTy { get; set; }
        public string? DiaChi { get; set; }
        public string? Email { get; set; }
        public string? HouseBill { get; set; }
        public string? SoCont { get; set; }
        public DateTime? NgayLayHang { get; set; }
        public string? SoToKhai { get; set; }
        public int TrangThai { get; set; }
        public long IDDanhMucKhachHangDoiLenh { get; set; }
        public bool? HoanThanh { get; set; }
    }
}


