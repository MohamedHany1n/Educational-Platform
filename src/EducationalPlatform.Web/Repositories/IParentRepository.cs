using EducationalPlatform.Web.Models.ViewModels.Parent;

namespace EducationalPlatform.Web.Repositories;

public interface IParentRepository
{
    Task<List<ChildSummaryViewModel>> GetChildrenAsync(int parentId);

    /// <summary>Null when the student is not linked to this parent (or was deleted).</summary>
    Task<ChildReportViewModel?> GetChildReportAsync(int parentId, int studentId);
}
