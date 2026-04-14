using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Entities
{
    public class FormationMember
    {
        public int FormationID { get; set; }
        public Formation Formation { get; set; }

        public int AircraftID { get; set; }
        public ScenarioAircraft Aircraft { get; set; }

        public int Order { get; set; } 
    }
}
