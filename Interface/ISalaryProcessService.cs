using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Interface
{
    public interface ISalaryProcessService
    {
        Task<ApiResult> ProcessSalary(List<EmployeeAttendanceDTO> attendanceModels);

        Task<(byte[] FileBytes, string FileName)> ExportTxtFilesAsync(string Month = "", int Year = 0, int? deptId = 0);

        Task<byte[]> ExportSalariesToExcelAsync(string Month, int Year, int? deptId = 0);

        Task<SalaryPdfResult> ExportSalariesToPdfAsync(string Month, int Year, int? deptId = 0, string checkNoBob = "", string checkNoOther = "" ,string firstAccNo = "", string secondAccNo = "");


        // New method for salary viewing
        Task<ApiResult<List<SalaryViewModel>>> ViewSalaryAsync(int? deptId, string month, int year);

        Task<ApiResult<PagedResult<SalaryInfo>>> ViewSalaryPagedAsync(
    int? deptId, string month, int year, int pageNumber, int pageSize,
    string? searchEmpName, string? searchEmpCode, string? searchDesignation);

        Task<ApiResult<SalaryDashboardResponse>>GetSalaryDashboardAsync(SalaryDashboardFilters filter);

        Task<ApiResult> DeleteProcessedSalary(List<EmployeeProcessedSalaryDTO> salaryProcessedModels);

        Task<SalarySlip> ProcessSalarySlip(int Id, string month, int year, string empCode);



        Task<object> GetHRMasterMappingAsync(
     int? tenantId,
     int? clientId,
     int? companyId,
     int? empId,
     int pageNumber = 1,
     int pageSize = 20,
     string? sortColumn = null,
     string? sortDirection = "asc"
 );



        byte[] GenerateSalaryDashboardExcel(SalaryDashboardFilters filter);


    }
}
