using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Entities
{
    public class Runway
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public double Length { get; set; }
        public double Width { get; set; }
        public double StartLatitude { get; set; }
        public double StartLongitude { get; set; }
        public double EndLatitude { get; set; }
        public double EndLongitude { get; set; }
        public double Altitude { get; set; }
        public Airport Airport { get; set; }
        public int AirportId { get; set; }
    }
}
