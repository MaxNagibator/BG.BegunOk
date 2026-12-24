namespace BG.BegunOk.Logistic.Geo.Api.Models;

/// <summary>
/// Географическая точка в градусах.
/// </summary>
public sealed record MapPoint(double Latitude, double Longitude)
{
    public bool IsValid()
    {
        return Latitude is >= -90 and <= 90 && Longitude is >= -180 and <= 180;
    }
}
