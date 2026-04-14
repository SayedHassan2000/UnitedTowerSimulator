using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Entities
{
    public class RoutePoint
    {
        public int RouteId { get; set; }
        public Route Route { get; set; }

        public int PointId { get; set; }
        public Point Point { get; set; }

        public int Order { get; set; } 
    }
}
