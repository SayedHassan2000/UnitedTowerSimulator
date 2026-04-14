using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Entities
{
    public class Scenario
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public ICollection<ScenarioAiObject> ScenarioAiObjects { get; set; }
        public ICollection<ScenarioAircraft> ScenarioAircrafts { get; set; }
        public ICollection<Formation> Formations { get; set; }
        public Airport Airport { get; set; }
        public int AirportId { get; set; }

    }
}
