namespace BackBase.Domain.Services;

public static class LevelScaling
{
    public static double Smoothed(double step, int level) => 1 + step * (level - 1);
}
