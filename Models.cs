using System;
using System.Collections.Generic;

namespace UwvMapApp
{
    // latitude/longitude point
    public struct GeoPoint
    {
        public double Latitude;
        public double Longitude;

        public GeoPoint(double latitude, double longitude)
        {
            Latitude = latitude;
            Longitude = longitude;
        }
    }

    public class UwvRecord
    {
        public string ProfessionName = "";
        public string RecordType = "";

        public string Postcode4 = "";
        public string Municipality = "";
        public int Count = 0;
    }

    // point we draw on the map
    public class OverlayPoint
    {
        public GeoPoint Location;
        public int Count;

        public OverlayPoint(GeoPoint location, int count)
        {
            Location = location;
            Count = count;
        }
    }

    // Lookup tables built from postcodetabel.xlsx
    public class PostcodeIndex
    {
        // 4-digit postcode
        public Dictionary<string, GeoPoint> PostcodeLocation = new Dictionary<string, GeoPoint>(StringComparer.OrdinalIgnoreCase);

        // municipality 
        public Dictionary<string, GeoPoint> MunicipalityToLocation = new Dictionary<string, GeoPoint>(StringComparer.OrdinalIgnoreCase);

        // All postcode points
        public List<GeoPoint> BackgroundPoints = new List<GeoPoint>();
    }
}
