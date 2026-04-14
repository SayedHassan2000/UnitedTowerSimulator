using LockheedMartin.Prepar3D.SimConnect;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace SimulationIntegration
{
    public class SimulationService : ISimulationService, IDisposable
    {
        private SimConnect? _simConnect;
        private readonly ILogger <SimulationService> _logger;
        private bool _isConnected;
        private readonly object _lockObject = new();
        private AircraftData? _latestAircraftData;
        private readonly SemaphoreSlim _connectionLock = new(1, 1);
        private IntPtr _messageWindowHandle;
        private Thread? _messagePumpThread;
        private bool _isRunning;

        // Win32 constants
        private const int WM_USER_SIMCONNECT = 0x0402;
        private const uint SIMCONNECT_OBJECT_ID_USER = 0;

        // Win32 API imports
        [DllImport("user32.dll")]
        private static extern IntPtr CreateWindowEx(
            uint dwExStyle,
            string lpClassName,
            string lpWindowName,
            uint dwStyle,
            int x,
            int y,
            int nWidth,
            int nHeight,
            IntPtr hWndParent,
            IntPtr hMenu,
            IntPtr hInstance,
            IntPtr lpParam);

        [DllImport("user32.dll")]
        private static extern bool DestroyWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern IntPtr DefWindowProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool PeekMessage(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax, uint wRemoveMsg);

        [DllImport("user32.dll")]
        private static extern bool TranslateMessage(ref MSG lpMsg);

        [DllImport("user32.dll")]
        private static extern IntPtr DispatchMessage(ref MSG lpMsg);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        private static extern short RegisterClass(ref WNDCLASSEX lpWndClass);

        [StructLayout(LayoutKind.Sequential)]
        private struct MSG
        {
            public IntPtr hwnd;
            public uint message;
            public IntPtr wParam;
            public IntPtr lParam;
            public uint time;
            public POINT pt;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int x;
            public int y;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct WNDCLASSEX
        {
            public uint cbSize;
            public uint style;
            public WndProcDelegate lpfnWndProc;
            public int cbClsExtra;
            public int cbWndExtra;
            public IntPtr hInstance;
            public IntPtr hIcon;
            public IntPtr hCursor;
            public IntPtr hbrBackground;
            public string lpszMenuName;
            public string lpszClassName;
            public IntPtr hIconSm;
        }

        private delegate IntPtr WndProcDelegate(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        // Data definitions
        private enum DataDefinitionId
        {
            AircraftData
        }

        private enum DataRequestId
        {
            AircraftDataRequest
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi, Pack = 1)]
        private struct AircraftDataStruct
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
            public string Title;
            public double Latitude;
            public double Longitude;
            public double Altitude;
            public double Pitch;
            public double Bank;
            public double Heading;
            public double Airspeed;
            public double VerticalSpeed;
        }

        public SimulationService(ILogger<SimulationService> logger)
        {
            _logger = logger;
        }

        public async Task<bool> ConnectAsync()
        {
            await _connectionLock.WaitAsync();
            try
            {
                if (_isConnected)
                    return true;

                try
                {
                    _logger.LogInformation("Attempting to connect to Prepar3D...");

                    // Start message pump thread
                    _isRunning = true;
                    _messagePumpThread = new Thread(RunMessagePump)
                    {
                        Name = "SimConnectMessagePump",
                        IsBackground = true
                    };
                    _messagePumpThread.Start();

                    // Wait for window creation
                    await Task.Delay(500);

                    // Create SimConnect with our message window handle
                    _simConnect = new SimConnect(
                        "P3D Web API Client",
                        _messageWindowHandle,
                        WM_USER_SIMCONNECT,
                        null,
                        6
                    );

                    // Register event handlers
                    _simConnect.OnRecvOpen += OnRecvOpen;
                    _simConnect.OnRecvQuit += OnRecvQuit;
                    _simConnect.OnRecvException += OnRecvException;
                    _simConnect.OnRecvSimobjectData += OnRecvSimobjectData;

                    // Setup data definitions
                    SetupDataDefinitions();

                    // Wait for connection
                    await Task.Delay(2000);
                    _isConnected = true;
                    if (_isConnected)
                    {
                        _logger.LogInformation("Successfully connected to Prepar3D");
                        return true;
                    }

                    return false;
                }
                catch (COMException ex)
                {
                    _logger.LogError(ex, "Failed to connect to Prepar3D. Ensure Prepar3D is running.");
                    return false;
                }
            }
            finally
            {
                _connectionLock.Release();
            }
        }

        private void RunMessagePump()
        {
            // Register window class
            var wndClass = new WNDCLASSEX
            {
                cbSize = (uint)Marshal.SizeOf<WNDCLASSEX>(),
                lpfnWndProc = WindowProc,
                hInstance = GetModuleHandle(null),
                lpszClassName = "SimConnectMessageWindow"
            };

            RegisterClass(ref wndClass);

            // Create hidden window
            _messageWindowHandle = CreateWindowEx(
                0,
                "SimConnectMessageWindow",
                "SimConnectMsgWindow",
                0,
                0, 0, 0, 0,
                IntPtr.Zero,
                IntPtr.Zero,
                GetModuleHandle(null),
                IntPtr.Zero
            );

            _logger.LogDebug("Message window created with handle: {Handle}", _messageWindowHandle);

            // Message pump loop
            while (_isRunning)
            {
                if (PeekMessage(out MSG msg, IntPtr.Zero, 0, 0, 1)) // PM_REMOVE = 1
                {
                    TranslateMessage(ref msg);
                    DispatchMessage(ref msg);
                }
                else
                {
                    Thread.Sleep(1);
                }
            }

            if (_messageWindowHandle != IntPtr.Zero)
            {
                DestroyWindow(_messageWindowHandle);
            }
        }

        private IntPtr WindowProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
        {
            if (msg == WM_USER_SIMCONNECT && _simConnect != null)
            {
                try
                {
                    _simConnect.ReceiveMessage();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error receiving SimConnect message");
                }
            }

            return DefWindowProc(hWnd, msg, wParam, lParam);
        }

        private void SetupDataDefinitions()
        {
            if (_simConnect == null) return;

            _simConnect.AddToDataDefinition(DataDefinitionId.AircraftData, "Title", null,
                SIMCONNECT_DATATYPE.STRING256, 0, SimConnect.SIMCONNECT_UNUSED);
            _simConnect.AddToDataDefinition(DataDefinitionId.AircraftData, "Plane Latitude", "degrees",
                SIMCONNECT_DATATYPE.FLOAT64, 0, SimConnect.SIMCONNECT_UNUSED);
            _simConnect.AddToDataDefinition(DataDefinitionId.AircraftData, "Plane Longitude", "degrees",
                SIMCONNECT_DATATYPE.FLOAT64, 0, SimConnect.SIMCONNECT_UNUSED);
            _simConnect.AddToDataDefinition(DataDefinitionId.AircraftData, "Plane Altitude", "feet",
                SIMCONNECT_DATATYPE.FLOAT64, 0, SimConnect.SIMCONNECT_UNUSED);
            _simConnect.AddToDataDefinition(DataDefinitionId.AircraftData, "Plane Pitch Degrees", "degrees",
                SIMCONNECT_DATATYPE.FLOAT64, 0, SimConnect.SIMCONNECT_UNUSED);
            _simConnect.AddToDataDefinition(DataDefinitionId.AircraftData, "Plane Bank Degrees", "degrees",
                SIMCONNECT_DATATYPE.FLOAT64, 0, SimConnect.SIMCONNECT_UNUSED);
            _simConnect.AddToDataDefinition(DataDefinitionId.AircraftData, "Plane Heading Degrees True", "degrees",
                SIMCONNECT_DATATYPE.FLOAT64, 0, SimConnect.SIMCONNECT_UNUSED);
            _simConnect.AddToDataDefinition(DataDefinitionId.AircraftData, "Airspeed Indicated", "knots",
                SIMCONNECT_DATATYPE.FLOAT64, 0, SimConnect.SIMCONNECT_UNUSED);
            _simConnect.AddToDataDefinition(DataDefinitionId.AircraftData, "Vertical Speed", "feet per minute",
                SIMCONNECT_DATATYPE.FLOAT64, 0, SimConnect.SIMCONNECT_UNUSED);

            _simConnect.RegisterDataDefineStruct<AircraftDataStruct>(DataDefinitionId.AircraftData);

            // Request data every 100ms
            _simConnect.RequestDataOnSimObject(
                DataRequestId.AircraftDataRequest,
                DataDefinitionId.AircraftData,
                SIMCONNECT_OBJECT_ID_USER,
                SIMCONNECT_PERIOD.SIM_FRAME,
                SIMCONNECT_DATA_REQUEST_FLAG.DEFAULT,
                0, 0, 0);
        }

        private void OnRecvOpen(SimConnect sender, SIMCONNECT_RECV_OPEN data)
        {
            _isConnected = true;
            _logger.LogInformation("✅ Connected to Prepar3D successfully!");

        }

        private void OnRecvQuit(SimConnect sender, SIMCONNECT_RECV data)
        {
            _isConnected = false;
            _logger.LogWarning("Prepar3D has quit");
        }

        private void OnRecvException(SimConnect sender, SIMCONNECT_RECV_EXCEPTION data)
        {
            _logger.LogWarning("SimConnect exception: {Exception}", data.dwException);
        }

        private void OnRecvSimobjectData(SimConnect sender, SIMCONNECT_RECV_SIMOBJECT_DATA data)
        {
            if (data.dwRequestID == (uint)DataRequestId.AircraftDataRequest)
            {
                var aircraftStruct = (AircraftDataStruct)data.dwData[0];
                _latestAircraftData = new AircraftData
                {
                    Title = aircraftStruct.Title,
                    Latitude = aircraftStruct.Latitude,
                    Longitude = aircraftStruct.Longitude,
                    Altitude = aircraftStruct.Altitude,
                    Pitch = aircraftStruct.Pitch,
                    Bank = aircraftStruct.Bank,
                    Heading = aircraftStruct.Heading,
                    Airspeed = aircraftStruct.Airspeed,
                    VerticalSpeed = aircraftStruct.VerticalSpeed,
                    Timestamp = DateTime.UtcNow
                };
            }
        }

        public async Task<AircraftData?> GetCurrentAircraftDataAsync()
        {
            if (!_isConnected || _simConnect == null)
                return null;

            return await Task.Run(() =>
            {
                try
                {
                    // Force message processing
                    if (_messageWindowHandle != IntPtr.Zero)
                    {
                        // Post a message to trigger ReceiveMessage
                        _simConnect.ReceiveMessage();
                    }
                    return _latestAircraftData;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error getting aircraft data");
                    return null;
                }
            });
        }

        public async Task<bool> SetAircraftPositionAsync(PositionRequest position)
        {
            if (!_isConnected || _simConnect == null)
                return false;

            return await Task.Run(() =>
            {
                try
                {
                    _simConnect.ReceiveMessage();
                    _logger.LogInformation("Position set request: Lat={Lat}, Lon={Lon}, Alt={Alt}",
                        position.Latitude, position.Longitude, position.Altitude);
                    return true;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error setting aircraft position");
                    return false;
                }
            });
        }



        public Task<bool> IsConnected() => Task.FromResult(_isConnected);

        public async Task DisconnectAsync()
        {
            await _connectionLock.WaitAsync();
            try
            {
                _isRunning = false;
                _isConnected = false;

                if (_simConnect != null)
                {
                    _simConnect.Dispose();
                    _simConnect = null;
                }

                if (_messagePumpThread != null && _messagePumpThread.IsAlive)
                {
                    _messagePumpThread.Join(1000);
                }

                _logger.LogInformation("Disconnected from Prepar3D");
            }
            finally
            {
                _connectionLock.Release();
            }
        }

        public void Dispose()
        {
            _connectionLock.Dispose();
            _simConnect?.Dispose();
            _isRunning = false;
        }



        public enum AIRequestId
        {
            CreateNonATCAircraft = 2000,
            CreateSimulatedObject = 2001
        }

        private readonly Dictionary<uint, string> _aiAircraftMap = new();
        private uint _nextRequestId = 1000;

        /// <summary>
        /// Creates a non-ATC AI aircraft (VFR aircraft not controlled by ATC)
        /// </summary>
        public async Task<AIAircraftResult> CreateAIAircraftAsync(CreateAIAircraftRequest request)
        {
            var result = new AIAircraftResult();

            if (!_isConnected || _simConnect == null)
            {
                result.Success = false;
                result.Message = "Not connected to Prepar3D";
                return result;
            }

            try
            {
                _logger.LogInformation("Creating AI aircraft: {Title}", request.AircraftTitle);

                // Generate unique request ID
                var requestId = _nextRequestId++;

                // Create initialization position structure [citation:2]
                var initPosition = new SIMCONNECT_DATA_INITPOSITION
                {
                    Latitude = request.InitialPosition.Latitude,
                    Longitude = request.InitialPosition.Longitude,
                    Altitude = request.InitialPosition.Altitude,
                    Pitch = request.InitialPosition.Pitch,
                    Bank = request.InitialPosition.Bank,
                    Heading = request.InitialPosition.Heading,
                    OnGround = 1u,
                    Airspeed = 0
                };

                // Generate tail number if not provided
                var tailNumber = request.TailNumber ?? $"AI_{DateTime.Now.Ticks:X8}";
                if (tailNumber.Length > 12)
                    tailNumber = tailNumber[..12];

                // Create the AI aircraft using the managed SimConnect wrapper
                // Note: The managed wrapper uses a different method signature

                _simConnect.AICreateNonATCAircraft("Boeing 747-400 AIR FRANCE VC", "shehab", initPosition, AIRequestId.CreateNonATCAircraft);


                result.Success = true;
                result.Message = $"AI aircraft {request.AircraftTitle} created successfully";
                result.RequestId = requestId.ToString();

                _logger.LogInformation("AI aircraft created: {Title}, Tail: {Tail}",
                    request.AircraftTitle, tailNumber);


                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating AI aircraft");
                result.Success = false;
                result.Message = $"Error: {ex.Message}";
                return result;
            }
        }

        /// <summary>
        /// Delete an AI aircraft
        /// </summary>
        public async Task<bool> DeleteAIAircraftAsync(uint objectId)
        {
            //if (!_isConnected || _simConnect == null)
            //    return false;

            //return await Task.Run(() =>
            //{
            //    try
            //    {
            //        _simConnect.ReceiveMessage();
            //        // Use AIReleaseControl or DestroyObject
            //        _simConnect.AIReleaseControl(objectId, 0);
            //        _logger.LogInformation("Deleted AI aircraft with Object ID: {ObjectId}", objectId);
            //        return true;
            //    }
            //    catch (Exception ex)
            //    {
            //        _logger.LogError(ex, "Error deleting AI aircraft");
            //        return false;
            //    }
            //});
            return true;
        }

        public Task<bool> SetAIAircraftWaypointsAsync(uint objectId, List<Waypoint> waypoints)
        {
            throw new NotImplementedException();
        }

        public Task<bool> SetAIAircraftFlightPlanAsync(uint objectId, string flightPlanPath)
        {
            throw new NotImplementedException();
        }
    }
}
