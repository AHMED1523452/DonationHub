using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;

namespace DonationHub.Application.Factories;

public sealed class ModelFactory(TimeProvider timeProvider) : IModelFactory
{
    public Category CreateCategory(string nameAr, string nameEn, string descriptionAr, string descriptionEn)
    {
        var now = timeProvider.GetUtcNow();

        //. the constructor validates the names and descriptions
        return new Category(nameAr, nameEn, descriptionAr, descriptionEn)
        {
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public Campaign CreateCampaign(string titleAr, string titleEn, string? descriptionAr, string? descriptionEn, string? bannerName,
                                   decimal goalAmount, CurrencyValues currency, DateTime endDate, Guid categoryId,
                                   Guid ownerId)
    {
        var now = timeProvider.GetUtcNow();

        //. the constructor validates the titles, goal amount, end date and category id
        return new Campaign(titleAr, titleEn, descriptionAr, descriptionEn, bannerName,
                            goalAmount, currency, endDate, categoryId, now.UtcDateTime, ownerId)
        {
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public Donation CreateDonation(decimal amount,
                                   CurrencyValues currency,
                                   Guid campaignId)
    {
        var now = timeProvider.GetUtcNow();

        //. the constructor validates the amount range and the campaign id
        return new Donation(amount, currency, campaignId)
        {
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public PaymentAttempt CreatePaymentAttempt(string checkoutSessionId, decimal amount, CurrencyValues currency, Guid donationId)
    {
        var now = timeProvider.GetUtcNow();

        //. the constructor validates the checkout session id, amount and donation id
        return new PaymentAttempt(checkoutSessionId, amount, currency, donationId)
        {
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public IdempotencyRecord CreateIdempotencyRecord(string userId, string requestHash, string responseBody, string responseStatusCode)
    {
        //. the constructor validates the user id, hash, body and status code
        return new IdempotencyRecord(userId, requestHash, responseBody, responseStatusCode, timeProvider.GetUtcNow());
    }

    public ProcessedStripeEvent CreateProcessedStripeEvent(Guid eventId, string type)
    {
        //. the constructor validates the event id and type
        return new ProcessedStripeEvent(eventId, type, timeProvider.GetUtcNow());
    }

    public RefreshTokens CreateRefreshToken(string userId, string tokenHash, string? replacedByTokenId, DateTimeOffset expiresAt)
    {
        //. the constructor validates the user id, hash and that the expiry is in the future
        return new RefreshTokens(userId, tokenHash, replacedByTokenId, timeProvider.GetUtcNow(), expiresAt);
    }
}
