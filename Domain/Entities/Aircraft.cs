using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Entities
{
    public class Aircraft
    {   public int Id { get; set; }
        public string SimulationName { get; set; }
        public string Model { get; set; }
        public AircraftType type {  get; set; }
        public ICollection<ScenarioAircraft> scenarioAircrafts { get; set; }

    }
}
