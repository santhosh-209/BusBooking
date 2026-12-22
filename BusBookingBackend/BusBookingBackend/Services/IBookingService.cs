using BusBookingBackend.DTOs;

namespace BusBookingBackend.Services;

public interface IBookingService
{
    Task<BookingResponseDto> BookTicketAsync(int userId, CreateBookingDto dto);
    Task<BookingResponseDto> CancelTicketAsync(int userId, int bookingId);
    Task<List<BookingResponseDto>> GetMyBookingsAsync(int userId);
    Task<BookingResponseDto> GetBookingAsync(int userId, int bookingId);
}
