using System;
using System.Drawing;

namespace UwvMapApp
{
    public static class Geo
    {
        //  map bounds
        private const double LongitudeMin = 3.3;
        private const double LongitudeMax = 7.3;

        private const double LatitudeMin = 48.0;
        private const double LatitudeMax = 53.6;

        private const double LatitudeScale = 1.6;

        // simple projection
        // This is NOT a real geographic projection
        public static PointF ProjectToPixel(GeoPoint geoPoint, RectangleF viewport)
        {
            double x01 = (geoPoint.Longitude - LongitudeMin) / (LongitudeMax - LongitudeMin);

            double scaledMin = LatitudeMin * LatitudeScale;
            double scaledMax = LatitudeMax * LatitudeScale;
            double y01 = (geoPoint.Latitude * LatitudeScale - scaledMin) / (scaledMax - scaledMin);

            float x = viewport.Left + (float)(x01 * viewport.Width);

            float y = viewport.Top + (float)((1.0 - y01) * viewport.Height);

            return new PointF(x, y);
        }

        // distance approximation (km) 
        public static double DistanceKm(GeoPoint a, GeoPoint b)
        {
            const double KmPerDegreeLat = 111.0;
            const double KmPerDegreeLon = 69.0;

            double dLat = a.Latitude - b.Latitude;
            double dLon = a.Longitude - b.Longitude;

            double dy = dLat * KmPerDegreeLat;
            double dx = dLon * KmPerDegreeLon;

            return Math.Sqrt(dx * dx + dy * dy);
        }

        // Map width/height ratio
        public static float MapAspectRatio
        {
            get
            {
                double mapWidth = LongitudeMax - LongitudeMin;
                double mapHeight = (LatitudeMax - LatitudeMin) * LatitudeScale;
                return (float)(mapWidth / mapHeight);
            }
        }
    }
}
