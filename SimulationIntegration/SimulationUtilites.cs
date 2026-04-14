using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SimulationIntegration
{


        public class AircraftData
        {
            public string? Title { get; set; }
            public double Latitude { get; set; }
            public double Longitude { get; set; }
            public double Altitude { get; set; } // Feet
            public double Pitch { get; set; } // Degrees
            public double Bank { get; set; } // Degrees
            public double Heading { get; set; } // Degrees True
            public double Airspeed { get; set; } // Knots
            public double VerticalSpeed { get; set; } // Feet per minute
            public DateTime Timestamp { get; set; }
        }

        public class PositionRequest
        {
            public double Latitude { get; set; }
            public double Longitude { get; set; }
            public double Altitude { get; set; } // Feet
            public double? Heading { get; set; }
        }

        public class ControlInput
        {
            public double Elevator { get; set; } // -1 to 1
            public double Aileron { get; set; } // -1 to 1
            public double Rudder { get; set; } // -1 to 1
            public double Throttle { get; set; } // 0 to 1
        }

    }


    public class CreateAIAircraftRequest
    {
        /// <summary>
        /// Aircraft title from aircraft.cfg (e.g., "Boeing 747-8f Asobo")
        /// </summary>
        public required string AircraftTitle { get; set; }

        /// <summary>
        /// Tail number (max 12 characters)
        /// </summary>
        public string? TailNumber { get; set; }

        /// <summary>
        /// Initial position of the AI aircraft
        /// </summary>
        public required AIInitialPosition InitialPosition { get; set; }

        /// <summary>
        /// Optional: Flight plan file path (.pln)
        /// </summary>
        public string? FlightPlanPath { get; set; }

        /// <summary>
        /// Optional: Set of waypoints for the AI to follow
        /// </summary>
        public List<Waypoint>? Waypoints { get; set; }
    }

    public class AIInitialPosition
    {
        public double Latitude { get; set; }   // -90 to 90
        public double Longitude { get; set; }  // -180 to 180
        public double Altitude { get; set; }   // Feet
        public double Pitch { get; set; }      // Degrees
        public double Bank { get; set; }       // Degrees
        public double Heading { get; set; }    // Degrees
        public bool OnGround { get; set; } = true;
        public double Airspeed { get; set; }   // Knots
    }

    public class Waypoint
    {
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public double Altitude { get; set; }   // Feet
        public double Speed { get; set; }      // Knots
    }

    public class AIAircraftResult
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public uint? ObjectId { get; set; }     // SimConnect assigned object ID
        public string? RequestId { get; set; }
    }

