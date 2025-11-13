using System;
using System.Data;
using System.IO.Ports;
using System.Text;

public class RS232_Maglumi
{
    private SerialPort port = new SerialPort();
    private string Machine = "";
    private string sendData = "";
    private bool isTransfer = false;
    private string MsgData = "";
    private string NextMsg = "";

    private enum TransferState { Idle, SentENQ, SentSTX, SendingData, SentETX }
    private TransferState currentState = TransferState.Idle;

    private int Prefix = 1;
    private int strIndex = 0;

    private DataLog traceLog = new DataLog();

    private string _RequestCode = "";

    public void load()
    {
        Machine = Util.getApp("Machine");
        traceLog.strPrefix = "MaglumiTrace";

        GlobalData.OpenPort();
        port = GlobalData.comPort;
        port.DataReceived += port_DataReceived;
    }

    private void port_DataReceived(object sender, SerialDataReceivedEventArgs e)
    {
        if (!port.IsOpen) return;

        int bytes = port.BytesToRead;
        byte[] buffer = new byte[bytes];
        port.Read(buffer, 0, bytes);
        string rec_msg = Util.ByteArrayToHexString(buffer).Trim();

        traceLog.GeneralLog("RECV: " + rec_msg);

        MsgData += rec_msg;

        // Handle control characters
        if (rec_msg == "05" || rec_msg == "02" || rec_msg == "03" || rec_msg == "04")
        {
            SendACK();
        }

        // Handle data transfer state
        if (isTransfer)
        {
            HandleDataTransfer(rec_msg);
        }

        // Check for complete ASTM message
        if (MsgData.StartsWith("05") && MsgData.EndsWith("04"))
        {
            string hexMessage = MsgData;
            MsgData = "";
            GlobalData.DisplayData(Util.HexString2Ascii(hexMessage));
            Insert(hexMessage);
        }

        // Reset MsgData if garbage
        if (!MsgData.StartsWith("05"))
        {
            MsgData = "";
        }
    }

    private void HandleDataTransfer(string rec_msg)
    {
        if (rec_msg.Contains("06"))
        {
            if (NextMsg == "02" || NextMsg == "03" || NextMsg == "04")
            {
                SendNextFrame(NextMsg);
            }
        }
        else
        {
            SendNextFrame("04"); // Send EOT if no ACK
        }
    }

    private void SendNextFrame(string msg)
    {
        byte[] data = Util.HexStringToByteArray(msg);
        port.Write(data, 0, data.Length);
        traceLog.GeneralLog("SEND: " + msg);

        if (msg == "04") // End of transfer
        {
            isTransfer = false;
            sendData = "";
            NextMsg = "";
            Prefix = 1;
            strIndex = 0;
        }
        else if (msg == "03")
        {
            NextMsg = "04";
        }
    }

    private void SendACK()
    {
        byte[] ack = Util.HexStringToByteArray("06");
        port.Write(ack, 0, ack.Length);
        traceLog.GeneralLog("SEND: 06 (ACK)");
    }

    public void Insert(string Data)
    {
        try
        {
            Data = Data.Replace("05", "").Replace("04", "").Replace("03", "").Replace("02", "").Replace("06", "").Trim();
            Data = Util.HexString2Ascii(Data);

            string[] lines = Data.Split('\r');
            string LabNo = "", Reading = "", Param = "";

            Mac_Observation objObservation = new Mac_Observation();

            foreach (string line in lines)
            {
                if (line.StartsWith("O|"))
                {
                    string[] parts = line.Split('|');
                    if (parts.Length > 2)
                        LabNo = parts[2].Split('^')[0].Trim();
                }
                else if (line.StartsWith("R|"))
                {
                    string[] parts = line.Split('|');
                    if (parts.Length > 3)
                    {
                        string[] subparts = parts[2].Split('^');
                        Param = subparts.Length > 3 ? subparts[3].Split('/')[0].Trim() : "";
                        Reading = parts[3].Split('/')[0].Trim();

                        objObservation.LabNo = LabNo;
                        objObservation.Machine = Machine;
                        objObservation.Param = Machine + "_" + Param;
                        objObservation.Suffix = "";
                        objObservation.Reading = Reading;
                        objObservation.AddRecord();
                    }
                }
                else if (line.StartsWith("Q|"))
                {
                    string[] parts = line.Split('|');
                    if (parts.Length > 2)
                    {
                        string requestLabNo = parts[2].Split('^')[1].Trim();
                        SendMachineParam(requestLabNo);
                        break;
                    }
                }
            }

            if (objObservation.dtRecord.Rows.Count > 0)
                objObservation.Insert();
        }
        catch (Exception ex)
        {
            DataLog errLog = new DataLog();
            errLog.strPrefix = "error";
            errLog.GeneralLog(ex.GetBaseException().ToString());
        }
    }

    public void SendMachineParam(string RequestCode)
    {
        _RequestCode = RequestCode;
        DataTable dt = GlobalData.getOrder(RequestCode);
        StringBuilder sbHash = new StringBuilder();

        sbHash.Append("H|\\^&||PSWD|Maglumi 1000|||||Lis||P|E1394-97|" + DateTime.Now.ToString("yyyyMMdd") + "\r");
        sbHash.Append("P|1\r");

        for (int i = 0; i < dt.Rows.Count; i++)
        {
            sbHash.Append("O|" + (i + 1) + "|" + RequestCode + "||^^^" + dt.Rows[i]["AssayNo"].ToString() + "|R\r");
        }

        sbHash.Append("L|1|N\r");

        sendData = sbHash.ToString();

        DataLog objSendData = new DataLog();
        objSendData.strPrefix = "Order";
        objSendData.GeneralLog(sendData);

        Prefix = 1;
        isTransfer = true;
        NextMsg = "02";

        // Start communication with ENQ
        byte[] enq = Util.HexStringToByteArray("05");
        port.Write(enq, 0, enq.Length);
        traceLog.GeneralLog("SEND: 05 (ENQ)");
    }
}
