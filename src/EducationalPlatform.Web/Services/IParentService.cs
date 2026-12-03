using EducationalPlatform.Web.Models.ViewModels.Parent;

namespace EducationalPlatform.Web.Services;

public interface IParentService
{
    Task<List<ChildSummaryViewModel>> GetChildrenAsync(int parentId);
    Task<ChildReportViewModel?> GetChildReportAsync(int parentId, int studentId);
}
