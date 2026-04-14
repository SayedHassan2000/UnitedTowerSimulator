using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Entities
{
    public class ScenarioAircraft
    {
        public int Id { get; set; }
        public string Callsign { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public double Altitude { get; set; }
        public double Heading { get; set; }
        public double Speed { get; set; }
        public bool IsOnGround { get; set; } = false;
        public AircraftCategory Category { get; set; }
        public Aircraft Aircraft { get; set; }
        public Scenario Scenario { get; set; }
        public int ScenarioId { get; set; }
        public int AircraftId { get; set; } 

        public FormationMember? Formation { get; set; }
    }
}
