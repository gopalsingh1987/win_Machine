using System;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

public class LAN_MINICAP
{
    private TcpListener tcpListener;

    private Thread listenThread;

    private DataLog dl = new DataLog();

    private ASCIIEncoding encoder;

    private string msg = "";

    private string Machine = "";

    private bool isTransfer = false;

    private string sendData = "";

    private int Prefix = 1;

    private Mac_Observation objMac = new Mac_Observation();

    private TcpClient client;

    private string LastMsg = "";

    private string rec_msg = "";

    private DataTable dtList = new DataTable();

    public NetworkStream stream;

    public void load()
    {
        try
        {
            Machine = Util.getApp("Machine");
            tcpListener = new TcpListener(IPAddress.Any, Util.GetInt(Util.getApp("PortNo")));
            listenThread = new Thread(ListenForClients);
            listenThread.Start();
            dl.GeneralLog("HL7 Server(Port No." + Util.GetInt(Util.getApp("PortNo")) + ") : " + DateTime.Now.ToString());
         //     Insert("");
        }
        catch (Exception ex)
        {
            dl.GeneralLog(ex.Message);
            throw ex;
        }
    }

    private void ListenForClients()
    {
        tcpListener.Start();
        while (true)
        {
            TcpClient parameter = tcpListener.AcceptTcpClient();
            Thread thread = new Thread(HandleClientComm);
            thread.Start(parameter);
        }
    }

    private void HandleClientComm(object client)
    {
        TcpClient tcpClient = (TcpClient)client;
        stream = tcpClient.GetStream();
        byte[] array = new byte[4096];
        while (true)
        {
            bool flag = true;
            int num = 0;
            try
            {
                num = stream.Read(array, 0, 4096);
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
                encoder = new ASCIIEncoding();
                Debug.WriteLine(encoder.GetString(array, 0, num));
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
                SendAck(stream);
                msg = msg + " " + text;
                msg = msg.Trim();
                if (!msg.StartsWith("02"))
                {
                    msg = "";
                }
                if (msg.StartsWith("02") && msg.EndsWith("04"))
                {
                    Insert(msg);
                    msg = "";
                }
                else if (msg.StartsWith("02") && msg.EndsWith("03"))
                {
                    Insert(msg);
                    msg = "";
                }
            }
            catch (Exception ex)
            {
                DataLog dataLog = new DataLog();
                dataLog.GeneralLog(ex.Message);
            }
        }
    }

    private void SendMsg(string _msg, NetworkStream clientStream)
    {
        byte[] bytes = encoder.GetBytes(_msg);
        clientStream.Write(bytes, 0, bytes.Length);
    }

    private void SendAck(NetworkStream clientStream)
    {
        GlobalData.DisplayData("ACK");
        byte[] bytes = encoder.GetBytes(Convert.ToChar(2).ToString() + Convert.ToChar(6) + Convert.ToChar(3));
        clientStream.Write(bytes, 0, bytes.Length);
    }

    public void Insert(string Data)
    {
       // Data = "02 4A 30 30 30 31 53 53 30 30 30 30 36 32 34 32 20 20 20 20 20 44 55 4D 4D 59 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 4D 30 33 34 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 30 36 2E 36 37 67 2F 64 6C 20 20 20 20 53 44 41 32 35 30 30 30 30 30 30 33 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 41 44 4D 31 36 30 31 32 30 32 35 30 36 41 6C 62 75 6D 69 6E 20 20 20 41 6C 70 68 61 20 31 20 20 20 41 6C 70 68 61 20 32 20 20 20 42 65 74 61 20 31 20 20 20 20 42 65 74 61 20 32 20 20 20 20 47 61 6D 6D 61 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 30 35 30 2E 35 30 30 34 2E 38 30 31 32 2E 30 30 30 37 2E 34 30 30 35 2E 32 30 32 30 2E 31 30 30 30 30 30 30 30 30 30 30 30 30 30 30 30 30 30 30 30 30 30 33 2E 33 37 30 30 2E 33 32 30 30 2E 38 30 30 30 2E 34 39 30 30 2E 33 35 30 31 2E 33 34 30 30 30 30 30 30 30 30 30 30 30 30 30 30 30 30 30 30 30 30 4D 2D 42 61 6E 64 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 30 30 37 2E 33 30 30 30 30 30 30 30 30 30 30 30 30 30 30 30 30 30 2E 34 39 30 30 30 30 30 30 30 30 30 30 30 30 30 30 30 30 30 31 2E 30 32 30 31 2E 30 30 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 30 30 04";
        msg = "";
        try
        {
            string[] array = Regex.Split(Data, "03");
            Data = "";
            Machine = Util.getApp("Machine");
            objMac.Machine = Machine;
            for (int i = 0; i < array.Length; i++)
            {
                Data = array[i].Replace("02", "").Trim();
                Data = Util.HexString2Ascii(Data);
                if (Data.Length > 50)
                {
                    Data = Util.HexString2Ascii(array[i]);
                    string Labno = Data.Substring(6, 15).Trim();
                    string MParammeter = Data.Substring(267, 100);
                    string MReading = Data.Substring(418, 100);

                    string date = "";
                    try
                    {
                       date = DateTime.Now.ToString("yyyyMMddHHmmss");

                    }
                    catch (Exception p)
                    {
                        GlobalData.DisplayData(p.Message);
                        date = DateTime.Now.ToString("yyyyMMddHHmmss");
                    }



                    int r1 = 0;
                    for (int p = 0; p < MParammeter.Length; p += 10)
                    {
                        string param = MParammeter.Substring(p, 10).Replace(" ", "");
                        string read = MReading.Substring(r1, 5).TrimStart('0');
                        r1 += 5;
                        if (read.StartsWith("."))
                        {
                            read = "0" + read;
                        }
                        objMac.LabNo = Labno.Trim();
                        objMac.Machine = Machine;
                        objMac.Param = Machine + "_" + param.Trim();
                        objMac.Reading = read.Trim();
                        objMac.Modelno = Util.getApp("ModelNo");
                        objMac.RunningMachineId = Util.getApp("RuningMachineid");
                        objMac.dtentry = date;
                        if (!string.IsNullOrEmpty(param.Trim()))
                        {
                            objMac.AddRecord();
                        }
                    }
                }
                else
                {
                    //string text2 = Data.Trim();
                    //if (!string.IsNullOrEmpty(text2))
                    //{
                    //    SendMachineParam(text2);
                    //}
                }
            }
            if (objMac.dtRecord.Rows.Count > 0)
            {
                objMac.Insert();
            }
        }
        catch (Exception ex)
        {
            DataLog dataLog = new DataLog();
            dataLog.GeneralLog(ex.Message);
        }
    }

    public void SendMachineParam(string RequestCode)
    {
        try
        {
            GlobalData.DisplayData("orderInsert " + RequestCode);
            string labnowithsymbol = RequestCode.Substring(0, 1).Trim();
            GlobalData.DisplayData("labnowithsymbol " + labnowithsymbol);
            RequestCode = RequestCode.Substring(1).Trim();
            GlobalData.DisplayData("RequestCode " + RequestCode);
            StringBuilder sb = new StringBuilder();
            DataTable dt = Util_local.getDT("CALL select_MachineOrder('" + Machine + "','" + RequestCode + "','') ");
            if (dt.Rows.Count > 0)
            {
                GlobalData.DisplayData("dtRows.Count " + dt.Rows.Count);
                string RequestCodeBatch = RequestCode.ToString();
                string LabNo = RequestCode.ToString().Trim();
                string order = null;
                sb = new StringBuilder();
                for (int i = dt.Rows.Count - 1; i < dt.Rows.Count; i++)
                {
                    string Age = dt.Rows[0]["Age"].ToString().Split(' ')[0].Trim().PadLeft(3, '0');
                    GlobalData.DisplayData("Age " + Age);
                    string FinalDOB = DateTime.Now.AddYears(-1 * Util.GetInt(Age)).ToString("ddMMyyyy");
                    string Gender = dt.Rows[0]["Gender"].ToString().Substring(0, 1);
                    string Sampledate = "20230321100548";
                    string date0 = DateTime.ParseExact(Sampledate, "yyyyMMddHHmmss", CultureInfo.InvariantCulture).ToString("ddMMyyyy");
                    string Assayno = dt.Rows[0]["Assayno"].ToString();
                    string PName = dt.Rows[0]["PName"].ToString().Trim();
                    string DoctorName = dt.Rows[0]["DoctorName"].ToString().Trim();
                    order = Convert.ToChar(2).ToString();
                    order = ((!labnowithsymbol.Contains("V")) ? ((!labnowithsymbol.Contains("@")) ? (order + "NoOrder0001" + LabNo.PadRight(15) + "Dummy".PadRight(30) + FinalDOB + Gender + Age + "BIO                 " + date0 + "                                                                                                                                                           ") : (order + "@0001" + LabNo.PadRight(15) + PName.PadRight(30) + FinalDOB + Gender + Age + "BIO                 " + date0 + "".PadRight(5) + DoctorName.PadRight(30) + "Test2".PadRight(30) + "Test3".PadRight(30) + "Test4".PadRight(30) + "Test5".PadRight(30))) : (order + "V0001" + LabNo.PadRight(15) + PName.PadRight(30) + FinalDOB + Gender + Age + "BIO                 " + date0 + "".PadRight(5) + DoctorName.PadRight(30) + "Test2".PadRight(30) + "Test3".PadRight(30) + "Test4".PadRight(30) + "Test5".PadRight(30)));
                    string d = Util.HexString2Ascii("03");
                    order += d;
                }
                DataLog dataLog = new DataLog();
                dataLog.strPrefix = "Order";
                dataLog.GeneralLog(order);
                SendMsg(order, stream);
                GlobalData.DisplayDataReading(order);
            }
        }
        catch (Exception q)
        {
            GlobalData.DisplayData("ordererror " + q.Message);
            GlobalData.DisplayData("ordererror " + q.InnerException.ToString());
        }
    }

    public void closeCon()
    {
        listenThread.Abort();
        tcpListener.Stop();
    }
}
