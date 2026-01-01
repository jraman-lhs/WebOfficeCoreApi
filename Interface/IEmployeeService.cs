using static LHS_WEB_API.Models.TableModel.TableModel;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Interface
{
    public interface IEmployeeService
    {
        //Task<IEnumerable<Employee>> GetAllAsync();
        Task<(IEnumerable<Employee> Items, int TotalCount)> GetFilteredAsync(EmployeeQueryParameters query);
        Task<Employee> GetByIdAsync(int id);
        Task<EmployeeDTO> GetEmployeeByUserName(string userName);
        Task<EmployeeLeaveDTO> GetEmployeeLeaveData(string userCode);

        //Task<Employee> AddAsync(Employee employee);
        Task<Employee> AddWithAttachmentsAsync(Employee employee,
        IFormFile? image, IFormFile? resume, IFormFile? aadhaar, IFormFile? pan, IFormFile? higherQualificationDoc, IFormFile? policeVerification, IFormFile? passport, IFormFile?  bankPassbookDoc, List<IFormFile>? otherDocs);
        Task<Employee> UpdateAsync(Employee employee);
        Task<bool> DeleteAsync(int id);
        Task<bool> DeactivateAsync(int id);

        // Task<IActionResult> GetAttendanceData(EmployeeAttendanceDaily employeeAttendance);
        Task<IEnumerable<object>> GetAttendanceDataAsync();
        Task<IEnumerable<object>> GetEmployeeAttendanceDataAsync(string? EmpCode, int? year);
        Task<IEnumerable<object>> GetAttendanceListAsync(string empCode);
        Task<object?> GetAttendanceDataByDateAsync(DateTime date);
        Task<ApiResult> SubmitDailyAttendanceAsync(List<AttendanceDailyModel> attendanceModels, double userLat, double userLon);
        Task<ApiResult> UpdateSubmittedAttendanceAsync(List<AttendanceDailyModel> attendanceModels, string empCode);
        Task<Employee> AddExistingEmployee(Employee employee);
        Task<ApiResult<string>> UploadAttachemnt(EmpUploadAttchmentDTO employee);
        Task<ApiResult<string>> RemoveRenewableEmployeeAttachemnt(EmpUploadAttchmentDTO employee);        
        //for face recognition based attendance
        Task<ApiResult<string>> UploadProfileImages(EmpProfileImagesDTO employee);

        Task<ApiResult<EmployeeApproveProfileDTO>> ApproveEmeployeeprofileAsync(EmployeeApproveProfileDTO employee);

        Task<List<EmployeeWODS>> GetEmployeeWODUserName(string username);


    }
}
