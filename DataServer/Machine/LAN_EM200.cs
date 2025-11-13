using System;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Timers;
using System.Threading;
// Removed: System.IO.Ports (SerialPort)
// Removed: static System.Windows.Forms.VisualStyles.VisualStyleElement (Likely UI-related)

// =============================================================================
// I. CORE LAN SERVER CLASS (RS232_EM200 replacement)
// =============================================================================

public class LAN_EM200
{
    // --- Networking Fields ---
    private TcpListener listener = null;
    private TcpClient client = null;
    private NetworkStream stream = null;
    private int portNumber = 5000; // Default Port
    private BackgroundWorker connectionListener = new BackgroundWorker();
    private BackgroundWorker dataReceiver = new BackgroundWorker();
    // -------------------------

    private string msg = "";
    private string Machine = "";
    private string sendData = "";
    private bool isTransfer = false;
    public string RacNo;
    public string Pos;
    private string _RequestCode = "";
    private int Prefix = 1;
    private string MsgData = "";
    private DataLog dlMsgLog = new DataLog();
    private BackgroundWorker bwWork = new BackgroundWorker();
    private System.Timers.Timer connectionTimer = new System.Timers.Timer();

    /// <summary>
    /// Initializes the LAN server and starts listening for connections.
    /// </summary>
    public void load()
    {
        // 1. Get configuration
        this.Machine = Util.getApp("Machine");
        // Attempt to read the dedicated LAN port, default to 5000 if not found/valid
       
         portNumber = Util.GetInt(Util.getApp("PortNo"));
        this.dlMsgLog.strPrefix = "Trace";

        // 2. Setup Connection Listener (to accept client)
        this.connectionListener.DoWork += new DoWorkEventHandler(this.connectionListener_DoWork);
        if (!this.connectionListener.IsBusy)
        {
            this.connectionListener.RunWorkerAsync();
        }

        // 3. Setup Timer for periodic ENQ/Status check
        connectionTimer.Interval = (double)Util.GetInt(Util.getApp("SyncInterval")); // Default to 60s
        connectionTimer.Elapsed += new ElapsedEventHandler(this.time_Elapsed);
        connectionTimer.Enabled = true;
        connectionTimer.Start();

        // 4. Setup Background Worker for time_Elapsed (ENQ/Status check)
        this.bwWork.DoWork += new DoWorkEventHandler(this.bwWork_DoWork);
    }

    private void connectionListener_DoWork(object sender, DoWorkEventArgs e)
    {
        try
        {
            // Start listening on all interfaces (IPAddress.Any)
            this.listener = new TcpListener(IPAddress.Any, this.portNumber);
            this.listener.Start();
            this.dlMsgLog.GeneralLog($"Server listening on port {this.portNumber}...");

            while (true) // Keep listening for connections
            {
                this.dlMsgLog.GeneralLog("Waiting for EM200 machine to connect...");

                // If a client is already connected, wait for it to disconnect before accepting new one
                if (this.client != null && this.client.Connected)
                {
                    Thread.Sleep(5000);
                    continue;
                }

                this.client = this.listener.AcceptTcpClient(); // Blocking call: waits for a client
                this.client.ReceiveTimeout = 5000; // Set timeout for reading 
                this.client.SendTimeout = 5000; // Set timeout for sending

                this.dlMsgLog.GeneralLog($"Client connected: {((IPEndPoint)this.client.Client.RemoteEndPoint).Address}");

                this.stream = this.client.GetStream();

                // Start data reception loop in a dedicated background worker
                if (!this.dataReceiver.IsBusy)
                {
                    this.dataReceiver.DoWork += new DoWorkEventHandler(this.dataReceiver_DoWork);
                    this.dataReceiver.RunWorkerAsync();
                }
            }
        }
        catch (SocketException sockEx)
        {
            this.dlMsgLog.GeneralLog("Socket Error (Listener): " + sockEx.Message);
        }
        catch (Exception ex)
        {
            this.dlMsgLog.GeneralLog("Error in connection listener: " + ex.Message);
        }
    }

    private void dataReceiver_DoWork(object sender, DoWorkEventArgs e)
    {
        byte[] buffer = new byte[1024]; // Buffer for incoming data
        int bytesRead;

        try
        {
            while (this.client != null && this.client.Connected)
            {
                bytesRead = this.stream.Read(buffer, 0, buffer.Length);

                if (bytesRead > 0)
                {
                    byte[] receivedBytes = new byte[bytesRead];
                    Array.Copy(buffer, receivedBytes, bytesRead);
                    string rec_msg = Util.ByteArrayToHexString(receivedBytes).Trim();

                    // Call the original processing logic
                    this.ProcessReceivedData(rec_msg);
                }
                else if (bytesRead == 0)
                {
                    // Connection closed gracefully by client
                    throw new SocketException();
                }
            }
        }
        catch (IOException ioEx)
        {
            this.dlMsgLog.GeneralLog("IO Error (Likely Disconnected): " + ioEx.Message);
        }
        catch (SocketException sockEx)
        {
            this.dlMsgLog.GeneralLog("Socket Error (Data Receiver): " + sockEx.Message);
        }
        catch (Exception ex)
        {
            this.dlMsgLog.GeneralLog("Unexpected Error in DataReceiver: " + ex.Message);
        }
        finally
        {
            SafeCloseConnection();
        }
    }

    /// <summary>
    /// Contains the original serial data processing logic, now fed by the TCP stream.
    /// </summary>
    private void ProcessReceivedData(string rec_msg)
    {
        this.msg = this.msg.Trim() + " " + rec_msg.Trim();
        this.msg = this.msg.Trim();
        GlobalData.DisplayData(rec_msg);
        GlobalData.DisplayDataReading(Util.HexString2Ascii(rec_msg));
        this.dlMsgLog.GeneralLog("Machine:".PadLeft(15, ' ') + Util.HexString2Ascii(rec_msg));

        // --- Message processing logic (ENQ, STX/ETX/ETB/CRLF) ---
        if (rec_msg == "05") // ENQ
        {
            this.MsgData = this.MsgData + " " + this.msg;
            this.msg = "";
            this.SendACK();
            rec_msg = "";
        }
        else
        {
            if (this.msg.StartsWith("02") && this.msg.EndsWith("0D 0A")) // STX...ETX/ETB...CRLF
            {
                this.MsgData = this.MsgData + " " + this.msg;
                this.msg = "";
                this.SendACK();
                rec_msg = "";
            }
            else
            {
                if (this.msg.StartsWith("04")) // EOT
                {
                    this.MsgData = this.MsgData + " " + this.msg;
                    this.msg = "";
                    rec_msg = "";
                }
                else
                {
                    if (this.msg.Contains("06")) // ACK
                    {
                        this.msg = "";
                        this.MsgData = "";
                    }
                }
            }
        }
        this.MsgData = this.MsgData.Trim();

        // --- Data transfer logic (Handling ACK for Host -> Machine transfer) ---
        if (this.isTransfer)
        {
            if (rec_msg == "06") // ACK received, send next frame or EOT
            {
                if (this.sendData.Length == 0)
                {
                    // Send EOT (04)
                    GlobalData.DisplayDataReading(Util.HexString2Ascii("04"));
                    byte[] data = Util.HexStringToByteArray("04");
                    this.dlMsgLog.GeneralLog("Host:".PadLeft(15, ' ') + Util.HexString2Ascii("04"));
                    this.Send(data);
                    this.isTransfer = false;
                }
                else
                {
                    string MsgFrame;
                    string currentDataChunk;
                    char endChar;

                    if (this.sendData.Length > 1024)
                    {
                        currentDataChunk = this.sendData.Substring(0, 1024);
                        this.sendData = this.sendData.Substring(1024); // Remaining data
                        endChar = Convert.ToChar(23); // ETB
                    }
                    else
                    {
                        currentDataChunk = this.sendData;
                        this.sendData = ""; // Clear remaining data
                        endChar = Convert.ToChar(3); // ETX
                    }

                    MsgFrame = this.Prefix + currentDataChunk;
                    this.Prefix++;
                    if (this.Prefix > 7) this.Prefix = 0;

                    // Build final frame with STX, Prefix, Data, ETX/ETB, Checksum, CRLF
                    MsgFrame = string.Concat(new object[]
                    {
                        Convert.ToChar(2).ToString(), // STX
                        MsgFrame,
                        endChar.ToString(),
                        Util.computeCheckSum(Convert.ToChar(2).ToString() + MsgFrame + endChar.ToString()),
                        "\r\n"
                    });

                    this.dlMsgLog.GeneralLog("Host:".PadLeft(15, ' ') + MsgFrame.Replace("\r\n", "[CRLF]"));
                    GlobalData.DisplayDataReading(MsgFrame.Replace("\r\n", "[CRLF]"));
                    byte[] data = Encoding.ASCII.GetBytes(MsgFrame);
                    this.Send(data);
                }
            }
            else
            {
                // Send EOT (04) to abort transfer (NACK/other unexpected control character)
                byte[] data = Util.HexStringToByteArray("04");
                this.dlMsgLog.GeneralLog("Host:".PadLeft(15, ' ') + Util.HexString2Ascii("04") + " (Transfer aborted)");
                this.Send(data);
                this.isTransfer = false;
                this.sendData = "";
                this.Prefix = 1;
            }
        }

        // Final message complete processing logic (ENQ...EOT)
        if (MsgData.StartsWith("05") && MsgData.EndsWith("04"))
        {
            GlobalData.DisplayData("HI..");
            Insert(this.MsgData);
            this.msg = "";
            this.MsgData = "";
        }
        else if (!this.MsgData.StartsWith("05"))
        {
            // Clear partial/invalid message data
            this.MsgData = "";
            this.msg = "";
        }
    }

    // Helper function to safely send data over the network stream
    private void Send(byte[] data)
    {
        try
        {
            if (this.stream != null && this.client.Connected)
            {
                this.stream.Write(data, 0, data.Length);
                this.stream.Flush();
            }
        }
        catch (Exception ex)
        {
            this.dlMsgLog.GeneralLog("Error during data Send: " + ex.Message);
            SafeCloseConnection();
        }
    }

    private void SafeCloseConnection()
    {
        try
        {
            if (this.stream != null)
            {
                this.stream.Close();
                this.stream = null;
            }
            if (this.client != null)
            {
                this.client.Close();
                this.client = null;
                this.dlMsgLog.GeneralLog("Client connection safely closed. Waiting for new connection.");
            }
        }
        catch (Exception closeEx)
        {
            this.dlMsgLog.GeneralLog("Error during forced connection closure: " + closeEx.Message);
        }
    }

    private void bwWork_DoWork(object sender, DoWorkEventArgs e)
    {
        // Periodic check: send ENQ if connected and idle
        if (this.sendData.Length == 0 && this.msg.Trim() == "")
        {
            if (this.client != null && this.client.Connected)
            {
                this.SendEnq();
            }
            else
            {
                this.dlMsgLog.GeneralLog("Client not connected. Listener thread handles reconnection.");
            }
        }
    }

    private void time_Elapsed(object sender, ElapsedEventArgs e)
    {
        if (!this.bwWork.IsBusy)
        {
            this.bwWork.RunWorkerAsync();
        }
    }

    private void SendACK()
    {
        this.dlMsgLog.GeneralLog("Host:".PadLeft(15, ' ') + Util.HexString2Ascii("06"));
        byte[] data = Util.HexStringToByteArray("06");
        this.Send(data);
    }

    private void SendEnq()
    {
        if (this.client != null && this.client.Connected)
        {
            this.dlMsgLog.GeneralLog("Host:".PadLeft(15, ' ') + Util.HexString2Ascii("05"));
            byte[] data = Util.HexStringToByteArray("05");
            this.Send(data);
        }
    }

    public void Insert(string Data)
    {
        try
        {
            this.msg = "";
            this.MsgData = "";
            Data = Data.Replace("05", "").Replace("04", "").Trim();
            Data = Util.HexString2Ascii(Data);

            string[] lines = Regex.Split(Data, "\r\n");
            Data = "";
            for (int i = 0; i < lines.Length - 1; i++)
            {
                Data += lines[i].Substring(2, lines[i].Length - 5);
            }
            lines = Data.Split(new char[]
            {
                '\r'
            });
            string LabNo = "";
            Mac_Observation objObservation = new Mac_Observation();
            for (int i = 0; i < lines.Length - 1; i++)
            {
                if (lines[i].StartsWith("O|"))
                {
                    LabNo = lines[i].Split('|')[2].Trim();
                }
                else
                {
                    if (lines[i].StartsWith("R|"))
                    {
                        string Param = lines[i].Split('|')[2].Split('^')[3].Trim();
                        string Reading = lines[i].Split('|')[3].Trim();
                        string date = "";
                        try
                        {
                            date = lines[i].Split('|')[12].Trim();
                            if (string.IsNullOrEmpty(date))
                                date = DateTime.Now.ToString("yyyyMMddHHmmss");
                        }
                        catch
                        {
                            date = DateTime.Now.ToString("yyyyMMddHHmmss");
                        }

                        objObservation.LabNo = LabNo;
                        objObservation.Machine = this.Machine;
                        objObservation.Param = this.Machine + "_" + Param;
                        objObservation.Reading = Reading;
                        // ... (Other properties) ...
                        objObservation.AddRecord();
                    }
                    else
                    {
                        if (lines[i].StartsWith("Q|"))
                        {
                            LabNo = lines[i].Split('|')[2].Split('^')[1].Trim();
                            this.sendMachineParam(LabNo.Trim());
                            break;
                        }
                    }
                }
            }
            if (objObservation.dtRecord.Rows.Count > 0)
            {
                objObservation.Insert();
            }
        }
        catch (Exception ex)
        {
            new DataLog
            {
                strPrefix = "Error"
            }.GeneralLog(ex.GetBaseException().ToString());
        }
    }

    public void sendMachineParam(string RequestCode)
    {
        GlobalData.DisplayDataReading("labno:" + RequestCode);
        this._RequestCode = RequestCode;
        DataTable dt = Util_local.getDT("CALL select_MachineOrder..."); // Placeholder SP call

        StringBuilder sbHash = new StringBuilder();
        StringBuilder sb = new StringBuilder();

        string sampletype = GetSampleType(RequestCode);
        string pname = "", PatientID = "";

        if (dt.Rows.Count > 0)
        {
            // Build assay list (sb)
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                string assayNo = dt.Rows[i]["AssayNo"].ToString();
                sb.Append("^^^" + assayNo + (i < dt.Rows.Count - 1 ? "`" : ""));
            }

            // Build ASTM message frames (Order Available)
            sbHash.Append(@"H|`^&||||||||||P|E 1394-97|" + DateTime.Now.ToString("yyyyMMddHHmmss") + "\r");
            sbHash.Append("P|1|" + PatientID + "|" + RequestCode + "||" + pname.Trim().Replace(" ", "") + "|||U||||||||||||||||||||||||||" + "\r");
            sbHash.Append("O|1|" + RequestCode + "||" + sb.ToString() + "|R||||||A||||" + sampletype + "||||||||||O|||||" + "\r");
            sbHash.Append("C|1|L|" + pname.Trim() + "^" + PatientID + "^" + "Age" + "^" + "Gender" + "^|G" + "\r");
            sbHash.Append("L|1|N\r"); // Message type: Normal (N)
        }
        else
        {
            // Build ASTM message frames (No Order)
            sbHash.Append(@"H|`^&||||||||||P|E 1394-97|" + DateTime.Now.ToString("yyyyMMddHHmmss") + "\r");
            sbHash.Append("O|1|" + RequestCode + "|||R||||||A||||||||||||||O|||||" + "\r");
            sbHash.Append("C|1|L|^|G" + "\r");
            sbHash.Append("L|1|I\r"); // Message type: Information (I - no order found)
        }

        this.sendData = sbHash.ToString();
        new DataLog { strPrefix = (dt.Rows.Count > 0 ? "Order" : "NoOrder") }.GeneralLog(this.sendData);

        this.Prefix = 1;
        this.isTransfer = true;

        // Send ENQ (05) to initiate Host -> Machine transfer
        GlobalData.DisplayDataReading(Util.HexString2Ascii("05"));
        byte[] data = Util.HexStringToByteArray("05");
        this.Send(data);
        this.dlMsgLog.GeneralLog("Host:".PadLeft(15, ' ') + Util.HexString2Ascii("05"));
    }

    private string GetSampleType(string requestCode)
    {
        string map = ConfigurationManager.AppSettings["SampleMap"];
        if (string.IsNullOrEmpty(map) || string.IsNullOrEmpty(requestCode))
            return "SERUM";

        requestCode = requestCode.Trim().ToUpper();
        string[] mappings = map.Split(',');

        foreach (string pair in mappings)
        {
            string[] kv = pair.Split(':');
            if (kv.Length != 2) continue;

            string suffix = kv[0].Trim().ToUpper();
            string sampleType = kv[1].Trim();

            if (suffix != "DEFAULT" && requestCode.EndsWith(suffix))
                return sampleType;
        }

        string def = mappings.FirstOrDefault(x => x.StartsWith("DEFAULT:", StringComparison.OrdinalIgnoreCase));
        return def?.Split(':')[1] ?? "SERUM";
    }
}