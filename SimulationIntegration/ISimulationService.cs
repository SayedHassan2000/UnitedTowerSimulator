using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SimulationIntegration
{
    public interface ISimulationService
    {
        Task<bool> ConnectAsync();
        Task DisconnectAsync();
        Task<bool> IsConnected();
        Task<AIAircraftResult> CreateAIAircraftAsync(CreateAIAircraftRequest request);
    }
}
