using System.Net.Http.Json;
using AssetManagement_FrontEnd.Models;

namespace AssetManagement_FrontEnd.Services.Report;
public class ReportService : IReportService
{
    private readonly HttpClient _httpClient;

    public ReportService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<AnalyticsReport>> GetCategoryAnalyticsAsync()
    {
        return await _httpClient.GetFromJsonAsync<List<AnalyticsReport>>("api/Report/Category-Analytics")
               ?? new List<AnalyticsReport>();
    }

    public async Task<List<AnalyticsReport>> GetDepartmentAnalyticsAsync()
    {
        return await _httpClient.GetFromJsonAsync<List<AnalyticsReport>>("api/Report/Department-Analytics")
               ?? new List<AnalyticsReport>();
    }

    public async Task<List<AnalyticsReport>> GetStatusAnalyticsAsync()
    {
        return await _httpClient.GetFromJsonAsync<List<AnalyticsReport>>("api/Report/Status-Analytics")
               ?? new List<AnalyticsReport>();
    }
    public async Task<FluctuationReport> GetFluctuationReportAsync(DateTime? fromDate, DateTime? toDate)
    {
        string from = fromDate?.ToString("yyyy-MM-ddTHH:mm:ss") ?? "";
        string to = toDate?.ToString("yyyy-MM-ddTHH:mm:ss") ?? "";

        var url = $"api/Report/Fluctuation?from={from}&to={to}";

        return await _httpClient.GetFromJsonAsync<FluctuationReport>(url)
               ?? new FluctuationReport();
    }
    public async Task<AssetHistoryResponse> GetRecentHistoryAsync()
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<AssetHistoryResponse>("api/Asset/History?pageIndex=1&pageSize=5");
        }
        catch
        {
            throw new Exception("Không thể lấy dữ liệu lịch sử của tài sản. Vui lòng thử lại sau");
        }
    }
    public async Task<PagedResponse<Asset>> GetAssetsByStatusAsync(int status, int pageIndex, int pageSize)
    {
        var url = $"api/Asset/GetPageList?pageIndex={pageIndex}&pageSize={pageSize}&status={status}&sortBy=date&desc=true";
        var response = await _httpClient.GetFromJsonAsync<PagedResponse<Asset>>(url);
        return response ?? new PagedResponse<Asset>();
    }
    public async Task<KivaDepartment> GetDepartmentByIdAsync(int id)
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<KivaDepartment>($"api/Department/{id}");
        }
        catch
        {
            throw new Exception("Hệ thống lỗi, Vui lòng thử lại sau ít phút");
        }
    }
}
