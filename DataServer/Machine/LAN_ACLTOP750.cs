using System;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

public class LAN_ACLTOP750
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
    private TcpClient tcpClient;
    private string rec_msg = "";
    private DataTable dtList = new DataTable();
    private NetworkStream clientStream;

    // ✅ New fields to store machine and sender IDs from the query header
    private string _SenderID = "";
    private string _MachineID = "";

    public void load()
    {
        try
        {
            this.Machine = Util.getApp("Machine");
            this.dlll.strPrefix = "Trace";
            this.tcpListener = new TcpListener(IPAddress.Any, Util.GetInt(Util.getApp("PortNo")));
            this.listenThread = new Thread(new ThreadStart(this.ListenForClients));
            this.listenThread.Start();
            this.dl.GeneralLog(string.Concat(new object[]
            {
                "HL7 Server(Port No.",
                Util.GetInt(Util.getApp("PortNo")),
                ") : ",
                DateTime.Now.ToString()
            }));
        }
        catch (Exception ex)
        {
            this.dl.GeneralLog(ex.Message);
            throw ex;
        }
    }

    private void ListenForClients()
    {
        this.tcpListener.Start();
        while (true)
        {
            TcpClient tcpClient = this.tcpListener.AcceptTcpClient();
            Thread thread = new Thread(new ParameterizedThreadStart(this.HandleClientComm));
            thread.Start(tcpClient);
            if (tcpClient.Connected)
            {
                GlobalData.DisplayData("R-Connected");
            }
        }
    }

    private void HandleClientComm(object client)
    {
        this.tcpClient = (TcpClient)client;
        this.clientStream = this.tcpClient.GetStream();
        byte[] array = new byte[this.tcpClient.ReceiveBufferSize];

        while (true)
        {
            int num = 0;
            try
            {
                num = this.clientStream.Read(array, 0, 4096);
            }
            catch
            {
                break;
            }
            if (num == 0)
            {
                break;
            }
            try
            {
                this.encoder = new ASCIIEncoding();
                Debug.WriteLine(this.encoder.GetString(array, 0, num));
                string text = Util.ByteArrayToHexString(array);
                int num2 = text.IndexOf("00");
                if (num2 == -1)
                {
                    num2 = text.Length;
                }
                text = text.Substring(0, num2).Trim();
                array = new byte[4096];
                GlobalData.DisplayData(text);
                GlobalData.DisplayDataReading(Util.HexString2Ascii(text));
                this.rec_msg = text;
                this.dlll.GeneralLog("Machine:".PadLeft(15, ' ') + Util.HexString2Ascii(text));

                // Transfer handling logic
                if (this.isTransfer)
                {
                    if (this.rec_msg == "06")
                    {
                        if (this.sendData.Length == 0)
                        {
                            this.SendMsg(this.clientStream, Convert.ToChar(4).ToString());
                            this.isTransfer = false;
                            this.dtList = new DataTable();
                            this.rec_msg = "";
                        }
                        else if (this.sendData.Length > 240)
                        {
                            string text2 = this.Prefix + this.sendData.Substring(0, 240);
                            this.Prefix++;
                            if (this.Prefix > 7) this.Prefix = 0;
                            this.sendData = this.sendData.Substring(240);
                            text2 = string.Concat(new string[]
                            {
                                Convert.ToChar(2).ToString(),
                                text2,
                                Convert.ToChar(23).ToString(),
                                Util.computeCheckSum(Convert.ToChar(2).ToString() + text2 + Convert.ToChar(23).ToString()),
                                "\r\n"
                            });
                            this.SendMsg(this.clientStream, text2);
                        }
                        else
                        {
                            string text2 = this.Prefix + this.sendData;
                            this.Prefix++;
                            if (this.Prefix > 7) this.Prefix = 0;
                            text2 = string.Concat(new string[]
                            {
                                Convert.ToChar(2).ToString(),
                                text2,
                                Convert.ToChar(3).ToString(),
                                Util.computeCheckSum(Convert.ToChar(2).ToString() + text2 + Convert.ToChar(3).ToString()),
                                "\r\n"
                            });
                            this.SendMsg(this.clientStream, text2);
                            this.sendData = "";
                            this.rec_msg = "";
                        }
                    }
                    else
                    {
                        this.SendMsg(this.clientStream, Convert.ToChar(5).ToString());
                        this.isTransfer = false;
                        this.sendData = "";
                        this.Prefix = 1;
                        this.rec_msg = "";
                    }
                }

                if (text.StartsWith("05") || text.EndsWith("0A"))
                {
                    this.SendAck(this.clientStream);
                }

                this.msg = (this.msg + " " + text).Trim();
                if (!this.msg.StartsWith("05"))
                {
                    this.msg = "";
                }
                if (this.msg.StartsWith("05") && this.msg.EndsWith("04"))
                {
                    DataLog dataLog = new DataLog { strPrefix = "Hexdata" };
                    dataLog.GeneralLog(this.msg);
                    this.Insert(this.msg);
                    this.msg = "";
                }
            }
            catch (Exception ex)
            {
                new DataLog().GeneralLog(ex.Message);
            }
        }
    }

    private void SendAck(NetworkStream clientStream)
    {
        this.dlll.GeneralLog("Host:".PadLeft(15, ' ') + Util.HexString2Ascii("06"));
        byte[] bytes = this.encoder.GetBytes(Convert.ToChar(6).ToString());
        clientStream.Write(bytes, 0, bytes.Length);
    }

    private void SendMsg(NetworkStream clientStream, string msg)
    {
        GlobalData.DisplayDataReading(msg);
        this.dlll.GeneralLog("Host:".PadLeft(15, ' ') + msg);
        byte[] bytes = this.encoder.GetBytes(msg);
        clientStream.Write(bytes, 0, bytes.Length);
    }

    public void Insert(string Data)
    {
        this.msg = "";
        try
        {
            Data = Util.HexString2Ascii(Data);
            string[] array = Regex.Split(Data, "\r\n");
            Data = "";
            for (int i = 0; i < array.Length - 1; i++)
            {
                Data += array[i].Substring(2, array[i].Length - 5);
            }
            array = Data.Split('\r');

            string text = "";
            Mac_Observation mac_Observation = new Mac_Observation();

            for (int i = 0; i < array.Length - 1; i++)
            {
                try
                {
                    // ✅ Capture MachineID and SenderID from header
                    if (array[i].StartsWith("H|"))
                    {
                        string[] parts = array[i].Split('|');
                        if (parts.Length > 2)
                        {
                            _SenderID = parts.Length > 2 ? parts[2].Replace("\\", "").Trim() : "";
                            _MachineID = parts.Length > 4 ? parts[4].Trim() : "";
                        }
                    }
                    else if (array[i].StartsWith("Q|"))
                    {
                        text = array[i].Split('|')[2].Split('^')[1].Trim();
                        this.dl.GeneralLog("Query from MachineID=" + _MachineID + ", SenderID=" + _SenderID);
                        this.SendMachineParam(text);
                        break;
                    }
                    else if (array[i].StartsWith("O|"))
                    {
                        text = array[i].Split('|')[2].Trim();
                    }
                    else if (array[i].StartsWith("R|"))
                    {
                        string text2 = array[i].Split('|')[2].Split('^')[3].Trim();
                        string text3 = array[i].Split('|')[3].Trim();
                        string text4 = array[i].Split('|')[4].Trim();
                        string text5 = "";
                        try
                        {
                            text5 = array[i].Split('|')[12].Trim();
                            if (string.IsNullOrEmpty(text5))
                                text5 = DateTime.Now.ToString("yyyyMMddHHmmss");
                        }
                        catch
                        {
                            text5 = DateTime.Now.ToString("yyyyMMddHHmmss");
                        }

                        string app = Util.getApp("Cutofftime_Hour");
                        if (!double.TryParse(app, NumberStyles.Any, CultureInfo.InvariantCulture, out double num))
                        {
                            num = 2.0;
                        }

                        if (DateTime.TryParseExact(text5, "yyyyMMddHHmmss", null, DateTimeStyles.None, out DateTime d))
                        {
                            if ((DateTime.Now - d).TotalHours <= num)
                            {
                                if (text3 != "----" && text2.Length < 15 && text3.Length < 10)
                                {
                                    mac_Observation.LabNo = text;
                                    mac_Observation.Param = this.Machine + "_" + text2 + "_" + text4;
                                    mac_Observation.Machine = this.Machine;
                                    mac_Observation.Reading = text3;
                                    mac_Observation.dtentry = text5;
                                    mac_Observation.Modelno = Util.getApp("ModelNo");
                                    mac_Observation.RunningMachineId = Util.getApp("RuningMachineid");
                                    mac_Observation.AddRecord();
                                }
                            }
                            else
                            {
                                this.dl.GeneralLog("SKIPPED cutoff: Barcode=" + text + ", Code=" + text2 + ", Value=" + text3 + ", ProcessDate=" + text5);
                            }
                        }
                        else
                        {
                            this.dl.GeneralLog("Invalid process date: " + text5);
                        }
                    }
                }
                catch (Exception ex2)
                {
                    new DataLog { strPrefix = "errorinsert" }.GeneralLog(ex2.ToString());
                }
            }

            if (mac_Observation.dtRecord.Rows.Count > 0)
            {
                mac_Observation.Insert();
                mac_Observation.dtRecord.Clear();
            }
        }
        catch (Exception ex3)
        {
            new DataLog().GeneralLog(ex3.Message);
        }
    }

    public void SendMachineParam(string RequestCode)
    {
        this._RequestCode = RequestCode;
        DataTable dT = Util_local.getDT($"CALL select_MachineOrder('{this.Machine}','{RequestCode}','') ");
        StringBuilder stringBuilder = new StringBuilder();
        StringBuilder stringBuilder2 = new StringBuilder();
        string text = "";
        string text2 = "";

        for (int i = 0; i < dT.Rows.Count; i++)
        {
            if (dT.Rows.Count - 1 != i)
                stringBuilder2.Append("^^^" + dT.Rows[i]["AssayNo"].ToString() + "@");
            else
                stringBuilder2.Append("^^^" + dT.Rows[i]["AssayNo"].ToString());

            text = dT.Rows[i]["Pname"].ToString();
            text2 = dT.Rows[i]["Patient_ID"].ToString();
        }

        // ✅ Use MachineID and SenderID from received query header
        stringBuilder.Append("H|@^\\|" + _SenderID + "||" + _MachineID + "|||||" + this.Machine + "||P|1394-97|" + DateTime.Now.ToString("yyyyMMddHHmmss") + "\r");
        stringBuilder.Append("P|1|" + text2 + "|||" + text + "^^^^|||||||||||||||||||||||||||||\r");
        stringBuilder.Append("O|1|" + RequestCode + "||" + stringBuilder2.ToString() + "|R|" + DateTime.Now.ToString("yyyyMMddHHmmss") + "|||||A||||P||||||||||Q\r");
        stringBuilder.Append("L|1|F\r");

        this.sendData = stringBuilder.ToString();
        new DataLog { strPrefix = "Order" }.GeneralLog(this.sendData);
        this.Prefix = 1;
        this.isTransfer = true;

        GlobalData.DisplayDataReading(Util.HexString2Ascii("05"));
        this.SendMsg(this.clientStream, Convert.ToChar(5).ToString());
    }

    public void closeCon()
    {
        this.tcpClient.GetStream().Close();
        this.tcpClient.Close();
        this.listenThread.Abort();
        this.tcpListener.Stop();
    }
}
