using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Entities
{
    public class ScenarioAiObject
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public double Altitude { get; set; }
        public double Heading { get; set; }
        public bool IsOnGround { get; set; } = true;
        public AiObject AiObject { get; set; }
        public Scenario Scenario { get; set; }
        public int ScenarioId { get; set; }
        public int AiObjectId { get; set; }
    }
}
