using System;
using System.Data;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;


public class LAN_MindrayM600
{
    private TcpListener tcpListener;
    private Thread listenThread;
    private ASCIIEncoding encoder = new ASCIIEncoding();
    private string MachineID = "";
    private int _seq = 0;

    // Communication trace log file
    private string traceFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "CommTrace.log");

    public void load()
    {
        try
        {
            this.MachineID = Util.getApp("Machine");
            GlobalData.DisplayData("ITDOSE");

            int port = Util.GetInt(Util.getApp("PortNo"));
            this.tcpListener = new TcpListener(IPAddress.Any, port);
            this.listenThread = new Thread(ListenForClients);
            this.listenThread.Start();

            LogTrace($"HL7 Server started on port {port}");
        }
        catch (Exception ex)
        {
            LogTrace("Error in load(): " + ex.Message);
            throw;
        }
    }

    private void ListenForClients()
    {
        tcpListener.Start();
        LogTrace("Listening for clients...");

        while (true)
        {
            TcpClient client = tcpListener.AcceptTcpClient();
            LogTrace("Client connected: " + client.Client.RemoteEndPoint);

            Thread clientThread = new Thread(HandleClientComm);
            clientThread.Start(client);
        }
    }

    private void HandleClientComm(object client)
    {
        TcpClient tcpClient = (TcpClient)client;
        NetworkStream clientStream = tcpClient.GetStream();
        byte[] message = new byte[4096];
        int bytesRead;

        while (true)
        {
            bytesRead = 0;
            try
            {
                bytesRead = clientStream.Read(message, 0, message.Length);
            }
            catch
            {
                LogTrace("Socket error, disconnecting client: " + tcpClient.Client.RemoteEndPoint);
                break;
            }

            if (bytesRead == 0)
            {
                LogTrace("Client disconnected: " + tcpClient.Client.RemoteEndPoint);
                break;
            }

            string recMessage = encoder.GetString(message, 0, bytesRead);
            LogTrace("Received message: " + recMessage);

            processMultipleOrder(message, clientStream, tcpClient);

            message = new byte[4096];
        }
    }

    private void processMultipleOrder(byte[] message, NetworkStream clientStream, TcpClient tcpClient)
    {
        string temp = "";
        for (int j = 0; j < message.Length; j++)
        {
            char c = Convert.ToChar(message[j]);

            if (c == '\v') // VT: start of message
            {
                temp = "";
            }
            else if (c == '\u001c') // FS: end of message
            {
                saveMessage(temp, clientStream, tcpClient);
                temp = "";
            }
            else
            {
                temp += c;
            }
        }
    }


    private void saveMessage(string Rec_Message, NetworkStream clientStream, TcpClient tcpClient)
    {
        try
        {
            HL7_Parser hL7_Parser = new HL7_Parser(Rec_Message);
            GlobalData.DisplayData(Rec_Message);
            LogTrace("Processing message: " + Rec_Message);
            if (hL7_Parser.getMessageSegment("MSH", 8) == "ORU^R01")
            {
                Mac_Observation mac_Observation = new Mac_Observation();
                string[] array = Rec_Message.Split('\r');
                for (int i = 0; i < array.Length - 1; i++)
                {
                    if (array[i].StartsWith("OBX"))
                    {
                        mac_Observation.Machine = this.MachineID;
                        mac_Observation.LabNo = hL7_Parser.getMessageSegment("OBR", 3).Trim();
                        mac_Observation.Param = this.MachineID + "_" + array[i].Split(new char[]
                        {
                            '|'
                        })[3].Split('^')[1].Trim();
                        mac_Observation.Reading = array[i].Split(new char[]
                        {
                            '|'
                        })[5];
                        mac_Observation.Suffix = "";
                        mac_Observation.AddRecord();
                    }
                }

                if (mac_Observation.dtRecord.Rows.Count > 0)
                {

                    mac_Observation.Insert();

                }
                string controlnum = hL7_Parser.getMessageSegment("MSH", 9);
                string msh15 = hL7_Parser.getMessageSegment("MSH", 15);
                string text = @"MSH|^~\&|||||" + DateTime.Now.ToString("yyyyMMddHHmmss") + "||ACK^R01|" + controlnum + "|P|2.3.1||||" + msh15 + "||ASCII|||" + "\r" + Convert.ToChar(13).ToString() + "MSA|AA|" + controlnum + "|Message accepted|||0|" + "\r" + Convert.ToChar(13).ToString() + "";
                GlobalData.DisplayDataReading(text);
                text = Convert.ToChar(11).ToString() + text + Convert.ToChar(28).ToString() + Convert.ToChar(13).ToString();
                byte[] bytes = this.encoder.GetBytes(text);
                clientStream.Write(bytes, 0, bytes.Length);
                clientStream.Flush();
            }
            else if (hL7_Parser.getMessageSegment("MSH", 8) == "QRY^Q02")
            {
                string controlnum = hL7_Parser.getMessageSegment("MSH", 9);
                string controlnum1 = hL7_Parser.getMessageSegment("MSH", 9);
                string messageSegment = hL7_Parser.getMessageSegment("QRD", 8);
                string text = @"MSH|^~\&|||||" + DateTime.Now.ToString("yyyyMMddHHmmss") + "||QCK^Q02|" + controlnum + "|P|2.3.1||||||ASCII|||" + "\r" + Convert.ToChar(13).ToString() + "MSA|AA|" + controlnum1 + "|Message accepted|||0|" + "\r" + Convert.ToChar(13).ToString() + "";

                DataTable dT = Util_local.getDT(string.Concat(new string[]
                {
                    " CALL select_MachineOrder('",
                    this.MachineID,
                    "','",
                    messageSegment,
                    "','')  "
                }));
                if (dT.Rows.Count == 0)
                {
                    text = text + "QAK|SR|NF|" + Convert.ToChar(13).ToString();
                    GlobalData.DisplayDataReading(text);
                    text = Convert.ToChar(11).ToString() + text + Convert.ToChar(28).ToString() + Convert.ToChar(13).ToString();
                    byte[] bytes = this.encoder.GetBytes(text);
                    clientStream.Write(bytes, 0, bytes.Length);
                    clientStream.Flush();
                }
                else
                {
                    text = text + "QAK|SR|OK|" + Convert.ToChar(13).ToString();
                    GlobalData.DisplayDataReading(text);
                    text = Convert.ToChar(11).ToString() + text + Convert.ToChar(28).ToString() + Convert.ToChar(13).ToString();
                    byte[] bytes = this.encoder.GetBytes(text);
                    clientStream.Write(bytes, 0, bytes.Length);
                    clientStream.Flush();
                    StringBuilder stringBuilder = new StringBuilder();
                    stringBuilder.Append(string.Concat(new string[]
                    {
                        "MSH|^~\\&|||||",
                        DateTime.Now.ToString("yyyyMMddHHmmss"),
                        "||DSR^Q03|",
                        hL7_Parser.getMessageSegment("MSH", 9),
                        "|P|2.3.1||||0||ASCII|||",
                        Convert.ToChar(13).ToString()
                    }));
                    stringBuilder.Append("MSA|AA|" + controlnum1 + "|Message accepted|||0|" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("ERR|0|" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("QAK|SR|OK|" + Convert.ToChar(13).ToString());
                    this._seq++;
                    stringBuilder.Append(string.Concat(new string[]
                    {
                        "QRD|",
                        DateTime.Now.ToString("yyyyMMddHHmmss"),
                        "|R|D|1|||RD|",
                        messageSegment,
                        "|OTH|||T|",
                        Convert.ToChar(13).ToString()
                    }));
                    stringBuilder.Append(string.Concat(new string[]
                    {
                        "QRF|BS-800|",
                        DateTime.Now.ToString("yyyyMMddHHmmss"),
                        "|",
                        DateTime.Now.ToString("yyyyMMddHHmmss"),
                        "|||RCT|COR|ALL||",
                        Convert.ToChar(13).ToString()
                    }));
                    stringBuilder.Append("DSP|1|||||" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("DSP|2|||||" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("DSP|3||" + dT.Rows[0]["PName"].ToString() + "|||" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("DSP|4|||||" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("DSP|5|||||" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("DSP|6|||||" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("DSP|7|||||" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("DSP|8|||||" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("DSP|9|||||" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("DSP|10|||||" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("DSP|11|||||" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("DSP|12|||||" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("DSP|13|||||" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("DSP|14|||||" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("DSP|15|||||" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("DSP|16|||||" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("DSP|17|||||" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("DSP|18|||||" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("DSP|19|||||" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("DSP|20|||||" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("DSP|21||" + messageSegment + "|||" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("DSP|22|||||" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("DSP|23||" + DateTime.Now.ToString("yyyyMMddHHmmss") + "|||" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("DSP|24|||||" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("DSP|25|||||" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("DSP|26||serum|||" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("DSP|27|||||" + Convert.ToChar(13).ToString());
                    stringBuilder.Append("DSP|28|||||" + Convert.ToChar(13).ToString());
                    foreach (DataRow dataRow in dT.Rows)
                    {
                        stringBuilder.Append("DSP|29||" + dataRow["AssayNo"].ToString() + "^^^|||" + Convert.ToChar(13).ToString());
                    }
                    stringBuilder.Append("DSC||" + Convert.ToChar(13).ToString());
                    GlobalData.DisplayDataReading(stringBuilder.ToString());
                    text = Convert.ToChar(11).ToString() + stringBuilder.ToString() + Convert.ToChar(28).ToString() + Convert.ToChar(13).ToString();
                    bytes = this.encoder.GetBytes(text);
                    clientStream.Write(bytes, 0, bytes.Length);
                    clientStream.Flush();
                }
            }
        }
        catch (Exception ex)
        {
            GlobalData.DisplayDataReading(ex.Message);
        }
    }



    private void LogTrace(string message)
    {
        try
        {
            using (StreamWriter sw = new StreamWriter(traceFile, true))
            {
                sw.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} - {message}");
            }
        }
        catch
        {
            // Fail-safe: do nothing if logging fails
        }
    }

    public void closeCon()
    {
        try { listenThread?.Abort(); } catch { }
        try { tcpListener?.Stop(); } catch { }

        LogTrace("Server closed.");
    }
}
