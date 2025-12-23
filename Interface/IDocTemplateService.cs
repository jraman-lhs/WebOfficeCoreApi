using static LHS_WEB_API.Models.TableModel.TableModel;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Interface
{
    public interface IDocTemplateService
    {
        Task<DocumentTemplateMaster> SaveTemplateAsync(DocumentTemplateMasterDTO template);
        Task<DocumentTemplateMaster?> GetLatestTemplateAsync();
        Task<DocumentTemplateMaster?> GenerateDocumentForEmployeeAsync(int employeeId);
    }
}
