namespace Sanayi.Domain.Enums;

/// <summary>Worker verification flow: Draft -> UnderReview -> Approved | NeedsCorrection | Rejected.</summary>
public enum VerificationStatus
{
    Draft = 1,
    UnderReview = 2,
    Approved = 3,
    NeedsCorrection = 4,
    Rejected = 5
}
