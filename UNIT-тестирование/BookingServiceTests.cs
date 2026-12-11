using BookingSystem;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BookingSystem.Tests;

[TestClass]
public sealed class BookingServiceTests
{
    private FakeEventRepository _eventRepository = null!;
    private FakeBookingRepository _bookingRepository = null!;
    private FakePaymentService _paymentService = null!;
    private FakeClock _clock = null!;
    private FakeBookingIdGenerator _idGenerator = null!;
    private BookingService _bookingService = null!;

    private readonly Guid _expectedId =
        Guid.Parse("11111111-2222-3333-4444-555555555555");

    private readonly DateTimeOffset _expectedTime =
        new(2026, 12, 10, 10, 30, 0, TimeSpan.Zero);

    [TestInitialize]
    public void Setup()
    {
        _eventRepository = new FakeEventRepository
        {
            EventExists = true,
            AvailableSeats = 20
        };

        _bookingRepository = new FakeBookingRepository();
        _paymentService = new FakePaymentService
        {
            PaymentResult = true
        };
        _clock = new FakeClock { CurrentTime = _expectedTime };
        _idGenerator = new FakeBookingIdGenerator { BookingId = _expectedId };

        _bookingService = new BookingService(
            _eventRepository,
            _bookingRepository,
            _paymentService,
            _clock,
            _idGenerator);
    }

    [TestMethod]
    public void CreateBooking_ValidRequest_ReturnsConfirmedBooking()
    {
        // Arrange
        var request = new BookingRequest(
            7, "customer@example.com", 2, 500m);

        // Act
        Booking result = _bookingService.CreateBooking(request);

        // Assert
        Assert.AreEqual(_expectedId, result.Id);
        Assert.AreEqual(_expectedTime, result.CreatedAt);
        Assert.AreEqual(7, result.EventId);
        Assert.AreEqual("customer@example.com", result.CustomerEmail);
        Assert.AreEqual(2, result.SeatsCount);
        Assert.AreEqual(1000m, result.TotalAmount);
        Assert.AreEqual(BookingStatus.Confirmed, result.Status);

        Assert.AreEqual(1, _eventRepository.ReserveCalls);
        Assert.AreEqual(2, _eventRepository.LastReservedSeats);
        Assert.AreEqual(1, _paymentService.CallCount);
        Assert.AreEqual(1000m, _paymentService.LastAmount);
        Assert.AreEqual("customer@example.com", _paymentService.LastEmail);
        Assert.AreEqual(1, _bookingRepository.SavedBookings.Count);
        Assert.AreEqual(result, _bookingRepository.SavedBookings[0]);
        Assert.AreEqual(0, _eventRepository.ReleaseCalls);
    }

    [TestMethod]
    public void CreateBooking_PaymentFails_ReleasesReservedSeats()
    {
        // Arrange
        _paymentService.PaymentResult = false;
        var request = new BookingRequest(
            7, "customer@example.com", 3, 200m);

        // Act
        Booking result = _bookingService.CreateBooking(request);

        // Assert
        Assert.AreEqual(BookingStatus.PaymentFailed, result.Status);
        Assert.AreEqual(1, _eventRepository.ReserveCalls);
        Assert.AreEqual(1, _eventRepository.ReleaseCalls);
        Assert.AreEqual(3, _eventRepository.LastReleasedSeats);
        Assert.AreEqual(1, _paymentService.CallCount);
        Assert.AreEqual(1, _bookingRepository.SavedBookings.Count);
        Assert.AreEqual(result, _bookingRepository.SavedBookings[0]);
    }

    [TestMethod]
    public void CreateBooking_PaymentThrowsException_ReleasesSeatsAndDoesNotSave()
    {
        // Arrange
        _paymentService.ExceptionToThrow =
            new InvalidOperationException("Payment service error");

        var request = new BookingRequest(
            7, "customer@example.com", 2, 300m);

        // Act
        InvalidOperationException exception =
            Assert.ThrowsException<InvalidOperationException>(
                () => _bookingService.CreateBooking(request));

        // Assert
        Assert.AreEqual("Payment service error", exception.Message);
        Assert.AreEqual(1, _eventRepository.ReserveCalls);
        Assert.AreEqual(1, _eventRepository.ReleaseCalls);
        Assert.AreEqual(2, _eventRepository.LastReleasedSeats);
        Assert.AreEqual(1, _paymentService.CallCount);
        Assert.AreEqual(0, _bookingRepository.SavedBookings.Count);
    }

    [DataTestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    [DataRow(11)]
    [DataRow(100)]
    public void CreateBooking_InvalidSeatsCount_ThrowsExceptionAndDoesNothing(
        int seatsCount)
    {
        // Arrange
        var request = new BookingRequest(
            7, "customer@example.com", seatsCount, 100m);

        // Act
        Assert.ThrowsException<ArgumentOutOfRangeException>(
            () => _bookingService.CreateBooking(request));

        // Assert
        Assert.AreEqual(0, _eventRepository.ExistsCalls);
        Assert.AreEqual(0, _eventRepository.GetAvailableSeatsCalls);
        Assert.AreEqual(0, _eventRepository.ReserveCalls);
        Assert.AreEqual(0, _eventRepository.ReleaseCalls);
        Assert.AreEqual(0, _paymentService.CallCount);
        Assert.AreEqual(0, _bookingRepository.SavedBookings.Count);
    }

    [TestMethod]
    public void CreateBooking_EventDoesNotExist_ThrowsExceptionAndDoesNothing()
    {
        // Arrange
        _eventRepository.EventExists = false;
        var request = new BookingRequest(
            7, "customer@example.com", 2, 100m);

        // Act
        Assert.ThrowsException<InvalidOperationException>(
            () => _bookingService.CreateBooking(request));

        // Assert
        Assert.AreEqual(0, _eventRepository.ReserveCalls);
        Assert.AreEqual(0, _eventRepository.ReleaseCalls);
        Assert.AreEqual(0, _paymentService.CallCount);
        Assert.AreEqual(0, _bookingRepository.SavedBookings.Count);
    }

    [TestMethod]
    public void CreateBooking_NotEnoughSeats_ThrowsExceptionAndDoesNothing()
    {
        // Arrange
        _eventRepository.AvailableSeats = 1;
        var request = new BookingRequest(
            7, "customer@example.com", 2, 100m);

        // Act
        Assert.ThrowsException<InvalidOperationException>(
            () => _bookingService.CreateBooking(request));

        // Assert
        Assert.AreEqual(0, _eventRepository.ReserveCalls);
        Assert.AreEqual(0, _eventRepository.ReleaseCalls);
        Assert.AreEqual(0, _paymentService.CallCount);
        Assert.AreEqual(0, _bookingRepository.SavedBookings.Count);
    }

    [DataTestMethod]
    [DataRow(1, 100, 100)]
    [DataRow(2, 500, 1000)]
    [DataRow(3, 1250, 3750)]
    public void CreateBooking_VariousPrices_ReturnsCorrectTotalAmount(
        int seatsCount,
        decimal pricePerSeat,
        decimal expectedTotal)
    {
        // Arrange
        var request = new BookingRequest(
            7, "customer@example.com", seatsCount, pricePerSeat);

        // Act
        Booking result = _bookingService.CreateBooking(request);

        // Assert
        Assert.AreEqual((decimal)expectedTotal, result.TotalAmount);
    }
}

// Fake-объекты заменяют реальные внешние зависимости.
public sealed class FakeEventRepository : IEventRepository
{
    public bool EventExists { get; set; } = true;
    public int AvailableSeats { get; set; } = 20;

    public int ExistsCalls { get; private set; }
    public int GetAvailableSeatsCalls { get; private set; }
    public int ReserveCalls { get; private set; }
    public int ReleaseCalls { get; private set; }

    public int LastReservedSeats { get; private set; }
    public int LastReleasedSeats { get; private set; }

    public bool Exists(int eventId)
    {
        ExistsCalls++;
        return EventExists;
    }

    public int GetAvailableSeats(int eventId)
    {
        GetAvailableSeatsCalls++;
        return AvailableSeats;
    }

    public void ReserveSeats(int eventId, int seatsCount)
    {
        ReserveCalls++;
        LastReservedSeats = seatsCount;
        AvailableSeats -= seatsCount;
    }

    public void ReleaseSeats(int eventId, int seatsCount)
    {
        ReleaseCalls++;
        LastReleasedSeats = seatsCount;
        AvailableSeats += seatsCount;
    }
}

public sealed class FakeBookingRepository : IBookingRepository
{
    public List<Booking> SavedBookings { get; } = new();

    public void Save(Booking booking)
    {
        SavedBookings.Add(booking);
    }
}

public sealed class FakePaymentService : IPaymentService
{
    public bool PaymentResult { get; set; } = true;
    public Exception? ExceptionToThrow { get; set; }

    public int CallCount { get; private set; }
    public string? LastEmail { get; private set; }
    public decimal LastAmount { get; private set; }

    public bool Charge(string customerEmail, decimal amount)
    {
        CallCount++;
        LastEmail = customerEmail;
        LastAmount = amount;

        if (ExceptionToThrow is not null)
        {
            throw ExceptionToThrow;
        }

        return PaymentResult;
    }
}

public sealed class FakeClock : IClock
{
    public DateTimeOffset CurrentTime { get; set; }

    public DateTimeOffset UtcNow => CurrentTime;
}

public sealed class FakeBookingIdGenerator : IBookingIdGenerator
{
    public Guid BookingId { get; set; }

    public Guid Create() => BookingId;
}
