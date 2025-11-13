using System;
using System.Data;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

/// <summary>
/// Maglumi 800 TCP Bidirectional Interface (ASTM-style communication)
/// Handles order request (Q|) and result (R|) message processing.
/// </summary>
public class TCP_Maglumi800
{
    private TcpListener tcpListener;
    private Thread listenThread;
    private TcpClient tcpClient;
    private NetworkStream clientStream;
    private ASCIIEncoding encoder = new ASCIIEncoding();

    private DataLog dl = new DataLog();           // General log
    private DataLog dlMsgLog = new DataLog();     // Trace log
    private DataLog dd = new DataLog();           // Debug or insert error log

    private string Machine = "";
    private string msg = "";
    private string rec_msg = "";
    private string MsgData = "";
    private string sendData = "";
    private string _RequestCode = "";
    private string NextMsg = "";
    private bool isTransfer = false;
    private int Prefix = 1;
    private int strIndex = 0;

    // ===============================
    // Initialization
    // ===============================
    public void load()
    {
        try
        {
            Machine = Util.getApp("Machine");
            int port = Util.GetInt(Util.getApp("PortNo"));

            dlMsgLog.strPrefix = "Trace";
            Insert("");
            tcpListener = new TcpListener(IPAddress.Any, port);
            listenThread = new Thread(new ThreadStart(ListenForClients));
            listenThread.Start();

            dl.GeneralLog($"HL7 Server (Port {port}) started at {DateTime.Now}");
        }
        catch (Exception ex)
        {
            dl.GeneralLog("Load Error: " + ex.Message);
        }
    }

    // ===============================
    // Listening Thread
    // ===============================
    private void ListenForClients()
    {
        tcpListener.Start();
        while (true)
        {
            TcpClient client = tcpListener.AcceptTcpClient();
            Thread clientThread = new Thread(new ParameterizedThreadStart(HandleClientComm));
            clientThread.Start(client);
        }
    }

    // ===============================
    // Client Communication
    // ===============================
    private void HandleClientComm(object client)
    {
        tcpClient = (TcpClient)client;
        clientStream = tcpClient.GetStream();
        byte[] buffer = new byte[4096];

        while (true)
        {
            int bytesRead;
            try
            {
                bytesRead = clientStream.Read(buffer, 0, buffer.Length);
                if (bytesRead == 0) break; // client disconnected
            }
            catch
            {
                break;
            }

            try
            {
                // Convert incoming bytes to HEX
                string hex = Util.ByteArrayToHexString(buffer, bytesRead);
                string ascii = Util.HexString2Ascii(hex);

                GlobalData.DisplayData($"RECEIVED HEX: {hex}");
                GlobalData.DisplayData($"RECEIVED ASCII: {ascii}");
                dlMsgLog.GeneralLog($"[{DateTime.Now:HH:mm:ss.fff}] CLIENT → HOST\nHEX: {hex}\nASCII: {ascii}\n");

                rec_msg = hex.Trim();

                // Handle Control Characters
                HandleControlCharacters(rec_msg);

                // If transferring data (order response)
                if (isTransfer) HandleTransferPhase();

                // Accumulate message data for full ASTM frame
                MsgData = (MsgData + " " + rec_msg).Trim().Replace("06", "");

                if (!MsgData.StartsWith("05")) { MsgData = ""; msg = ""; }
                if (MsgData.StartsWith("05") && MsgData.EndsWith("04"))
                {
                    GlobalData.DisplayData(Util.HexString2Ascii(MsgData));
                    Insert(MsgData);
                    MsgData = "";
                    msg = "";
                }
            }
            catch (Exception ex)
            {
                dlMsgLog.GeneralLog("HandleClientComm Error: " + ex.Message);
            }
        }
    }

    // ===============================
    // Control Character Handling
    // ===============================
    private void HandleControlCharacters(string msg)
    {
        switch (msg)
        {
            case "05": SendAck(clientStream); break; // ENQ
            case "02": SendAck(clientStream); break; // STX
            case "03": SendAck(clientStream); break; // ETX
            case "04": SendAck(clientStream); break; // EOT
        }
    }

    // ===============================
    // Transfer Phase (Order sending)
    // ===============================
    private void HandleTransferPhase()
    {
        if (rec_msg.Contains("06"))
        {
            if (NextMsg == "02")
            {
                SendMsg(clientStream, Convert.ToChar(2).ToString());
                NextMsg = "";
            }
            else if (NextMsg == "04")
            {
                SendMsg(clientStream, Convert.ToChar(4).ToString());
                isTransfer = false;
                NextMsg = "";
            }
            else if (NextMsg == "03")
            {
                NextMsg = "04";
                Prefix = 1;
                strIndex = 0;
                SendMsg(clientStream, Convert.ToChar(3).ToString());
                sendData = "";
            }
            else
            {
                foreach (string str in sendData.Split('\n'))
                {
                    if (!string.IsNullOrWhiteSpace(str))
                    {
                        strIndex++;
                        SendMsg(clientStream, str + "\n");
                    }
                }
                NextMsg = "03";
            }
        }
        else
        {
            SendMsg(clientStream, Convert.ToChar(4).ToString());
            isTransfer = false;
            sendData = "";
            Prefix = 1;
            NextMsg = "";
        }
    }

    // ===============================
    // Send ACK
    // ===============================
    private void SendAck(NetworkStream clientStream)
    {
        byte[] ack = encoder.GetBytes(Convert.ToChar(6).ToString());
        clientStream.Write(ack, 0, ack.Length);
        dlMsgLog.GeneralLog($"[{DateTime.Now:HH:mm:ss.fff}] HOST → CLIENT (ACK) HEX: 06 ASCII: {Util.HexString2Ascii("06")}");
        GlobalData.DisplayData("HOST → CLIENT : ACK (06)");
    }

    // ===============================
    // Send Message
    // ===============================
    private void SendMsg(NetworkStream clientStream, string msg)
    {
        byte[] bytes = encoder.GetBytes(msg);
        clientStream.Write(bytes, 0, bytes.Length);

        string hex = Util.AsciiToHexString(msg);
        GlobalData.DisplayData($"SENT HEX: {hex}");
        GlobalData.DisplayData($"SENT ASCII: {msg.Replace("\r", "\\r").Replace("\n", "\\n")}");
        dlMsgLog.GeneralLog($"[{DateTime.Now:HH:mm:ss.fff}] HOST → CLIENT\nHEX: {hex}\nASCII: {msg}\n");
    }

    // ===============================
    // Process and Insert Results
    // ===============================
    public void Insert(string Data)
    {
        try
        {
            string asciiData = Util.HexString2Ascii(Data);
            string[] lines = asciiData.Split('\r');
            string labNo = "";
            Mac_Observation mac = new Mac_Observation();
            Machine = Util.getApp("Machine");

            foreach (string line in lines)
            {
                if (line.StartsWith("O|"))
                    labNo = line.Split('|')[2].Trim();

                else if (line.StartsWith("R|"))
                {
                    try
                    {
                        string param = line.Split('|')[2].Split('^')[3].Trim();
                        string reading = line.Split('|')[3].Trim();
                        string date = line.Split('|')[12].Trim();

                        if (string.IsNullOrEmpty(date))
                            date = DateTime.Now.ToString("yyyyMMddHHmmss");

                        mac.dtentry = date;
                        mac.LabNo = labNo;
                        mac.Param = $"{Machine}_{param}";
                        mac.Machine = Machine;
                        mac.Reading = reading;

                        if (reading != "----") mac.AddRecord();
                    }
                    catch (Exception ex) { dd.GeneralLog("Result Parse Error: " + ex.Message); }
                }

                else if (line.StartsWith("Q|"))
                {
                    string req = line.Split('|')[2].Split('^')[1].Trim();
                    dd.GeneralLog($"Order Request: {req}");
                    SendMachineParam(req);
                    break;
                }
            }

            if (mac.dtRecord.Rows.Count > 0)
            {
                mac.Insert();
                mac.dtRecord.Clear();
            }
        }
        catch (Exception ex)
        {
            dlMsgLog.GeneralLog("Insert Error: " + ex.Message);
        }
    }

    // ===============================
    // Send Order Data (Query Response)
    // ===============================
    public void SendMachineParam(string RequestCode)
    {
        try
        {
            _RequestCode = RequestCode;
            DataTable dt = Util_local.getDT($"CALL select_MachineOrder('{Machine}','{RequestCode}','') ");

            if (dt.Rows.Count == 0)
            {
                GlobalData.DisplayDataReading($"No orders found for {RequestCode}");
                return;
            }

            string pname = dt.Rows[0]["Pname"].ToString().Trim();
            string gender = dt.Rows[0]["Gender"].ToString().Trim();

            StringBuilder sb = new StringBuilder();
            sb.Append($"H|\\^&||PSWD|Maglumi User|||||Lis||P|E1394-97{DateTime.Now:yyyyMMdd}\r\n");
            sb.Append($"P|1||||{pname}|||{gender}\r\n");

            for (int i = 0; i < dt.Rows.Count; i++)
            
            {
                sb.Append($"O|{i + 1}|{RequestCode}||^^^{dt.Rows[i]["AssayNo"]}|R\r\n");

            }

            sb.Append("L|1|N\r");

            sendData = sb.ToString();
            isTransfer = true;
            NextMsg = "02";

            dlMsgLog.strPrefix = "Order";
            dlMsgLog.GeneralLog(sendData);

            SendMsg(clientStream, Convert.ToChar(5).ToString()); // ENQ
        }
        catch (Exception ex)
        {
            GlobalData.DisplayDataReading("Order Send Error: " + ex.Message);
            dlMsgLog.GeneralLog("SendMachineParam Error: " + ex.Message);
        }
    }

    // ===============================
    // Close Connection
    // ===============================
    public void CloseCon()
    {
        try
        {
            clientStream?.Close();
            tcpClient?.Close();
            listenThread?.Abort();
            tcpListener?.Stop();
            dl.GeneralLog("Server closed successfully.");
        }
        catch (Exception ex)
        {
            dl.GeneralLog("CloseCon Error: " + ex.Message);
        }
    }
}
