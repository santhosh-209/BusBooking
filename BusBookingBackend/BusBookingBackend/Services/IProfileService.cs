using BusBookingBackend.DTOs.Profile;

namespace BusBookingBackend.Services;

public interface IProfileService
{
    Task<MeDto> GetMeAsync(int accountId, string role);
    Task<ProfileSummaryDto> GetSummaryAsync(int userId);
    Task<MeDto> UpdateNameAsync(int userId, string name);
    Task ChangePasswordAsync(int userId, string currentPassword, string newPassword);
}