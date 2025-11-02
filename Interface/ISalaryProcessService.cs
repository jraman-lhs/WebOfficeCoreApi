using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Interface
{
    public interface ISalaryProcessService
    {
        Task<ApiResult> ProcessSalary(List<EmployeeAttendanceDTO> attendanceModels);

        Task<(byte[] FileBytes, string FileName)> ExportTxtFilesAsync(string Month = "", int Year = 0);

        Task<byte[]> ExportSalariesToExcelAsync(string Month, int Year);
    }
}
