using System;

namespace NotificationsService.Contracts;

public record QuoteCompletedNotification(
    Guid QuoteId,
    Guid ClientId,
    decimal Amount,
    decimal? MonthlyPayment,
    decimal? InterestRate
);
