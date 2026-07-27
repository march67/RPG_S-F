using BackBase.Domain.Constants;

namespace BackBase.Domain.Services;

public static class EloCalculator
{
    public static int RatingExchange(int winnerRating, int loserRating)
    {
        var diff = loserRating - winnerRating;

        if (diff <= -EloConstants.CutoffSpread)
            return 0;

        if (diff <= 0)
            return (int)Math.Round(EloConstants.BaseGain * (1 + diff / (double)EloConstants.CutoffSpread));

        return Math.Min(EloConstants.MaxGain, (int)Math.Round(EloConstants.BaseGain + EloConstants.SlopePerPoint * diff));
    }
}
