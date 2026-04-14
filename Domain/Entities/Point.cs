using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Entities
{
    public class Point
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public double Altitude { get; set; }    
        public PointType Type { get; set; }
        public bool IsGround {  get; set; }
        public ICollection<Route> Routes { get; set; }

    }
}
