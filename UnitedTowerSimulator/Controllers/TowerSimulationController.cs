using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SimulationIntegration;

namespace UnitedTowerSimulator.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TowerSimulatorController : ControllerBase
    {
        private readonly ISimulationService _simConnectService;
        private readonly ILogger<TowerSimulatorController> _logger;

        public TowerSimulatorController(ISimulationService simConnectService, ILogger<TowerSimulatorController> logger)
        {
            _simConnectService = simConnectService;
            _logger = logger;
        }

        /// <summary>
        /// Check connection status
        /// </summary>
        [HttpGet("status")]
        public async Task<ActionResult<object>> GetStatus()
        {
            var isConnected = await _simConnectService.IsConnected();
            return Ok(new
            {
                connected = isConnected,
                simulator = "Prepar3D",
                apiVersion = "1.0.0"
            });
        }




        /// <summary>
        /// Create a new AI aircraft (non-ATC controlled)
        /// </summary>
        [HttpPost("create")]
        [ProducesResponseType(typeof(AIAircraftResult), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(503)]
        public async Task<ActionResult<AIAircraftResult>> CreateAIAircraft([FromBody] CreateAIAircraftRequest request)
        {
            // Validate connection
            if (!await _simConnectService.IsConnected())
            {
                return StatusCode(503, new AIAircraftResult
                {
                    Success = false,
                    Message = "Not connected to Prepar3D"
                });
            }

            // Validate request
            if (string.IsNullOrEmpty(request.AircraftTitle))
            {
                return BadRequest(new AIAircraftResult
                {
                    Success = false,
                    Message = "AircraftTitle is required"
                });
            }

            // Validate position
            if (request.InitialPosition.Latitude < -90 || request.InitialPosition.Latitude > 90)
                return BadRequest("Latitude must be between -90 and 90");

            if (request.InitialPosition.Longitude < -180 || request.InitialPosition.Longitude > 180)
                return BadRequest("Longitude must be between -180 and 180");

            // Create the AI aircraft
            var result = await _simConnectService.CreateAIAircraftAsync(request);

            if (!result.Success)
            {
                return StatusCode(500, result);
            }

            return Ok(result);
        }
        /// <summary>
        /// Connect to Prepar3D
        /// </summary>
        [HttpPost("connect")]
        public async Task<IActionResult> Connect()
        {
            var success = await _simConnectService.ConnectAsync();
            if (success)
            {
                return Ok(new { message = "Connected to Prepar3D successfully" });
            }

            return StatusCode(500, new { message = "Failed to connect to Prepar3D. Ensure Prepar3D is running." });
        }

        /// <summary>
        /// Disconnect from Prepar3D
        /// </summary>
        [HttpPost("disconnect")]
        public async Task<IActionResult> Disconnect()
        {
            await _simConnectService.DisconnectAsync();
            return Ok(new { message = "Disconnected from Prepar3D" });
        }
    }
}
