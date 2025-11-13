using System;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Data;
using System.Text.RegularExpressions;
using System.ComponentModel;
using System.IO;

public class LAN_Alinity
{
    private TcpListener tcpListener;
    private Thread listenThread;
    private DataLog dlll = new DataLog();
    private ASCIIEncoding encoder;
    private DataLog dl = new DataLog();
    private string msg = "";
    private string Machine = "";
    private bool isTransfer = false;
    private string _RequestCode = "";
    private string sendData = "";
    private int Prefix = 1;
    private int strIndex = 0;
    private TcpClient client;
    private string LastMsg = "";
    private string rec_msg = "";
    private DataTable dtList = new DataTable();
    private NetworkStream clientStream;
    private BackgroundWorker bwWork = new BackgroundWorker();
    public string ss = "";

    // Trace log variables
    private string TracePath = AppDomain.CurrentDomain.BaseDirectory + "AlinityTrace.log";
    private object traceLock = new object();

    private void RotateTraceIfNeeded()
    {
        try
        {
            FileInfo fi = new FileInfo(TracePath);
            if (fi.Exists && fi.Length > 5 * 1024 * 1024) // 5 MB
            {
                string newName = TracePath + "." + DateTime.Now.ToString("yyyyMMddHHmmss");
                File.Move(TracePath, newName);
            }
        }
        catch { }
    }

    private void Trace(string message)
    {
        try
        {
            RotateTraceIfNeeded();
            string log = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " | " + message;
            lock (traceLock)
            {
                File.AppendAllText(TracePath, log + Environment.NewLine);
            }
            dlll.GeneralLog("TRACE: " + message);
        }
        catch { }
    }

    public void load()
    {
        try
        {
            this.Machine = Util.getApp("Machine").Trim();
            dlll.strPrefix = "Trace";

            this.tcpListener = new TcpListener(IPAddress.Any, Util.GetInt(Util.getApp("PortNo")));
            this.listenThread = new Thread(new ThreadStart(this.ListenForClients));
            this.listenThread.Start();

            Trace("Listener started on port " + Util.getApp("PortNo"));

            // Timer for sync
            System.Timers.Timer timer1 = new System.Timers.Timer();
            timer1.Interval = Util.GetInt(Util.getApp("SyncInterval"));
            timer1.Elapsed += new System.Timers.ElapsedEventHandler(time_Elapsed);
            timer1.Enabled = true;
            timer1.Start();

            // Background worker
            bwWork.DoWork += new DoWorkEventHandler(bwWork_DoWork);
            bwWork.RunWorkerAsync();
        }
        catch (Exception ex)
        {
            this.dl.GeneralLog(ex.Message);
            Trace("Error in load(): " + ex.Message);
            throw;
        }
    }

    private void ListenForClients()
    {
        this.tcpListener.Start();
        Trace("Listener started. Waiting for clients...");
        while (true)
        {
            TcpClient client = this.tcpListener.AcceptTcpClient();
            Trace("Accepted client from " + ((IPEndPoint)client.Client.RemoteEndPoint).ToString());
            Thread clientThread = new Thread(new ParameterizedThreadStart(this.HandleClientComm));
            clientThread.Start(client);
        }
    }

    private void time_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
    {
        if (!bwWork.IsBusy)
            bwWork.RunWorkerAsync();
    }

    private void bwWork_DoWork(object sender, DoWorkEventArgs e)
    {
        // Optional periodic maintenance
    }

    private void Ack()
    {
        this.SendMsg(clientStream, Convert.ToChar(5).ToString());
    }

    private void HandleClientComm(object client)
    {
        TcpClient tcpClient = (TcpClient)client;
        Trace("HandleClientComm started for " + tcpClient.Client.RemoteEndPoint);
        clientStream = tcpClient.GetStream();
        byte[] message = new byte[tcpClient.ReceiveBufferSize];

        while (true)
        {
            int bytesRead = 0;
            try
            {
                bytesRead = clientStream.Read(message, 0, 4096);
            }
            catch
            {
                Trace("Read failed / client disconnected: " + tcpClient.Client.RemoteEndPoint);
                break;
            }

            if (bytesRead == 0)
            {
                Trace("Client closed connection (bytesRead == 0)");
                break;
            }

            try
            {
                this.encoder = new ASCIIEncoding();
                string hexMessage = Util.ByteArrayToHexString(message);
                int str_ind = hexMessage.IndexOf("00");
                if (str_ind == -1) str_ind = hexMessage.Length;
                hexMessage = hexMessage.Substring(0, str_ind).Trim();
                message = new byte[4096];

                Trace("Raw buffer hex (len " + bytesRead + "): " + (hexMessage.Length > 400 ? hexMessage.Substring(0, 400) + "..." : hexMessage));

                GlobalData.DisplayData(hexMessage);
                string ascii = Util.HexString2Ascii(hexMessage);
                Trace("Trimmed hex -> ASCII: " + ascii.Replace("\r", "\\r").Replace("\n", "\\n"));

                GlobalData.DisplayDataReading(ascii);
                rec_msg = hexMessage;
                ss = rec_msg;
                dlll.GeneralLog("Machine:".PadLeft(15, ' ') + ascii);

                Trace("rec_msg set: " + rec_msg + " | isTransfer=" + isTransfer + " | Prefix=" + Prefix + " | strIndex=" + strIndex);

                // Transfer logic
                if (isTransfer)
                {
                    HandleTransfer();
                }
                else if (rec_msg == "06")
                {
                    Trace("Received ENQ (0x06) -> sending EOT (0x04)");
                    SendMsg(clientStream, Convert.ToChar(4).ToString());
                    isTransfer = false;
                    sendData = "";
                    Prefix = 1;
                }

                if (rec_msg.StartsWith("05") || rec_msg.EndsWith("0A"))
                {
                    Trace("Detected ENQ (05) or LF (0A) pattern, auto ACK");
                    this.SendAck(clientStream);
                }

                if (!msg.StartsWith("05")) msg = "";
                msg = (msg + " " + hexMessage).Trim();

                if (msg.StartsWith("05") && msg.EndsWith("04"))
                {
                    Trace("Complete message assembled. Length hex: " + msg.Length);
                    DataLog dm = new DataLog { strPrefix = "Hexdata" };
                    dm.GeneralLog(msg);
                    Insert(msg);
                    msg = "";
                }
            }
            catch (Exception ex)
            {
                DataLog d1 = new DataLog();
                d1.GeneralLog(ex.Message);
                Trace("HandleClientComm error: " + ex.Message);
            }
        }
    }

    private void HandleTransfer()
    {
        if (rec_msg == "06")
        {
            string[] frames = sendData.Split('\n');
            Trace("Transfer: rec_msg==06, frames=" + frames.Length + ", strIndex=" + strIndex + "");
            if (strIndex >= frames.Length)
            {
                Prefix = 1;
                strIndex = 0;
                Trace("Transfer complete, sending EOT");
                SendMsg(clientStream, Convert.ToChar(4).ToString());
                isTransfer = false;
                sendData = "";
            }
            else
            {
                string MsgFrame = Prefix + frames[strIndex];
                Prefix = (Prefix + 1) % 8;
                strIndex++;

                if (MsgFrame.Contains(""))
                    MsgFrame = Convert.ToChar(2).ToString() + MsgFrame + Convert.ToChar(3).ToString() + Util.computeCheckSum(Convert.ToChar(2) + MsgFrame) + "\r\n";
                else
                    MsgFrame = Convert.ToChar(2).ToString() + MsgFrame + Convert.ToChar(3).ToString() + Util.computeCheckSum(Convert.ToChar(2) + MsgFrame + Convert.ToChar(3)) + "\r\n";

                Trace("Sending transfer frame Prefix=" + Prefix + " idx=" + (strIndex - 1) + " len=" + MsgFrame.Length);
                SendMsg(clientStream, MsgFrame);
            }
        }
        else
        {
            Trace("Transfer aborted - unexpected rec_msg=" + rec_msg);
            SendMsg(clientStream, Convert.ToChar(4).ToString());
            isTransfer = false;
            sendData = "";
            Prefix = 1;
        }
    }

    private void SendAck(NetworkStream clientStream)
    {
        dlll.GeneralLog("Host:".PadLeft(15, ' ') + Util.HexString2Ascii("06"));
        Trace("Sending ACK (0x06) to client");
        byte[] buffer = this.encoder.GetBytes(Convert.ToChar(6).ToString());
        clientStream.Write(buffer, 0, buffer.Length);
    }

    private void SendMsg(NetworkStream clientStream, string msg)
    {
        Trace("SendMsg -> " + msg.Replace("\r", "\\r").Replace("\n", "\\n"));
        GlobalData.DisplayDataReading(msg);
        dlll.GeneralLog("Host:".PadLeft(15, ' ') + msg);
        byte[] buffer = this.encoder.GetBytes(msg);
        clientStream.Write(buffer, 0, buffer.Length);
    }

    public void Insert(string Data)
    {
        try
        {
            Trace("Insert() called with hex length " + (Data.Length > 0));
            Data = Util.HexString2Ascii(Data);
            Trace("Insert ascii preview: " + (Data.Length > 500 ? Data.Substring(0, 500) + "..." : Data));

            string[] lines = Regex.Split(Data, "\r\n");
            Data = "";

            for (int i = 0; i < lines.Length - 1; i++)
            {
                if (lines[i].Length > 5)
                    Data += lines[i].Substring(2, lines[i].Length - 5);
            }

            lines = Data.Split('\r');
            string LabNo = "";
            Machine = Util.getApp("Machine").Trim();
            Mac_Observation obj = new Mac_Observation();
            string reading = "";

            for (int i = 1; i < lines.Length - 1; i++)
            {
                try
                {
                    if (lines[i].StartsWith("O|"))
                    {
                        LabNo = lines[i].Split('|')[2].Trim();
                        Trace("Parsed O| segment. LabNo=" + LabNo);
                    }
                    else if (lines[i].StartsWith("R|"))
                    {
                        Trace("Parsed R| segment raw: " + lines[i]);
                        string date = DateTime.Now.ToString("yyyyMMddHHmmss");
                        try
                        {
                            date = lines[i].Split('|')[12].Trim();
                            if (string.IsNullOrEmpty(date))
                                date = DateTime.Now.ToString("yyyyMMddHHmmss");
                        }
                        catch { }

                        string machineid = lines[i].Split('|')[13].Trim();
                        string Param_Name = lines[i].Split('|')[2].Split('^')[3].Trim();
                        string readindchech = lines[i].Split('|')[2].Split('^')[6].Trim();

                        if (readindchech == "F")
                            reading = lines[i].Split('|')[3].Trim();

                        obj.LabNo = LabNo;
                        obj.dtentry = date;
                        obj.Param = Machine + "_" + Param_Name;
                        obj.Machine = Machine;
                        obj.Reading = reading;
                        obj.Result = machineid;
                        obj.Modelno = Util.getApp("ModelNo");
                        obj.RunningMachineId = Util.getApp("RuningMachineid");

                        Trace("Parsed Result: LabNo=" + LabNo + ", Param=" + Param_Name + ", Reading=" + reading + ", machineid=" + machineid + ", date=" + date + "");

                        if (!string.IsNullOrEmpty(LabNo) && !string.IsNullOrEmpty(obj.Reading) && obj.Reading != "----")
                        {
                            Trace("AddRecord called for LabNo=" + LabNo);
                            obj.AddRecord();
                            reading = string.Empty;
                        }
                    }
                    else if (lines[i].StartsWith("Q|"))
                    {
                        LabNo = lines[i].Split('|')[2].Split('^')[1].Trim();
                        Trace("Parsed Q| segment. LabNo=" + LabNo);
                        SendMachineParam(LabNo.Trim());
                        break;
                    }
                }
                catch (Exception exInner)
                {
                    Trace("Insert inner parse error: " + exInner.Message);
                }
            }

            if (obj.dtRecord.Rows.Count > 0)
            {
                Trace("Calling obj.Insert() to push " + obj.dtRecord.Rows.Count + " rows to DB");
                obj.Insert();
                obj.dtRecord.Clear();
            }

            ss = "";
        }
        catch (Exception ex)
        {
            Trace("InsertSection exception: " + ex.ToString());
            GlobalData.DisplayData("InsertSection: " + ex.ToString());
        }
    }

    public void SendMachineParam(string RequestCode)
    {
        if (string.IsNullOrEmpty(RequestCode)) return;

        RequestCode = RequestCode.Trim();
        GlobalData.DisplayData("Order: " + RequestCode);
        Trace("Preparing order for RequestCode=" + RequestCode);

        DataTable dt = Util_local.getDT("CALL select_MachineOrder('" + Machine + "','" + RequestCode + "','')");
        StringBuilder sb = new StringBuilder();
        string pname = "", PatientID = "", DOB = "", Gender = "", sampletype = "";
        int num = 1;

        sampletype = RequestCode.Contains("U") ? "Urine" : "Serum";

        for (int i = 0; i < dt.Rows.Count; i++)
        {
            sb.Append("O|" + num + "|" + RequestCode + "||^^^" + dt.Rows[i]["AssayNo"] + "|||||||N||||||||||||||O\r\n");
            num++;
            pname = dt.Rows[i]["Pname"].ToString();
            PatientID = dt.Rows[i]["Patient_ID"].ToString();
        }

        StringBuilder sbHash = new StringBuilder();

        if (dt.Rows.Count > 0)
        {
            sbHash.Append("H|\\^&||||||||||P\r\n");
            sbHash.Append("P|1|||" + RequestCode + "|^" + pname + "^||" + DOB + "|" + Gender + "|||||||||||||||||Immuno\r\n");
            sbHash.Append(sb.ToString());
            sbHash.Append("C|1|L|Order comment.|G\r\n");
            sbHash.Append("L|1\r");
        }
        else
        {
            sbHash.Append("H|\\^&||||||||||P\r\n");
            sbHash.Append("Q|1|^" + RequestCode + "||^^^ALL||||||||X\r\n");
            sbHash.Append("L|\r");
        }

        this.sendData = sbHash.ToString();
        new DataLog { strPrefix = "Order" }.GeneralLog(this.sendData);
        this.Prefix = 1;
        this.isTransfer = true;
        Trace("Order payload prepared, length=" + sendData.Length);
        SendMsg(clientStream, Convert.ToChar(5).ToString());
    }

    public void closeCon()
    {
        try
        {
            Trace("Closing listener and threads");
            this.listenThread.Abort();
            this.tcpListener.Stop();
        }
        catch (Exception ex)
        {
            Trace("Error closing connection: " + ex.Message);
        }
    }
}
