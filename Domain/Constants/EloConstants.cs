namespace BackBase.Domain.Constants;

public static class EloConstants
{
    public const int StartingRating = 0;
    public const int BaseGain = 10;
    public const int CutoffSpread = 100;
    public const int MaxGain = 25;
    public const double SlopePerPoint = 0.15;
    public const int RatingFloor = 0;
}
