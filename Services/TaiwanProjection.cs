using ProjNet.CoordinateSystems;
using ProjNet.CoordinateSystems.Transformations;
namespace _2026_WpfApp6.Services;
public static class TaiwanProjection
{
    static readonly MathTransform ToWgs84=new CoordinateTransformationFactory().CreateFromCoordinateSystems(
        new CoordinateSystemFactory().CreateFromWkt("PROJCS[\"TWD97 / TM2 zone 121\",GEOGCS[\"TWD97\",DATUM[\"Taiwan_Datum_1997\",SPHEROID[\"GRS 1980\",6378137,298.257222101]],PRIMEM[\"Greenwich\",0],UNIT[\"degree\",0.0174532925199433]],PROJECTION[\"Transverse_Mercator\"],PARAMETER[\"latitude_of_origin\",0],PARAMETER[\"central_meridian\",121],PARAMETER[\"scale_factor\",0.9999],PARAMETER[\"false_easting\",250000],PARAMETER[\"false_northing\",0],UNIT[\"metre\",1]]"),GeographicCoordinateSystem.WGS84).MathTransform;
    public static (double? Longitude,double? Latitude) Tm2(double? x,double? y)
    {
        if(x is not (>=100000 and <=400000)||y is not (>=2300000 and <=3000000))return(null,null);
        var p=ToWgs84.Transform(x.Value,y.Value);
        return p.x is >=117.5 and <=123&&p.y is >=21 and <=27?(p.x,p.y):(null,null);
    }
}
