using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Interface
{
    public interface IAttendanceService
    {
        Task<ApiResult<List<EmployeeAttendanceDTO>>> GetEmployeeMonthlyAttendanceAsync(int? DeptId, string month,int year);

        Task<EmployeeAttendancePDFDTO> GetEmployeeAttendanceReportAsync(string empCode, string month, int year);



        //Task<EmployeeAttendancePDFDTO> GetEmployeeAttendanceReportAsync(string empCode, string month, int year);
    }
}
