using VenueBookings.Application.Rooms;
using VenueBookings.Domain;
using VenueBookings.Domain.Bookings;
using VenueBookings.Domain.Rooms;
using VenueBookings.Domain.Validation;

namespace VenueBookings.Application.Bookings;

public sealed class BookingService(
    IRoomRepository rooms,
    IBookingRepository bookings,
    IRoomDayScheduleRepository schedules,
    IUnitOfWork unitOfWork,
    VenueClock clock,
    TimeProvider timeProvider) : IBookingService
{
    public async Task<Validated<BookingListing>> ListAsync(
        ListBookingsRequest request,
        Guid viewerId,
        CancellationToken cancellationToken)
    {
        var criteria = BookingListCriteria.For(viewerId, request.Status, request.RoomId, request.From, request.To, clock.Today());
        if (!criteria.IsValid)
        {
            return new Validated<BookingListing>(criteria.Errors);
        }

        var loaded = await bookings.ListAsync(criteria.Value, cancellationToken);
        return new Validated<BookingListing>(criteria.Value.Arrange(loaded));
    }

    public async Task<Booking?> FindAsync(Guid bookingId, Guid viewerId, CancellationToken cancellationToken)
    {
        var booking = await bookings.FindByIdAsync(bookingId, cancellationToken);
        return booking?.ViewFor(viewerId) == BookingVisibility.Details ? booking : null;
    }

    public async Task<BookingResult> CreateAsync(
        SaveBookingRequest request,
        Guid coordinatorId,
        CancellationToken cancellationToken)
    {
        await unitOfWork.BeginAsync(cancellationToken);
        try
        {
            var result = await RecordAsync(request, coordinatorId, cancellationToken);
            await FinishAsync(result, cancellationToken);
            return result;
        }
        catch
        {
            await unitOfWork.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<BookingResult> UpdateAsync(
        Guid bookingId,
        SaveBookingRequest request,
        Guid viewerId,
        CancellationToken cancellationToken)
    {
        await unitOfWork.BeginAsync(cancellationToken);
        try
        {
            var result = await RescheduleAsync(bookingId, request, viewerId, cancellationToken);
            await FinishAsync(result, cancellationToken);
            return result;
        }
        catch
        {
            await unitOfWork.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<BookingResult> ChangeStatusAsync(
        Guid bookingId,
        ChangeBookingStatusRequest request,
        Guid viewerId,
        CancellationToken cancellationToken)
    {
        await unitOfWork.BeginAsync(cancellationToken);
        try
        {
            var result = await MoveToStatusAsync(bookingId, request.Status, viewerId, cancellationToken);
            await FinishAsync(result, cancellationToken);
            return result;
        }
        catch
        {
            await unitOfWork.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<BookingResult> DeleteAsync(Guid bookingId, Guid viewerId, CancellationToken cancellationToken)
    {
        await unitOfWork.BeginAsync(cancellationToken);
        try
        {
            var result = await RemoveAsync(bookingId, viewerId, cancellationToken);
            await FinishAsync(result, cancellationToken);
            return result;
        }
        catch
        {
            await unitOfWork.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    private async Task<BookingResult> RecordAsync(SaveBookingRequest request, Guid coordinatorId, CancellationToken cancellationToken)
    {
        var room = await FindRoomAsync(request.RoomId, cancellationToken);
        var form = BookingForm.ForNewBooking(
            request.EventName,
            request.ClientName,
            request.ClientEmail,
            request.RoomId,
            room,
            request.Date,
            request.Start,
            request.End,
            request.Guests,
            request.Notes,
            clock.Now());
        if (!form.IsValid)
        {
            return BookingResult.Invalid(form.Errors);
        }

        var booking = Booking.Create(coordinatorId, form.Value, timeProvider.GetUtcNow());
        bookings.Add(booking);
        return BookingResult.Saved(booking);
    }

    private async Task<BookingResult> RescheduleAsync(
        Guid bookingId,
        SaveBookingRequest request,
        Guid viewerId,
        CancellationToken cancellationToken)
    {
        var booking = await FindAsync(bookingId, viewerId, cancellationToken);
        if (booking is null)
        {
            return BookingResult.Missing();
        }

        var room = await FindRoomAsync(request.RoomId, cancellationToken);
        var form = BookingForm.ForChangeOf(
            booking,
            request.EventName,
            request.ClientName,
            request.ClientEmail,
            request.RoomId,
            room,
            request.Date,
            request.Start,
            request.End,
            request.Guests,
            request.Notes,
            clock.Now());
        if (!form.IsValid)
        {
            return BookingResult.Invalid(form.Errors);
        }

        var schedule = await schedules.LoadForUpdateAsync(form.Value.Room, form.Value.Slot.Date, cancellationToken);
        var conflict = schedule.Reschedule(booking, form.Value);
        return UpdateUnlessRefused(booking, conflict);
    }

    private async Task<BookingResult> MoveToStatusAsync(
        Guid bookingId,
        BookingStatus status,
        Guid viewerId,
        CancellationToken cancellationToken)
    {
        var booking = await FindAsync(bookingId, viewerId, cancellationToken);
        if (booking is null)
        {
            return BookingResult.Missing();
        }

        var schedule = await schedules.LoadForUpdateAsync(booking.Room, booking.Slot.Date, cancellationToken);
        var conflict = schedule.ChangeStatus(booking, status, clock.Now());
        return UpdateUnlessRefused(booking, conflict);
    }

    private async Task<BookingResult> RemoveAsync(Guid bookingId, Guid viewerId, CancellationToken cancellationToken)
    {
        var booking = await FindAsync(bookingId, viewerId, cancellationToken);
        if (booking is null)
        {
            return BookingResult.Missing();
        }

        var refusal = booking.Delete();
        if (refusal is not null)
        {
            return BookingResult.Refused(refusal);
        }

        bookings.Remove(booking);
        return BookingResult.Saved(booking);
    }

    private BookingResult UpdateUnlessRefused(Booking booking, BookingConflict? conflict)
    {
        if (conflict is not null)
        {
            return BookingResult.Refused(conflict);
        }

        bookings.Update(booking);
        return BookingResult.Saved(booking);
    }

    private Task FinishAsync(BookingResult result, CancellationToken cancellationToken) =>
        result.Succeeded ? unitOfWork.CommitAsync(cancellationToken) : unitOfWork.RollbackAsync(cancellationToken);

    private async Task<Room?> FindRoomAsync(Guid? roomId, CancellationToken cancellationToken) =>
        roomId is null ? null : await rooms.FindByIdAsync(roomId.Value, cancellationToken);
}
