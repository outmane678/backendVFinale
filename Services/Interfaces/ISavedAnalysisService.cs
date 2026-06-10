using backendVFinale.DTOs.SavedAnalysis;

namespace backendVFinale.Services.Interfaces;

public interface ISavedAnalysisService
{
    Task<List<SavedAnalysisDto>> GetAllAsync();
    Task<SavedAnalysisDto?>      GetByIdAsync(string id);
    Task<SavedAnalysisDto>       CreateAsync(SaveAnalysisRequestDto request);
    Task<SavedAnalysisDto?>      UpdateAsync(string id, UpdateAnalysisRequestDto request);
    Task<bool>                   DeleteAsync(string id);
}
