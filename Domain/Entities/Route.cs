using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Entities
{
    public class Route
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public bool IsOnGround { get; set; }
        public ICollection<Point> Points { get; set; }
    }
}
