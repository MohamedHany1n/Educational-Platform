using EducationalPlatform.Web.Models.ViewModels.Parent;
using EducationalPlatform.Web.Repositories;

namespace EducationalPlatform.Web.Services;

public class ParentService : IParentService
{
    private readonly IParentRepository _repo;

    public ParentService(IParentRepository repo)
    {
        _repo = repo;
    }

    public Task<List<ChildSummaryViewModel>> GetChildrenAsync(int parentId)
        => _repo.GetChildrenAsync(parentId);

    public Task<ChildReportViewModel?> GetChildReportAsync(int parentId, int studentId)
        => _repo.GetChildReportAsync(parentId, studentId);
}
