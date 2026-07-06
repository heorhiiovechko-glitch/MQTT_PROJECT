using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Collections;
using System.IO;
using System.Configuration;
using Versatile.Common;
//

namespace VersatileGPRSScada
{

    public class TCPServer
    {
        /// <summary>
        /// Default Constants.
        /// </summary>

        public static IPAddress DEFAULT_SERVER = IPAddress.Parse(LocalIPAddress());
        public static int DEFAULT_PORT = LocalPort();
        public static IPEndPoint DEFAULT_IP_END_POINT =
            new IPEndPoint(DEFAULT_SERVER, DEFAULT_PORT);

        /// <summary>
        /// Local Variables Declaration.
        /// </summary>
        private TcpListener m_server = null;
        private bool m_stopServer = false;
        private bool m_stopPurging = false;
        private Thread m_serverThread = null;
        private Thread m_purgingThread = null;
        private ArrayList m_socketListenersList = null;
        /// <summary>
        /// Constructors.
        /// </summary>
        public TCPServer()
        {
            Init(DEFAULT_IP_END_POINT);
        }
        public TCPServer(IPAddress serverIP)
        {
            Init(new IPEndPoint(serverIP, DEFAULT_PORT));
        }

        public TCPServer(int port)
        {
            Init(new IPEndPoint(DEFAULT_SERVER, port));
        }

        public TCPServer(IPAddress serverIP, int port)
        {
            Init(new IPEndPoint(serverIP, port));
        }

        public TCPServer(IPEndPoint ipNport)
        {
            Init(ipNport);
        }

        static public string LocalIPAddress()
        {
            string localIP = "";
            try
            {
                //localIP = VesatileApp.Properties.Settings.Default.IpAddress.Split('$')[1];
                string FileName = "VersatileApp.exe.config";
                string path = Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath);
                string text = File.ReadAllText(path + "\\" + FileName);

               // var path = @"C:\Users\Stephen\source\repos\SensurityConfigurationTool\Configuration.UI\App.config";
                string directory = Path.GetDirectoryName(path);
                var pathRoot = Path.GetPathRoot(directory);
                string file = Path.GetFileName(path);


                ExeConfigurationFileMap fileMap = new ExeConfigurationFileMap
                {
                    ExeConfigFilename = Path.Combine(Path.GetFullPath(directory + "\\" + file))
                };

                System.Configuration.Configuration config = ConfigurationManager.OpenMappedExeConfiguration(fileMap, ConfigurationUserLevel.None);
               ////@@ActionLog.Log(localIP, EventLog_VS.LocalEndpoint, Properties.Settings.Default.PortNum.ToString(), "Ok", "Test");
                string[] s3 = text.Split('$');
                //localIP = s3[1];
               localIP= common.Decrypt(common.ReadUserSettingDefault("IpAddress").ToString());

                if (localIP == "$IPADDRESS$")
                {

                    IPHostEntry host;

                    host = Dns.GetHostEntry(Dns.GetHostName());
                    foreach (IPAddress ip in host.AddressList)
                    {
                        if (ip.AddressFamily == AddressFamily.InterNetwork)
                        {
                            localIP = ip.ToString();
                            break;
                        }
                    }
                }

            }
            catch
            {
                IPHostEntry host;
                host = Dns.GetHostEntry(Dns.GetHostName());
                foreach (IPAddress ip in host.AddressList)
                {
                    if (ip.AddressFamily == AddressFamily.InterNetwork)
                    {
                        localIP = ip.ToString();
                        break;
                    }
                }
            }
            ////ActionLog.Log(localIP, EventLog_VS.LocalEndpoint, "Local IP Address", "Ok", "Service");
            return localIP;

            //return ip;
        }
        /*static object ReadUserSettingDefault(string Name)
        {
            var configLocation = new ExeConfigurationFileMap();
            configLocation.ExeConfigFilename = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "VersatileApp.exe.config");
            var exeConfig = ConfigurationManager.OpenMappedExeConfiguration(configLocation, ConfigurationUserLevel.None);

            ConfigurationSectionGroup userSettings = exeConfig.SectionGroups[@"userSettings"];
            var settingsSection = userSettings.Sections["VersatileApp.Properties.Settings"] as ClientSettingsSection;
            return settingsSection.Settings.Get(Name).Value.ValueXml.InnerText;
        }*/
        static public int LocalPort()
        {
            string PortNum = ""; //VesatileApp.Properties.Settings.Default.PortNum.Split('$')[1];
            int Port;
            try
            {
                string FileName = "VersatileApp.exe.config";
                string path = Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath);
                string text = File.ReadAllText(path + "\\" + FileName);
                string[] s3 = text.Split('$');

                PortNum = s3[3];

                Port = Convert.ToInt32(common.Decrypt(common.ReadUserSettingDefault("PortNum").ToString()));
                //ActionLog.Log(DEFAULT_SERVER.ToString(), EventLog_VS.LocalEndpoint, Port.ToString(), "Ok", "Test");
            }
            catch
            {
                 Port = 8888;
            }
            return Port;

            //return ip;
        }

        /// <summary>
        /// Destructor.
        /// </summary>
        ~TCPServer()
        {
            StopServer();
        }

        /// <summary>
        /// Init method that create a server (TCP Listener) Object based on the
        /// IP Address and Port information that is passed in.
        /// </summary>
        /// <param name="ipNport"></param>
        private void Init(IPEndPoint ipNport)
        {
            try
            {
                m_server = new TcpListener(ipNport);
                // Create a directory for storing client sent files.

            }
            catch (Exception e)
            {
                m_server = null;
                ErrorLog.Log_Exception(e, "TCPServer: Init");
            }
        }

        /// <summary>
        /// Method that starts TCP/IP Server.
        /// </summary>
        public void StartServer()
        {
            try
            {
                if (m_server != null)
                {
                    // Create a ArrayList for storing SocketListeners before
                    // starting the server.
                    m_socketListenersList = new ArrayList();

                    // Start the Server and start the thread to listen client 
                    // requests.
                    m_server.Start();
                    m_serverThread = new Thread(new ThreadStart(ServerThreadStart));
                    m_serverThread.Start();

                    // Create a low priority thread that checks and deletes client
                    // SocktConnection objcts that are marked for deletion.
                    m_purgingThread = new Thread(new ThreadStart(PurgingThreadStart));
                    m_purgingThread.Priority = ThreadPriority.Lowest;
                    m_purgingThread.Start();
                }
            }
            catch (Exception ec) { ErrorLog.Log_Exception(ec, "StartServer()"); }
        }

        /// <summary>
        /// Method that stops the TCP/IP Server.
        /// </summary>
        public void StopServer()
        {
            try
            {
                if (m_server != null)
                {
                    // It is important to Stop the server first before doing
                    // any cleanup. If not so, clients might being added as
                    // server is running, but supporting data structures
                    // (such as m_socketListenersList) are cleared. This might
                    // cause exceptions.

                    // Stop the TCP/IP Server.
                    m_stopServer = true;
                    m_server.Stop();

                    // Wait for one second for the the thread to stop.
                    m_serverThread.Join(1000);

                    // If still alive; Get rid of the thread.
                    if (m_serverThread.IsAlive)
                    {
                        m_serverThread.Abort();
                    }
                    m_serverThread = null;

                    m_stopPurging = true;

                    m_purgingThread.Join(1000);
                    if (m_purgingThread.IsAlive)
                    {
                        m_purgingThread.Abort();
                    }
                    m_purgingThread = null;

                    // Free Server Object.
                    m_server = null;

                    // Stop All clients.
                    StopAllSocketListers();
                }
            }
            catch (Exception ec) { ErrorLog.Log_Exception(ec, "StopServer()"); }
        }


        /// <summary>
        /// Method that stops all clients and clears the list.
        /// </summary>
        private void StopAllSocketListers()
        {
            foreach (TCPSocketListener socketListener
                         in m_socketListenersList)
            {
                socketListener.StopSocketListener();
            }
            // Remove all elements from the list.
            m_socketListenersList.Clear();
            m_socketListenersList = null;
        }

        /// <summary>
        /// TCP/IP Server Thread that is listening for clients.
        /// </summary>
        private void ServerThreadStart()
        {
            // Client Socket variable;
            Socket clientSocket = null;
            TCPSocketListener socketListener = null;
            while (!m_stopServer)
            {
                try
                {
                    // Wait for any client requests and if there is any 
                    // request from any client accept it (Wait indefinitely).
                    clientSocket = m_server.AcceptSocket();

                    // Create a SocketListener object for the client.
                    socketListener = new TCPSocketListener(clientSocket);

                    // Add the socket listener to an array list in a thread 
                    // safe fashon.
                    //Monitor.Enter(m_socketListenersList);
                    lock (m_socketListenersList)
                    {
                        m_socketListenersList.Add(socketListener);
                    }
                    //Monitor.Exit(m_socketListenersList);

                    // Start a communicating with the client in a different
                    // thread.
                    socketListener.StartSocketListener();
                }
                catch (SocketException se)
                {
                    m_stopServer = true;
                    //if (se.Message.Trim() != "An established connection was aborted by the software in your host machine")
                    //{

                    //    ErrorLog.Log_Exception(se, "TCPServer: ServerThreadStart()");
                    //}
                }
            }

        }


        private void PurgingThreadStart()
        {
            try
            {
                while (!m_stopPurging)
                {
                    ArrayList deleteList = new ArrayList();

                    // Check for any clients SocketListeners that are to be
                    // deleted and put them in a separate list in a thread sage
                    // fashon.
                    //Monitor.Enter(m_socketListenersList);
                    lock (m_socketListenersList)
                    {
                        foreach (TCPSocketListener socketListener
                                     in m_socketListenersList)
                        {
                            if (socketListener.IsMarkedForDeletion())
                            {
                                deleteList.Add(socketListener);
                                socketListener.StopSocketListener();
                            }
                        }

                        // Delete all the client SocketConnection ojects which are
                        // in marked for deletion and are in the delete list.
                        for (int i = 0; i < deleteList.Count; ++i)
                        {
                            m_socketListenersList.Remove(deleteList[i]);
                        }
                    }
                    //Monitor.Exit(m_socketListenersList);

                    deleteList = null;
                    Thread.Sleep(10000);
                }
            }
            catch (Exception ec)
            {
                //    ErrorLog.Log_Exception(ec, "PurgingThreadStart()"); 
            }
        }

    }
}
